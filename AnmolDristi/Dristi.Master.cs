using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Services;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AnmolDristi
{
    public partial class Dristi : System.Web.UI.MasterPage
    {
        /// <summary>
        /// Filenames of Master-hosted pages that are allowed to run without an ERP
        /// <c>Session["USERID"]</c> (public / anonymous VMS workflow pages).
        /// </summary>
        /// <remarks>
        /// Security boundary: single source of truth for the USERID exemption in
        /// <see cref="Page_Load"/>. Do not add employee VMS tools (e.g. MyVisitors,
        /// AdminPending) here.
        /// </remarks>
        private static readonly HashSet<string> AnonymousAccessPages =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "vms_selflogin.aspx",
                "vms_registration.aspx",
                "vms_myvisits.aspx",
                "vms_gatescanner.aspx",
            };

        /// <summary>
        /// Returns whether the current request targets a page in
        /// <see cref="AnonymousAccessPages"/>.
        /// </summary>
        /// <returns>
        /// <c>true</c> if the request filename is an anonymous-access VMS page;
        /// <c>false</c> if the filename is null/empty or not in the set.
        /// </returns>
        /// <remarks>
        /// Uses <c>Path.GetFileName(Request.Url.AbsolutePath)</c> with
        /// case-insensitive membership in <see cref="AnonymousAccessPages"/>.
        /// Consumed by the USERID gate in <see cref="Page_Load"/> and exposed to
        /// client script via <c>window.__anonymousAccessPage</c> in Dristi.Master
        /// (server remains the only authority; JS must not maintain its own page list).
        /// </remarks>
        protected bool IsAnonymousAccessPage()
        {
            if (Request == null || Request.Url == null)
                return false;

            string filename = System.IO.Path.GetFileName(Request.Url.AbsolutePath);
            if (string.IsNullOrEmpty(filename))
                return false;

            return AnonymousAccessPages.Contains(filename);
        }

        //protected void Page_Load(object sender, EventArgs e)
        //{
        //    if (!IsPostBack)
        //    {
        //        if (Session["USERID"] == null || Session["USERNAME"] == null || Session["WORKMAN"] == null)
        //        {
        //            Response.Redirect("login.aspx");
        //        }
        //        else
        //        {
        //            Label lbl1 = (Label)Page.Master.FindControl("lbl_loginusername2");
        //            lbl1.Text = Session["USERNAME"].ToString();

        //            Label lbl2 = (Label)Page.Master.FindControl("lbl_loginusername1");
        //            lbl2.Text = Session["USERFNAME"].ToString();

        //            if (Session["MODULE"].ToString() == "Quality")
        //            {
        //                if (Session["WORKMAN"].ToString() == "AHO445" || Session["WORKMAN"].ToString() == "ADMIN")
        //                {
        //                    AdminControl.Visible = true;
        //                    WebLogins.Visible = true;
        //                    WebLogins_Viewall.Visible = true;
        //                }
        //                else if (Session["WORKMAN"].ToString() == "S449")
        //                {
        //                    AdminControl.Visible = true;
        //                    WebLogins.Visible = false;
        //                    WebLogins_Viewall.Visible = false;
        //                }
        //                else
        //                {
        //                    AdminControl.Visible = false;
        //                    WebLogins.Visible = false;
        //                }
        //            }
        //            else if (Session["MODULE"].ToString() == "Vault")
        //            {
        //                if (Session["WORKMAN"].ToString() == "D006")
        //                {
        //                    ImputForms.Visible = false;
        //                    Reports.Visible = false;
        //                    AdminControl.Visible = false;
        //                    WebLogins.Visible = true;
        //                    FormsApprovals.Visible = false;
        //                    WebLogins_Viewall.Visible = true;
        //                }
        //                else
        //                {
        //                    ImputForms.Visible = false;
        //                    Reports.Visible = false;
        //                    AdminControl.Visible = false;
        //                    WebLogins.Visible = true;
        //                    FormsApprovals.Visible = false;
        //                    WebLogins_Viewall.Visible = false;
        //                }
        //            }
        //        }
        //    }
        //}

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                //// Basic auth/session check
                //if (Session["USERID"] == null || Session["USERNAME"] == null || Session["WORKMAN"] == null)
                //{
                //    Response.Redirect("login.aspx");
                //    return;
                //}

                //// Set browser sessionStorage ActiveSessionId (if present in server session)
                //if (Session["ActiveSessionId"] != null)
                //{
                //    int activeSessionId;
                //    if (int.TryParse(Session["ActiveSessionId"].ToString(), out activeSessionId))
                //    {
                //        string script = $"sessionStorage.setItem('ActiveSessionId','{activeSessionId}');";
                //        ScriptManager.RegisterStartupScript(this, this.GetType(),"setActiveSession", script, true);

                //    }
                //}

                // Anonymous/public VMS pages are exempt from ERP USERID gate
                // (membership: AnonymousAccessPages / IsAnonymousAccessPage).
                if (!IsAnonymousAccessPage())
                {
                    // Standard employee security check
                    if (Session["USERID"] == null)
                    {
                        Response.Redirect(LoginTheme.LoginUrlForPath(Request.Path), true);
                        return;
                    }
                }

                // emit LoginToken and ActiveSessionId to sessionStorage (client)
                if (Session["LoginToken"] != null)
                {
                    string token = Session["LoginToken"].ToString();
                    //string token = CurrentLoginToken;
                    string activeId = Session["ActiveSessionId"] != null ? Session["ActiveSessionId"].ToString() : "";
                    //string activeId = ActiveSessionId;
                    // ScriptManager will wrap the script tag for us
                    string script = $"sessionStorage.setItem('ActiveLoginToken','{token}'); sessionStorage.setItem('ActiveSessionId','{activeId}');";
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "setLoginToken", script, true);
                }

                // Menu visibility logic - null-safe checks
                string module = Session["MODULE"] != null ? Session["MODULE"].ToString() : string.Empty;
                string workman = Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : string.Empty;

                RefreshChromeAfterIdentityChange();

                //---- Added on 17-Sep-2025------//
                //UiPermissionController.Apply(this);// apply to whole master
                //UiPermissionController.DumpVisible(this);

                // or apply only to sidebar wrapper if you have runat="server" and id="sidebarMenu":
                // UiPermissionController.Apply(this.sidebarMenu);

                // dev-only: dump visibility for menu controls

                

                // Optionally: ensure top-level menu group visibility policy:
                // HomePage.Visible = HasPermission("UI.HomePage.View");
                // ImputForms.Visible = HasPermission("UI.ImputForms.View");


                //if (module == "Quality")
                //{
                //    if (workman == "AHO445" || workman == "ADMIN")
                //    {
                //        AdminControl.Visible = true;
                //        WebLogins.Visible = true;
                //        WebLogins_Viewall.Visible = true;
                //    }
                //    else if (workman == "S449")
                //    {
                //        AdminControl.Visible = true;
                //        WebLogins.Visible = false;
                //        WebLogins_Viewall.Visible = false;
                //    }
                //    else
                //    {
                //        AdminControl.Visible = false;
                //        WebLogins.Visible = false;
                //    }
                //}
                //else if (module == "Vault")
                //{
                //    if (workman == "D006")
                //    {
                //        ImputForms.Visible = false;
                //        Reports.Visible = false;
                //        AdminControl.Visible = false;
                //        WebLogins.Visible = true;
                //        FormsApprovals.Visible = false;
                //        WebLogins_Viewall.Visible = true;
                //    }
                //    else
                //    {
                //        ImputForms.Visible = false;
                //        Reports.Visible = false;
                //        AdminControl.Visible = false;
                //        WebLogins.Visible = true;
                //        FormsApprovals.Visible = false;
                //        WebLogins_Viewall.Visible = false;
                //    }
                //}
                //else
                //{
                //    // default behavior when Module is empty/other
                //    // hide admin/weblogin controls by default to be safe
                //    AdminControl.Visible = false;
                //    WebLogins.Visible = false;
                //    WebLogins_Viewall.Visible = false;
                //}
            }
        }

        /// <summary>
        /// Rebuilds header labels, sidebar UI permissions, and the Switch User banner/menu
        /// from the current session identity. Used on first GET and immediately after
        /// impersonation so the sidebar does not wait for a later navigation.
        /// </summary>
        public void RefreshChromeAfterIdentityChange()
        {
            if (lbl_loginusername2 != null && Session["USERNAME"] != null)
                lbl_loginusername2.Text = Session["USERNAME"].ToString();

            if (lbl_loginusername1 != null && Session["USERFNAME"] != null)
                lbl_loginusername1.Text = Session["USERFNAME"].ToString();

            PermissionHelper.ApplyUiPermissions(this);
            DumpControls(this);
            SetupSwitchUserBannerAndMenu();

            // ITSM module is visible to every authenticated employee.
            // Ticket Queue and Create Ticket are shown in the ITSM menu.
            // Category Config and Approval Config stay hidden until their
            // UI.*.View keys are granted (ApplyUiPermissions above).
            if (ITSM_Module != null)
                ITSM_Module.Visible = true;
            if (ITSM_TicketList != null)
                ITSM_TicketList.Visible = true;
            if (ITSM_CreateTicket != null)
                ITSM_CreateTicket.Visible = true;

            // Dashboard uses the same page-open rule as TicketDashboardService:
            // ITSM.Dashboard.View OR ITSM.Queue.View OR a same-company reportee.
            // Apply after the ITSM module force-show so a manager without
            // Dashboard.View still sees the menu when they have reportees.
            if (ITSM_Dashboard != null)
            {
                var dashboardVisible = false;
                try
                {
                    var actor = Convert.ToString(Session["WORKMAN"]);
                    var service = new AnmolDristi.ITSM.BLL.TicketDashboardService();
                    dashboardVisible = service.CanOpenPage(
                        actor,
                        PermissionHelper.CurrentUserHasPermission("ITSM.Dashboard.View"),
                        PermissionHelper.CurrentUserHasPermission("ITSM.Queue.View"));
                }
                catch (Exception)
                {
                    dashboardVisible = false;
                }

                ITSM_Dashboard.Visible = dashboardVisible;
            }

            // VMS "My Visitors" is the host's own approval list: every query and action on the
            // page is scoped to the logged-in employee's HostEmployeeCode, so it is shown to
            // every authenticated employee. The other VMS items (Org Details, Gate Scanner,
            // Admin Pending, Reception View, My Visits) stay driven by UI.*.View permissions
            // applied above. Force the parent first: Control.Visible is false while any parent is hidden.
            if (VMS_Module != null)
                VMS_Module.Visible = true;
            if (VMS_MyVisitors != null)
                VMS_MyVisitors.Visible = true;

            // SLA Config has no read-only View mode: the page requires
            // ITSM.SlaConfig.Manage on load. Gate the menu on Manage after
            // ITSM_Module is forced visible — Control.Visible is false while
            // any parent is hidden, so checking Visible before the force-show
            // would skip the Manage gate for View-only users (always-403 link).
            if (ITSM_SlaConfig != null)
            {
                ITSM_SlaConfig.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.SlaConfig.Manage");
            }

            // Support Group Config has no dedicated UI.*.View key. The page
            // requires ITSM.ApprovalConfig.Manage (existing admin key). Gate
            // the menu on that same Manage permission after the module force-show.
            if (ITSM_SupportGroupConfig != null)
            {
                ITSM_SupportGroupConfig.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.ApprovalConfig.Manage");
            }

            // Routing Dry Run (read-only) uses the same admin permission as
            // Support Group Config and Approval Config.
            if (ITSM_RoutingDryRun != null)
            {
                ITSM_RoutingDryRun.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.ApprovalConfig.Manage");
            }

            // Notification Config has no read-only View mode: the page requires
            // ITSM.NotificationConfig.Manage on load. Gate the menu on Manage
            // after the module force-show (same pattern as SLA Config).
            if (ITSM_NotificationConfig != null)
            {
                ITSM_NotificationConfig.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.NotificationConfig.Manage");
            }

            // Company IT Team has no dedicated UI.*.View key. The page requires
            // ITSM.CategoryConfig.Manage. Gate the menu on that key after the
            // module force-show, same pattern as Support Group Config.
            if (ITSM_CompanyItTeam != null)
            {
                ITSM_CompanyItTeam.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.CategoryConfig.Manage");
            }

            // Branch routing layer (O-5): Company Branches reuses
            // ITSM.CategoryConfig.Manage, Routing Policy reuses
            // ITSM.ApprovalConfig.Manage. Same gate pattern as above.
            if (ITSM_CompanyBranches != null)
            {
                ITSM_CompanyBranches.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.CategoryConfig.Manage");
            }

            if (ITSM_RoutingPolicy != null)
            {
                ITSM_RoutingPolicy.Visible = PermissionHelper.CurrentUserHasPermission(
                    "ITSM.ApprovalConfig.Manage");
            }

            // 2026-12-28: QA Owner Delegation is for the QA owner themselves, who
            // needs no ITSM admin key, and for ITSM admins.
            if (ITSM_ApprovalDelegation != null)
            {
                ITSM_ApprovalDelegation.Visible =
                    PermissionHelper.CurrentUserHasPermission("ITSM.ApprovalConfig.Manage")
                    || IsQaOwner(Convert.ToString(Session["WORKMAN"]));
            }

            // ITSM Admin Home lists every admin page; shown when the user holds
            // any of the Manage keys those pages demand (same list the page checks).
            var isItsmAdmin = AnmolDristi.ITSM.UI.ItsmAdminHome.AdminKeys
                .Any(PermissionHelper.CurrentUserHasPermission);
            if (ITSM_AdminHome != null)
            {
                ITSM_AdminHome.Visible = isItsmAdmin;
            }

            // Back button for pages opened from an Admin Home tile. The marker
            // stays in the form action, so it survives the page's own postbacks.
            if (lnkItsmAdminHome != null)
            {
                lnkItsmAdminHome.NavigateUrl = AnmolDristi.ITSM.UI.ItsmAdminHome.HomeUrl;
                lnkItsmAdminHome.Visible = isItsmAdmin && string.Equals(
                    Request.QueryString[AnmolDristi.ITSM.UI.ItsmAdminHome.FromQueryKey],
                    AnmolDristi.ITSM.UI.ItsmAdminHome.FromQueryValue,
                    StringComparison.OrdinalIgnoreCase);
            }
        }

        internal const string QaOwnerCacheKey = "ITSM_QaOwnerCodes";

        /// <summary>
        /// True for a current QA owner. The short list is cached for five
        /// minutes because this runs on every page. A failure only hides the link.
        /// </summary>
        private bool IsQaOwner(string employeeCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
                return false;

            try
            {
                var codes = System.Web.HttpRuntime.Cache[QaOwnerCacheKey] as System.Collections.Generic.List<string>;
                if (codes == null)
                {
                    codes = new AnmolDristi.ITSM.BLL.MasterDataApprovalAdminService().ListActiveOwnerCodes();
                    System.Web.HttpRuntime.Cache.Insert(
                        QaOwnerCacheKey, codes, null,
                        DateTime.UtcNow.AddMinutes(5), System.Web.Caching.Cache.NoSlidingExpiration);
                }

                return codes.Any(c => string.Equals(c, employeeCode.Trim(), StringComparison.OrdinalIgnoreCase));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("QA owner menu check failed: " + ex);
                return false;
            }
        }

        /// <summary>
        /// Controls the impersonation banner and the Switch User sidebar link.
        /// Banner is visible only while impersonating. Sidebar link is visible only
        /// when the feature is enabled and the current employee is allowlisted.
        /// </summary>
        private void SetupSwitchUserBannerAndMenu()
        {
            try
            {
                if (SwitchUserHelper.IsCurrentlyImpersonating(Session))
                {
                    pnlSuBanner.Visible = true;
                    string currentName = Session["USERNAME"] != null ? Session["USERNAME"].ToString() : "Unknown";
                    string currentCode = Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : "Unknown";
                    string originalName = Session["Original_USERNAME"] != null ? Session["Original_USERNAME"].ToString() : "Unknown";
                    string originalCode = Session["Original_WORKMAN"] != null ? Session["Original_WORKMAN"].ToString() : "Unknown";
                    lblSuBannerCurrent.Text = currentName + " (" + currentCode + ")";
                    lblSuBannerOriginal.Text = originalName + " (" + originalCode + ")";
                }
                else
                {
                    pnlSuBanner.Visible = false;
                }

                if (SwitchUserHelper.IsFeatureEnabled())
                {
                    string workman = Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : null;
                    SwitchUserLink.Visible = !string.IsNullOrEmpty(workman) && SwitchUserHelper.IsEmployeeAuthorized(workman);
                }
                else
                {
                    SwitchUserLink.Visible = false;
                }
            }
            catch
            {
                try { pnlSuBanner.Visible = false; } catch { }
                try { SwitchUserLink.Visible = false; } catch { }
            }
        }

        void DumpControls(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (!string.IsNullOrEmpty(c.ID))
                {
                    var visProp = c.GetType().GetProperty("Visible");
                    var value = visProp != null ? (visProp.GetValue(c, null) ?? "(null)") : "(no Visible)";
                    System.Diagnostics.Debug.WriteLine($"ID={c.ID} Visible={value}");
                }
                if (c.HasControls()) DumpControls(c);
            }
        }


        protected void btn_Logout_Click_OLD(object sender, EventArgs e)
        {
            //dbcl.WriteToFile("User :" + lbl_loginusername1.Text.ToString() + " Singout Successfully");
            //Update loginstatus and Last Login Information i.e. date
            //dbcl.UPDT_EmpMuster_LogoutInfo(Session["WORKMAN"].ToString(), Session["USERID"].ToString());

            Session.Abandon();
            Response.Redirect("login.aspx");
        }


        private void EndActiveSession(int activeSessionId, int userId)
        {
            string sql = @"UPDATE ActiveUserSession SET IsActive = 0, LogoutTime = GETDATE() WHERE ActiveSessionId = @ActiveSessionId;
            UPDATE MST_UserMaster SET LastLogoutDate = GETDATE() WHERE Id = @UserId;";

            using (SqlConnection con = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (SqlCommand cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@ActiveSessionId", activeSessionId);
                cmd.Parameters.AddWithValue("@UserId", userId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        // In your logout click handler:
        protected void btn_Logout_Click_OLD2(object sender, EventArgs e)
        {
            try
            {
                if (Session["ActiveSessionId"] != null && Session["USERID"] != null)
                {
                    int activeSessionId = Convert.ToInt32(Session["ActiveSessionId"]);
                    int userId = Convert.ToInt32(Session["USERID"]);
                    EndActiveSession(activeSessionId, userId);
                }
            }
            catch { /* log if needed */ }
            finally
            {
                Session.Abandon();
                Response.Redirect("login.aspx", false);
            }
        }

        protected void btn_Logout_Click_OLD3(object sender, EventArgs e)
        {
            try
            {
                if (Session["LoginToken"] != null)
                {
                    Guid token;
                    if (Guid.TryParse(Session["LoginToken"].ToString(), out token))
                    {
                        SessionHelper.EndActiveSession(token);
                    }
                }
                else if (Session["ActiveSessionId"] != null)
                {
                    int activeId;
                    if (int.TryParse(Session["ActiveSessionId"].ToString(), out activeId))
                    {
                        SessionHelper.EndActiveSession(activeId);
                    }
                }
            }
            catch (Exception ex)
            {
                // optional: log exception (your logging helper)
                // LogError(ex);
            }
            finally
            {
                // Clear server-side session & cookie
                Session.Clear();
                Session.Abandon();

                HttpCookie cookie = new HttpCookie("ASP.NET_SessionId", "");
                cookie.Expires = DateTime.Now.AddDays(-1);
                Response.Cookies.Add(cookie);

                // Optionally: emit client-side script to clear sessionStorage ActiveLoginToken before redirecting.
                // But since we are redirecting to login.aspx, and the login/master page won't set the token,
                // it will remain in sessionStorage until cleared. If you want to clear it now, you can register a small page
                // that runs client script to clear token and then redirect. For simplicity we redirect directly.
                Response.Redirect("login.aspx", false);
            }
        }

        protected void btn_Logout_Click_OLD4(object sender, EventArgs e)
        {
            try
            {
                if (Session["LoginToken"] != null)
                {
                    Guid token;
                    if (Guid.TryParse(Session["LoginToken"].ToString(), out token))
                    {
                        SessionHelper.EndActiveSession(token);
                    }
                }
                else if (Session["ActiveSessionId"] != null)
                {
                    int activeId;
                    if (int.TryParse(Session["ActiveSessionId"].ToString(), out activeId))
                    {
                        SessionHelper.EndActiveSession(activeId);
                    }
                }
            }
            catch (Exception ex)
            {
                // optional: log exception (your logging helper)
                // LogError(ex);
            }
            finally
            {
                // Clear server-side session & cookie
                Session.Clear();
                Session.Abandon();

                HttpCookie cookie = new HttpCookie("ASP.NET_SessionId", "");
                cookie.Expires = DateTime.Now.AddDays(-1);
                Response.Cookies.Add(cookie);

                // Emit client-side script to:
                // 1) set localStorage.app_logout so other tabs receive storage event
                // 2) clear sessionStorage ActiveLoginToken/ActiveSessionId on this tab
                // 3) redirect to login.aspx
                string clientScript = @"
                    try {
                        // notify other tabs
                        localStorage.setItem('app_logout', JSON.stringify({ ts: Date.now(), reason: 'user_logout' }));
                    } catch(e) { }

                    try {
                        sessionStorage.removeItem('ActiveLoginToken');
                        sessionStorage.removeItem('ActiveSessionId');
                    } catch(e) { }

                    // small delay to ensure storage event propagation in other tabs, then redirect
                    setTimeout(function(){ window.location.href = 'login.aspx'; }, 150);
                ";

                // Use ScriptManager if available (MasterPage should have a ScriptManager); fallback to Page.ClientScript
                if (ScriptManager.GetCurrent(this.Page) != null)
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "clientLogout", clientScript, true);
                }
                else
                {
                    Page.ClientScript.RegisterStartupScript(this.GetType(), "clientLogout", "<script>" + clientScript + "</script>");
                }

                // IMPORTANT: don't call Response.Redirect here — the client script will redirect.
            }
        }

        protected void btn_Logout_Click(object sender, EventArgs e)
        {
            bool ended = false;
            try
            {
                // If impersonating, restore original identity before ending the active session.
                if (SwitchUserHelper.IsCurrentlyImpersonating(Session))
                {
                    SwitchUserHelper.ReturnToOriginalSession(Session);
                }

                // 1) Try token-based logout (preferred)
                if (Session["LoginToken"] != null)
                {
                    Guid token;
                    if (Guid.TryParse(Convert.ToString(Session["LoginToken"]), out token))
                    {
                        try
                        {
                            ended = SessionHelper.EndActiveSession(token);
                        }
                        catch (Exception ex)
                        {
                            // optional: log the exception for later debugging
                            // Logger.Log("EndActiveSession(token) failed: " + ex.Message);
                        }
                    }
                }

                // 2) If token path didn't work, try ActiveSessionId (and optionally userId)
                if (!ended && Session["ActiveSessionId"] != null)
                {
                    int activeId;
                    if (int.TryParse(Convert.ToString(Session["ActiveSessionId"]), out activeId))
                    {
                        try
                        {
                            // Prefer calling the stronger overload if we have USERID
                            if (Session["USERID"] != null)
                            {
                                int userId;
                                if (int.TryParse(Convert.ToString(Session["USERID"]), out userId))
                                {
                                    ended = SessionHelper.EndActiveSession(activeId, userId);
                                }
                            }

                            // fallback to plain ActiveSessionId if above didn't run or failed
                            if (!ended)
                            {
                                ended = SessionHelper.EndActiveSession(activeId);
                            }
                        }
                        catch (Exception ex)
                        {
                            // optional: log the exception
                            //Logger.Log("EndActiveSession(activeId) failed: " + ex.Message);
                        }
                    }
                }

                // optional: record audit/log that logout was attempted and whether it succeeded
                // Logger.Log($"Logout attempted. tokenPresent={(Session[\"LoginToken\"]!=null)}, activeIdPresent={(Session[\"ActiveSessionId\"]!=null)}, ended={ended}");
            }
            catch (Exception ex)
            {
                // optional: log unexpected exceptions
                // Logger.Log("Logout handler exception: " + ex.Message);
            }
            finally
            {
                // 3) Clear server session & cookie
                try { Session.Clear(); } catch { }
                try { Session.Abandon(); } catch { }

                HttpCookie cookie = new HttpCookie("ASP.NET_SessionId", "");
                cookie.Expires = DateTime.Now.AddDays(-1);
                cookie.Path = "/"; // ensure path matches app root
                Response.Cookies.Add(cookie);

                // 4) Emit client-side script to notify other tabs and redirect
                string clientScript = @"
            window.__signingOut = true;
            if (typeof showSigningOut === 'function') { showSigningOut(); }
            try { localStorage.setItem('app_logout', JSON.stringify({ ts: Date.now(), reason: 'user_logout' })); } catch(e) {}
            try { sessionStorage.removeItem('ActiveLoginToken'); sessionStorage.removeItem('ActiveSessionId'); } catch(e) {}
            setTimeout(function(){ window.location.href = window.__loginUrl; }, 150);";

                if (ScriptManager.GetCurrent(this.Page) != null)
                {
                    ScriptManager.RegisterStartupScript(this, this.GetType(), "clientLogout", clientScript, true);
                }
                else
                {
                    Page.ClientScript.RegisterStartupScript(this.GetType(), "clientLogout", clientScript, true);
                }

                // do not call Response.Redirect here — let client script handle the redirect after it runs
            }
        }


        [WebMethod]
        public static void Heartbeat(int activeSessionId)
        {
            string sql = "UPDATE ActiveUserSession SET LastHeartbeat = GETDATE() WHERE ActiveSessionId = @id";
            // run update using ADO.NET
        }

    }
}