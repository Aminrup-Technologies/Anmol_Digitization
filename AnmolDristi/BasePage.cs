using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;
using System.Web.SessionState;
using System.Web.UI;

namespace AnmolDristi  // use your project namespace
{
    public class BasePage : System.Web.UI.Page
    {
        private readonly string _connString = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        private const string SessionPermSetKey = "PH_UserPermSet";

        protected virtual bool ValidateTokenOnEveryRequest => true;

        protected string CurrentEmployeeCode => Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : string.Empty;
        protected string CurrentEmployeeName => Session["USERNAME"] != null ? Session["USERNAME"].ToString() : string.Empty;
        protected string CurrentEmployeeFName => Session["USERFNAME"] != null ? Session["USERFNAME"].ToString() : string.Empty;
        protected string CurrentLoginToken => Session["LoginToken"] != null ? Session["LoginToken"].ToString() : null;
        protected string ActiveSessionId => Session["ActiveSessionId"] != null ? Session["ActiveSessionId"].ToString() : null;

        protected override void OnInit(EventArgs e)
        {
            base.OnInit(e);
            EnsureSessionValid();
            RedirectIfActionRequired();
        }

        //------------------------------- Administrator-required actions -----------------------//
        private const string ACTION_REQUIRED_KEY = "__ActionRequired";
        private const string ACTION_REQUIRED_PAGE = "~/AccountActionRequired.aspx";

        /// <summary>
        /// Called by AccountActionRequired.aspx once the user has finished everything pending.
        /// </summary>
        public static void ClearActionRequiredFlag(HttpSessionState session)
        {
            if (session != null) session.Remove(ACTION_REQUIRED_KEY);
        }

        private bool IsActionRequiredPage()
        {
            return string.Equals(AppRelativeVirtualPath, ACTION_REQUIRED_PAGE, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Refreshes the "administrator asked this user to act" flag from dbo.USR_PendingAction.
        /// Runs on the heartbeat. Skipped while impersonating so an administrator is never trapped
        /// on, or able to complete, another person's pending action.
        /// </summary>
        private void RefreshActionRequiredFlag()
        {
            try
            {
                if (SwitchUserHelper.IsCurrentlyImpersonating(Session))
                {
                    Session.Remove(ACTION_REQUIRED_KEY);
                    return;
                }

                int userId;
                if (!TryGetCurrentUserId(out userId)) return;

                if (AnmolDristi.DAL.PendingActionRepository.HasPending(userId))
                    Session[ACTION_REQUIRED_KEY] = "1";
                else
                    Session.Remove(ACTION_REQUIRED_KEY);
            }
            catch
            {
                // Never block a page on a failed lookup; the next heartbeat retries.
            }
        }

        /// <summary>
        /// Sends the user to AccountActionRequired.aspx on their next page navigation (GET only, so a
        /// form being filled in is never discarded by a postback).
        /// </summary>
        private void RedirectIfActionRequired()
        {
            try
            {
                if (Session == null || Session[ACTION_REQUIRED_KEY] == null) return;
                if (!string.Equals(Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase)) return;
                if (IsActionRequiredPage()) return;
                if (SwitchUserHelper.IsCurrentlyImpersonating(Session)) return;

                Response.Redirect(ACTION_REQUIRED_PAGE, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch
            {
                // Never block a page on a failed redirect check.
            }
        }

        //------------------------------- Session & Heartbeat Flow -----------------------//
        private const int HEARTBEAT_SEC = 60;
        private const int LOGOUT_GRACE_MIN = 5;
        private const string LAST_BEAT_KEY = "__LastHeartUtc";
        private const string LAST_OK_KEY = "__LastSessionOkUtc";

        protected void EnsureSessionValid()
        {
            if (Session["LoginToken"] == null) return;

            Guid token;
            if (!Guid.TryParse(CurrentLoginToken, out token)) return;

            try
            {
                var now = DateTime.UtcNow;

                // Heartbeat update
                DateTime lastBeat = DateTime.MinValue;
                if (Session[LAST_BEAT_KEY] != null)
                    DateTime.TryParse(Session[LAST_BEAT_KEY].ToString(), out lastBeat);

                if ((now - lastBeat).TotalSeconds >= HEARTBEAT_SEC)
                {
                    if (SessionHelper.UpdateHeartbeat(token))
                    {
                        Session[LAST_BEAT_KEY] = now.ToString("o");
                        Session[LAST_OK_KEY] = now.ToString("o");
                        ApplyPendingPermissionRefresh();
                        RefreshActionRequiredFlag();
                    }
                    else
                    {
                        // The session row is no longer active (forced logout, idle cleanup, or a newer
                        // login elsewhere): run the soft validation below now instead of waiting for it.
                        Session.Remove(LAST_OK_KEY);
                    }
                }

                // Soft validation
                DateTime lastOk = DateTime.MinValue;
                if (Session[LAST_OK_KEY] != null)
                    DateTime.TryParse(Session[LAST_OK_KEY].ToString(), out lastOk);

                if ((now - lastOk).TotalMinutes >= LOGOUT_GRACE_MIN)
                {
                    if (!SessionHelper.IsSessionActive(token))
                    {
                        RedirectToLogin();
                    }
                    else
                    {
                        Session[LAST_OK_KEY] = now.ToString("o");
                    }
                }
            }
            catch
            {
                // NEVER logout on transient failures
            }
        }

        private const string PERM_SIGNAL_KEY_PREFIX = "__PermRefreshSignal_";

        /// <summary>
        /// Drops the cached permission sets when an administrator has requested a refresh for this
        /// user (dbo.USR_SessionSignal) since this session last checked. The baseline is keyed per
        /// user so switching user (impersonation) does not mix up signals.
        /// </summary>
        private void ApplyPendingPermissionRefresh()
        {
            try
            {
                int userId;
                if (!TryGetCurrentUserId(out userId)) return;

                long latest = AnmolDristi.DAL.UserSessionSignals.GetLatestRefreshSignalId(userId);
                if (latest < 0) return;

                string key = PERM_SIGNAL_KEY_PREFIX + userId;
                object seen = Session[key];
                Session[key] = latest;

                if (seen is long && latest > (long)seen)
                {
                    Session.Remove(SessionPermSetKey);
                    Session.Remove("UserPermittedControls");
                }
            }
            catch
            {
                // A failed lookup must never block the page; the next heartbeat retries.
            }
        }

        protected void RedirectToLogin()
        {
            try { Session.Clear(); } catch { }
            try { Session.Abandon(); } catch { }

            HttpCookie cookie = new HttpCookie("ASP.NET_SessionId", "");
            cookie.Expires = DateTime.Now.AddDays(-1);
            cookie.Path = "/";
            Response.Cookies.Add(cookie);

            Response.Redirect(LoginTheme.LoginUrlForPath(Request == null ? null : Request.Path), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        //------------------------------- Access Controls -----------------------//

        public int CurrentUserId
        {
            get
            {
                int id;
                if (TryGetCurrentUserId(out id))
                    return id;

                throw new InvalidOperationException("CurrentUserId not set in Session. Ensure login code sets it.");
            }
        }

        protected bool TryGetCurrentUserId(out int userId)
        {
            userId = 0;
            try
            {
                if (Session["CurrentUserId"] != null && int.TryParse(Session["CurrentUserId"].ToString(), out userId))
                    return true;

                if (Session["USERID"] != null && int.TryParse(Session["USERID"].ToString(), out userId))
                    return true;

                return false;
            }
            catch
            {
                return false;
            }
        }

        // Single Source of Truth for Permissions
        protected HashSet<string> UserPermissionSet
        {
            get
            {
                var userPermSet = Session[SessionPermSetKey] as HashSet<string>;
                if (userPermSet == null)
                {
                    RebuildSessionPermissions();
                    userPermSet = Session[SessionPermSetKey] as HashSet<string> ?? new HashSet<string>();
                }
                return userPermSet;
            }
        }

        // Call to refresh, e.g., after role change
        protected void RefreshUserPermissions()
        {
            Session.Remove(SessionPermSetKey);
            var _ = UserPermissionSet; // reload
        }

        protected void RebuildSessionPermissions()
        {
            var perms = LoadPermissionSet(Session);
            if (perms == null) return;
            Session[SessionPermSetKey] = perms;
        }

        /// <summary>
        /// Same session permission set used by pages. Handlers call this so
        /// they do not keep a second copy of the permission query.
        /// </summary>
        public static bool SessionHasPermission(HttpContext context, string permissionKey)
        {
            if (context == null
                || context.Session == null
                || string.IsNullOrWhiteSpace(permissionKey))
            {
                return false;
            }

            var set = context.Session[SessionPermSetKey] as HashSet<string>;
            if (set == null)
            {
                set = LoadPermissionSet(context.Session);
                if (set == null)
                {
                    return false;
                }

                context.Session[SessionPermSetKey] = set;
            }

            return set.Contains(permissionKey);
        }

        private static HashSet<string> LoadPermissionSet(HttpSessionState session)
        {
            int userId;
            if (!TryReadUserId(session, out userId))
            {
                return null;
            }

            var settings = ConfigurationManager.ConnectionStrings["DbConn"];
            if (settings == null || string.IsNullOrEmpty(settings.ConnectionString))
            {
                return null;
            }

            var perms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cn = new SqlConnection(settings.ConnectionString))
            using (var cmd = new SqlCommand(@"
                SELECT p.PermissionKey FROM dbo.UserRole ur
                JOIN dbo.RolePermission rp ON ur.RoleId = rp.RoleId
                JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
                WHERE ur.UserId = @u AND p.IsObsolete = 0", cn))
            {
                cmd.Parameters.AddWithValue("@u", userId);
                cn.Open();
                using (var rdr = cmd.ExecuteReader())
                {
                    while (rdr.Read())
                    {
                        var key = rdr.GetString(0);
                        if (!string.IsNullOrEmpty(key)) perms.Add(key);
                    }
                }
            }

            return perms;
        }

        private static bool TryReadUserId(HttpSessionState session, out int userId)
        {
            userId = 0;
            if (session == null)
            {
                return false;
            }

            if (session["CurrentUserId"] != null
                && int.TryParse(session["CurrentUserId"].ToString(), out userId))
            {
                return true;
            }

            return session["USERID"] != null
                && int.TryParse(session["USERID"].ToString(), out userId);
        }

        protected bool HasPermission(string permissionKey)
        {
            if (string.IsNullOrWhiteSpace(permissionKey)) return false;
            return UserPermissionSet.Contains(permissionKey);
        }

        protected void RequirePermission(string permissionKey)
        {
            if (string.IsNullOrEmpty(permissionKey)) return;

            if (!UserPermissionSet.Contains(permissionKey))
            {
                Response.StatusCode = 403;
                // Redirect with false is safer when followed by CompleteRequest
                Response.Redirect("~/AccessDenied.aspx?perm=" + HttpUtility.UrlEncode(permissionKey), false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        //------------------------------- UI Permissions (Show/Hide Controls) -----------------------//

        protected virtual void ApplyUiPermissions(Control rootControl)
        {
            if (rootControl == null) return;
            foreach (Control c in rootControl.Controls)
            {
                if (!string.IsNullOrEmpty(c.ID))
                {
                    string permKey = $"UI.{c.ID}.View";
                    if (PermissionKeyExistsInSystem(permKey))
                    {
                        bool visible = HasPermission(permKey);
                        SetControlVisible(c, visible);
                    }
                }

                if (c.HasControls())
                    ApplyUiPermissions(c);
            }
        }

        protected void SetControlVisible(Control c, bool visible)
        {
            var prop = c.GetType().GetProperty("Visible");
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(c, visible, null);
            }
        }

        private static HashSet<string> _permissionKeysCache = null;
        private bool PermissionKeyExistsInSystem(string key)
        {
            if (_permissionKeysCache == null)
            {
                _permissionKeysCache = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                using (var cn = new SqlConnection(_connString))
                using (var cmd = new SqlCommand("SELECT PermissionKey FROM dbo.Permission WHERE IsObsolete = 0", cn))
                {
                    cn.Open();
                    using (var rdr = cmd.ExecuteReader())
                    {
                        while (rdr.Read())
                        {
                            _permissionKeysCache.Add(rdr.GetString(0));
                        }
                    }
                }
            }
            return _permissionKeysCache.Contains(key);
        }
    }
}