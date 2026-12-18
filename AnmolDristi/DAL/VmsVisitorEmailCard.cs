using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace AnmolDristi.DAL
{
    public class VmsVisitorEmailCardData
    {
        public int LogId { get; set; }
        public string PassCategory { get; set; }
        public string VisitorName { get; set; }
        public string VisitorCompany { get; set; }
        public string VisitorDesignation { get; set; }
        public string VisitorMobile { get; set; }
        public string VisitorEmail { get; set; }
        public string PurposeOfVisit { get; set; }
        public string PhotoPath { get; set; }
        public DateTime? CreatedDate { get; set; }
        public string ScheduleType { get; set; }
        public DateTime? RequestedValidFrom { get; set; }
        public DateTime? RequestedValidUpto { get; set; }
        public DateTime? ValidFrom { get; set; }
        public DateTime? ValidUpto { get; set; }
        public string ApprovalStatus { get; set; }
        public string VisitStatus { get; set; }
        public DateTime? ApprovedOn { get; set; }
        public DateTime? ActualInTime { get; set; }
        public DateTime? ActualOutTime { get; set; }
        public string HostEmployeeCode { get; set; }
        public string HostName { get; set; }
        public string HostDepartment { get; set; }
        public int TargetBranchId { get; set; }
        public string BranchDescription { get; set; }
        public List<VisitDayLogInfo> Days { get; set; } = new List<VisitDayLogInfo>();
    }

    /// <summary>
    /// Email-safe (table layout, inline styles, HTML-encoded) visitor and gate-pass blocks shared by
    /// VMS notification emails. The visitor photo is referenced by absolute public URL because
    /// NotificationQueue carries only an HTML body (no attachments / CID images).
    /// </summary>
    public static class VmsVisitorEmailCard
    {
        // Must match the paths VMS_Registration.PersistSelfie writes; anything else is not linked.
        private static readonly Regex VisitorPhotoPathPattern = new Regex(
            @"^/Uploads/VisitorPhotos/[A-Za-z0-9_\-]+\.(png|jpe?g)\z",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private const string DateTimeFormat = "dd MMM yyyy, hh:mm tt";
        private const string HeaderStyle = "background:#2A3F54;color:#ffffff;padding:8px 12px;font-weight:bold;font-size:13px;";
        private const string LabelStyle = "padding:5px 8px;border-bottom:1px solid #f0f0f0;width:150px;color:#73879C;font-size:12px;vertical-align:top;";
        private const string ValueStyle = "padding:5px 8px;border-bottom:1px solid #f0f0f0;font-size:13px;color:#2A3F54;vertical-align:top;";

        public static VmsVisitorEmailCardData Load(SqlConnection con, int logId, SqlTransaction trans = null)
        {
            const string sql = @"
                SELECT TOP 1
                       v.LogID,
                       v.PassCategory,
                       v.VisitorName,
                       v.VisitorCompany,
                       v.VisitorDesignation,
                       v.VisitorMobile,
                       v.VisitorEmail,
                       v.PurposeOfVisit,
                       v.PhotoPath,
                       v.CreatedDate,
                       ISNULL(v.ScheduleType, 'SingleDay') AS ScheduleType,
                       v.RequestedValidFrom,
                       v.RequestedValidUpto,
                       v.ValidFrom,
                       v.ValidUpto,
                       v.ApprovalStatus,
                       v.VisitStatus,
                       v.ApprovedOn,
                       v.ActualInTime,
                       v.ActualOutTime,
                       v.HostEmployeeCode,
                       u.EmployeeName AS HostName,
                       dept.Department_Description AS HostDepartment,
                       ISNULL(v.TargetBranchID, 0) AS TargetBranchID,
                       b.Branch_Description
                FROM dbo.VMS_VisitLog v
                LEFT JOIN dbo.MST_UserMaster u ON v.HostEmployeeCode = u.EmployeeCode
                OUTER APPLY (
                    SELECT TOP 1 d.Department_Description
                    FROM dbo.MST_Department d
                    WHERE CAST(d.Department_ID AS VARCHAR(50)) = CAST(u.DepartmentId AS VARCHAR(50))
                ) dept
                LEFT JOIN dbo.MST_Branch b ON v.TargetBranchID = b.Branch_ID
                WHERE v.LogID = @LogID";

            VmsVisitorEmailCardData data = null;
            using (SqlCommand cmd = new SqlCommand(sql, con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        data = new VmsVisitorEmailCardData
                        {
                            LogId = Convert.ToInt32(r["LogID"]),
                            PassCategory = Str(r["PassCategory"]),
                            VisitorName = Str(r["VisitorName"]),
                            VisitorCompany = Str(r["VisitorCompany"]),
                            VisitorDesignation = Str(r["VisitorDesignation"]),
                            VisitorMobile = Str(r["VisitorMobile"]),
                            VisitorEmail = Str(r["VisitorEmail"]),
                            PurposeOfVisit = Str(r["PurposeOfVisit"]),
                            PhotoPath = Str(r["PhotoPath"]),
                            CreatedDate = Date(r["CreatedDate"]),
                            ScheduleType = Str(r["ScheduleType"]),
                            RequestedValidFrom = Date(r["RequestedValidFrom"]),
                            RequestedValidUpto = Date(r["RequestedValidUpto"]),
                            ValidFrom = Date(r["ValidFrom"]),
                            ValidUpto = Date(r["ValidUpto"]),
                            ApprovalStatus = Str(r["ApprovalStatus"]),
                            VisitStatus = Str(r["VisitStatus"]),
                            ApprovedOn = Date(r["ApprovedOn"]),
                            ActualInTime = Date(r["ActualInTime"]),
                            ActualOutTime = Date(r["ActualOutTime"]),
                            HostEmployeeCode = Str(r["HostEmployeeCode"]),
                            HostName = Str(r["HostName"]),
                            HostDepartment = Str(r["HostDepartment"]),
                            TargetBranchId = Convert.ToInt32(r["TargetBranchID"]),
                            BranchDescription = Str(r["Branch_Description"])
                        };
                    }
                }
            }

            if (data != null)
                data.Days = VmsVisitScheduleHelper.GetDayLogsForVisit(con, logId, trans);

            return data;
        }

        /// <summary>Load that never blocks queuing: returns null (callers fall back to the plain body) on any read failure.</summary>
        public static VmsVisitorEmailCardData TryLoad(SqlConnection con, int logId, SqlTransaction trans = null)
        {
            try
            {
                return Load(con, logId, trans);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("VmsVisitorEmailCard.Load failed for LogID " + logId + ": " + ex);
                return null;
            }
        }

        /// <summary>Absolute public URL for a stored PhotoPath, or null when the path is not a recognised visitor photo.</summary>
        public static string BuildPhotoUrl(string photoPath)
        {
            string path = (photoPath ?? string.Empty).Trim();
            return VisitorPhotoPathPattern.IsMatch(path) ? VmsHelper.BuildPublicUrl(path) : null;
        }

        public static string BuildPhotoThumbnailHtml(string photoPath, int widthPx)
        {
            string url = BuildPhotoUrl(photoPath);
            if (url == null)
                return "<span style='color:#999;font-size:11px;'>No photo</span>";

            string encUrl = HttpUtility.HtmlAttributeEncode(url);
            string width = widthPx.ToString(CultureInfo.InvariantCulture);
            return "<a href='" + encUrl + "'><img src='" + encUrl + "' width='" + width + "' alt='Visitor photo'"
                + " style='display:block;width:" + width + "px;max-width:" + width + "px;height:auto;border:1px solid #ccc;border-radius:3px;' /></a>";
        }

        public static string BuildVisitorSectionHtml(VmsVisitorEmailCardData visit)
        {
            var sb = new StringBuilder();
            sb.Append("<table cellpadding='0' cellspacing='0' border='0' style='width:100%;border-collapse:collapse;margin:12px 0;border:1px solid #e1e5ea;'>");
            sb.Append("<tr><td colspan='2' style='").Append(HeaderStyle).Append("'>Visitor Details</td></tr>");
            sb.Append("<tr>");

            sb.Append("<td style='width:136px;padding:12px;vertical-align:top;text-align:center;'>");
            string photoUrl = BuildPhotoUrl(visit.PhotoPath);
            if (photoUrl != null)
            {
                sb.Append(BuildPhotoThumbnailHtml(visit.PhotoPath, 120));
                sb.Append("<div style='font-size:11px;margin-top:6px;'><a href='")
                  .Append(HttpUtility.HtmlAttributeEncode(photoUrl))
                  .Append("' style='color:#1ABB9C;'>View full photo</a></div>");
            }
            else
            {
                sb.Append("<div style='width:120px;height:140px;line-height:140px;border:1px dashed #ccc;color:#999;font-size:11px;'>No photo on file</div>");
            }
            sb.Append("</td>");

            sb.Append("<td style='padding:8px 4px;vertical-align:top;'>");
            sb.Append("<table cellpadding='0' cellspacing='0' border='0' style='width:100%;border-collapse:collapse;'>");
            AppendRow(sb, "Name", "<b>" + Enc(visit.VisitorName) + "</b>");
            AppendRow(sb, "Company", Enc(OrNa(visit.VisitorCompany)));
            if (!string.IsNullOrWhiteSpace(visit.VisitorDesignation))
                AppendRow(sb, "Designation", Enc(visit.VisitorDesignation));
            AppendRow(sb, "Mobile", ContactLink("tel:", visit.VisitorMobile));
            AppendRow(sb, "Email", ContactLink("mailto:", visit.VisitorEmail));
            AppendRow(sb, "Purpose", Enc(OrNa(visit.PurposeOfVisit)));
            if (!string.IsNullOrWhiteSpace(visit.PassCategory))
                AppendRow(sb, "Pass Category", Enc(visit.PassCategory));
            AppendRow(sb, "Requested On", Enc(FormatDateTime(visit.CreatedDate)));
            sb.Append("</table>");
            sb.Append("</td>");

            sb.Append("</tr></table>");
            return sb.ToString();
        }

        public static string BuildGatePassSectionHtml(VmsVisitorEmailCardData visit, string branchDisplay)
        {
            bool isMultiDay = VmsVisitScheduleHelper.IsMultiDaySchedule(visit.ScheduleType, visit.Days);
            bool isApproved = string.Equals(visit.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase);

            DateTime? requestedFrom = visit.RequestedValidFrom ?? visit.ValidFrom;
            DateTime? requestedTo = visit.RequestedValidUpto ?? visit.ValidUpto;
            string requestedWindow = VmsVisitScheduleHelper.FormatVisitScheduleSummary(
                visit.ScheduleType, requestedFrom, requestedTo);

            string host = string.IsNullOrWhiteSpace(visit.HostName)
                ? OrNa(visit.HostEmployeeCode)
                : visit.HostName + " (" + visit.HostEmployeeCode + ")";
            if (!string.IsNullOrWhiteSpace(visit.HostDepartment))
                host += " - " + visit.HostDepartment;

            string branch = string.IsNullOrWhiteSpace(branchDisplay) ? visit.BranchDescription : branchDisplay;
            if (!string.IsNullOrWhiteSpace(visit.BranchDescription)
                && !string.Equals(branch, visit.BranchDescription, StringComparison.OrdinalIgnoreCase))
                branch += " (" + visit.BranchDescription + ")";

            var sb = new StringBuilder();
            sb.Append("<table cellpadding='0' cellspacing='0' border='0' style='width:100%;border-collapse:collapse;margin:12px 0;border:1px solid #e1e5ea;'>");
            sb.Append("<tr><td style='").Append(HeaderStyle).Append("'>Gate Pass Requested For</td></tr>");
            sb.Append("<tr><td style='padding:8px 4px;'>");
            sb.Append("<table cellpadding='0' cellspacing='0' border='0' style='width:100%;border-collapse:collapse;'>");
            AppendRow(sb, "Gate Pass / Visit #", "#" + visit.LogId.ToString(CultureInfo.InvariantCulture));
            AppendRow(sb, "Branch", Enc(OrNa(branch)));
            AppendRow(sb, "Host (To Meet)", Enc(host));
            AppendRow(sb, "Visit Type", isMultiDay ? "Multi-Day" : "Single Day");
            AppendRow(sb, "Requested Window", Enc(requestedWindow));
            if (isApproved && visit.ValidFrom.HasValue && visit.ValidUpto.HasValue)
            {
                AppendRow(sb, "Approved Window", Enc(VmsVisitScheduleHelper.FormatVisitScheduleSummary(
                    visit.ScheduleType, visit.ValidFrom, visit.ValidUpto, visit.ValidFrom, visit.ValidUpto, visit.ApprovalStatus)));
            }

            string approval = OrNa(visit.ApprovalStatus);
            if (isApproved && visit.ApprovedOn.HasValue)
                approval += " on " + FormatDateTime(visit.ApprovedOn);
            AppendRow(sb, "Approval Status", Enc(approval));
            AppendRow(sb, "Visit Status", Enc(OrNa(visit.VisitStatus)));

            if (!isMultiDay)
            {
                AppendRow(sb, "Actual Check-In", Enc(FormatDateTime(visit.ActualInTime, "Not checked in")));
                AppendRow(sb, "Actual Check-Out", Enc(FormatDateTime(visit.ActualOutTime, "Not checked out")));
            }
            sb.Append("</table>");

            if (isMultiDay && visit.Days != null && visit.Days.Count > 0)
                sb.Append(BuildDayTableHtml(visit.Days));

            sb.Append("</td></tr></table>");
            return sb.ToString();
        }

        private static string BuildDayTableHtml(IList<VisitDayLogInfo> days)
        {
            const string th = "border-bottom:1px solid #ddd;padding:5px 6px;text-align:left;font-size:12px;background:#f4f6f9;";
            const string td = "border-bottom:1px solid #eee;padding:5px 6px;font-size:12px;";
            DateTime today = DateTime.Now.Date;

            var sb = new StringBuilder();
            sb.Append("<div style='margin:10px 8px 4px;font-size:12px;color:#73879C;font-weight:bold;'>Day-wise Gate Pass</div>");
            sb.Append("<table cellpadding='0' cellspacing='0' border='0' style='width:100%;border-collapse:collapse;margin:0 0 6px;'>");
            sb.Append("<tr>");
            sb.Append("<th style='").Append(th).Append("'>Date</th>");
            sb.Append("<th style='").Append(th).Append("'>Window</th>");
            sb.Append("<th style='").Append(th).Append("'>Approved</th>");
            sb.Append("<th style='").Append(th).Append("'>Check-In</th>");
            sb.Append("<th style='").Append(th).Append("'>Check-Out</th>");
            sb.Append("<th style='").Append(th).Append("'>Status</th>");
            sb.Append("</tr>");

            foreach (VisitDayLogInfo day in days)
            {
                string flag = null;
                if (day.ActualInTime.HasValue && !day.ActualOutTime.HasValue && day.VisitDate.Date < today)
                    flag = "IN without OUT";
                else if (!day.ActualInTime.HasValue && day.ActualOutTime.HasValue)
                    flag = "OUT without IN";

                string status = string.IsNullOrWhiteSpace(day.VisitStatus) ? "Scheduled" : day.VisitStatus.Trim();
                string statusCell = flag == null
                    ? Enc(status)
                    : Enc(status) + " <b style='color:#d9534f;'>(" + Enc(flag) + ")</b>";

                sb.Append(flag == null ? "<tr>" : "<tr style='background:#fdf2f2;'>");
                sb.Append("<td style='").Append(td).Append("'>")
                  .Append(Enc(day.VisitDate.ToString("ddd dd MMM yyyy", CultureInfo.InvariantCulture))).Append("</td>");
                sb.Append("<td style='").Append(td).Append("'>")
                  .Append(Enc(VmsVisitScheduleHelper.FormatClockTime(day.DayValidFrom.TimeOfDay) + " - "
                      + VmsVisitScheduleHelper.FormatClockTime(day.DayValidUpto.TimeOfDay))).Append("</td>");
                sb.Append("<td style='").Append(td).Append("'>").Append(day.IsDayApproved ? "Yes" : "No").Append("</td>");
                sb.Append("<td style='").Append(td).Append("'>").Append(Enc(FormatTime(day.ActualInTime))).Append("</td>");
                sb.Append("<td style='").Append(td).Append("'>").Append(Enc(FormatTime(day.ActualOutTime))).Append("</td>");
                sb.Append("<td style='").Append(td).Append("'>").Append(statusCell).Append("</td>");
                sb.Append("</tr>");
            }

            sb.Append("</table>");
            return sb.ToString();
        }

        private static void AppendRow(StringBuilder sb, string label, string encodedHtmlValue)
        {
            sb.Append("<tr><td style='").Append(LabelStyle).Append("'>").Append(Enc(label)).Append("</td>");
            sb.Append("<td style='").Append(ValueStyle).Append("'>").Append(encodedHtmlValue).Append("</td></tr>");
        }

        private static string ContactLink(string scheme, string value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return "N/A";
            string trimmed = value.Trim();
            return "<a href='" + HttpUtility.HtmlAttributeEncode(scheme + trimmed) + "' style='color:#2A3F54;'>"
                + Enc(trimmed) + "</a>";
        }

        public static string FormatDateTime(DateTime? value, string fallback = "N/A")
        {
            return value.HasValue ? value.Value.ToString(DateTimeFormat, CultureInfo.InvariantCulture) : fallback;
        }

        private static string FormatTime(DateTime? value)
        {
            return value.HasValue ? value.Value.ToString("hh:mm tt", CultureInfo.InvariantCulture) : "-";
        }

        private static string OrNa(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "N/A" : value.Trim();
        }

        private static string Enc(string value)
        {
            return HttpUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string Str(object value)
        {
            return value == null || value == DBNull.Value ? string.Empty : value.ToString().Trim();
        }

        private static DateTime? Date(object value)
        {
            return value == null || value == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(value);
        }
    }
}
