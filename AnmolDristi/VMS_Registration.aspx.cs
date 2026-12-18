using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.SqlClient;
using System.Configuration;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net.Mail;
using System.Text;
using System.Web;
using System.Web.Services;
using System.Web.Script.Services;
using AnmolDristi.DAL;

// 2026-08-22: WHAT — Added System.Drawing and System.Drawing.Imaging for server-side image validation.
// WHY — Registration now requires camera-captured photo with dimension, MIME, and near-blank validation.
// WHEN — VMS Registration Validation Enforcement (lost local changes re-applied from remote HEAD).

namespace AnmolDristi
{
    public partial class VMS_Registration : System.Web.UI.Page
    {
        static string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;

        // 2026-08-22: Named constants for image validation thresholds.
        // Replaces magic numbers throughout PersistSelfie/ValidateImageDimensions.
        private const int MinPhotoSizeBytes = 5 * 1024;            // 5 KB minimum
        private const int MaxPhotoSizeBytes = 5 * 1024 * 1024;     // 5 MB maximum
        private const int MinPhotoDimension = 240;                  // 240px minimum width/height
        private const int MaxPhotoDimension = 4096;                 // 4096px maximum width/height
        private const double MaxAspectRatio = 3.0;                  // Max width:height or height:width ratio
        private const int VarianceSampleGrid = 10;                  // 10x10 pixel grid for variance check
        private const double MinImageVariance = 350.0;              // Below this = near-blank/uniform image

        // VMS_VisitLog name/email columns are varchar under SQL_Latin1_General_CP1_CI_AS (code page 1252).
        private const int SqlVarcharCodePage = 1252;
        private const int MaxVisitorFirstNameLength = 50;           // VisitorFirstName varchar(50)
        private const int MaxVisitorLastNameLength = 50;            // VisitorLastName varchar(50)
        private const int MaxVisitorNameLength = 100;               // VisitorName varchar(100)
        private const int MaxVisitorEmailLength = 100;              // VisitorEmail varchar(100)

        // Exception fallback, not replacement: SQL Server would otherwise store a best-fit or '?'
        // substitute for any character the column code page cannot hold.
        private static readonly Encoding SqlVarcharEncoding = Encoding.GetEncoding(
            SqlVarcharCodePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);

        protected void Page_Load(object sender, EventArgs e)
        {
            // 2026-08-22: Manage rfvCompany lifecycle on EVERY postback.
            // When Purpose = "I Work Here", Company is auto-filled by ResolveApprovalMode(),
            // so rfvCompany must be disabled BEFORE Page.Validate() fires.
            // Must run on every postback (not just !IsPostBack) to prevent
            // ViewState from trapping the validator in a stale disabled state
            // when the user changes Purpose away from "I Work Here".
            // rfvFirstName follows the same rule: the name comes from the HR record.
            bool isInternalEmployee = (ddlPurpose.SelectedValue == "I Work Here");
            rfvCompany.Enabled = !isInternalEmployee;
            rfvFirstName.Enabled = !isInternalEmployee;

            if (!IsPostBack)
            {
                if (!InitializeRegistrationRequest())
                    return;

                InitializeRegistrationPage();
            }
        }

        /// <summary>
        /// 2026-08-22: Validates OTP session and BranchId, binds hfBranchId.
        /// Does NOT host-blind redirect: an existing pass for Host A must not block
        /// a new request to Host B. Duplicate checks run at submit against the selected host.
        /// Restores Session["VmsBranchId"] for downstream page compatibility.
        /// </summary>
        private bool InitializeRegistrationRequest()
        {
            // 1. Existing Security Check (Ensure they passed OTP)
            if (Session["VerifiedMobile"] == null ||
                string.IsNullOrEmpty(Session["VerifiedMobile"].ToString()))
            {
                Response.Redirect(VmsHelper.BuildSessionExpiredLoginPath(VmsHelper.ParseBranchId(Request.QueryString["BranchId"])), false);
                Context.ApplicationInstance.CompleteRequest();
                return false;
            }

            if (Request.QueryString["BranchId"] == null)
            {
                Response.Redirect("VMS_SelfLogin.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return false;
            }

            hfBranchId.Value = Request.QueryString["BranchId"].ToString();

            // 2. Restore Session VmsBranchId for downstream pages
            int parsedBranchId;
            if (int.TryParse(hfBranchId.Value, out parsedBranchId) && parsedBranchId > 0)
                Session["VmsBranchId"] = parsedBranchId;

            return true;
        }

        /// <summary>
        /// Binds facility flag, quick hosts, contact fields, and default visit schedule controls.
        /// </summary>
        private void InitializeRegistrationPage()
        {
            string closedMsg;
            bool isOpen = VmsHelper.IsFacilityOpen(Convert.ToInt32(hfBranchId.Value), out closedMsg);
            hfIsFacilityOpen.Value = isOpen.ToString().ToLower();
            hfPlantTimingsJson.Value = VmsVisitScheduleHelper.GetPlantTimingsJson(Convert.ToInt32(hfBranchId.Value));

            // Bind quick-select host chips from branch preconfigured hosts
            BindQuickHosts();

            // 3. Safely Pre-fill the contact fields (Existing Logic)
            if (Session["VerifiedMobile"] != null && !string.IsNullOrEmpty(Session["VerifiedMobile"].ToString()))
            {
                txtMobile.Text = Session["VerifiedMobile"].ToString();
                txtMobile.ReadOnly = true;
            }

            txtEmail.ReadOnly = false;

            string today = DateTime.Now.ToString("yyyy-MM-dd");
            txtVisitFromDate.Text = today;
            txtVisitToDate.Text = today;
            txtTimeFrom.Text = "09:00";
            txtTimeTo.Text = "18:00";
        }

        /// <summary>
        /// Persists the captured selfie from hfSelfieBase64 and returns the relative PhotoPath.
        /// </summary>
        /// <summary>
        /// 2026-08-22: WHAT — Rewrote with comprehensive server-side image validation.
        /// WHY — Business requires camera-captured photo with usable face visibility.
        /// Validates: Base64 integrity, MIME type, payload size, image decode,
        /// dimensions, aspect ratio, and near-blank rejection via pixel variance.
        /// WHEN — VMS Registration Validation Enforcement.
        /// </summary>
        private string PersistSelfie()
        {
            string base64Data = hfSelfieBase64.Value;

            // 1. Base64 existence
            if (string.IsNullOrWhiteSpace(base64Data))
                throw new Exception("No photo captured. Please use the camera to take a photo.");

            // 2. MIME type validation
            string detectedMime = "image/png";
            if (base64Data.StartsWith("data:image/jpeg", StringComparison.OrdinalIgnoreCase))
                detectedMime = "image/jpeg";
            else if (base64Data.StartsWith("data:image/png", StringComparison.OrdinalIgnoreCase))
                detectedMime = "image/png";
            else
                throw new Exception("Invalid photo format. Only PNG and JPEG images are accepted.");

            // Strip data URI prefix
            int commaIndex = base64Data.IndexOf(',');
            if (commaIndex > 0)
                base64Data = base64Data.Substring(commaIndex + 1);

            // 3. Base64 integrity
            byte[] imageBytes;
            try
            {
                imageBytes = Convert.FromBase64String(base64Data);
            }
            catch (FormatException)
            {
                throw new Exception("Corrupted photo data. Please retake your photo.");
            }

            // 4. Payload size validation
            if (imageBytes.Length < MinPhotoSizeBytes)
                throw new Exception("Photo is too small to be usable. Please retake your photo with better lighting.");
            if (imageBytes.Length > MaxPhotoSizeBytes)
                throw new Exception("Photo file is too large. Maximum allowed size is 5 MB.");

            // 5. Image decode + dimension validation
            using (MemoryStream ms = new MemoryStream(imageBytes))
            {
                ValidateImageDimensions(ms, detectedMime);
            }

            // 6. Write to disk
            string extension = detectedMime == "image/jpeg" ? ".jpg" : ".png";
            string folderPath = Server.MapPath("~/Uploads/VisitorPhotos/");
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string fileName = $"Vis_{DateTime.Now.Ticks}{extension}";
            string physicalFullPath = Path.Combine(folderPath, fileName);
            File.WriteAllBytes(physicalFullPath, imageBytes);

            return "/Uploads/VisitorPhotos/" + fileName;
        }

        /// <summary>
        /// 2026-08-22: WHAT — Validates image dimensions, aspect ratio, and pixel variance.
        /// WHY — Rejects blank/uniform images and images too small for identification.
        /// WHEN — VMS Registration Validation Enforcement.
        /// </summary>
        private void ValidateImageDimensions(MemoryStream ms, string mimeType)
        {
            Bitmap bitmap;
            try
            {
                bitmap = new Bitmap(ms);
            }
            catch
            {
                throw new Exception("Unable to read photo data. Please retake your photo.");
            }

            using (bitmap)
            {
                int width = bitmap.Width;
                int height = bitmap.Height;

                if (width < MinPhotoDimension || height < MinPhotoDimension)
                    throw new Exception($"Photo is too small ({width}x{height}). Minimum required is {MinPhotoDimension}x{MinPhotoDimension} pixels.");

                if (width > MaxPhotoDimension || height > MaxPhotoDimension)
                    throw new Exception($"Photo is too large ({width}x{height}). Maximum allowed is {MaxPhotoDimension}x{MaxPhotoDimension} pixels.");

                double ratio = (double)Math.Max(width, height) / Math.Min(width, height);
                if (ratio > MaxAspectRatio)
                    throw new Exception("Photo aspect ratio is unusual. Please take a standard portrait photo.");

                ValidateImageVariance(bitmap);
            }
        }

        /// <summary>
        /// 2026-08-22: WHAT — Rejects near-blank or uniformly colored images.
        /// WHY — Catches white screens, dark rooms, hand-over-lens submissions.
        /// Samples a 10x10 grid. Threshold: variance < 350 = blank.
        /// WHEN — VMS Registration Validation Enforcement.
        /// </summary>
        private void ValidateImageVariance(Bitmap bitmap)
        {
            int width = bitmap.Width;
            int height = bitmap.Height;
            int stepX = Math.Max(1, width / VarianceSampleGrid);
            int stepY = Math.Max(1, height / VarianceSampleGrid);

            List<int> rValues = new List<int>();
            List<int> gValues = new List<int>();
            List<int> bValues = new List<int>();

            for (int y = stepY / 2; y < height && rValues.Count < VarianceSampleGrid * VarianceSampleGrid; y += stepY)
            {
                for (int x = stepX / 2; x < width && rValues.Count < VarianceSampleGrid * VarianceSampleGrid; x += stepX)
                {
                    Color pixel = bitmap.GetPixel(x, y);
                    rValues.Add(pixel.R);
                    gValues.Add(pixel.G);
                    bValues.Add(pixel.B);
                }
            }

            if (rValues.Count == 0) return;

            double avgR = rValues.Average();
            double avgG = gValues.Average();
            double avgB = bValues.Average();

            double variance = rValues.Sum(v => Math.Pow(v - avgR, 2))
                            + gValues.Sum(v => Math.Pow(v - avgG, 2))
                            + bValues.Sum(v => Math.Pow(v - avgB, 2));

            double normalizedVariance = variance / (rValues.Count * 3);

            if (normalizedVariance < MinImageVariance)
                throw new Exception("Photo appears to be blank or uniformly colored. Please retake your photo with your face clearly visible.");
        }

        /// <summary>
        /// Queues host approval/FYI, escalation CC, and optional visitor pass notifications.
        /// </summary>
        private void QueueNotifications(
            int visitId,
            string hostEmpCode,
            string fullName,
            string currentApprovalStatus,
            string scheduleSummary,
            string visitorEmail,
            string visitorMobile,
            object qrTokenParam,
            bool shouldQueueVisitorPass)
        {
            string hostEmail = "";
            string hostName = "";

            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();

                // ==========================================================
                // 12. FETCH HOST DETAILS
                // ==========================================================
                string hostQuery = @"
                            SELECT
                            EmployeeName,
                            Email
                            FROM MST_UserMaster
                            WHERE EmployeeCode=@HostCode";

                using (SqlCommand hostCmd =
                    new SqlCommand(hostQuery, con))
                {
                    hostCmd.Parameters.AddWithValue(
                        "@HostCode",
                        hostEmpCode);

                    using (SqlDataReader dr =
                        hostCmd.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            hostName =
                                dr["EmployeeName"].ToString();

                            hostEmail =
                                dr["Email"].ToString();
                        }
                    }
                }

                // ==========================================================
                // 13. FALLBACK EMAIL LOGIC
                // ==========================================================
                bool isFallbackEmail = false;

                if (string.IsNullOrWhiteSpace(hostEmail))
                {
                    hostEmail = "dgtlautomation@anmolindustries.com";
                    isFallbackEmail = true;
                }

                string fallbackNote = "";

                if (isFallbackEmail)
                {
                    fallbackNote =
                            $@"<p style='color:red;font-size:12px;'>
                                <em>
                                System Note:
                                This email was routed to the fallback address because
                                no valid email was found for Host Code:
                                {hostEmpCode}.
                                </em>
                                </p>";
                }

                // ==========================================================
                // 14. QUEUE EMAIL NOTIFICATION
                // ==========================================================

                if (!string.IsNullOrWhiteSpace(hostEmail))
                {
                    string subject;
                    string body;
                    string sourceModule;

                    if (currentApprovalStatus == "Pending")
                    {
                        subject = $"Approval Needed: Visitor {fullName} has arrived";

                        if (isFallbackEmail)
                            subject = "[FALLBACK] " + subject;

                        string quickApproveLink =
                            VmsHelper.BuildHostQuickLoginUrl(visitId, hostEmpCode);

                        body = $@"
                                            <div style='font-family:Arial;padding:20px;'>

                                            {fallbackNote}

                                            <h3 style='color:#1ABB9C;'>
                                            Hello {hostName},
                                            </h3>

                                            <p>
                                            <strong>{fullName}</strong>
                                            from
                                            <strong>{txtCompany.Text}</strong>
                                            has requested a visit on:
                                            <strong>{scheduleSummary}</strong>
                                            </p>

                                            <br/>

                                            <a href='{quickApproveLink}'
                                            style='background:#1ABB9C;
                                            color:white;
                                            padding:12px 25px;
                                            text-decoration:none;
                                            border-radius:5px;
                                            font-weight:bold;'>

                                            Review & Approve Visitor

                                            </a>

                                            </div>";

                        sourceModule = "VMS_APPROVAL";
                    }
                    else
                    {
                        subject =
                            $"FYI: Internal Colleague {fullName} has arrived";

                        if (isFallbackEmail)
                            subject = "[FALLBACK] " + subject;

                        body = $@"
                                        <div style='font-family:Arial;padding:20px;'>

                                        {fallbackNote}

                                        <h3 style='color:#1ABB9C;'>

                                        Hello {hostName},

                                        </h3>

                                        <p>

                                        <strong>{fullName}</strong>

                                        from

                                        <strong>{txtCompany.Text}</strong>

                                        (Internal Employee)

                                        is currently at the reception to meet you.

                                        </p>

                                        <p style='color:#73879C;'>

                                        <em>

                                        Their visitor pass has already been automatically approved.

                                        They will check in at the security gate using their digital pass.

                                        </em>

                                        </p>

                                        </div>";

                        sourceModule = "VMS_FYI_ARRIVAL";
                    }

                    string queueQuery = @"

                                    INSERT INTO NotificationQueue
                                    (
                                    FormSubmissionId,
                                    EscalationLevel,
                                    RecipientEmail,
                                    RecipientName,
                                    Subject,
                                    Body,
                                    NotificationType,
                                    Status,
                                    SourceModule
                                    )

                                    VALUES
                                    (
                                    @VisitId,
                                    0,
                                    @Email,
                                    @Name,
                                    @Subject,
                                    @Body,
                                    'Email',
                                    'Pending',
                                    @SourceModule
                                    )";

                    using (SqlCommand qCmd =
                        new SqlCommand(queueQuery, con))
                    {
                        qCmd.Parameters.AddWithValue("@VisitId", visitId);
                        qCmd.Parameters.AddWithValue("@Email", hostEmail);
                        qCmd.Parameters.AddWithValue("@Name", hostName);
                        qCmd.Parameters.AddWithValue("@Subject", subject);
                        qCmd.Parameters.AddWithValue("@Body", body);
                        qCmd.Parameters.AddWithValue("@SourceModule", sourceModule);

                        qCmd.ExecuteNonQuery();
                    }

                    // ==========================================================
                    // 14b. SECURITY CC ROUTING (active SECURITY contacts in VMS_BranchContacts)
                    // ==========================================================
                    int ccBranchId = Convert.ToInt32(hfBranchId.Value);
                    List<string> securityCcEmails = new VmsBranchContactRepository().GetActiveSecurityEmails(ccBranchId, con);

                    if (securityCcEmails.Count > 0)
                    {
                        string ccQueueQuery = @"
                                        INSERT INTO NotificationQueue
                                        (
                                            FormSubmissionId,
                                            EscalationLevel,
                                            RecipientEmail,
                                            RecipientName,
                                            Subject,
                                            Body,
                                            NotificationType,
                                            Status,
                                            SourceModule
                                        )
                                        VALUES
                                        (
                                            @VisitId,
                                            0,
                                            @Email,
                                            @Name,
                                            @Subject,
                                            @Body,
                                            'Email',
                                            'Pending',
                                            'VMS_REG_CC'
                                        )";

                        string ccSubject = "[Security CC] " + subject;
                        string ccRecipientName = "Branch Security";
                        string encodedVisitor = HttpUtility.HtmlEncode(fullName);
                        string encodedCompany = HttpUtility.HtmlEncode(txtCompany.Text);
                        string encodedHost = HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(hostName) ? hostEmpCode : hostName);
                        string encodedSchedule = HttpUtility.HtmlEncode(scheduleSummary);
                        string ccStatusNote = currentApprovalStatus == "Pending"
                            ? "Pending Host Approval (approval action link sent only to the Host)."
                            : "Automatically Approved (Internal Colleague).";

                        VmsVisitorEmailCardData ccCard = VmsVisitorEmailCard.TryLoad(con, visitId);
                        string ccBody = ccCard == null
                            ? $@"<div style='font-family:Arial,sans-serif;padding:20px;border:1px solid #ddd;'>
                                            <h3 style='color:#34495E;margin-top:0;'>Branch Security Notification (Visit #{visitId})</h3>
                                            <p><strong>Visitor:</strong> {encodedVisitor} ({encodedCompany})</p>
                                            <p><strong>Host:</strong> {encodedHost}</p>
                                            <p><strong>Schedule:</strong> {encodedSchedule}</p>
                                            <p><strong>Status:</strong> {ccStatusNote}</p>
                                           </div>"
                            : $@"<div style='font-family:Arial,sans-serif;padding:20px;border:1px solid #ddd;'>
                                            <h3 style='color:#34495E;margin-top:0;'>Branch Security Notification (Visit #{visitId})</h3>
                                            <p><strong>Status:</strong> {ccStatusNote}</p>"
                                + VmsVisitorEmailCard.BuildVisitorSectionHtml(ccCard)
                                + VmsVisitorEmailCard.BuildGatePassSectionHtml(ccCard, VmsHelper.GetBranchDisplayName(ccBranchId))
                                + "</div>";

                        foreach (string ccEmail in securityCcEmails)
                        {
                            if (!IsValidNotificationEmail(ccEmail))
                                continue;

                            using (SqlCommand ccCmd = new SqlCommand(ccQueueQuery, con))
                            {
                                ccCmd.Parameters.AddWithValue("@VisitId", visitId);
                                ccCmd.Parameters.AddWithValue("@Email", ccEmail);
                                ccCmd.Parameters.AddWithValue("@Name", ccRecipientName);
                                ccCmd.Parameters.AddWithValue("@Subject", ccSubject);
                                ccCmd.Parameters.AddWithValue("@Body", ccBody);
                                ccCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

                if (shouldQueueVisitorPass)
                {
                    VmsHelper.QueueVisitorPassNotification(
                        con,
                        visitId,
                        (Guid)qrTokenParam,
                        fullName,
                        visitorEmail,
                        visitorMobile);
                }
            }
        }

        private class ApprovalResolution
        {
            public string ApprovalStatus { get; set; }
            public string VisitStatus { get; set; }
            public object ActualInTime { get; set; }
            public object ApprovedOn { get; set; }
            public string FullName { get; set; }
            public object QrTokenParam { get; set; }
            public bool ShouldQueueVisitorPass { get; set; }
        }

        /// <summary>
        /// Resolves Pending vs internal-employee auto-Approved mode, including QR/pass-queue flags.
        /// </summary>
        private ApprovalResolution ResolveApprovalMode(string fullName)
        {
            ApprovalResolution resolution = new ApprovalResolution
            {
                ApprovalStatus = "Pending",
                VisitStatus = "Scheduled",
                ActualInTime = DBNull.Value,
                ApprovedOn = DBNull.Value,
                FullName = fullName,
                QrTokenParam = DBNull.Value,
                ShouldQueueVisitorPass = false
            };

            // ==========================================================
            // 7. INTERNAL EMPLOYEE AUTO APPROVAL
            // ==========================================================
            if (ddlPurpose.SelectedValue == "I Work Here")
            {
                string internalCode =
                    txtInternalEmpCode.Text.Trim();

                if (string.IsNullOrWhiteSpace(internalCode))
                {
                    throw new Exception(
                        "You must provide your internal Employee Code to self-approve your pass.");
                }

                string confirmedCode = hfConfirmedEmpCode != null
                    ? hfConfirmedEmpCode.Value.Trim()
                    : string.Empty;
                bool confirmed = hfInternalEmpConfirmed != null
                    && string.Equals(hfInternalEmpConfirmed.Value, "true", StringComparison.OrdinalIgnoreCase);
                if (!confirmed || !string.Equals(internalCode, confirmedCode, StringComparison.OrdinalIgnoreCase))
                {
                    throw new Exception(
                        "Please look up your Employee Code and confirm your details before submitting.");
                }

                using (SqlConnection conCheck =
                    new SqlConnection(connStr))
                {
                    conCheck.Open();

                    string empQuery = @"
                        SELECT
                            EmployeeName,
                            Email,
                            Mobile
                        FROM MST_UserMaster
                        WHERE EmployeeCode=@EmpCode
                        AND EmployeeStatus='Active'";

                    using (SqlCommand cmd =
                        new SqlCommand(empQuery, conCheck))
                    {
                        cmd.Parameters.AddWithValue("@EmpCode",
                            internalCode);

                        using (SqlDataReader dr =
                            cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                            {
                                throw new Exception(
                                    "The Employee Code entered is invalid or inactive. Registration denied.");
                            }

                            resolution.ApprovalStatus = "Approved";
                            resolution.VisitStatus = "Scheduled";
                            resolution.ApprovedOn = DateTime.Now;

                            resolution.FullName =
                                dr["EmployeeName"].ToString();

                            string[] parts =
                                resolution.FullName.Split(new[] { ' ' }, 2);

                            txtFirstName.Text =
                                parts.Length > 0
                                ? parts[0]
                                : resolution.FullName;

                            txtLastName.Text =
                                parts.Length > 1
                                ? parts[1]
                                : "";

                            txtCompany.Text =
                                "Anmol Industries Ltd.";

                            resolution.QrTokenParam = Guid.NewGuid();
                            resolution.ShouldQueueVisitorPass = true;
                        }
                    }
                }
            }

            return resolution;
        }

        private void BindQuickHosts()
        {
            int branchId = Convert.ToInt32(hfBranchId.Value);
            List<HostEmployee> quickHosts = GetPreconfiguredHosts(branchId);

            if (quickHosts != null && quickHosts.Count > 0)
            {
                rptQuickHosts.DataSource = quickHosts;
                rptQuickHosts.DataBind();
                divQuickHosts.Visible = true;
            }
            else
            {
                rptQuickHosts.DataSource = null;
                rptQuickHosts.DataBind();
                divQuickHosts.Visible = false;
            }
        }

        private static bool IsValidNotificationEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            email = email.Trim();
            if (email.Length < 5 || email.Length > 254)
                return false;

            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1)
                return false;

            string domain = email.Substring(at + 1);
            return domain.IndexOf('.') > 0;
        }

        /// <summary>
        /// Validates and normalizes the visitor email. Blank input becomes the "N/A" sentinel
        /// (VmsHelper.NormalizeEmail); a supplied address must be one well-formed mailbox that fits
        /// VisitorEmail. Returns null when valid, otherwise a user-facing message.
        /// </summary>
        private static string ValidateVisitorEmail(string rawEmail, out string visitorEmail)
        {
            visitorEmail = VmsHelper.NormalizeEmail(rawEmail);
            if (visitorEmail == "N/A")
                return null;

            if (visitorEmail.Any(c => char.IsControl(c)))
                return "Email address contains invalid characters.";

            if (visitorEmail.Any(c => char.IsWhiteSpace(c)))
                return "Email address must not contain spaces.";

            string capacityError = ValidateSqlVarcharCapacity(visitorEmail, "Email address", MaxVisitorEmailLength);
            if (capacityError != null)
                return capacityError;

            if (!IsValidNotificationEmail(visitorEmail) || !IsSingleMailAddress(visitorEmail))
                return "Please enter a valid email address (for example name@company.com), or leave it blank.";

            return null;
        }

        /// <summary>
        /// Requires the input to parse as exactly one mailbox with no display name, and rejects
        /// empty dot-separated labels, which MailAddress tolerates. Expects a value that already
        /// passed IsValidNotificationEmail.
        /// </summary>
        private static bool IsSingleMailAddress(string email)
        {
            int at = email.IndexOf('@');
            string localPart = email.Substring(0, at);
            string domain = email.Substring(at + 1);
            if (email.Contains("..")
                || localPart.StartsWith(".", StringComparison.Ordinal)
                || localPart.EndsWith(".", StringComparison.Ordinal)
                || domain.EndsWith(".", StringComparison.Ordinal))
                return false;

            try
            {
                MailAddress parsed = new MailAddress(email);
                return string.IsNullOrEmpty(parsed.DisplayName)
                    && string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>
        /// Validates first/last name and builds the persisted VisitorName ("First" or "First Last").
        /// Returns null when valid, otherwise a user-facing message.
        /// </summary>
        private static string ValidateVisitorName(
            string rawFirstName,
            string rawLastName,
            out string firstName,
            out string lastName,
            out string fullName)
        {
            lastName = string.Empty;
            fullName = string.Empty;

            string error = NormalizeVisitorText(rawFirstName, "First name", MaxVisitorFirstNameLength, out firstName);
            if (error != null)
                return error;
            if (firstName.Length == 0)
                return "First name is required.";

            error = NormalizeVisitorText(rawLastName, "Last name", MaxVisitorLastNameLength, out lastName);
            if (error != null)
                return error;

            fullName = lastName.Length == 0 ? firstName : firstName + " " + lastName;
            return ValidateSqlVarcharCapacity(fullName, "First and last name together", MaxVisitorNameLength);
        }

        /// <summary>
        /// Rejects control characters, collapses each whitespace run to one space, trims, and checks
        /// the result against the SQL column capacity. Returns null when valid, otherwise a user-facing message.
        /// </summary>
        private static string NormalizeVisitorText(string raw, string fieldLabel, int maxLength, out string normalized)
        {
            normalized = string.Empty;
            if (string.IsNullOrEmpty(raw))
                return null;

            StringBuilder builder = new StringBuilder(raw.Length);
            bool pendingSpace = false;
            foreach (char c in raw)
            {
                if (char.IsControl(c))
                    return fieldLabel + " contains invalid characters such as tabs or line breaks.";

                if (char.IsWhiteSpace(c))
                {
                    pendingSpace = builder.Length > 0;
                    continue;
                }

                if (pendingSpace)
                {
                    builder.Append(' ');
                    pendingSpace = false;
                }
                builder.Append(c);
            }

            string candidate = builder.ToString();
            string capacityError = ValidateSqlVarcharCapacity(candidate, fieldLabel, maxLength);
            if (capacityError != null)
                return capacityError;

            normalized = candidate;
            return null;
        }

        private static string ValidateSqlVarcharCapacity(string value, string fieldLabel, int maxLength)
        {
            int byteCount;
            try
            {
                byteCount = SqlVarcharEncoding.GetByteCount(value);
            }
            catch (EncoderFallbackException)
            {
                return fieldLabel + " contains characters that cannot be saved (for example Devanagari script or emoji). "
                    + "Please use Latin letters; accented letters such as é or ö are allowed.";
            }

            if (byteCount > maxLength)
                return $"{fieldLabel} must be {maxLength} characters or fewer.";

            return null;
        }

        public class InternalEmployeeLookupResult
        {
            public bool Found { get; set; }
            public string Message { get; set; }
            public string EmpCode { get; set; }
            public string EmployeeName { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
            public string Email { get; set; }
            public string Mobile { get; set; }
            public string DepartmentName { get; set; }
            public string DesignationName { get; set; }
            public string CompanyName { get; set; }
        }

        [WebMethod(EnableSession = true)]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static InternalEmployeeLookupResult LookupInternalEmployee(string empCode)
        {
            var result = new InternalEmployeeLookupResult
            {
                Found = false,
                Message = "The Employee Code entered is invalid or inactive.",
                CompanyName = "Anmol Industries Ltd."
            };

            if (HttpContext.Current == null
                || HttpContext.Current.Session == null
                || HttpContext.Current.Session["VerifiedMobile"] == null)
            {
                result.Message = "Please verify your mobile number before looking up an employee code.";
                return result;
            }

            if (string.IsNullOrWhiteSpace(empCode))
            {
                result.Message = "Please enter your Employee Code.";
                return result;
            }

            empCode = empCode.Trim();
            if (empCode.Length > 30)
            {
                result.Message = "The Employee Code entered is invalid or inactive.";
                return result;
            }

            string query = @"
                SELECT TOP 1
                    u.EmployeeCode,
                    u.EmployeeName,
                    u.Email,
                    u.Mobile,
                    ISNULL(d.Department_Description, '') AS DepartmentName,
                    ISNULL(desg.Designation_Description, '') AS DesignationName
                FROM MST_UserMaster u
                LEFT JOIN MST_Department d ON u.DepartmentId = CAST(d.Department_ID AS INT)
                LEFT JOIN MST_Designation desg ON TRY_CAST(u.Designation_ID AS INT) = desg.Id
                WHERE u.EmployeeCode = @EmpCode
                  AND u.EmployeeStatus = 'Active'";

            using (SqlConnection con = new SqlConnection(connStr))
            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                cmd.Parameters.AddWithValue("@EmpCode", empCode);
                con.Open();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return result;

                    string employeeName = reader["EmployeeName"] == DBNull.Value
                        ? string.Empty
                        : reader["EmployeeName"].ToString().Trim();
                    string[] parts = employeeName.Split(new[] { ' ' }, 2);

                    result.Found = true;
                    result.Message = null;
                    result.EmpCode = reader["EmployeeCode"].ToString();
                    result.EmployeeName = employeeName;
                    result.FirstName = parts.Length > 0 ? parts[0] : employeeName;
                    result.LastName = parts.Length > 1 ? parts[1] : string.Empty;
                    result.Email = reader["Email"] == DBNull.Value ? string.Empty : reader["Email"].ToString().Trim();
                    result.Mobile = reader["Mobile"] == DBNull.Value ? string.Empty : reader["Mobile"].ToString().Trim();
                    result.DepartmentName = reader["DepartmentName"] == DBNull.Value
                        ? string.Empty
                        : reader["DepartmentName"].ToString().Trim();
                    result.DesignationName = reader["DesignationName"] == DBNull.Value
                        ? string.Empty
                        : reader["DesignationName"].ToString().Trim();
                }
            }

            return result;
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static List<HostEmployee> SearchHost(string prefixText, int branchId)
        {
            List<HostEmployee> hosts = new List<HostEmployee>();
            string query = @"SELECT TOP 10 EmployeeCode, EmployeeName, ISNULL(d.Department_Description, 'General') AS DepartmentName
                             FROM MST_UserMaster u
                             LEFT JOIN MST_Department d ON u.DepartmentId = CAST(d.Department_ID AS INT)
                             WHERE u.BranchId = @BranchId AND u.EmployeeStatus = 'Active' 
                               AND (u.EmployeeName LIKE @SearchText OR u.EmployeeCode LIKE @SearchText)
                             ORDER BY u.EmployeeName ASC";

            using (SqlConnection con = new SqlConnection(connStr))
            {
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    cmd.Parameters.AddWithValue("@SearchText", "%" + prefixText + "%");
                    con.Open();
                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        while (sdr.Read())
                        {
                            hosts.Add(new HostEmployee
                            {
                                EmpCode = sdr["EmployeeCode"].ToString(),
                                DisplayText = $"{sdr["EmployeeName"].ToString()} - {sdr["DepartmentName"].ToString()}"
                            });
                        }
                    }
                }
            }
            return hosts;
        }

        public class HostEmployee
        {
            public string EmpCode { get; set; }
            public string DisplayText { get; set; }
        }

        protected void btnSubmit_Click(object sender, EventArgs e)
        {
            string fullPath = "";
            string dbPhotoPath = "";
            int newVisitId = 0;

            try
            {
                lblMessage.Text = "";

                // ==========================================================
                // 1. SESSION VALIDATION
                // ==========================================================
                if (Session["VerifiedMobile"] == null ||
                    string.IsNullOrEmpty(Session["VerifiedMobile"].ToString()))
                {
                    Response.Redirect(VmsHelper.BuildSessionExpiredLoginPath(VmsHelper.ParseBranchId(hfBranchId.Value)), false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                // ==========================================================
                // 1b. ASP.NET VALIDATION GATE (2026-08-22)
                // Fires rfvCompany, rfvDesignation RequiredFieldValidators.
                // rfvCompany.Enabled is managed in Page_Load (disabled for internal employees).
                // ==========================================================
                Page.Validate("Registration");
                if (!Page.IsValid)
                    return;

                // ==========================================================
                // 1c. CAMERA WORKFLOW CHECK (2026-08-22)
                // hfCameraActive is a client-controlled workflow indicator, NOT proof of liveness.
                // Its absence confirms getUserMedia was never activated — practical denylist.
                // ==========================================================
                if (hfCameraActive.Value != "true")
                {
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    lblMessage.Text = "Camera access is required. Please grant camera permission and take a photo.";
                    return;
                }

                // ==========================================================
                // 2. BASIC VARIABLES
                // ==========================================================
                string visitorMobile = Session["VerifiedMobile"].ToString();
                if (visitorMobile.Length > 15)
                    visitorMobile = visitorMobile.Substring(0, 15);

                // ==========================================================
                // 2a. VISITOR EMAIL VALIDATION
                // Blank stays the "N/A" sentinel. A supplied address must be
                // valid before the duplicate check, insert or notification queue.
                // Internal employees ("I Work Here") are exempt and keep the
                // pre-VMS-07 normalization.
                // ==========================================================
                bool isInternalEmployee = (ddlPurpose.SelectedValue == "I Work Here");
                string visitorEmail;
                if (isInternalEmployee)
                {
                    visitorEmail = VmsHelper.NormalizeEmail(txtEmail.Text.Trim());
                }
                else
                {
                    string emailError = ValidateVisitorEmail(txtEmail.Text, out visitorEmail);
                    if (emailError != null)
                    {
                        lblMessage.ForeColor = System.Drawing.Color.Red;
                        lblMessage.Text = emailError;
                        return;
                    }
                }

                int branchId = Convert.ToInt32(hfBranchId.Value);

                // ==========================================================
                // 3. HOST + SAME-HOST SAME-CALENDAR-DAY DUPLICATE CHECK
                // Host validation MUST come before duplicate check so that
                // HasSameCalendarDayVisitForHost receives the selected host code.
                // ==========================================================
                string hostEmpCode = hfSelectedHostCode.Value == null
                    ? ""
                    : hfSelectedHostCode.Value.Trim();
                if (string.IsNullOrEmpty(hostEmpCode))
                {
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    lblMessage.Text = "Selecting a Host Employee is mandatory to generate a pass.";
                    return;
                }

                VisitScheduleRequest visitSchedule = VmsVisitScheduleHelper.ParseSchedule(
                    ddlScheduleType.SelectedValue,
                    txtVisitFromDate.Text,
                    txtVisitToDate.Text,
                    txtTimeFrom.Text,
                    txtTimeTo.Text);

                if (VmsHelper.HasSameCalendarDayVisitForHost(
                    visitorMobile,
                    visitorEmail,
                    branchId,
                    hostEmpCode,
                    visitSchedule.FromDate,
                    visitSchedule.ToDate))
                {
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    lblMessage.Text = "A visit request for this host already exists for the selected date.";
                    return;
                }

                // ==========================================================
                // 3a. VISITOR NAME VALIDATION
                // Runs before the selfie is written so a rejected name never
                // leaves a photo on disk. Internal employees ("I Work Here")
                // are exempt; their names are resolved in 6a.
                // ==========================================================
                string firstName = string.Empty;
                string lastName = string.Empty;
                string fullName = string.Empty;
                if (!isInternalEmployee)
                {
                    string nameError = ValidateVisitorName(
                        txtFirstName.Text,
                        txtLastName.Text,
                        out firstName,
                        out lastName,
                        out fullName);
                    if (nameError != null)
                    {
                        lblMessage.ForeColor = System.Drawing.Color.Red;
                        lblMessage.Text = nameError;
                        return;
                    }
                }

                // ==========================================================
                // 4. SELFIE VALIDATION
                // ==========================================================
                string photoPath = PersistSelfie();
                fullPath = Server.MapPath("~" + photoPath);
                dbPhotoPath = photoPath;

                // ==========================================================
                // 6. DEFAULT VISIT VALUES / APPROVAL RESOLUTION
                // ==========================================================
                string purposeOfVisit = ddlPurpose.SelectedItem != null
                    ? ddlPurpose.SelectedItem.Text
                    : ddlPurpose.SelectedValue;

                ApprovalResolution approval = ResolveApprovalMode(
                    txtFirstName.Text.Trim() + " " + txtLastName.Text.Trim());

                // ==========================================================
                // 6a. INTERNAL EMPLOYEE NAME
                // Internal employees ("I Work Here") keep their HR-derived
                // EmployeeName and the name fields set by ResolveApprovalMode(),
                // persisted as before VMS-07.
                // ==========================================================
                if (isInternalEmployee)
                {
                    firstName = txtFirstName.Text.Trim();
                    lastName = txtLastName.Text.Trim();
                    fullName = approval.FullName;
                }

                string currentApprovalStatus = approval.ApprovalStatus;
                string currentVisitStatus = approval.VisitStatus;
                object actualInTime = approval.ActualInTime;
                object approvedOn = approval.ApprovedOn;
                object qrTokenParam = approval.QrTokenParam;

                // ==========================================================
                // 6b. COMPANY NAME ENFORCEMENT (2026-08-22)
                // Runs AFTER ResolveApprovalMode() which auto-fills Company
                // for internal employees ("I Work Here"). This is the
                // authoritative server-side check — rfvCompany is disabled
                // for internal employees in Page_Load.
                // ==========================================================
                if (string.IsNullOrWhiteSpace(txtCompany.Text))
                {
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    lblMessage.Text = "Company Name is mandatory. Please enter your company name.";
                    return;
                }

                // ==========================================================
                // 6c. DESIGNATION ENFORCEMENT (2026-08-22)
                // Authoritative server-side check for mandatory designation.
                // ==========================================================
                if (string.IsNullOrWhiteSpace(txtDesignation.Text))
                {
                    lblMessage.ForeColor = System.Drawing.Color.Red;
                    lblMessage.Text = "Designation is mandatory. Please enter your designation.";
                    return;
                }

                string scheduleSummary = VmsVisitScheduleHelper.FormatScheduleSummary(visitSchedule);

                // ==========================================================
                // 8-11. PERSIST VISITOR VISIT (repository transaction)
                // ==========================================================
                DateTime validFrom = visitSchedule.RequestedValidFrom;
                DateTime validUpto = visitSchedule.RequestedValidUpto;

                VmsVisitorRepository visitorRepository = new VmsVisitorRepository();
                newVisitId = visitorRepository.CreateVisitorVisit(
                    ddlPurpose.SelectedValue,
                    fullName,
                    firstName,
                    lastName,
                    visitorMobile,
                    visitorEmail,
                    txtCompany.Text.Trim(),
                    txtDesignation.Text.Trim(),
                    dbPhotoPath,
                    branchId,
                    hostEmpCode,
                    purposeOfVisit,
                    currentApprovalStatus,
                    validFrom,
                    validUpto,
                    qrTokenParam,
                    currentVisitStatus,
                    actualInTime,
                    approvedOn,
                    visitSchedule);

                QueueNotifications(
                    newVisitId,
                    hostEmpCode,
                    fullName,
                    currentApprovalStatus,
                    scheduleSummary,
                    visitorEmail,
                    visitorMobile,
                    qrTokenParam,
                    approval.ShouldQueueVisitorPass);

                // ==========================================================
                // 16. SUCCESS
                // ==========================================================
                Session["VerifiedEmail"] = visitorEmail != "N/A" ? visitorEmail : string.Empty;
                Response.Redirect(VmsHelper.BuildMyVisitsPath(VmsHelper.ParseBranchId(hfBranchId.Value)), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (SqlException sqlEx)
            {
                DeleteOrphanedSelfie(fullPath);

                string reference = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                System.Diagnostics.Trace.TraceError(
                    $"VMS registration SQL error. Ref: {reference}, Number={sqlEx.Number}\n{sqlEx}");

                lblMessage.ForeColor = System.Drawing.Color.Red;
                lblMessage.Text = "Submission Error: a database error occurred while processing your registration. "
                    + "Please check My Visits before trying again, or contact reception. Ref: " + reference;
            }
            catch (Exception ex)
            {
                DeleteOrphanedSelfie(fullPath);

                lblMessage.ForeColor = System.Drawing.Color.Red;
                lblMessage.Text = "Submission Error: " + ex.Message;
            }
        }

        private static void DeleteOrphanedSelfie(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
                return;

            try
            {
                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }
            catch
            {
                // Ignore cleanup failure
            }
        }

        protected void btnSubmit_Click_OLD(object sender, EventArgs e)
        {
            try
            {
                lblMessage.Text = ""; // Reset errors

                // --- 1. Gather Identifying Variables Early ---
                string visitorMobile = Session["VerifiedMobile"] != null ? Session["VerifiedMobile"].ToString() : "";
                if (visitorMobile.Length > 15) visitorMobile = visitorMobile.Substring(0, 15);

                string visitorEmail = txtEmail.Text.Trim();
                if (string.IsNullOrEmpty(visitorEmail) && Session["VerifiedEmail"] != null)
                {
                    visitorEmail = Session["VerifiedEmail"].ToString();
                }
                if (string.IsNullOrEmpty(visitorEmail))
                {
                    visitorEmail = "N/A";
                }

                int branchId = Convert.ToInt32(hfBranchId.Value);

                // --- 2. 🌟 ANTI-SPAM FAILSAFE: Prevent Duplicate Rapid-Clicks ---
                using (SqlConnection con = new SqlConnection(connStr))
                {
                    string checkQuery = @"
            SELECT COUNT(1) FROM VMS_VisitLog 
            WHERE (VisitorMobile = @Mobile OR VisitorEmail = @Email) 
              AND TargetBranchID = @BranchId 
              AND ApprovalStatus IN ('Pending', 'Approved')
              AND ISNULL(VisitStatus, '') != 'Checked-Out'
              AND ValidUpto >= GETDATE()";

                    using (SqlCommand cmdCheck = new SqlCommand(checkQuery, con))
                    {
                        cmdCheck.Parameters.AddWithValue("@Mobile", string.IsNullOrEmpty(visitorMobile) ? "N/A" : visitorMobile);
                        cmdCheck.Parameters.AddWithValue("@Email", string.IsNullOrEmpty(visitorEmail) ? "N/A" : visitorEmail);
                        cmdCheck.Parameters.AddWithValue("@BranchId", branchId);

                        con.Open();
                        int activePassCount = Convert.ToInt32(cmdCheck.ExecuteScalar());
                        con.Close();

                        if (activePassCount > 0)
                        {
                            // A pass was literally just generated a millisecond ago. 
                            // Redirect them peacefully without inserting a duplicate.
                            Session["VerifiedContact"] = !string.IsNullOrEmpty(visitorMobile) ? visitorMobile : visitorEmail;
                            Response.Redirect(VmsHelper.BuildMyVisitsPath(VmsHelper.ParseBranchId(hfBranchId.Value)), false);
                            Context.ApplicationInstance.CompleteRequest();
                            return;
                        }
                    }
                }

                // --- 3. Process Selfie Image ---
                string base64Data = hfSelfieBase64.Value;
                if (string.IsNullOrEmpty(base64Data)) throw new Exception("No photo captured.");
                base64Data = base64Data.Replace("data:image/png;base64,", "");
                byte[] imageBytes = Convert.FromBase64String(base64Data);

                string fileName = $"Vis_{DateTime.Now.Ticks}.png";
                string folderPath = Server.MapPath("~/Uploads/VisitorPhotos/");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                string fullPath = Path.Combine(folderPath, fileName);
                File.WriteAllBytes(fullPath, imageBytes);
                string dbPhotoPath = "/Uploads/VisitorPhotos/" + fileName;

                // --- 4. Validate Host ---
                string hostEmpCode = hfSelectedHostCode.Value;
                if (string.IsNullOrEmpty(hostEmpCode))
                {
                    throw new Exception("Selecting a Host Employee is mandatory to generate a pass.");
                }

                string fullName = txtFirstName.Text.Trim() + " " + txtLastName.Text.Trim();
                int newVisitId = 0;
                string hostEmail = "", hostName = "";

                // 🌟 DEFAULT STATUSES (For Standard Visitors)
                string currentApprovalStatus = "Pending";
                string currentVisitStatus = "Scheduled";
                object actualInTime = DBNull.Value;

                // --- 5. Internal Employee Auto-Approval & Auto Check-In Logic ---
                if (ddlPurpose.SelectedValue == "I Work Here")
                {
                    string internalCode = txtInternalEmpCode.Text.Trim();
                    if (string.IsNullOrEmpty(internalCode))
                    {
                        throw new Exception("You must provide your internal Employee Code to self-approve your pass.");
                    }

                    using (SqlConnection conCheck = new SqlConnection(connStr))
                    {
                        conCheck.Open();
                        string empCheckQuery = "SELECT EmployeeName, Email, Mobile FROM MST_UserMaster WHERE EmployeeCode = @EmpCode AND EmployeeStatus = 'Active'";

                        using (SqlCommand cmdCheck = new SqlCommand(empCheckQuery, conCheck))
                        {
                            cmdCheck.Parameters.AddWithValue("@EmpCode", internalCode);
                            using (SqlDataReader sdrCheck = cmdCheck.ExecuteReader())
                            {
                                if (sdrCheck.Read())
                                {
                                    // 1. Grant Auto-Approval
                                    currentApprovalStatus = "Approved";

                                    // 2. 🌟 GRANT AUTO CHECK-IN
                                    currentVisitStatus = "Checked-In";
                                    actualInTime = DateTime.Now;

                                    // 3. Fetch the official name from the Master Table
                                    fullName = sdrCheck["EmployeeName"].ToString();

                                    // 4. Silently override the manual text inputs to ensure DB consistency
                                    string[] nameParts = fullName.Split(new[] { ' ' }, 2);
                                    txtFirstName.Text = nameParts.Length > 0 ? nameParts[0] : fullName;
                                    txtLastName.Text = nameParts.Length > 1 ? nameParts[1] : "";

                                    // 5. Force the company name
                                    txtCompany.Text = "Anmol Industries Ltd.";
                                }
                                else
                                {
                                    throw new Exception("The Employee Code entered is invalid or inactive. Registration denied.");
                                }
                            }
                        }
                    }
                }

                // --- 6. DB Insertion & Timings Logic ---
                using (SqlConnection con = new SqlConnection(connStr))
                {
                    con.Open();
                    DateTime validFrom = DateTime.Now;
                    DateTime validUpto = validFrom.AddHours(8);
                    string currentDay = validFrom.ToString("dddd");

                    string timingQuery = "SELECT CloseTime FROM VMS_PlantTimings WHERE Branch_ID = @BranchID AND DayOfWeek = @DayOfWeek";
                    using (SqlCommand timeCmd = new SqlCommand(timingQuery, con))
                    {
                        timeCmd.Parameters.AddWithValue("@BranchID", branchId);
                        timeCmd.Parameters.AddWithValue("@DayOfWeek", currentDay);
                        object closeTimeObj = timeCmd.ExecuteScalar();

                        if (closeTimeObj != null && closeTimeObj != DBNull.Value)
                        {
                            TimeSpan closingTime = (TimeSpan)closeTimeObj;
                            validUpto = new DateTime(validFrom.Year, validFrom.Month, validFrom.Day, closingTime.Hours, closingTime.Minutes, closingTime.Seconds);

                            if (validFrom >= validUpto)
                            {
                                throw new Exception($"Registration denied. The visiting hours for this facility ended at {validUpto.ToString("hh:mm tt")}.");
                            }
                        }
                    }

                    Guid newQrToken = Guid.NewGuid();

                    // 🌟 UPDATED INSERT QUERY: Added VisitStatus and ActualInTime
                    string insertQuery = @"
            INSERT INTO VMS_VisitLog 
            (PassCategory, VisitorName, VisitorFirstName, VisitorLastName, VisitorMobile, VisitorEmail, VisitorCompany, VisitorDesignation, PhotoPath, TargetBranchID, HostEmployeeCode, PurposeOfVisit, ApprovalStatus, ValidFrom, ValidUpto, QRToken, VisitStatus, ActualInTime)
            VALUES 
            (@Category, @FullName, @FirstName, @LastName, @Mobile, @Email, @Company, @Designation, @PhotoPath, @BranchID, @HostCode, 'General Visit', @ApprovalStatus, @ValidFrom, @ValidUpto, @QRToken, @VisitStatus, @ActualInTime);
            SELECT SCOPE_IDENTITY();";

                    using (SqlCommand cmd = new SqlCommand(insertQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Category", ddlPurpose.SelectedValue);
                        cmd.Parameters.AddWithValue("@FullName", fullName);
                        cmd.Parameters.AddWithValue("@FirstName", txtFirstName.Text.Trim());
                        cmd.Parameters.AddWithValue("@LastName", txtLastName.Text.Trim());
                        cmd.Parameters.AddWithValue("@Mobile", visitorMobile);
                        cmd.Parameters.AddWithValue("@Email", visitorEmail);
                        cmd.Parameters.AddWithValue("@Company", txtCompany.Text.Trim());
                        cmd.Parameters.AddWithValue("@Designation", txtDesignation.Text.Trim());
                        cmd.Parameters.AddWithValue("@PhotoPath", dbPhotoPath);
                        cmd.Parameters.AddWithValue("@BranchID", branchId);
                        cmd.Parameters.AddWithValue("@HostCode", hostEmpCode);
                        cmd.Parameters.AddWithValue("@ApprovalStatus", currentApprovalStatus);
                        cmd.Parameters.AddWithValue("@ValidFrom", validFrom);
                        cmd.Parameters.AddWithValue("@ValidUpto", validUpto);
                        cmd.Parameters.AddWithValue("@QRToken", newQrToken);

                        // 🌟 NEW PARAMETERS ADDED HERE
                        cmd.Parameters.AddWithValue("@VisitStatus", currentVisitStatus);
                        cmd.Parameters.AddWithValue("@ActualInTime", actualInTime);

                        newVisitId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    // --- 7. Queue Notifications ---
                    string hostQuery = "SELECT EmployeeName, Email FROM MST_UserMaster WHERE EmployeeCode = @HostCode";
                    using (SqlCommand hostCmd = new SqlCommand(hostQuery, con))
                    {
                        hostCmd.Parameters.AddWithValue("@HostCode", hostEmpCode);
                        using (SqlDataReader sdr = hostCmd.ExecuteReader())
                        {
                            if (sdr.Read())
                            {
                                hostName = sdr["EmployeeName"].ToString();
                                hostEmail = sdr["Email"].ToString();
                            }
                        }
                    }

                    // Smart Fallback Email Routing
                    bool isFallbackEmail = false;
                    if (string.IsNullOrEmpty(hostEmail))
                    {
                        hostEmail = "dgtlautomation@anmolindustries.com";
                        isFallbackEmail = true;
                    }

                    if (!string.IsNullOrEmpty(hostEmail))
                    {
                        if (currentApprovalStatus == "Pending")
                        {
                            string subject = $"Approval Needed: Visitor {fullName} has arrived";
                            if (isFallbackEmail) subject = "[FALLBACK] " + subject;

                            string quickApproveLink = VmsHelper.BuildHostQuickLoginUrl(newVisitId, hostEmpCode);

                            string fallbackNote = isFallbackEmail
                                ? $"<p style='color: red; font-size: 12px;'><em>System Note: This email was routed to the fallback address because no valid email was found in the database for Host Code: {hostEmpCode}.</em></p>"
                                : "";

                            string body = $@"
                    <div style='font-family: Arial; padding: 20px;'>
                        {fallbackNote}
                        <h3 style='color: #1ABB9C;'>Hello {hostName},</h3>
                        <p><strong>{fullName}</strong> from <strong>{txtCompany.Text}</strong> is waiting for your approval at the reception.</p>
                        <br/>
                        <a href='{quickApproveLink}' style='background: #1ABB9C; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold;'>Review & Approve Visitor</a>
                    </div>";

                            string queueQuery = @"
                    INSERT INTO NotificationQueue 
                    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule) 
                    VALUES 
                    (@VisitId, 0, @Email, @Name, @Subject, @Body, 'Email', 'Pending', 'VMS_APPROVAL')";

                            using (SqlCommand qCmd = new SqlCommand(queueQuery, con))
                            {
                                qCmd.Parameters.AddWithValue("@VisitId", newVisitId);
                                qCmd.Parameters.AddWithValue("@Email", hostEmail);
                                qCmd.Parameters.AddWithValue("@Name", hostName);
                                qCmd.Parameters.AddWithValue("@Subject", subject);
                                qCmd.Parameters.AddWithValue("@Body", body);
                                qCmd.ExecuteNonQuery();
                            }
                        }
                        else if (currentApprovalStatus == "Approved")
                        {
                            string fyiSubject = $"FYI: Internal Colleague {fullName} has arrived";
                            if (isFallbackEmail) fyiSubject = "[FALLBACK] " + fyiSubject;

                            string fallbackNote = isFallbackEmail
                                ? $"<p style='color: red; font-size: 12px;'><em>System Note: This email was routed to the fallback address because no valid email was found in the database for Host Code: {hostEmpCode}.</em></p>"
                                : "";

                            string fyiBody = $@"
                    <div style='font-family: Arial; padding: 20px;'>
                        {fallbackNote}
                        <h3 style='color: #1ABB9C;'>Hello {hostName},</h3>
                        <p><strong>{fullName}</strong> from <strong>{txtCompany.Text}</strong> (Internal Employee) is currently at the reception to meet you.</p>
                        <p style='color: #73879C;'><em>Note: Their visitor pass has been automatically approved and they have been checked in. No further action is required from your end.</em></p>
                    </div>";

                            string queueQuery = @"
                    INSERT INTO NotificationQueue 
                    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule) 
                    VALUES 
                    (@VisitId, 0, @Email, @Name, @Subject, @Body, 'Email', 'Pending', 'VMS_FYI_ARRIVAL')";

                            using (SqlCommand qCmd = new SqlCommand(queueQuery, con))
                            {
                                qCmd.Parameters.AddWithValue("@VisitId", newVisitId);
                                qCmd.Parameters.AddWithValue("@Email", hostEmail);
                                qCmd.Parameters.AddWithValue("@Name", hostName);
                                qCmd.Parameters.AddWithValue("@Subject", fyiSubject);
                                qCmd.Parameters.AddWithValue("@Body", fyiBody);
                                qCmd.ExecuteNonQuery();
                            }
                        }
                    }
                }

                // Smooth redirect to the dashboard
                Response.Redirect(VmsHelper.BuildMyVisitsPath(VmsHelper.ParseBranchId(hfBranchId.Value)), false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                lblMessage.ForeColor = System.Drawing.Color.Red;
                lblMessage.Text = "Submission Error: " + ex.Message;
            }
        }

        [WebMethod]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static List<HostEmployee> GetPreconfiguredHosts(int branchId)
        {
            List<HostEmployee> hosts = new List<HostEmployee>();

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"
            SELECT u.EmployeeCode, u.EmployeeName, ISNULL(d.Department_Description, 'General') AS DepartmentName
            FROM VMS_OfficeSettings s
            CROSS APPLY STRING_SPLIT(s.PreconfiguredHostCodes, ',') split
            INNER JOIN MST_UserMaster u ON RTRIM(LTRIM(split.value)) = u.EmployeeCode
            LEFT JOIN MST_Department d ON u.DepartmentId = CAST(d.Department_ID AS INT)
            WHERE s.Branch_ID = @BranchId AND u.EmployeeStatus = 'Active'";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    con.Open();
                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        while (sdr.Read())
                        {
                            hosts.Add(new HostEmployee
                            {
                                EmpCode = sdr["EmployeeCode"].ToString(),
                                DisplayText = $"{sdr["EmployeeName"]} - {sdr["DepartmentName"]}"
                            });
                        }
                    }
                }
            }
            return hosts;
        }
    }
}