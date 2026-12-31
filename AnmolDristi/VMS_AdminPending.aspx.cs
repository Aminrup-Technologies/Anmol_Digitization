using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Configuration;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;
using System.Drawing;
using System.Web.UI;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    public partial class VMS_AdminPending : System.Web.UI.Page
    {
        string connStr = ConfigurationManager.ConnectionStrings["DbConn"].ConnectionString;
        private readonly VmsVisitorManagementRepository _visitorManagementRepository =
            new VmsVisitorManagementRepository();
        private readonly VmsAdminNotificationRepository _adminNotificationRepository =
            new VmsAdminNotificationRepository();
        private Dictionary<int, List<VisitDayLogInfo>> _dayLogsByVisit;
        private Dictionary<int, VmsGateNotifyStatus> _gateNotifyStatuses;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (Session["WORKMAN"] == null)
                {
                    Response.Redirect("Login.aspx");
                    return;
                }

                LoadBranches();
                ApplyCombinedMailAvailability();
                ApplyScenarioRecipientDefaults(ddlNotifyScenario.SelectedValue);
                ApplyGateRecipientDefaults();
                BindAllGrids();
                SetActiveTabValue("tabPending");
                KeepTabActive("tabPending");
            }
        }

        private void KeepTabActive(string tabId)
        {
            string resolvedTab = NormalizeTabId(tabId);
            SetActiveTabValue(resolvedTab);
            ScriptManager.RegisterStartupScript(
                this,
                this.GetType(),
                "FocusTab",
                "if (typeof showAdminTab === 'function') { showAdminTab('" + resolvedTab + "'); } else { $('#adminTabs a[href=\"#" + resolvedTab + "\"]').tab('show'); }",
                true);
        }

        private void SetActiveTabValue(string tabId)
        {
            if (hfActiveTab != null)
                hfActiveTab.Value = NormalizeTabId(tabId);
        }

        private static string NormalizeTabId(string tabId)
        {
            if (string.Equals(tabId, "tabGateOverride", StringComparison.OrdinalIgnoreCase))
                return "tabGateOverride";
            if (string.Equals(tabId, "tabNotify", StringComparison.OrdinalIgnoreCase))
                return "tabNotify";
            return "tabPending";
        }

        private void LoadBranches()
        {
            using (SqlConnection con = new SqlConnection(connStr))
            {
                // RESTORED: Added back 'where VMS_Menu=1' from your original code
                string query = "SELECT Branch_ID, Branch_Description FROM MST_Branch WHERE VMS_Menu=1 ORDER BY Branch_Description";
                using (SqlDataAdapter sda = new SqlDataAdapter(query, con))
                {
                    DataTable dt = new DataTable();
                    sda.Fill(dt);
                    ddlBranchFilter.DataSource = dt;
                    ddlBranchFilter.DataTextField = "Branch_Description";
                    ddlBranchFilter.DataValueField = "Branch_ID";
                    ddlBranchFilter.DataBind();
                    ddlBranchFilter.Items.Insert(0, new ListItem("-- All Branches --", "0"));

                    ddlNotifyBranch.DataSource = dt;
                    ddlNotifyBranch.DataTextField = "Branch_Description";
                    ddlNotifyBranch.DataValueField = "Branch_ID";
                    ddlNotifyBranch.DataBind();
                    ddlNotifyBranch.Items.Insert(0, new ListItem("-- All Branches --", "0"));
                }
            }
        }

        protected void ddlBranchFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindAllGrids();
            KeepTabActive("tabGateOverride");
        }

        /// <summary>
        /// Nightly-style backflush: close expired open visits using ValidUpto / existing Out.
        /// </summary>
        protected void btnBackflushExpired_Click(object sender, EventArgs e)
        {
            try
            {
                ExpiredVisitBackflushResult result = _visitorManagementRepository.BackflushExpiredOpenVisits(
                    asOf: DateTime.Now,
                    actor: "NIGHTLY_BACKFLUSH",
                    triggeredBy: ResolveAdminDisplayName());

                if (result.ClosedCount > 0 || result.DaysMarkedNoShow > 0 || result.DaysForcedOut > 0)
                {
                    lblMessage.ForeColor = Color.Green;
                    lblMessage.Text =
                        $"<i class='fa fa-check-circle'></i> Nightly backflush: visits closed {result.ClosedCount} " +
                        $"({result.ClosedCount - result.ParentsMarkedNoShow} Checked-Out, {result.ParentsMarkedNoShow} NoShow); " +
                        $"days Out@23:59 {result.DaysForcedOut}; days NoShow {result.DaysMarkedNoShow}" +
                        (result.SkippedCount > 0 ? $" ({result.SkippedCount} skipped)." : ".");
                }
                else if (result.CandidateCount == 0)
                {
                    lblMessage.ForeColor = Color.DarkGoldenrod;
                    lblMessage.Text = "<i class='fa fa-info-circle'></i> No expired visits/days to backflush.";
                }
                else
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text =
                        $"<i class='fa fa-exclamation-triangle'></i> Backflush found {result.CandidateCount} candidate(s) but changed none.";
                }
            }
            catch (Exception ex)
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> Backflush failed: {ex.Message}";
            }

            BindAllGrids();
            KeepTabActive("tabGateOverride");
        }

        /// <summary>
        /// Soft-delete pending visit requests from previous dates that were not approved.
        /// Current-date and future requests are skipped. Rows stay in VMS_VisitLog as Deleted.
        /// </summary>
        protected void btnBackflushUnapproved_Click(object sender, EventArgs e)
        {
            try
            {
                UnapprovedVisitBackflushResult result =
                    _visitorManagementRepository.BackflushUnapprovedExpiredVisitRequests(
                        asOf: DateTime.Now,
                        triggeredBy: ResolveAdminDisplayName());

                if (result.SoftDeletedCount > 0)
                {
                    lblMessage.ForeColor = Color.Green;
                    lblMessage.Text =
                        $"<i class='fa fa-check-circle'></i> Unapproved backflush: {result.SoftDeletedCount} previous-date request(s) soft-deleted. Today and future requests were skipped" +
                        (result.SkippedCount > 0 ? $" ({result.SkippedCount} skipped)." : ".");
                }
                else if (result.CandidateCount == 0)
                {
                    lblMessage.ForeColor = Color.DarkGoldenrod;
                    lblMessage.Text = "<i class='fa fa-info-circle'></i> No previous-date unapproved visit requests to backflush. Today and future requests were left in place.";
                }
                else
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text =
                        $"<i class='fa fa-exclamation-triangle'></i> Backflush found {result.CandidateCount} unapproved request(s) but changed none.";
                }
            }
            catch (Exception ex)
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> Unapproved backflush failed: {ex.Message}";
            }

            BindAllGrids();
            KeepTabActive("tabPending");
        }

        private void BindAllGrids()
        {
            string branchFilter = ddlBranchFilter.SelectedValue;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                // --- TAB 1: PENDING ACTIONS (MERGED) ---
                string pendingQuery = @"
                SELECT 
                    v.LogID, v.VisitorName, v.VisitorEmail, v.VisitorCompany, v.PhotoPath,
                    v.PurposeOfVisit, v.CreatedDate, v.TargetBranchID,
                    ISNULL(v.ScheduleType, 'SingleDay') AS ScheduleType,
                    v.RequestedValidFrom, v.RequestedValidUpto, v.ValidFrom, v.ValidUpto,
                    v.ApprovalStatus,
                    u.EmployeeName AS HostName, u.EmployeeCode AS HostEmployeeCode,
                    u.Email AS HostEmail, ISNULL(b.Branch_Description, 'Unknown Location') AS Branch_Description
                FROM VMS_VisitLog v
                LEFT JOIN MST_UserMaster u ON v.HostEmployeeCode = u.EmployeeCode
                LEFT JOIN MST_Branch b ON v.TargetBranchID = b.Branch_ID
                WHERE v.ApprovalStatus = 'Pending'
                ORDER BY v.CreatedDate DESC";

                DataTable dtPending = new DataTable();
                using (SqlDataAdapter sda = new SqlDataAdapter(pendingQuery, con))
                {
                    sda.Fill(dtPending);
                }

                // --- TAB 2: GATE OVERRIDE ---
                string activeQuery = @"
                SELECT 
                    v.LogID, v.VisitorName, v.VisitorEmail, v.VisitStatus, v.PhotoPath,
                    v.ActualInTime, v.ActualOutTime, v.ValidFrom, v.ValidUpto,
                    ISNULL(v.ScheduleType, 'SingleDay') AS ScheduleType,
                    v.RequestedValidFrom, v.RequestedValidUpto, v.ApprovalStatus,
                    v.CreatedDate, v.ApprovedOn,
                    u.EmployeeName AS HostName, u.DepartmentId, 
                    u.EmployeeCode AS HostEmployeeCode, u.Email AS HostEmail
                FROM VMS_VisitLog v
                LEFT JOIN MST_UserMaster u ON v.HostEmployeeCode = u.EmployeeCode
                WHERE v.ApprovalStatus = 'Approved' 
                  AND v.VisitStatus IN ('Scheduled', 'Checked-In') " +
                          (branchFilter != "0" ? " AND v.TargetBranchID = @BranchID " : "") +
                        " ORDER BY v.ApprovedOn DESC";

                DataTable dtActive = new DataTable();
                using (SqlCommand cmd = new SqlCommand(activeQuery, con))
                {
                    if (branchFilter != "0") cmd.Parameters.AddWithValue("@BranchID", branchFilter);
                    using (SqlDataAdapter sdaActive = new SqlDataAdapter(cmd))
                    {
                        sdaActive.Fill(dtActive);
                    }
                }

                LoadDayLogs(dtPending, dtActive);
                LoadGateNotifyStatuses(branchFilter);
                gvAdminPending.DataSource = dtPending;
                gvAdminPending.DataBind();
                gvAdminGateOverride.DataSource = dtActive;
                gvAdminGateOverride.DataBind();
            }

            BindNotifyGrid();
        }

        private void LoadDayLogs(DataTable pending, DataTable active)
        {
            var logIds = new List<int>();
            CollectLogIds(pending, logIds);
            CollectLogIds(active, logIds);
            _dayLogsByVisit = logIds.Count == 0
                ? new Dictionary<int, List<VisitDayLogInfo>>()
                : _visitorManagementRepository.GetDayLogsForVisits(logIds);
        }

        private void LoadGateNotifyStatuses(string branchFilter)
        {
            int branchId;
            if (!int.TryParse(branchFilter, out branchId))
                branchId = 0;

            try
            {
                _gateNotifyStatuses = _adminNotificationRepository.GetGateNotifyStatuses(branchId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Gate notify status detection failed: " + ex);
                _gateNotifyStatuses = new Dictionary<int, VmsGateNotifyStatus>();
            }
        }

        private static void CollectLogIds(DataTable dt, List<int> logIds)
        {
            if (dt == null || !dt.Columns.Contains("LogID"))
                return;

            foreach (DataRow row in dt.Rows)
            {
                if (row["LogID"] == DBNull.Value)
                    continue;
                int logId = Convert.ToInt32(row["LogID"]);
                if (logId > 0 && !logIds.Contains(logId))
                    logIds.Add(logId);
            }
        }

        private void BindScheduleCell(GridViewRow row, string approvalStatus)
        {
            Literal litDayWindow = row.FindControl("litDayWindow") as Literal;
            if (litDayWindow == null)
                return;

            object logIdObj = DataBinder.Eval(row.DataItem, "LogID");
            if (logIdObj == null || logIdObj == DBNull.Value)
                return;

            int logId = Convert.ToInt32(logIdObj);
            List<VisitDayLogInfo> days = null;
            if (_dayLogsByVisit != null)
                _dayLogsByVisit.TryGetValue(logId, out days);

            litDayWindow.Text = VmsVisitScheduleHelper.BuildHostScheduleDisplayHtml(
                Convert.ToString(DataBinder.Eval(row.DataItem, "ScheduleType")),
                approvalStatus,
                ReadDate(DataBinder.Eval(row.DataItem, "RequestedValidFrom")),
                ReadDate(DataBinder.Eval(row.DataItem, "RequestedValidUpto")),
                ReadDate(DataBinder.Eval(row.DataItem, "ValidFrom")),
                ReadDate(DataBinder.Eval(row.DataItem, "ValidUpto")),
                days);
        }

        private static DateTime? ReadDate(object value)
        {
            if (value == null || value == DBNull.Value)
                return null;
            return Convert.ToDateTime(value);
        }

        // ==========================================
        // TAB 1: UNIFIED ACTIONS (Remind, Sync, Approve, Delete, Logs)
        // ==========================================
        protected void gvAdminPending_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            BindScheduleCell(e.Row, "Pending");

            LinkButton btnForceApprove = e.Row.FindControl("btnForceApprove") as LinkButton;
            if (btnForceApprove == null)
                return;

            object logIdObj = DataBinder.Eval(e.Row.DataItem, "LogID");
            if (logIdObj == null || logIdObj == DBNull.Value)
                return;

            int logId = Convert.ToInt32(logIdObj);
            VisitHoursEvaluation evaluation;
            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();
                evaluation = VmsVisitScheduleHelper.EvaluateVisitHoursForLog(con, logId);
            }

            List<VisitDayLogInfo> days = null;
            if (_dayLogsByVisit != null)
                _dayLogsByVisit.TryGetValue(logId, out days);

            btnForceApprove.OnClientClick = VmsVisitScheduleHelper.ToJsConfirm(
                VmsVisitScheduleHelper.BuildOverrideApprovalConfirm(
                    VmsVisitScheduleHelper.HoursWarningText(evaluation),
                    VmsVisitScheduleHelper.IsMultiDaySchedule(
                        Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ScheduleType")),
                        days),
                    onBehalf: true));
        }

        protected void txtHostCode_TextChanged(object sender, EventArgs e)
        {
            TextBox txtCode = (TextBox)sender;
            GridViewRow row = (GridViewRow)txtCode.NamingContainer;

            Label lblDetails = (Label)row.FindControl("lblHostDetails");
            HiddenField hfBranch = (HiddenField)row.FindControl("hfTargetBranchID");

            string empCode = txtCode.Text.Trim();
            string branchId = hfBranch.Value;

            if (string.IsNullOrEmpty(empCode))
            {
                lblDetails.Text = "<span class='text-danger'><i class='fa fa-times-circle'></i> Code required</span>";
                return;
            }

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = "SELECT EmployeeName, Email FROM MST_UserMaster WHERE EmployeeCode = @Code AND BranchId = @BranchId AND EmployeeStatus = 'Active'";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@Code", empCode);
                    cmd.Parameters.AddWithValue("@BranchId", branchId);
                    con.Open();

                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        if (sdr.Read())
                        {
                            lblDetails.Text = $"<strong style='color:#1ABB9C;'><i class='fa fa-check-circle'></i> {sdr["EmployeeName"]}</strong><br/><small class='text-muted'><i class='fa fa-envelope'></i> {sdr["Email"]}</small>";
                        }
                        else
                        {
                            lblDetails.Text = "<span class='text-danger'><i class='fa fa-exclamation-triangle'></i> Invalid or Wrong Branch</span>";
                        }
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, this.GetType(), "FocusTab", "$('#adminTabs a[href=\"#tabPending\"]').tab('show');", true);
        }

        protected void gvAdminPending_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            GridViewRow row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
            int logId = Convert.ToInt32(gvAdminPending.DataKeys[row.RowIndex].Values["LogID"]);

            if (e.CommandName == "Retrigger")
            {
                try
                {
                    SendReminderToHost(logId);
                    lblMessage.ForeColor = Color.Green;
                    lblMessage.Text = $"<i class='fa fa-check-circle'></i> Reminder successfully queued for Log ID: {logId}.";
                }
                catch (Exception ex)
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> Error: {ex.Message}";
                }
            }
            else if (e.CommandName == "SoftDelete")
            {
                SoftDeleteDuplicate(logId);
            }
            else if (e.CommandName == "ViewEmails")
            {
                ViewEmailLogs(logId);
            }
            else if (e.CommandName == "SyncHost")
            {
                // AR-VMS-11: Pending-only host reassignment.
                // TargetBranchID and Pending status come from VMS_VisitLog (not hfTargetBranchID).
                TextBox txtCode = (TextBox)row.FindControl("txtHostCode");
                string newHostCode = txtCode != null ? txtCode.Text.Trim() : string.Empty;

                if (string.IsNullOrEmpty(newHostCode))
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Save failed. Host employee code is required.";
                }
                else
                {
                    using (SqlConnection con = new SqlConnection(connStr))
                    {
                        con.Open();

                        object branchObj;
                        using (SqlCommand branchCmd = new SqlCommand(@"
                            SELECT TargetBranchID
                            FROM VMS_VisitLog
                            WHERE LogID = @LogID
                              AND ApprovalStatus = 'Pending'", con))
                        {
                            branchCmd.Parameters.AddWithValue("@LogID", logId);
                            branchObj = branchCmd.ExecuteScalar();
                        }

                        if (branchObj == null || branchObj == DBNull.Value)
                        {
                            lblMessage.ForeColor = Color.Red;
                            lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Save failed. Visit is not Pending or was not found.";
                        }
                        else
                        {
                            int targetBranchId = Convert.ToInt32(branchObj);

                            int activeHostCount;
                            using (SqlCommand checkCmd = new SqlCommand(@"
                                SELECT COUNT(1)
                                FROM MST_UserMaster
                                WHERE EmployeeCode = @Code
                                  AND BranchId = @BranchId
                                  AND EmployeeStatus = 'Active'", con))
                            {
                                checkCmd.Parameters.AddWithValue("@Code", newHostCode);
                                checkCmd.Parameters.AddWithValue("@BranchId", targetBranchId);
                                activeHostCount = Convert.ToInt32(checkCmd.ExecuteScalar());
                            }

                            if (activeHostCount <= 0)
                            {
                                lblMessage.ForeColor = Color.Red;
                                lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Save failed. Invalid or wrong branch.";
                            }
                            else
                            {
                                int rowsAffected;
                                using (SqlCommand updateCmd = new SqlCommand(@"
                                    UPDATE VMS_VisitLog
                                    SET HostEmployeeCode = @Code
                                    WHERE LogID = @LogID
                                      AND ApprovalStatus = 'Pending'
                                      AND TargetBranchID = @BranchId", con))
                                {
                                    updateCmd.Parameters.AddWithValue("@Code", newHostCode);
                                    updateCmd.Parameters.AddWithValue("@LogID", logId);
                                    updateCmd.Parameters.AddWithValue("@BranchId", targetBranchId);
                                    rowsAffected = updateCmd.ExecuteNonQuery();
                                }

                                if (rowsAffected == 1)
                                {
                                    lblMessage.ForeColor = Color.Green;
                                    lblMessage.Text = $"<i class='fa fa-check-circle'></i> Host successfully reassigned to Code: {newHostCode}.";
                                }
                                else
                                {
                                    lblMessage.ForeColor = Color.Red;
                                    lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Save failed. Visit status changed. Please refresh and try again.";
                                }
                            }
                        }
                    }
                }
            }
            else if (e.CommandName == "ForceApprove")
            {
                string visEmail = gvAdminPending.DataKeys[row.RowIndex].Values["VisitorEmail"].ToString();
                string visName = gvAdminPending.DataKeys[row.RowIndex].Values["VisitorName"].ToString();
                string hostEmail = gvAdminPending.DataKeys[row.RowIndex].Values["HostEmail"].ToString();
                string hostName = gvAdminPending.DataKeys[row.RowIndex].Values["HostName"].ToString();

                TextBox txtRemarks = (TextBox)row.FindControl("txtRemarks");
                string adminRemarks = txtRemarks.Text.Trim();

                TextBox txtDate = (TextBox)row.FindControl("txtScheduleDate");
                DateTime schedDate = string.IsNullOrEmpty(txtDate.Text) ? DateTime.Now : Convert.ToDateTime(txtDate.Text);

                if (string.IsNullOrEmpty(adminRemarks))
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> You must enter an Admin Remark to approve on-behalf.";
                    KeepTabActive("tabPending"); return;
                }

                string adminName = Session["UserName"] != null ? Session["UserName"].ToString() : "Admin";
                ApproveOnBehalf(logId, visEmail, visName, hostEmail, hostName, $"[On-Behalf by {adminName}] - {adminRemarks}", schedDate);
            }

            BindAllGrids();
            KeepTabActive("tabPending");
        }


        // ==========================================
        // TAB 2: GATE OVERRIDE (AUTO-SAVE & AUDIT FIX)
        // ==========================================
        protected void gvAdminGateOverride_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                BindScheduleCell(e.Row, "Approved");
                BindMultiDayAttendanceCells(e.Row);

                int currentRowLogId = Convert.ToInt32(gvAdminGateOverride.DataKeys[e.Row.RowIndex].Values["LogID"]);
                BindGateNotifyCell(e.Row, currentRowLogId);

                // Preserve the typed audit reason during postbacks
                if (ViewState["LastOverrideLogID"] != null && ViewState["LastOverrideReason"] != null)
                {
                    if (currentRowLogId == Convert.ToInt32(ViewState["LastOverrideLogID"]))
                    {
                        TextBox txtReason = (TextBox)e.Row.FindControl("txtOverrideReason");
                        if (txtReason != null) txtReason.Text = ViewState["LastOverrideReason"].ToString();
                    }
                }
            }
        }

        /// <summary>
        /// Multi-day In/Out are bound per VisitDayLog: show recorded times when present;
        /// otherwise blank with tentative suggestions. Single-day keeps parent textboxes.
        /// </summary>
        private void BindMultiDayAttendanceCells(GridViewRow row)
        {
            TextBox txtInTime = row.FindControl("txtInTime") as TextBox;
            TextBox txtOutTime = row.FindControl("txtOutTime") as TextBox;
            Repeater rptInDays = row.FindControl("rptInDays") as Repeater;
            Repeater rptOutDays = row.FindControl("rptOutDays") as Repeater;
            if (txtInTime == null || txtOutTime == null || rptInDays == null || rptOutDays == null)
                return;

            object logIdObj = DataBinder.Eval(row.DataItem, "LogID");
            object scheduleType = DataBinder.Eval(row.DataItem, "ScheduleType");
            if (!IsMultiDayGateRow(logIdObj, scheduleType))
            {
                rptInDays.Visible = false;
                rptOutDays.Visible = false;
                return;
            }

            int logId = Convert.ToInt32(logIdObj);
            List<VisitDayLogInfo> days = null;
            if (_dayLogsByVisit != null)
                _dayLogsByVisit.TryGetValue(logId, out days);

            txtInTime.Visible = false;
            txtInTime.Enabled = false;
            txtInTime.Text = string.Empty;
            txtOutTime.Visible = false;
            txtOutTime.Enabled = false;
            txtOutTime.Text = string.Empty;

            if (days == null || days.Count == 0)
            {
                rptInDays.Visible = false;
                rptOutDays.Visible = false;
                return;
            }

            rptInDays.Visible = true;
            rptInDays.DataSource = days;
            rptInDays.DataBind();
            rptOutDays.Visible = true;
            rptOutDays.DataSource = days;
            rptOutDays.DataBind();
        }

        protected void rptInDays_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            VisitDayLogInfo day = e.Item.DataItem as VisitDayLogInfo;
            Label lblInDay = e.Item.FindControl("lblInDay") as Label;
            HiddenField hfVisitDate = e.Item.FindControl("hfVisitDate") as HiddenField;
            TextBox txtDayInTime = e.Item.FindControl("txtDayInTime") as TextBox;
            Literal litInSuggest = e.Item.FindControl("litInSuggest") as Literal;
            if (day == null || lblInDay == null || hfVisitDate == null || txtDayInTime == null)
                return;

            GridViewRow row = FindGridRow(e.Item);
            int logId = 0;
            if (row != null && row.DataItem != null)
                logId = Convert.ToInt32(DataBinder.Eval(row.DataItem, "LogID"));

            string status = FormatDayAttendanceStatus(day);
            lblInDay.Text = day.VisitDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + " · " + status;
            hfVisitDate.Value = day.VisitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            bool hasIn = day.ActualInTime.HasValue;
            bool editable = IsDayInTimeEditable(day, logId);
            txtDayInTime.Enabled = editable;
            txtDayInTime.Text = hasIn
                ? FormatDateTimeLocalValue(day.ActualInTime.Value)
                : string.Empty;
            txtDayInTime.ToolTip = hasIn
                ? (editable ? "In-Time for this visit day" : "Recorded In-Time for this visit day")
                : (editable
                    ? "Set In-Time for this visit day"
                    : "In-Time is available only for approved Scheduled days");

            string dayToken = hfVisitDate.Value;
            txtDayInTime.Attributes["min"] = dayToken + "T00:00";
            txtDayInTime.Attributes["max"] = dayToken + "T23:59";

            if (litInSuggest != null)
            {
                litInSuggest.Text = !hasIn && ShouldSuggestDayTimes(day)
                    ? RenderDayTimeSuggestionHtml("IN", SuggestDayInTime(day))
                    : string.Empty;
            }
        }

        protected void rptOutDays_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            VisitDayLogInfo day = e.Item.DataItem as VisitDayLogInfo;
            Label lblOutDay = e.Item.FindControl("lblOutDay") as Label;
            HiddenField hfVisitDate = e.Item.FindControl("hfVisitDate") as HiddenField;
            TextBox txtDayOutTime = e.Item.FindControl("txtDayOutTime") as TextBox;
            Literal litOutSuggest = e.Item.FindControl("litOutSuggest") as Literal;
            if (day == null || lblOutDay == null || hfVisitDate == null || txtDayOutTime == null)
                return;

            GridViewRow row = FindGridRow(e.Item);
            int logId = 0;
            if (row != null && row.DataItem != null)
                logId = Convert.ToInt32(DataBinder.Eval(row.DataItem, "LogID"));

            string status = FormatDayAttendanceStatus(day);
            lblOutDay.Text = day.VisitDate.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) + " · " + status;
            hfVisitDate.Value = day.VisitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            bool hasOut = day.ActualOutTime.HasValue;
            bool eligible = IsDayOutTimeEditable(day, logId);
            txtDayOutTime.Enabled = eligible;
            txtDayOutTime.Text = hasOut
                ? FormatDateTimeLocalValue(day.ActualOutTime.Value)
                : string.Empty;
            txtDayOutTime.ToolTip = hasOut
                ? (eligible ? "Out-Time for this visit day" : "Recorded Out-Time for this visit day")
                : (eligible
                    ? "Out-Time for this visit day"
                    : "Out-Time correction is available only when this day is approved and Checked-In");

            string dayToken = hfVisitDate.Value;
            txtDayOutTime.Attributes["min"] = dayToken + "T00:00";
            txtDayOutTime.Attributes["max"] = dayToken + "T23:59";

            if (litOutSuggest != null)
            {
                // Out chips only when In exists (or Out is editable) so applySmartTime can write the field.
                litOutSuggest.Text = !hasOut && ShouldSuggestDayTimes(day) && (day.ActualInTime.HasValue || eligible)
                    ? RenderDayTimeSuggestionHtml("OUT", SuggestDayOutTime(day))
                    : string.Empty;
            }
        }

        private static string FormatDayAttendanceStatus(VisitDayLogInfo day)
        {
            if (day == null || !day.IsDayApproved)
                return "Not approved";
            return string.IsNullOrWhiteSpace(day.VisitStatus) ? "Scheduled" : day.VisitStatus.Trim();
        }

        private static bool ShouldSuggestDayTimes(VisitDayLogInfo day)
        {
            // Tentative chips for any approved day that still has a blank In/Out field.
            return day != null && day.IsDayApproved;
        }

        private static DateTime SuggestDayInTime(VisitDayLogInfo day)
        {
            DateTime suggested = day.DayValidFrom;
            if (suggested.Date != day.VisitDate.Date)
                suggested = day.VisitDate.Date.Add(day.DayValidFrom.TimeOfDay);
            if (suggested > DateTime.Now)
                suggested = DateTime.Now;
            if (suggested.Date != day.VisitDate.Date)
                suggested = day.VisitDate.Date.AddHours(9);
            return suggested;
        }

        private static DateTime SuggestDayOutTime(VisitDayLogInfo day)
        {
            DateTime suggested;
            if (day.ActualInTime.HasValue)
                suggested = day.ActualInTime.Value.AddHours(1);
            else
            {
                suggested = day.DayValidUpto;
                if (suggested.Date != day.VisitDate.Date)
                    suggested = day.VisitDate.Date.Add(day.DayValidUpto.TimeOfDay);
            }

            if (suggested > DateTime.Now)
                suggested = DateTime.Now;
            if (day.ActualInTime.HasValue && suggested < day.ActualInTime.Value)
                suggested = day.ActualInTime.Value;
            if (suggested.Date != day.VisitDate.Date)
                suggested = day.VisitDate.Date.AddHours(18);
            return suggested;
        }

        private static string FormatDateTimeLocalValue(DateTime value)
        {
            return value.ToString("yyyy-MM-dd'T'HH':'mm", CultureInfo.InvariantCulture);
        }

        private static string RenderDayTimeSuggestionHtml(string fieldType, DateTime suggestedTime)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "<div class='day-time-suggest'><span class='label label-info' style='cursor:pointer; display:inline-block; padding:5px 8px;' onclick=\"applySmartTime(this, '{0}')\" title='Tentative {1}'><i class='fa fa-magic'></i> {2}</span></div>",
                FormatDateTimeLocalValue(suggestedTime),
                fieldType,
                suggestedTime.ToString("dd MMM, HH:mm", CultureInfo.InvariantCulture));
        }

        private static bool IsDayInTimeEditable(VisitDayLogInfo day, int logId)
        {
            if (day == null
                || logId <= 0
                || day.DayLogId <= 0
                || day.LogId != logId
                || day.VisitDate.Date == DateTime.MinValue.Date
                || !day.IsDayApproved
                || day.ActualInTime.HasValue)
            {
                return false;
            }

            string status = string.IsNullOrWhiteSpace(day.VisitStatus) ? "Scheduled" : day.VisitStatus.Trim();
            return string.Equals(status, "Scheduled", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "NoShow", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsDayOutTimeEditable(VisitDayLogInfo day, int logId)
        {
            return day != null
                && logId > 0
                && day.DayLogId > 0
                && day.LogId == logId
                && day.VisitDate.Date != DateTime.MinValue.Date
                && day.IsDayApproved
                && string.Equals(day.VisitStatus, "Checked-In", StringComparison.OrdinalIgnoreCase)
                && day.ActualInTime.HasValue;
        }

        private static bool PostedInTimeMatchesVisitDay(TextBox txtDayInTime, DateTime newTime)
        {
            HiddenField hfVisitDate = txtDayInTime.NamingContainer.FindControl("hfVisitDate") as HiddenField;
            DateTime visitDate;
            return hfVisitDate != null
                && DateTime.TryParseExact(
                    hfVisitDate.Value,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out visitDate)
                && newTime.Date == visitDate.Date;
        }

        private static bool PostedOutTimeMatchesVisitDay(TextBox txtDayOutTime, DateTime newTime)
        {
            HiddenField hfVisitDate = txtDayOutTime.NamingContainer.FindControl("hfVisitDate") as HiddenField;
            DateTime visitDate;
            return hfVisitDate != null
                && DateTime.TryParseExact(
                    hfVisitDate.Value,
                    "yyyy-MM-dd",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out visitDate)
                && newTime.Date == visitDate.Date;
        }

        private static GridViewRow FindGridRow(Control control)
        {
            for (Control node = control; node != null; node = node.NamingContainer)
            {
                GridViewRow row = node as GridViewRow;
                if (row != null)
                    return row;
            }
            return null;
        }

        private bool IsMultiDayGateRow(object logIdObj, object scheduleType)
        {
            int logId;
            if (logIdObj == null || logIdObj == DBNull.Value || !int.TryParse(Convert.ToString(logIdObj), out logId) || logId <= 0)
                return false;

            List<VisitDayLogInfo> days = null;
            if (_dayLogsByVisit != null)
                _dayLogsByVisit.TryGetValue(logId, out days);
            return days != null
                && days.Count > 0
                && VmsVisitScheduleHelper.IsMultiDaySchedule(Convert.ToString(scheduleType), days);
        }

        protected void InlineEdit_TextChanged(object sender, EventArgs e)
        {
            TextBox txtChanged = (TextBox)sender;
            GridViewRow row = FindGridRow(txtChanged);
            if (row == null)
            {
                ShowValidationError("The override could not identify the visit row. No change was saved.");
                return;
            }

            int logId = Convert.ToInt32(gvAdminGateOverride.DataKeys[row.RowIndex].Values["LogID"]);
            string visName = gvAdminGateOverride.DataKeys[row.RowIndex].Values["VisitorName"].ToString();

            TextBox txtReason = (TextBox)row.FindControl("txtOverrideReason");
            string reason = txtReason.Text.Trim();

            if (string.IsNullOrEmpty(reason))
            {
                ShowValidationError("You must type an Audit Reason BEFORE changing the date/time.");
                return;
            }

            ViewState["LastOverrideLogID"] = logId;
            ViewState["LastOverrideReason"] = reason;

            DateTime newTime;
            if (!DateTime.TryParse(txtChanged.Text, out newTime))
            {
                ShowValidationError("Invalid time format selected.");
                return;
            }

            DateTime? createdDate = null;
            DateTime? approvedOn = null;
            DateTime? currentInTime = null;
            DateTime? currentOutTime = null;
            DateTime? currentValidUpto = null;

            using (SqlConnection con = new SqlConnection(connStr))
            {
                string checkQuery = "SELECT CreatedDate, ApprovedOn, ActualInTime, ActualOutTime, ValidUpto FROM VMS_VisitLog WHERE LogID = @LogID";
                using (SqlCommand cmd = new SqlCommand(checkQuery, con))
                {
                    cmd.Parameters.AddWithValue("@LogID", logId);
                    con.Open();
                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        if (sdr.Read())
                        {
                            if (sdr["CreatedDate"] != DBNull.Value) createdDate = Convert.ToDateTime(sdr["CreatedDate"]);
                            if (sdr["ApprovedOn"] != DBNull.Value) approvedOn = Convert.ToDateTime(sdr["ApprovedOn"]);
                            if (sdr["ActualInTime"] != DBNull.Value) currentInTime = Convert.ToDateTime(sdr["ActualInTime"]);
                            if (sdr["ActualOutTime"] != DBNull.Value) currentOutTime = Convert.ToDateTime(sdr["ActualOutTime"]);
                            if (sdr["ValidUpto"] != DBNull.Value) currentValidUpto = Convert.ToDateTime(sdr["ValidUpto"]);
                        }
                    }
                }
            }

            string adminName = Session["UserName"] != null ? Session["UserName"].ToString() : "Admin";

            // AR-VMS-04: In/Out corrections go through repository (timestamp-aware DayLog sync).
            if (txtChanged.ID == "txtInTime" || txtChanged.ID == "txtDayInTime")
            {
                if (txtChanged.ID == "txtInTime")
                {
                    Repeater rptInDays = row.FindControl("rptInDays") as Repeater;
                    if (rptInDays != null && rptInDays.Visible)
                    {
                        ShowValidationError("In-Time for a multi-day visit is set on the visit day. No change was saved.");
                        return;
                    }
                }
                else if (!PostedInTimeMatchesVisitDay(txtChanged, newTime))
                {
                    ShowValidationError("Check-In time must stay on this visit day. No change was saved.");
                    return;
                }

                if (approvedOn.HasValue && newTime < approvedOn.Value) { ShowValidationError($"Check-In ({newTime:HH:mm}) cannot be BEFORE Approval."); return; }
                if (newTime > DateTime.Now) { ShowValidationError("Check-In cannot be set in the future."); return; }
                if (currentOutTime.HasValue && newTime > currentOutTime.Value) { ShowValidationError("Check-In cannot be AFTER Check-Out."); return; }
                if (currentValidUpto.HasValue && newTime > currentValidUpto.Value) { ShowValidationError("Check-In cannot be AFTER Pass Expiry."); return; }

                AdminCorrectionResult result = _visitorManagementRepository.AdminCorrectInTime(
                    logId, newTime, reason, adminName);
                HandleAdminCorrectionResult(result, "Check-In Time", visName);
                return;
            }

            if (txtChanged.ID == "txtOutTime" || txtChanged.ID == "txtDayOutTime")
            {
                if (txtChanged.ID == "txtOutTime")
                {
                    Repeater rptOutDays = row.FindControl("rptOutDays") as Repeater;
                    if (rptOutDays != null && rptOutDays.Visible)
                    {
                        ShowValidationError("Out-Time for a multi-day visit is corrected on the visit day. No change was saved.");
                        return;
                    }
                }
                else if (!PostedOutTimeMatchesVisitDay(txtChanged, newTime))
                {
                    ShowValidationError("Check-Out time must stay on this visit day. No change was saved.");
                    return;
                }

                bool hasTargetDay;
                DateTime? targetDayInTime;
                if (!TryReadTargetDayCheckIn(logId, newTime.Date, out hasTargetDay, out targetDayInTime))
                {
                    ShowValidationError("Check-Out time could not be validated for the selected date.");
                    return;
                }

                if (hasTargetDay)
                {
                    if (!targetDayInTime.HasValue) { ShowValidationError("Cannot set Check-Out. Visitor has no Check-In time yet."); return; }
                    if (newTime < targetDayInTime.Value) { ShowValidationError("Check-Out cannot be BEFORE Check-In."); return; }
                }
                else
                {
                    if (!currentInTime.HasValue) { ShowValidationError("Cannot set Check-Out. Visitor has no Check-In time yet."); return; }
                    if (newTime < currentInTime.Value) { ShowValidationError("Check-Out cannot be BEFORE Check-In."); return; }
                }

                if (newTime > DateTime.Now) { ShowValidationError("Check-Out cannot be set in the future."); return; }
                if (currentValidUpto.HasValue && newTime > currentValidUpto.Value) { ShowValidationError("Check-Out cannot be AFTER Pass Expiry."); return; }

                AdminCorrectionResult result;
                try
                {
                    result = _visitorManagementRepository.AdminCorrectOutTime(
                        logId, newTime, reason, adminName);
                }
                catch
                {
                    ShowValidationError("Out-Time correction could not be completed. No change was saved.");
                    return;
                }

                HandleAdminCorrectionResult(result, "Check-Out Time", visName);
                return;
            }

            if (txtChanged.ID != "txtValidUpto")
            {
                ShowValidationError("Unrecognized override field.");
                return;
            }

            // ValidUpto path — AR-GS-11C unchanged (not part of AR-VMS-04 In/Out correction).
            if (currentOutTime.HasValue && newTime < currentOutTime.Value) { ShowValidationError("Pass Expiry cannot be set BEFORE Check-Out."); return; }
            else if (currentInTime.HasValue && newTime < currentInTime.Value) { ShowValidationError("Pass Expiry cannot be set BEFORE Check-In."); return; }
            else if (approvedOn.HasValue && newTime < approvedOn.Value) { ShowValidationError("Pass Expiry cannot be set BEFORE Approval."); return; }

            string friendlyName = "Pass Validity";
            string oldTimeRecord = currentValidUpto.HasValue
                ? currentValidUpto.Value.ToString("dd-MMM HH:mm")
                : "Empty";
            string auditTrail = $" | [{friendlyName}: {oldTimeRecord}->{newTime:dd-MMM HH:mm} by {adminName}] Rsn: {reason}";

            using (SqlConnection con = new SqlConnection(connStr))
            {
                con.Open();

                // AR-GS-11C: SingleDay ValidUpto edits must sync the corresponding DayLog atomically.
                using (SqlTransaction trans = con.BeginTransaction())
                {
                    try
                    {
                        VmsVisitorManagementRepository.LockVisitDayRange(con, trans, logId);
                        if (!VmsVisitorManagementRepository.LockVisitParent(con, trans, logId))
                        {
                            try { trans.Rollback(); } catch { }
                            ShowValidationError(
                                "Cannot update Pass Validity. Visit is no longer Approved and Scheduled/Checked-In. Please refresh.");
                            return;
                        }

                        string scheduleType = "SingleDay";
                        using (SqlCommand scheduleCmd = new SqlCommand(
                            "SELECT ISNULL(ScheduleType, 'SingleDay') AS ScheduleType FROM VMS_VisitLog WHERE LogID = @LogID",
                            con,
                            trans))
                        {
                            scheduleCmd.Parameters.AddWithValue("@LogID", logId);
                            object scheduleResult = scheduleCmd.ExecuteScalar();
                            if (scheduleResult != null && scheduleResult != DBNull.Value)
                                scheduleType = scheduleResult.ToString();
                        }

                        if (!string.Equals(scheduleType, "SingleDay", StringComparison.OrdinalIgnoreCase))
                        {
                            string conflictMessage = FindMultiDayValidUptoConflict(con, trans, logId, newTime);
                            if (conflictMessage != null)
                            {
                                try { trans.Rollback(); } catch { }
                                ShowValidationError(conflictMessage);
                                return;
                            }
                        }

                        // AR-VMS-12: Parent ValidUpto mutation is authoritative — reassert lifecycle
                        // state in SQL. UI/grid filtering alone is not authorization.
                        string updateQuery = @"
                            UPDATE VMS_VisitLog 
                            SET ValidUpto = @NewTime, 
                                ApprovalRemarks = LEFT(ISNULL(ApprovalRemarks, '') + @AuditTrail, 250) 
                            WHERE LogID = @LogID
                              AND ApprovalStatus = 'Approved'
                              AND VisitStatus IN ('Scheduled', 'Checked-In')";

                        int parentRowsAffected;
                        using (SqlCommand cmd = new SqlCommand(updateQuery, con, trans))
                        {
                            cmd.Parameters.AddWithValue("@NewTime", newTime);
                            cmd.Parameters.AddWithValue("@AuditTrail", auditTrail);
                            cmd.Parameters.AddWithValue("@LogID", logId);
                            parentRowsAffected = cmd.ExecuteNonQuery();
                        }

                        if (parentRowsAffected != 1)
                        {
                            try { trans.Rollback(); } catch { }
                            ShowValidationError(
                                "Cannot update Pass Validity. Visit is no longer Approved and Scheduled/Checked-In. Please refresh.");
                            return;
                        }

                        if (string.Equals(scheduleType, "SingleDay", StringComparison.OrdinalIgnoreCase))
                        {
                            int dayLogCount;
                            int dayLogId = 0;
                            using (SqlCommand countCmd = new SqlCommand(@"
                                SELECT COUNT(1) AS DayCount,
                                       ISNULL(MAX(DayLogID), 0) AS OnlyDayLogID
                                FROM VMS_VisitDayLog
                                WHERE LogID = @LogID", con, trans))
                            {
                                countCmd.Parameters.AddWithValue("@LogID", logId);
                                using (SqlDataReader reader = countCmd.ExecuteReader())
                                {
                                    reader.Read();
                                    dayLogCount = Convert.ToInt32(reader["DayCount"]);
                                    dayLogId = Convert.ToInt32(reader["OnlyDayLogID"]);
                                }
                            }

                            // Ambiguous or missing DayLog: do not guess — reject before partial commit.
                            if (dayLogCount != 1)
                            {
                                try { trans.Rollback(); } catch { }
                                ShowValidationError(
                                    "Cannot sync SingleDay pass validity: expected exactly one VisitDayLog row.");
                                return;
                            }

                            using (SqlCommand dayCmd = new SqlCommand(@"
                                UPDATE VMS_VisitDayLog
                                SET DayValidUpto = @NewTime
                                WHERE DayLogID = @DayLogID
                                  AND LogID = @LogID", con, trans))
                            {
                                dayCmd.Parameters.AddWithValue("@NewTime", newTime);
                                dayCmd.Parameters.AddWithValue("@DayLogID", dayLogId);
                                dayCmd.Parameters.AddWithValue("@LogID", logId);
                                if (dayCmd.ExecuteNonQuery() != 1)
                                {
                                    try { trans.Rollback(); } catch { }
                                    ShowValidationError("Failed to synchronize SingleDay VisitDayLog validity.");
                                    return;
                                }
                            }
                        }

                        // MultiDay: parent ValidUpto only — do not overwrite per-day windows.
                        trans.Commit();
                    }
                    catch
                    {
                        try { trans.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            lblMessage.ForeColor = System.Drawing.Color.Green;
            lblMessage.Text = $"<i class='fa fa-check-circle'></i> Auto-Saved: {friendlyName} updated for {visName}.";

            BindAllGrids();
            KeepTabActive("tabGateOverride");
        }

        /// <summary>
        /// MultiDay ValidUpto guard. Returns null when every approved Scheduled/Checked-In day keeps a
        /// non-empty parent ∩ day window under <paramref name="proposedValidUpto"/>; otherwise the
        /// operator message. Day rows are U-locked (with key range) before the parent, the same order
        /// as CheckInDay/CheckOutDay, and both stay locked until the caller commits or rolls back.
        /// All day rows are locked because a Checked-Out or unapproved day can become applicable.
        /// </summary>
        private static string FindMultiDayValidUptoConflict(
            SqlConnection con,
            SqlTransaction trans,
            int logId,
            DateTime proposedValidUpto)
        {
            using (SqlCommand lockCmd = new SqlCommand(@"
                SELECT DayLogID, DayValidFrom, DayValidUpto, VisitStatus, IsDayApproved
                FROM dbo.VMS_VisitDayLog WITH (UPDLOCK, HOLDLOCK, INDEX(UQ_VMS_VisitDayLog_LogDate))
                WHERE LogID = @LogID", con, trans))
            {
                lockCmd.Parameters.AddWithValue("@LogID", logId);
                using (SqlDataReader reader = lockCmd.ExecuteReader())
                {
                    while (reader.Read()) { }
                }
            }

            using (SqlCommand cmd = new SqlCommand(@"
                SELECT d.VisitDate, d.DayValidFrom, d.DayValidUpto, v.ValidFrom,
                       ISNULL(d.VisitStatus, 'Scheduled') AS DayStatus,
                       COUNT(1) OVER () AS ConflictCount
                FROM dbo.VMS_VisitDayLog d WITH (UPDLOCK, HOLDLOCK, INDEX(UQ_VMS_VisitDayLog_LogDate))
                INNER JOIN dbo.VMS_VisitLog v WITH (UPDLOCK, ROWLOCK) ON v.LogID = d.LogID
                WHERE d.LogID = @LogID
                  AND v.ApprovalStatus = 'Approved'
                  AND v.VisitStatus IN ('Scheduled', 'Checked-In')
                  AND d.IsDayApproved = 1
                  AND ISNULL(d.VisitStatus, 'Scheduled') IN ('Scheduled', 'Checked-In')
                  AND (
                        v.ValidFrom IS NULL
                        OR d.DayValidFrom IS NULL
                        OR d.DayValidUpto IS NULL
                        OR @ProposedValidUpto IS NULL
                        OR CASE WHEN v.ValidFrom > d.DayValidFrom THEN v.ValidFrom ELSE d.DayValidFrom END
                           > CASE WHEN @ProposedValidUpto < d.DayValidUpto THEN @ProposedValidUpto ELSE d.DayValidUpto END
                      )
                ORDER BY d.VisitDate DESC", con, trans))
            {
                cmd.Parameters.AddWithValue("@LogID", logId);
                cmd.Parameters.AddWithValue("@ProposedValidUpto", proposedValidUpto);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return null;

                    bool missingBoundary = reader["ValidFrom"] == DBNull.Value
                        || reader["DayValidFrom"] == DBNull.Value
                        || reader["DayValidUpto"] == DBNull.Value;
                    DateTime visitDate = Convert.ToDateTime(reader["VisitDate"]);
                    string dayStatus = Convert.ToString(reader["DayStatus"]);
                    int conflictCount = Convert.ToInt32(reader["ConflictCount"]);

                    string message;
                    if (missingBoundary)
                    {
                        message = string.Format(
                            CultureInfo.InvariantCulture,
                            "Pass Validity cannot be saved. Approved visit day {0:dd-MMM-yyyy} ({1}) has an incomplete validity boundary",
                            visitDate,
                            dayStatus);
                    }
                    else
                    {
                        DateTime dayFrom = Convert.ToDateTime(reader["DayValidFrom"]);
                        DateTime dayUpto = Convert.ToDateTime(reader["DayValidUpto"]);
                        message = string.Format(
                            CultureInfo.InvariantCulture,
                            "Pass Validity cannot end at {0:dd-MMM-yyyy HH:mm}. Approved visit day {1:dd-MMM-yyyy} ({2}, {3:HH:mm}-{4:HH:mm}) would have no valid entry time",
                            proposedValidUpto,
                            visitDate,
                            dayStatus,
                            dayFrom,
                            dayUpto);
                    }
                    if (conflictCount > 1)
                        message += string.Format(CultureInfo.InvariantCulture, " ({0} approved days affected)", conflictCount);
                    return message + ". No change was saved.";
                }
            }
        }

        /// <summary>
        /// Reads the target day's check-in so an Out-Time edit is compared with that day.
        /// Returns false only when the read itself fails. A missing day is a successful read.
        /// </summary>
        private bool TryReadTargetDayCheckIn(
            int logId,
            DateTime visitDate,
            out bool hasTargetDay,
            out DateTime? actualInTime)
        {
            hasTargetDay = false;
            actualInTime = null;
            try
            {
                using (SqlConnection con = new SqlConnection(connStr))
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT ActualInTime
                    FROM VMS_VisitDayLog
                    WHERE LogID = @LogID
                      AND VisitDate = @VisitDate", con))
                {
                    cmd.Parameters.AddWithValue("@LogID", logId);
                    cmd.Parameters.AddWithValue("@VisitDate", visitDate.Date);
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return true;

                        hasTargetDay = true;
                        if (reader["ActualInTime"] != DBNull.Value)
                            actualInTime = Convert.ToDateTime(reader["ActualInTime"]);
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private void HandleAdminCorrectionResult(AdminCorrectionResult result, string friendlyName, string visName)
        {
            bool isOutTime = string.Equals(friendlyName, "Check-Out Time", StringComparison.Ordinal);

            if (result != null && result.Succeeded)
            {
                if (isOutTime)
                    ApplyOutTimeSuccessMessage(result);
                else
                {
                    lblMessage.ForeColor = System.Drawing.Color.Green;
                    lblMessage.Text = $"<i class='fa fa-check-circle'></i> Auto-Saved: {friendlyName} updated for {visName}.";
                }

                BindAllGrids();
                KeepTabActive("tabGateOverride");
                return;
            }

            if (result != null && !string.IsNullOrEmpty(result.OperatorMessage))
            {
                ShowValidationError(result.OperatorMessage);
                return;
            }

            string message;
            AdminCorrectionFailureReason reason = result != null
                ? result.FailureReason
                : AdminCorrectionFailureReason.UnexpectedFailure;

            switch (reason)
            {
                case AdminCorrectionFailureReason.UnapprovedToday:
                    message = isOutTime
                        ? "The target visit day is not approved. Admin Out-Time correction was rejected."
                        : "Today's visit day is not approved. Admin time correction was rejected.";
                    break;
                case AdminCorrectionFailureReason.StateChanged:
                    message = "Visit status changed or is not eligible for this correction (concurrent update or wrong lifecycle state).";
                    break;
                case AdminCorrectionFailureReason.InconsistentAttendanceHistory:
                    message = "Out-Time correction was rejected because more than one open attendance-history record exists for this visit day. No change was saved.";
                    break;
                default:
                    message = isOutTime
                        ? "Out-Time correction could not be completed. No change was saved."
                        : "Admin time correction failed unexpectedly.";
                    break;
            }

            ShowValidationError(message);
        }

        private void ApplyOutTimeSuccessMessage(AdminCorrectionResult result)
        {
            string text;
            Color color;
            AdminOutTimeHistoryOutcome outcome = result != null
                ? result.HistoryOutcome
                : AdminOutTimeHistoryOutcome.NotApplicable;

            switch (outcome)
            {
                case AdminOutTimeHistoryOutcome.MissingHistoryNoSyntheticRow:
                    color = Color.DarkGoldenrod;
                    text = "Out-Time corrected, but no attendance-history record existed. No history record was fabricated. The discrepancy has been recorded for audit.";
                    break;
                case AdminOutTimeHistoryOutcome.NoOpenHistoryRow:
                    color = Color.DarkGoldenrod;
                    text = "Out-Time corrected, but no open attendance-history record existed. Existing history was preserved and the discrepancy was recorded for audit.";
                    break;
                default:
                    color = Color.Green;
                    text = "Out-Time corrected successfully.";
                    break;
            }

            lblMessage.ForeColor = color;
            lblMessage.Text = "<i class='fa fa-check-circle'></i> " + text;
        }

        protected void gvAdminGateOverride_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ViewEmails")
            {
                int logId = Convert.ToInt32(e.CommandArgument);
                ViewEmailLogs(logId);
                KeepTabActive("tabGateOverride");
            }
            else if (e.CommandName == "GateNotify")
            {
                int logId;
                if (!int.TryParse(Convert.ToString(e.CommandArgument), out logId) || logId <= 0)
                {
                    KeepTabActive("tabGateOverride");
                    return;
                }

                try
                {
                    VmsManualNotificationResult result = _adminNotificationRepository.SendGateVisitNotification(
                        logId,
                        ReadGateRecipientSelection(),
                        txtGateAdminNote.Text,
                        ResolveAdminDisplayName());

                    ApplyManualNotifyFeedback(result);
                }
                catch (Exception ex)
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Notification failed: " + HttpUtility.HtmlEncode(ex.Message);
                }

                BindAllGrids();
                KeepTabActive("tabGateOverride");
            }
        }

        private void BindGateNotifyCell(GridViewRow row, int logId)
        {
            Literal litStatus = row.FindControl("litGateNotifyStatus") as Literal;
            if (litStatus == null)
                return;

            VmsGateNotifyStatus status = null;
            if (_gateNotifyStatuses != null)
                _gateNotifyStatuses.TryGetValue(logId, out status);

            if (status == null)
            {
                litStatus.Text = "<span class='label label-default'>Status Update</span>";
                return;
            }

            string labelCss = status.IsException ? "label label-danger" : "label label-default";
            litStatus.Text =
                $"<span class='{labelCss}' style='white-space: normal; display: inline-block;'>{HttpUtility.HtmlEncode(VmsNotifyScenario.GetShortLabel(status.ScenarioCode))}</span>" +
                (string.IsNullOrWhiteSpace(status.TriggerSummary)
                    ? string.Empty
                    : $"<div style='font-size: 11px; color: #73879C; margin-top: 4px;'>{HttpUtility.HtmlEncode(status.TriggerSummary)}</div>");
        }

        private void ShowValidationError(string message)
        {
            lblMessage.ForeColor = System.Drawing.Color.Red;
            lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> Update Cancelled: {message}";
            BindAllGrids();
            KeepTabActive("tabGateOverride");
        }

        // ==========================================
        // SHARED METHODS: EMAIL, DELETE, NOTIFY
        // ==========================================
        private void ViewEmailLogs(int logId)
        {
            using (SqlConnection con = new SqlConnection(connStr))
            {
                string q = "SELECT RecipientEmail, RecipientName, Subject, Body, Status, CreatedOn, SentOn FROM NotificationQueue WHERE FormSubmissionId = @LogId and SourceModule like '%VMS_%' ORDER BY CreatedOn DESC";
                using (SqlDataAdapter sda = new SqlDataAdapter(q, con))
                {
                    sda.SelectCommand.Parameters.AddWithValue("@LogId", logId);
                    DataTable dt = new DataTable();
                    sda.Fill(dt);
                    if (dt.Rows.Count > 0)
                    {
                        rptEmailLogs.DataSource = dt;
                        rptEmailLogs.DataBind();
                        rptEmailLogs.Visible = true;
                        lblNoEmails.Visible = false;
                    }
                    else
                    {
                        rptEmailLogs.Visible = false;
                        lblNoEmails.Visible = true;
                    }
                }
            }
            ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowModal", "$('#emailLogsModal').modal('show');", true);
        }

        private void SoftDeleteDuplicate(int logId)
        {
            string adminName = Session["UserName"] != null ? Session["UserName"].ToString() : "Admin";
            if (_visitorManagementRepository.SoftDeleteDuplicate(logId, adminName))
            {
                lblMessage.ForeColor = Color.Green;
                lblMessage.Text = $"<i class='fa fa-check-circle'></i> Duplicate Request #{logId} has been securely soft-deleted.";
            }
            else
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> Unable to delete request #{logId}. It may already have been processed.";
            }

            BindAllGrids();
            KeepTabActive("tabPending");
        }

        private void SendReminderToHost(int logId)
        {
            string hostEmail = "", hostName = "", visitorName = "", company = "", hostEmpCode = "";
            using (SqlConnection con = new SqlConnection(connStr))
            {
                string query = @"SELECT v.VisitorName, v.VisitorCompany, v.HostEmployeeCode, u.EmployeeName AS HostName, u.Email AS HostEmail 
                                 FROM VMS_VisitLog v
                                 INNER JOIN MST_UserMaster u
                                     ON v.HostEmployeeCode = u.EmployeeCode
                                    AND u.EmployeeStatus = 'Active'
                                 WHERE v.LogID = @LogID AND v.ApprovalStatus = 'Pending'";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@LogID", logId);
                    con.Open();
                    using (SqlDataReader sdr = cmd.ExecuteReader())
                    {
                        if (sdr.Read())
                        {
                            visitorName = sdr["VisitorName"].ToString();
                            company = sdr["VisitorCompany"].ToString();
                            hostName = sdr["HostName"].ToString();
                            hostEmail = sdr["HostEmail"].ToString();
                            hostEmpCode = sdr["HostEmployeeCode"].ToString();
                        }
                    }
                }

                if (!string.IsNullOrEmpty(hostEmail) && !string.IsNullOrEmpty(hostEmpCode))
                {
                    string subject = $"[URGENT] Approval Needed: Visitor {visitorName} is waiting";
                    string quickApproveLink = VmsHelper.BuildHostQuickLoginUrl(logId, hostEmpCode);

                    string body = $@"<div style='padding:20px; border: 2px solid #f0ad4e; font-family: Arial, sans-serif;'>
                                     <h3 style='color:#f0ad4e;'>Reminder: Visitor Waiting</h3><p>Hello <b>{hostName}</b>,</p>
                                     <p>Priority reminder: <b>{visitorName}</b> from <b>{company}</b> is waiting for approval.</p><br/>
                                     <a href='{quickApproveLink}' style='background: #1ABB9C; color: white; padding: 12px 25px; text-decoration: none; border-radius: 5px; font-weight: bold; display: inline-block;'>Click Here to Verify & Approve</a></div>";

                    string qQuery = "INSERT INTO NotificationQueue (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule) VALUES (@LogId, 1, @Email, @Name, @Subject, @Body, 'Email', 'Pending', 'VMS_REMINDER')";
                    using (SqlCommand qCmd = new SqlCommand(qQuery, con))
                    {
                        qCmd.Parameters.AddWithValue("@LogId", logId);
                        qCmd.Parameters.AddWithValue("@Email", hostEmail);
                        qCmd.Parameters.AddWithValue("@Name", hostName);
                        qCmd.Parameters.AddWithValue("@Subject", subject);
                        qCmd.Parameters.AddWithValue("@Body", body);
                        qCmd.ExecuteNonQuery();
                    }
                }
                else { throw new Exception("Host has no valid email address or code."); }
            }
        }

        // ==========================================
        // TAB 1: ON-BEHALF APPROVAL (AR-VMS-02 shared lifecycle)
        // ==========================================
        /// <summary>
        /// Admin on-behalf approval via shared VisitLog+DayLog approval core.
        /// Contract defaults: Pending-only auth; Valid* from RequestedValid* via ApproveVisitSchedule;
        /// schedDate → ApprovedOn only; MultiDay = full requested range; QR + pass notify + VMS_ADMIN_ACTION in tx.
        /// </summary>
        private void ApproveOnBehalf(int logId, string visEmail, string visName, string hostEmail, string hostName, string remarks, DateTime schedDate)
        {
            // visEmail retained for call-site compatibility; pass notify loads contact from DB inside the repository.
            VisitorApprovalResult result = _visitorManagementRepository.ApproveVisitOnBehalf(new VisitorApprovalRequest
            {
                LogId = logId,
                ApprovalRemarksSuffix = remarks,
                ApprovedOnOverride = schedDate,
                QueueHostOnBehalfNotification = true,
                OnBehalfHostEmail = hostEmail,
                OnBehalfHostName = hostName,
                ApprovedBy = ResolveAdminApprovedBy()
            });

            if (!result.Succeeded)
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = $"<i class='fa fa-exclamation-triangle'></i> {FormatOnBehalfFailure(result.FailureReason, result.FailureDetail)}";
                return;
            }

            string validUptoText = result.ValidUpto.HasValue
                ? result.ValidUpto.Value.ToString("dd-MMM HH:mm")
                : "n/a";

            lblMessage.ForeColor = Color.Green;
            lblMessage.Text =
                $"<i class='fa fa-check-circle'></i> Visitor {visName} approved on-behalf (Valid Upto: {validUptoText}).";
        }

        private string ResolveAdminApprovedBy()
        {
            return VmsVisitScheduleHelper.FormatOverrideApprovedBy(
                "Admin",
                Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : null,
                Session["EmpCode"] != null ? Session["EmpCode"].ToString() : null,
                Session["UserName"] != null ? Session["UserName"].ToString() : null);
        }

        private static string FormatOnBehalfFailure(ApprovalFailureReason reason, string detail)
        {
            switch (reason)
            {
                case ApprovalFailureReason.NotFoundOrNotOwned:
                    return "Unable to approve on-behalf. Visit was not found.";
                case ApprovalFailureReason.NotPending:
                    return "Unable to approve on-behalf. Visit is no longer pending.";
                case ApprovalFailureReason.InvalidBranch:
                    return "Unable to approve on-behalf. The visit has no valid branch, so plant timings cannot be verified. Nothing was approved.";
                case ApprovalFailureReason.PlantTimingNotConfigured:
                    return $"Unable to approve on-behalf. Plant timings for this branch are missing or invalid for: {detail}. " +
                        "Set each of these days to Open or Closed in VMS Organization Details, then try again. Nothing was approved.";
                default:
                    return "Unable to approve on-behalf. Please try again.";
            }
        }

        protected string RenderGateInSuggestion(object logIdObj, object scheduleType, object currentValue, object createdDate, object approvedOn)
        {
            if (IsMultiDayGateRow(logIdObj, scheduleType))
                return string.Empty;
            return RenderTimeSuggestion("IN", currentValue, createdDate, approvedOn, currentValue);
        }

        protected string RenderGateOutSuggestion(object logIdObj, object scheduleType, object currentValue, object createdDate, object approvedOn, object actualInTime)
        {
            if (IsMultiDayGateRow(logIdObj, scheduleType))
                return string.Empty;
            return RenderTimeSuggestion("OUT", currentValue, createdDate, approvedOn, actualInTime);
        }

        protected string RenderTimeSuggestion(string fieldType, object currentValue, object createdDate, object approvedOn, object actualInTime)
        {
            if (currentValue != DBNull.Value && currentValue != null && !string.IsNullOrEmpty(currentValue.ToString())) return "";

            DateTime reqDate = createdDate != DBNull.Value ? Convert.ToDateTime(createdDate) : DateTime.Now;
            DateTime appDate = approvedOn != DBNull.Value ? Convert.ToDateTime(approvedOn) : reqDate;
            DateTime? inTime = actualInTime != DBNull.Value ? (DateTime?)Convert.ToDateTime(actualInTime) : null;

            DateTime suggestedTime;
            switch (fieldType)
            {
                case "IN": suggestedTime = appDate.AddMinutes(5); break;
                case "OUT": suggestedTime = inTime.HasValue ? inTime.Value.AddHours(1) : appDate.AddHours(1); break;
                case "VALID": suggestedTime = appDate.Date.AddHours(23).AddMinutes(59); break;
                default: return "";
            }

            if (suggestedTime > DateTime.Now && fieldType != "VALID") { suggestedTime = DateTime.Now; }
            return $"<div style='margin-top:6px; text-align:center;'><span class='label label-info' style='cursor:pointer; display:inline-block; padding:5px 8px;' onclick=\"applySmartTime(this, '{suggestedTime:yyyy-MM-ddTHH:mm}')\"><i class='fa fa-magic'></i> {suggestedTime:dd MMM, HH:mm}</span></div>";
        }

        // ==========================================
        // TAB 3: MANUAL SCENARIO NOTIFICATIONS & DIGEST
        // ==========================================
        private void FocusNotifyTab()
        {
            ScriptManager.RegisterStartupScript(
                upAdminGrid,
                GetType(),
                "FocusNotifyTab",
                "$('#adminTabs a[href=\"#tabNotify\"]').tab('show');",
                true);
        }

        private void ApplyScenarioRecipientDefaults(string scenarioCode)
        {
            VmsRecipientSelection defaults = VmsNotifyScenario.GetDefaultRecipients(scenarioCode);
            chkNotifyHost.Checked = defaults.IncludeHost;
            chkNotifyFactoryManager.Checked = defaults.IncludeFactoryManager;
            chkNotifyHrHead.Checked = defaults.IncludeHrHead;
            chkNotifySecurity.Checked = defaults.IncludeSecurity;
            chkNotifyReceptionist.Checked = defaults.IncludeReceptionist;

            ddlNotifyHostField.SelectedValue = VmsMailField.Normalize(defaults.HostField);
            ddlNotifyFactoryManagerField.SelectedValue = VmsMailField.Normalize(defaults.FactoryManagerField);
            ddlNotifyHrHeadField.SelectedValue = VmsMailField.Normalize(defaults.HrHeadField);
            ddlNotifySecurityField.SelectedValue = VmsMailField.Normalize(defaults.SecurityField);
            ddlNotifyReceptionistField.SelectedValue = VmsMailField.Normalize(defaults.ReceptionistField);
        }

        private void ApplyCombinedMailAvailability()
        {
            bool available;
            try
            {
                available = _adminNotificationRepository.IsCombinedMailAvailable();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Combined mail availability check failed: " + ex);
                available = false;
            }

            const string availableHint =
                "One email per send: one To address, everyone else as CC or BCC. A Host approval link is always sent to the Host separately.";
            const string unavailableHint =
                "Not enabled on this server, so each ticked recipient gets a separate email. Requires the CcEmails/BccEmails queue columns and VmsNotifyCombinedMailEnabled=true once the mail sender reads them.";

            SetCombinedControls(available, chkNotifyCombined, lblNotifyCombinedHint, availableHint, unavailableHint,
                ddlNotifyHostField, ddlNotifyFactoryManagerField, ddlNotifyHrHeadField, ddlNotifySecurityField, ddlNotifyReceptionistField);
            SetCombinedControls(available, chkGateCombined, lblGateCombinedHint,
                "One email per visit: one To address, everyone else as CC or BCC.", unavailableHint,
                ddlGateHostField, ddlGateFactoryManagerField, ddlGateHrHeadField, ddlGateSecurityField, ddlGateReceptionistField);
        }

        private static void SetCombinedControls(
            bool available,
            CheckBox chkCombined,
            Label lblHint,
            string availableHint,
            string unavailableHint,
            params DropDownList[] fieldLists)
        {
            chkCombined.Enabled = available;
            chkCombined.Checked = available;
            foreach (DropDownList ddl in fieldLists)
                ddl.Enabled = available;
            lblHint.Text = available ? availableHint : unavailableHint;
        }

        private void ApplyGateRecipientDefaults()
        {
            VmsRecipientSelection defaults = VmsNotifyScenario.GetDefaultRecipients(VmsNotifyScenario.VisitStatusUpdate);
            chkGateHost.Checked = defaults.IncludeHost;
            chkGateFactoryManager.Checked = defaults.IncludeFactoryManager;
            chkGateHrHead.Checked = defaults.IncludeHrHead;
            chkGateSecurity.Checked = defaults.IncludeSecurity;
            chkGateReceptionist.Checked = defaults.IncludeReceptionist;

            ddlGateHostField.SelectedValue = VmsMailField.Normalize(defaults.HostField);
            ddlGateFactoryManagerField.SelectedValue = VmsMailField.Normalize(defaults.FactoryManagerField);
            ddlGateHrHeadField.SelectedValue = VmsMailField.Normalize(defaults.HrHeadField);
            ddlGateSecurityField.SelectedValue = VmsMailField.Normalize(defaults.SecurityField);
            ddlGateReceptionistField.SelectedValue = VmsMailField.Normalize(defaults.ReceptionistField);
        }

        private VmsRecipientSelection ReadNotifyRecipientSelection()
        {
            return new VmsRecipientSelection
            {
                IncludeHost = chkNotifyHost.Checked,
                IncludeFactoryManager = chkNotifyFactoryManager.Checked,
                IncludeHrHead = chkNotifyHrHead.Checked,
                IncludeSecurity = chkNotifySecurity.Checked,
                IncludeReceptionist = chkNotifyReceptionist.Checked,
                CombineIntoSingleEmail = chkNotifyCombined.Enabled && chkNotifyCombined.Checked,
                HostField = ddlNotifyHostField.SelectedValue,
                FactoryManagerField = ddlNotifyFactoryManagerField.SelectedValue,
                HrHeadField = ddlNotifyHrHeadField.SelectedValue,
                SecurityField = ddlNotifySecurityField.SelectedValue,
                ReceptionistField = ddlNotifyReceptionistField.SelectedValue
            };
        }

        private VmsRecipientSelection ReadGateRecipientSelection()
        {
            return new VmsRecipientSelection
            {
                IncludeHost = chkGateHost.Checked,
                IncludeFactoryManager = chkGateFactoryManager.Checked,
                IncludeHrHead = chkGateHrHead.Checked,
                IncludeSecurity = chkGateSecurity.Checked,
                IncludeReceptionist = chkGateReceptionist.Checked,
                CombineIntoSingleEmail = chkGateCombined.Enabled && chkGateCombined.Checked,
                HostField = ddlGateHostField.SelectedValue,
                FactoryManagerField = ddlGateFactoryManagerField.SelectedValue,
                HrHeadField = ddlGateHrHeadField.SelectedValue,
                SecurityField = ddlGateSecurityField.SelectedValue,
                ReceptionistField = ddlGateReceptionistField.SelectedValue
            };
        }

        private void BindNotifyGrid()
        {
            int branchId;
            if (!int.TryParse(ddlNotifyBranch.SelectedValue, out branchId))
                branchId = 0;

            string scenarioCode = ddlNotifyScenario.SelectedValue;
            List<VmsNotifyCandidateRow> candidates =
                _adminNotificationRepository.GetScenarioCandidates(scenarioCode, branchId);

            gvAdminNotify.DataSource = candidates;
            gvAdminNotify.DataBind();

            bool canSendDigest = branchId > 0 && candidates.Count > 0;
            btnSendBranchDigest.Enabled = canSendDigest;
            if (branchId <= 0)
            {
                lblDigestHint.Text = "Select a specific branch above to enable Send Branch Digest.";
            }
            else if (candidates.Count == 0)
            {
                lblDigestHint.Text = "No matching visits for this branch — Send Branch Digest is disabled.";
            }
            else
            {
                lblDigestHint.Text = $"Branch Digest ready ({candidates.Count} visit(s)). Digest emails go to ticked branch roles; Host applies to per-row Notify only.";
            }
        }

        protected void ddlNotifyBranch_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindNotifyGrid();
            FocusNotifyTab();
        }

        protected void ddlNotifyScenario_SelectedIndexChanged(object sender, EventArgs e)
        {
            ApplyScenarioRecipientDefaults(ddlNotifyScenario.SelectedValue);
            BindNotifyGrid();
            FocusNotifyTab();
        }

        protected void btnRefreshNotify_Click(object sender, EventArgs e)
        {
            BindNotifyGrid();
            FocusNotifyTab();
        }

        protected void btnSendBranchDigest_Click(object sender, EventArgs e)
        {
            int branchId;
            if (!int.TryParse(ddlNotifyBranch.SelectedValue, out branchId) || branchId <= 0)
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Select a specific branch before sending a Branch Digest.";
                FocusNotifyTab();
                return;
            }

            try
            {
                VmsManualNotificationResult result = _adminNotificationRepository.SendBranchDigestNotification(
                    branchId,
                    ddlNotifyScenario.SelectedValue,
                    ReadNotifyRecipientSelection(),
                    txtNotifyAdminNote.Text,
                    ResolveAdminDisplayName());

                ApplyManualNotifyFeedback(result);
            }
            catch (Exception ex)
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Digest failed: " + HttpUtility.HtmlEncode(ex.Message);
            }

            BindNotifyGrid();
            FocusNotifyTab();
        }

        protected void gvAdminNotify_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int logId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out logId) || logId <= 0)
            {
                FocusNotifyTab();
                return;
            }

            if (e.CommandName == "ViewEmails")
            {
                ViewEmailLogs(logId);
                FocusNotifyTab();
                return;
            }

            if (e.CommandName == "SendVisitNotify")
            {
                try
                {
                    VmsManualNotificationResult result = _adminNotificationRepository.SendVisitNotification(
                        logId,
                        ddlNotifyScenario.SelectedValue,
                        ReadNotifyRecipientSelection(),
                        txtNotifyAdminNote.Text,
                        ResolveAdminDisplayName());

                    ApplyManualNotifyFeedback(result);
                }
                catch (Exception ex)
                {
                    lblMessage.ForeColor = Color.Red;
                    lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> Notification failed: " + HttpUtility.HtmlEncode(ex.Message);
                }

                BindNotifyGrid();
                FocusNotifyTab();
            }
        }

        private void ApplyManualNotifyFeedback(VmsManualNotificationResult result)
        {
            if (result.Succeeded)
            {
                lblMessage.ForeColor = Color.Green;
                lblMessage.Text = "<i class='fa fa-check-circle'></i> " + HttpUtility.HtmlEncode(result.Message);
            }
            else
            {
                lblMessage.ForeColor = Color.Red;
                lblMessage.Text = "<i class='fa fa-exclamation-triangle'></i> " + HttpUtility.HtmlEncode(result.Message);
            }
        }

        private string ResolveAdminDisplayName()
        {
            if (Session["UserName"] != null && !string.IsNullOrWhiteSpace(Session["UserName"].ToString()))
                return Session["UserName"].ToString().Trim();
            if (Session["EmployeeCode"] != null && !string.IsNullOrWhiteSpace(Session["EmployeeCode"].ToString()))
                return Session["EmployeeCode"].ToString().Trim();
            if (Session["WORKMAN"] != null && !string.IsNullOrWhiteSpace(Session["WORKMAN"].ToString()))
                return Session["WORKMAN"].ToString().Trim();
            return "VMS Admin";
        }
    }
}