using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    /// <summary>
    /// Where a signed-in user completes actions an administrator required on EditEmployee.aspx:
    /// a password change and/or a fresh DPDP consent. BasePage and login.aspx send the user here
    /// until everything pending is done.
    /// </summary>
    public partial class AccountActionRequired : BasePage
    {
        private const int MaxPasswordFailuresPerSession = 5;
        private const string FailureCountKey = "__AarPwdFailures";

        // Same policy as the legacy pwdchange.aspx page.
        private static readonly Regex PasswordPolicy =
            new Regex(@"^(?=.{8,})(?=.*\d)(?=.*[a-z])(?=.*[A-Z])(?=.*[!*@#$%^&+=]).*$", RegexOptions.Compiled);

        private int _userId;
        private string _employeeCode;
        private List<string> _pending;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["USERNAME"] == null || Session["WORKMAN"] == null)
            {
                Response.Redirect("~/login.aspx");
                return;
            }

            // An administrator who is impersonating must never complete another person's actions.
            if (SwitchUserHelper.IsCurrentlyImpersonating(Session) || !TryGetCurrentUserId(out _userId))
            {
                Response.Redirect("~/home.aspx");
                return;
            }

            _employeeCode = CurrentEmployeeCode;
            Evaluate();
        }

        /// <summary>Re-reads what is pending and shows the matching panels (or leaves for home).</summary>
        private void Evaluate()
        {
            _pending = PendingActionRepository.GetPendingTypes(_userId);

            if (_pending.Count == 0)
            {
                ClearActionRequiredFlag(Session);
                if (IsPostBack && lit_Message.Text.Length > 0)
                {
                    pnlPassword.Visible = false;
                    pnlConsent.Visible = false;
                    pnlDone.Visible = true;
                    return;
                }
                Response.Redirect("~/home.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            bool needPassword = _pending.Contains(PendingActionTypes.ForcePasswordChange);
            bool needConsent = _pending.Contains(PendingActionTypes.DpdpReconsent);

            pnlPassword.Visible = needPassword;
            pnlConsent.Visible = needConsent;
            pnlDone.Visible = false;
            lit_ConsentStep.Text = needPassword ? "2" : "1";

            if (needConsent) LoadContact();
        }

        private void LoadContact()
        {
            using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (var cmd = new SqlCommand("SELECT Mobile, Email FROM dbo.MST_UserMaster WHERE Id = @Id AND EmployeeCode = @Code", cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = _userId;
                cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = _employeeCode;
                cn.Open();
                using (SqlDataReader rdr = cmd.ExecuteReader())
                {
                    if (rdr.Read())
                    {
                        lit_Mobile.Text = rdr.IsDBNull(0) || string.IsNullOrWhiteSpace(rdr.GetString(0)) ? "-" : rdr.GetString(0);
                        lit_Email.Text = rdr.IsDBNull(1) || string.IsNullOrWhiteSpace(rdr.GetString(1)) ? "-" : rdr.GetString(1);
                    }
                }
            }
        }

        // =========================================================
        // --- PASSWORD ---
        // =========================================================

        protected void Btn_ChangePassword_Click(object sender, EventArgs e)
        {
            if (!_pending.Contains(PendingActionTypes.ForcePasswordChange)) return;

            Page.Validate("Pwd");
            if (!Page.IsValid) return;

            int failures = Session[FailureCountKey] is int ? (int)Session[FailureCountKey] : 0;
            if (failures >= MaxPasswordFailuresPerSession)
            {
                ShowError("Too many incorrect attempts. Sign out and sign in again, or use \"Forgot password\" on the login page.");
                return;
            }

            string current = txt_Current.Text;
            string newPassword = txt_New.Text;

            DataRow row = null;
            try
            {
                row = new UserAuthService(new DB_Utility_OH4Y()).AuthenticateAndMigrateIfNeeded(_employeeCode, current);
            }
            catch
            {
                ShowError("Could not verify your current password. Please try again.");
                return;
            }

            if (row == null || Convert.ToInt32(row["Id"]) != _userId)
            {
                Session[FailureCountKey] = failures + 1;
                ShowError("Your current password is incorrect.");
                return;
            }

            if (!PasswordPolicy.IsMatch(newPassword))
            {
                ShowError("The new password does not meet the rules: at least 8 characters with an upper-case letter, a lower-case letter, a digit and one of ! * @ # $ % ^ & + =.");
                return;
            }

            if (string.Equals(newPassword, current, StringComparison.Ordinal))
            {
                ShowError("The new password must be different from your current password.");
                return;
            }

            if (string.Equals(newPassword, _employeeCode, StringComparison.OrdinalIgnoreCase))
            {
                ShowError("Choose a password that is not your employee code.");
                return;
            }

            var hash = PasswordHasher.CreateHash(newPassword, PasswordHasher.DefaultIterations);

            using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            using (var cmd = new SqlCommand(@"
                UPDATE dbo.MST_UserMaster
                SET PasswordHash = @Hash, PasswordSalt = @Salt, PasswordIterations = @Iterations, Password = NULL,
                    Pass_UpdateDate = GETDATE(), PassUpdatedByName = @ByName, PassUpdatedByWrk = @ByCode,
                    PasswordExpiry = DATEADD(DAY, 180, CAST(GETDATE() AS date))
                WHERE Id = @Id AND EmployeeCode = @Code;", cn))
            {
                cmd.Parameters.Add("@Hash", SqlDbType.NVarChar, 800).Value = hash.Item1;
                cmd.Parameters.Add("@Salt", SqlDbType.NVarChar, 400).Value = hash.Item2;
                cmd.Parameters.Add("@Iterations", SqlDbType.Int).Value = hash.Item3;
                cmd.Parameters.Add("@ByName", SqlDbType.VarChar, 50).Value = Truncate(CurrentEmployeeName, 50);
                cmd.Parameters.Add("@ByCode", SqlDbType.VarChar, 50).Value = Truncate(_employeeCode, 50);
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = _userId;
                cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = _employeeCode;
                cn.Open();
                if (cmd.ExecuteNonQuery() <= 0)
                {
                    ShowError("Your password could not be saved. Please try again.");
                    return;
                }
            }

            Session.Remove(FailureCountKey);
            PendingActionRepository.Complete(_userId, PendingActionTypes.ForcePasswordChange, "Completed by the user");
            AppendUserLog("PASSWORD_CHANGED", "Password changed by the user after an administrator required it.");

            lit_Message.Text = "<div class='alert alert-success'>Your password has been changed.</div>";
            Evaluate();
        }

        // =========================================================
        // --- DPDP CONSENT ---
        // =========================================================

        protected void Btn_Consent_Click(object sender, EventArgs e)
        {
            if (!_pending.Contains(PendingActionTypes.DpdpReconsent)) return;

            if (!chk_Consent.Checked)
            {
                ShowError("Tick the box to give your consent, or sign out if you do not agree.");
                return;
            }

            string name = CurrentEmployeeName;
            string email = null;
            string mobile = null;

            using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.MST_UserMaster
                    SET DPDPConsentGiven = 1, DPDPConsentDate = GETDATE()
                    WHERE Id = @Id AND EmployeeCode = @Code;

                    SELECT Email, Mobile FROM dbo.MST_UserMaster WHERE Id = @Id AND EmployeeCode = @Code;", cn))
                {
                    cmd.Parameters.Add("@Id", SqlDbType.Int).Value = _userId;
                    cmd.Parameters.Add("@Code", SqlDbType.VarChar, 50).Value = _employeeCode;
                    using (SqlDataReader rdr = cmd.ExecuteReader())
                    {
                        if (rdr.Read())
                        {
                            email = rdr.IsDBNull(0) ? null : rdr.GetString(0);
                            mobile = rdr.IsDBNull(1) ? null : rdr.GetString(1);
                        }
                    }
                }
            }

            PendingActionRepository.Complete(_userId, PendingActionTypes.DpdpReconsent, "Consent given by the user");
            AppendUserLog("DPDP_CONSENT", "User re-confirmed DPDP consent from IP " + Request.UserHostAddress + ".");
            QueueConsentNotice(email, name, _employeeCode, mobile);

            lit_Message.Text = "<div class='alert alert-success'>Thank you. Your consent has been recorded.</div>";
            Evaluate();
        }

        /// <summary>Same confirmation email the first-time login sends; failures are ignored.</summary>
        private void QueueConsentNotice(string toEmail, string employeeName, string employeeCode, string mobile)
        {
            if (string.IsNullOrWhiteSpace(toEmail)) return;

            try
            {
                string safeName = HttpUtility.HtmlEncode(employeeName ?? "User");
                string safeCode = HttpUtility.HtmlEncode(employeeCode ?? string.Empty);
                string safeEmail = HttpUtility.HtmlEncode(toEmail);
                string digits = mobile ?? string.Empty;
                string maskedMobile = HttpUtility.HtmlEncode(digits.Length >= 4 ? digits.Substring(digits.Length - 4) : digits);

                string body = "<div style='font-family: Arial, sans-serif; padding: 20px; border: 1px solid #ddd; max-width: 600px;'>"
                    + "<h2 style='color: #1ABB9C;'>Anmol One Technology Portal</h2>"
                    + "<p>Dear " + safeName + " (" + safeCode + "),</p>"
                    + "<p>This is an automated confirmation that on <b>" + DateTime.Now.ToString("dd-MMM-yyyy HH:mm:ss") + " (IST)</b>, "
                    + "you confirmed your consent for Anmol Industries Limited to collect, store, and process your personal contact details.</p>"
                    + "<div style='background: #f8f9fa; padding: 15px; border-left: 4px solid #1ABB9C; margin: 15px 0;'>"
                    + "<b>Data Registered:</b><br/>Mobile: ******" + maskedMobile + "<br/>Email: " + safeEmail + "<br/><br/>"
                    + "<b>Purpose of Processing:</b><br/>System authentication (OTP generation) and critical official communications.</div>"
                    + "<p style='color: #777; font-size: 12px;'><i>If you wish to review, update, or withdraw this consent at any time, please contact the IT Helpdesk or your HR representative.</i></p>"
                    + "<br/><p>Regards,<br/>IT &amp; Cybersecurity Department<br/>Anmol Industries Limited</p></div>";

                using (var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString))
                using (var cmd = new SqlCommand(@"
                    INSERT INTO NotificationQueue
                    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule)
                    VALUES
                    (0, 0, @Email, @Name, @Subject, @Body, 'Email', 'Pending', 'DPDP_CONSENT')", cn))
                {
                    cmd.Parameters.AddWithValue("@Email", toEmail);
                    cmd.Parameters.AddWithValue("@Name", employeeName ?? "User");
                    cmd.Parameters.AddWithValue("@Subject", "Notice of Consent - Data Protection Compliance");
                    cmd.Parameters.AddWithValue("@Body", body);
                    cn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // The consent is already recorded; a missing confirmation email must not undo it.
            }
        }

        // =========================================================
        // --- helpers ---
        // =========================================================

        private void ShowError(string message)
        {
            lit_Message.Text = "<div class='alert alert-danger'>" + HttpUtility.HtmlEncode(message) + "</div>";
        }

        /// <summary>Writes to the same per-employee file log that EditEmployee.aspx shows on its Audit tab.</summary>
        private void AppendUserLog(string type, string details)
        {
            try
            {
                string safeCode = Regex.Replace(_employeeCode ?? string.Empty, @"[^A-Za-z0-9_\-]", "_");
                string dir = Server.MapPath("~/Logs/UserEdits/");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string line = string.Format("{0:yyyy-MM-dd HH:mm:ss} | {1} | {2} | By: {3} - {4} (self){5}",
                    DateTime.Now, type, details, _employeeCode, CurrentEmployeeName, Environment.NewLine);
                File.AppendAllText(Path.Combine(dir, "UserLog_" + safeCode + ".txt"), line);
            }
            catch { /* Silently fail if the file is locked */ }
        }

        private static string Truncate(string value, int max)
        {
            if (value == null) return string.Empty;
            return value.Length <= max ? value : value.Substring(0, max);
        }
    }
}
