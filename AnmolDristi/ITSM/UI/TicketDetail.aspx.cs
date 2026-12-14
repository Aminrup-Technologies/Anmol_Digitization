// ========================================================================
// When: 2026-12-07 (G-18)
// What: Page_Error answers event-validation, ViewState and
//       request-validation rejections with a controlled 400 response and a
//       sanitized log entry. A malformed posted ticket id shows a message.
// Why:  A tampered ddlReassignTo postback surfaced the framework error
//       page. Other exceptions still follow the application error handling.
// ========================================================================
// When: 2026-11-25
// What: R5 moves status mutation to dropdown selection with explicit
//       client confirmation and a post-success confirmation popup.
// Why: Remove the redundant Apply button while retaining BLL validation.
// ========================================================================
// When: 2026-08-21
// What: Session gate WORKMAN+USERID+BRANCH; detail/update without actor
//       CompanyId; tenant badge = MST_Company.Company_Description;
//       AddComment passes RowVersion; reassign agents are all Active users.
//       2026-08-24: Added ITSM.Ticket.View permission check with tenant
//       isolation — permission grants view only for tickets in the
//       user's authorized company (ItsmTenantContext.ResolveCompanyId).
// Why: Ticket.CompanyId is the tenant. Session CompanyID / actor company
//      must not gate shared-service processing. The permission gate
//      prevents cross-company access via ?id=.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class TicketDetail : BasePage
    {
        private string _requesterCode = string.Empty;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["WORKMAN"] == null
                || Session["USERID"] == null
                || Session["BRANCH"] == null)
            {
                Response.Redirect("~/login.aspx", true);
                return;
            }

            if (!IsPostBack)
            {
                int ticketId;
                if (!int.TryParse(Request.QueryString["id"], out ticketId))
                {
                    ShowNotFound();
                    return;
                }

                hfTicketId.Value = ticketId.ToString();
                LoadTicket(ticketId);
            }
        }

        protected void Page_Error(object sender, EventArgs e)
        {
            ItsmInvalidRequest.TryWriteRejection(Context, "TicketDetail", GetActorCode());
        }

        // ====================================================================
        // When: 2026-11-25
        // What: R5 executes the selected status transition directly from the
        //       dropdown postback and displays a completion confirmation.
        // Why: Remove the separate Apply button while retaining server-side
        //       transition, reason, authorization, tenant and RowVersion gates.
        // ====================================================================
        protected void ddlTargetStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            // A file selected in fuResolutionAttachment is ignored here.
            // Only btnUploadResolution stores a resolution file.
            ClearMessage();
            int ticketId;
            int targetStatusId;
            if (!TryGetTicketId(out ticketId)
                || !int.TryParse(ddlTargetStatus.SelectedValue, out targetStatusId))
            {
                ShowMessage("Invalid ticket or status action.", false);
                return;
            }

            var result = new TicketUpdateService().ChangeStatus(
                ticketId,
                targetStatusId,
                GetActorCode(),
                txtResolution.Text,
                GetRowVersion(),
                ddlHoldClass.SelectedValue);

            if (!result.Success)
            {
                LoadTicket(ticketId);
                ShowMessage(result.Error, false);
                return;
            }

            ApplyResult(result, ticketId, "Status updated successfully.");
            ClientScript.RegisterStartupScript(
                GetType(),
                "ItsmR5ActionConfirmation",
                "window.alert('Action executed successfully.');",
                true);
        }

        protected void btnUploadResolution_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var posted = fuResolutionAttachment.PostedFile;
            if (posted == null
                || (posted.ContentLength <= 0 && string.IsNullOrWhiteSpace(posted.FileName)))
            {
                LoadTicket(ticketId);
                return;
            }

            var failures = new TicketAttachmentService().SaveResolutionFile(
                ticketId,
                GetActorCode(),
                Server.MapPath("~/UploadedFiles/ITSM"),
                new List<IncomingAttachment>
                {
                    new IncomingAttachment
                    {
                        FileName = posted.FileName,
                        DeclaredLength = posted.ContentLength,
                        Content = posted.InputStream
                    }
                });
            if (failures.Count > 0)
            {
                Session[ItsmAttachmentFeedback.FailureSessionKey] =
                    new AttachmentFailureNotice
                    {
                        TicketId = ticketId,
                        Failures = failures
                    };
                LoadTicket(ticketId);
                return;
            }

            LoadTicket(ticketId);
            ShowMessage("Resolution file stored.", true);
        }

        protected void btnTakeOwnership_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var result = new TicketUpdateService().TakeOwnership(
                ticketId,
                GetActorCode(),
                GetRowVersion());
            ApplyResult(result, ticketId, "You are now the assignee.");
        }

        protected void btnReassign_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(ddlReassignTo.SelectedValue))
            {
                ShowMessage("Please select an agent to reassign to.", false);
                return;
            }

            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var result = new TicketUpdateService().ReassignTicket(
                ticketId,
                ddlReassignTo.SelectedValue,
                GetActorCode(),
                GetRowVersion(),
                txtReassignReason.Text);

            if (result.Success)
            {
                txtReassignReason.Text = string.Empty;
            }

            ApplyResult(result, ticketId, "Ticket reassigned successfully.");
        }

        protected void btnOverridePriority_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(ddlOverridePriority.SelectedValue))
            {
                ShowMessage("Please select a priority.", false);
                return;
            }

            int ticketId;
            int newPriorityId;
            if (!TryGetTicketId(out ticketId)
                || !int.TryParse(ddlOverridePriority.SelectedValue, out newPriorityId))
            {
                return;
            }

            var result = new TicketUpdateService().OverridePriority(
                ticketId,
                newPriorityId,
                GetActorCode(),
                txtOverrideReason.Text,
                GetRowVersion());

            if (result.Success)
            {
                txtOverrideReason.Text = string.Empty;
            }

            ApplyResult(result, ticketId, "Priority override recorded with audit justification.");
        }

        protected void btnApprove_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var result = new TicketUpdateService().ApproveTicket(
                ticketId,
                GetActorCode(),
                null,
                GetRowVersion());

            ApplyResult(result, ticketId, "Ticket approved successfully.");
        }

        protected void btnReject_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var result = new TicketUpdateService().RejectTicket(
                ticketId,
                GetActorCode(),
                txtRejectionReason.Text,
                GetRowVersion());

            if (result.Success)
            {
                txtRejectionReason.Text = string.Empty;
            }

            ApplyResult(result, ticketId, "Ticket rejected.");
        }

        protected void btnAddComment_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(txtComment.Text))
            {
                ShowMessage("Comment text is required.", false);
                OpenConversation();
                return;
            }

            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var result = new TicketUpdateService().AddComment(
                ticketId,
                txtComment.Text,
                GetActorCode(),
                chkInternal.Checked,
                GetRowVersion());

            if (result.Success)
            {
                txtComment.Text = string.Empty;
                chkInternal.Checked = false;
            }

            ApplyResult(result, ticketId, "Comment added.");
            OpenConversation();
        }

        private void LoadTicket(int ticketId)
        {
            // RBAC: resolve permission and authorized tenant at the UI layer.
            // BLL remains System.Web-agnostic.
            var hasTicketViewPermission = HasPermission("ITSM.Ticket.View");
            var authorizedCompanyId = ItsmTenantContext.ResolveCompanyId(GetActorCode());

            var dto = new TicketDetailService().GetTicketDetail(
                ticketId,
                GetActorCode(),
                hasTicketViewPermission,
                authorizedCompanyId);
            if (dto == null)
            {
                ShowNotFound();
                return;
            }

            pnlTicketContent.Visible = true;
            pnlNotFound.Visible = false;
            pnlTenantBadge.Visible = true;
            lblTenantBadge.Text = Enc(FormatTenantBadge(dto.CompanyName, dto.CompanyId));

            lblTicketNumber.Text = Enc("#" + dto.TicketNumber);
            lblTitle.Text = Enc(dto.Title);
            lblRequestType.Text = Enc(dto.RequestTypeName);
            lblRequester.Text = Enc(dto.RequesterName);
            lblAssignee.Text = Enc(dto.AssigneeName);
            lblCategory.Text = Enc(dto.CategoryName)
                + (string.IsNullOrEmpty(dto.SubCategoryName) ? "" : " > " + Enc(dto.SubCategoryName))
                + (string.IsNullOrEmpty(dto.ItemName) ? "" : " > " + Enc(dto.ItemName));
            lblBranch.Text = Enc(dto.BranchName);
            lblImpactUrgency.Text = Enc(dto.ImpactName) + " / " + Enc(dto.UrgencyName);
            lblCreatedOn.Text = dto.CreatedOn.ToString("dd-MMM-yyyy HH:mm");
            BindSlaClocks(dto.Id, dto.CompanyId);
            lblDescription.Text = Enc(string.IsNullOrEmpty(dto.Description)
                ? "(No description provided)"
                : dto.Description);

            pnlResolution.Visible = !string.IsNullOrEmpty(dto.ResolutionText);
            lblResolution.Text = Enc(dto.ResolutionText);
            pnlResolutionUpload.Visible = ResolutionAttachmentRules.CanShowUploadPanel(
                dto.StatusName,
                ResolutionAttachmentRules.IsAssignee(GetActorCode(), dto.AssigneeCode),
                dto.HasCurrentResolutionAttachment);
            if (pnlResolutionUpload.Visible)
            {
                Page.Form.Enctype = "multipart/form-data";
            }

            lblStatusBadge.Text = Enc(dto.StatusName);
            lblStatusBadge.CssClass = StatusCss(dto.StatusName);
            lblPriorityBadge.Text = Enc(dto.PriorityName);
            hfStatusName.Value = dto.StatusName ?? string.Empty;

            if (dto.CsatScore.HasValue)
            {
                pnlCsat.Visible = true;
                lblCsatScore.Text = dto.CsatScore.Value + " / 5";
                lblCsatFeedback.Text = Enc(string.IsNullOrEmpty(dto.CsatFeedback)
                    ? "(No feedback)"
                    : dto.CsatFeedback);
            }
            else
            {
                pnlCsat.Visible = false;
            }

            ddlTargetStatus.Items.Clear();
            ddlTargetStatus.AppendDataBoundItems = true;
            ddlTargetStatus.Items.Add(new ListItem("-- Select Action --", string.Empty));
            foreach (var status in dto.AvailableStatuses)
            {
                // R9: Resolved → In Progress is labeled Reopen for the requester.
                var actionLabel = TicketActionPolicy.ActionDisplayName(dto.StatusName, status.Name);
                ddlTargetStatus.Items.Add(new ListItem(actionLabel, status.Id.ToString()));
            }

            divResolution.Visible = true;
            divHoldClass.Visible = true;
            txtResolution.Text = string.Empty;
            ddlHoldClass.SelectedIndex = 0;

            BindAgentDropdown(dto);
            BindPriorityDropdown();

            var hasStatusActions = dto.AvailableStatuses != null && dto.AvailableStatuses.Count > 0;
            pnlStatusAction.Visible = hasStatusActions;
            pnlAssigneeTools.Visible = dto.CanProcess || dto.CanGroupAssign;
            pnlTakeOwnership.Visible = dto.CanTakeOwnership;
            pnlWorkActions.Visible = hasStatusActions || dto.CanProcess || dto.CanTakeOwnership || dto.CanGroupAssign;
            pnlApprovalActions.Visible = dto.CanApprove || dto.CanReject;
            btnApprove.Visible = dto.CanApprove;
            btnReject.Visible = dto.CanReject;
            txtRejectionReason.Visible = dto.CanReject;
            pnlActions.Visible = pnlWorkActions.Visible || pnlApprovalActions.Visible;
            pnlChatCompose.Visible = dto.CanComment;
            txtComment.Visible = dto.CanComment;
            btnAddComment.Visible = dto.CanComment;
            chkInternal.Visible = dto.CanAddInternalNote;
            if (!dto.CanAddInternalNote)
            {
                chkInternal.Checked = false;
            }

            _requesterCode = dto.RequesterCode ?? string.Empty;
            var comments = (dto.Comments ?? new List<TicketCommentDto>())
                .OrderBy(c => c.CreatedOn)
                .ThenBy(c => c.Id)
                .ToList();
            pnlChatEmpty.Visible = comments.Count == 0;
            lblChatCount.Text = comments.Count == 0 ? string.Empty : comments.Count.ToString();
            rptComments.DataSource = comments;
            rptComments.DataBind();
            var mail = dto.MailLog ?? new List<TicketMailLogDto>();
            pnlMailEmpty.Visible = mail.Count == 0;
            lblMailEmpty.Text = dto.MailLogShowsAll
                ? "No mail has been queued for this ticket."
                : "No mail has been queued in your name.";
            lblMailScope.Text = dto.MailLogShowsAll
                ? "Every notice queued for this ticket. The address shown is the queued address. Pending means the row is still waiting for the mail worker."
                : "Notices queued in your name. The address shown is the queued address. Pending means the row is still waiting for the mail worker.";
            lblMailCount.Text = mail.Count == 0 ? string.Empty : mail.Count.ToString();
            rptMail.DataSource = mail;
            rptMail.DataBind();
            var approvals = dto.Approvals ?? new List<TicketApprovalDto>();
            rptApprovals.Visible = approvals.Count > 0;
            rptApprovals.DataSource = approvals;
            rptApprovals.DataBind();
            gvAudit.DataSource = dto.AuditHistory;
            gvAudit.DataBind();

            var attachments = dto.Attachments ?? new System.Collections.Generic.List<TicketAttachmentDto>();
            lblNoAttachments.Visible = attachments.Count == 0;
            rptAttachments.DataSource = attachments;
            rptAttachments.DataBind();
            ShowPendingAttachmentFailures(ticketId);

            hfRowVersion.Value = dto.RowVersion != null
                ? Convert.ToBase64String(dto.RowVersion)
                : string.Empty;
        }

        private static string FormatTenantBadge(string companyName, int? companyId)
        {
            if (!string.IsNullOrWhiteSpace(companyName))
            {
                return companyName.Trim();
            }

            if (companyId.HasValue)
            {
                return "Company " + companyId.Value;
            }

            return "Tenant not recorded";
        }

        private void BindAgentDropdown(TicketDetailDto dto)
        {
            ddlReassignTo.Items.Clear();
            ddlReassignTo.AppendDataBoundItems = true;
            ddlReassignTo.Items.Add(new ListItem("-- Select Agent --", string.Empty));

            var listService = new TicketListService();
            if (dto != null
                && dto.SupportGroupId.HasValue
                && dto.CompanyId.HasValue)
            {
                // R6: group-scoped tickets offer active group members only.
                ddlReassignTo.DataSource = listService.GetGroupActiveMembers(
                    dto.SupportGroupId.Value, dto.CompanyId.Value);
            }
            else
            {
                ddlReassignTo.DataSource = listService.GetActiveAgents(GetActorCode());
            }

            ddlReassignTo.DataTextField = "EmployeeName";
            ddlReassignTo.DataValueField = "EmployeeCode";
            ddlReassignTo.DataBind();
        }

        private void BindPriorityDropdown()
        {
            ddlOverridePriority.Items.Clear();
            ddlOverridePriority.AppendDataBoundItems = true;
            ddlOverridePriority.Items.Add(new ListItem("-- Select Priority --", string.Empty));
            ddlOverridePriority.DataSource = new TicketListService().GetActivePriorities();
            ddlOverridePriority.DataTextField = "Name";
            ddlOverridePriority.DataValueField = "Id";
            ddlOverridePriority.DataBind();
        }

        private static string Enc(string value)
        {
            return System.Web.HttpUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string StatusCss(string statusName)
        {
            switch (statusName)
            {
                case "New":
                    return "badge-status badge-queue";
                case "In Progress":
                    return "badge-status badge-progress";
                case "Resolved":
                    return "badge-status badge-resolved";
                case "Closed":
                    return "badge-status badge-closed";
                case "Pending Approval":
                    return "badge-status badge-pending";
                case "On Hold":
                    return "badge-status badge-hold";
                case "Cancelled":
                case "Rejected":
                    return "badge-status badge-cancelled";
                default:
                    return "badge-status";
            }
        }

        private string GetActorCode()
        {
            return Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : string.Empty;
        }

        private bool TryGetTicketId(out int ticketId)
        {
            if (int.TryParse(hfTicketId.Value, out ticketId) && ticketId > 0)
            {
                return true;
            }

            ShowMessage("Invalid ticket request. Reload the ticket and try again.", false);
            return false;
        }

        private byte[] GetRowVersion()
        {
            if (string.IsNullOrWhiteSpace(hfRowVersion.Value))
            {
                return null;
            }

            try
            {
                return Convert.FromBase64String(hfRowVersion.Value);
            }
            catch
            {
                return null;
            }
        }

        private void ApplyResult(TicketUpdateResult result, int ticketId, string successMessage)
        {
            if (result.Success)
            {
                ShowMessage(successMessage, true);
                LoadTicket(ticketId);
            }
            else
            {
                ShowMessage(result.Error, false);
            }
        }

        private void ShowPendingAttachmentFailures(int ticketId)
        {
            var notice = Session[ItsmAttachmentFeedback.FailureSessionKey] as AttachmentFailureNotice;
            if (notice == null || notice.TicketId != ticketId || notice.Failures == null)
            {
                return;
            }

            Session.Remove(ItsmAttachmentFeedback.FailureSessionKey);
            if (notice.Failures.Count == 0)
            {
                return;
            }

            var parts = new System.Collections.Generic.List<string>();
            foreach (var failure in notice.Failures)
            {
                var name = string.IsNullOrWhiteSpace(failure.FileName) ? "attachment" : failure.FileName;
                var reason = string.IsNullOrWhiteSpace(failure.Reason)
                    ? "The file could not be saved."
                    : failure.Reason;
                parts.Add(name + ": " + reason);
            }

            ShowMessage(string.Join(" | ", parts), false);
        }

        private void BindSlaClocks(int ticketId, int? companyId)
        {
            lblSlaResponse.Text = "—";
            lblSlaResolution.Text = "—";
            if (!companyId.HasValue || companyId.Value <= 0)
            {
                return;
            }

            // Page-load monitor pass (background scheduler still deferred).
            new SlaMonitorService().RunMonitorPass(companyId.Value);

            // Product TAT: Closure = Assigned→Closed; Resolution = In Progress→Resolved.
            // Calculated via TicketTatRules; does not overwrite TicketSlaClock history.
            var tat = new TicketTatService().MeasureForTicket(ticketId, companyId.Value);
            var closureText = FormatClosureTat(tat);
            var resolutionText = FormatResolutionTat(tat);

            // Append live SLA clock state (due / pause / stop). Stopped clocks
            // are displayed but never rewritten by TAT measurement.
            var clocks = new SlaClockService().GetClocksForTicket(ticketId, companyId.Value);
            foreach (var clock in clocks)
            {
                var suffix = FormatSlaClock(clock);
                if (string.IsNullOrWhiteSpace(suffix))
                {
                    continue;
                }

                if (string.Equals(clock.MetricCode, "Response", StringComparison.OrdinalIgnoreCase))
                {
                    closureText = closureText + "\nSLA " + suffix;
                }
                else if (string.Equals(clock.MetricCode, "Resolution", StringComparison.OrdinalIgnoreCase))
                {
                    resolutionText = resolutionText + "\nSLA " + suffix;
                }
            }

            lblSlaResponse.Text = Enc(closureText);
            lblSlaResolution.Text = Enc(resolutionText);

            if (clocks.Count == 0 && (tat == null || !tat.AssignmentStart.HasValue))
            {
                if (closureText == "—" || closureText == "Not assigned yet")
                {
                    lblSlaResponse.Text = Enc(
                        closureText == "Not assigned yet"
                            ? closureText
                            : "No SLA policy was in force when this ticket was opened.");
                }
            }
        }

        private static string FormatClosureTat(TicketTatMeasurement tat)
        {
            if (tat == null)
            {
                return "—";
            }

            if (!tat.AssignmentStart.HasValue)
            {
                return "Not assigned yet";
            }

            if (!tat.ClosedOn.HasValue)
            {
                return "Assigned " + tat.AssignmentStart.Value.ToString("dd-MMM-yyyy HH:mm")
                    + " · awaiting Closed";
            }

            if (!tat.ClosureBusinessHours.HasValue)
            {
                return "Assigned " + tat.AssignmentStart.Value.ToString("dd-MMM-yyyy HH:mm")
                    + " → Closed " + tat.ClosedOn.Value.ToString("dd-MMM-yyyy HH:mm");
            }

            return FormatBusinessHours(tat.ClosureBusinessHours.Value) + " business hours"
                + "\nAssigned " + tat.AssignmentStart.Value.ToString("dd-MMM-yyyy HH:mm")
                + " → Closed " + tat.ClosedOn.Value.ToString("dd-MMM-yyyy HH:mm");
        }

        private static string FormatResolutionTat(TicketTatMeasurement tat)
        {
            if (tat == null)
            {
                return "—";
            }

            if (!tat.ProcessingStart.HasValue)
            {
                return "Processing not started";
            }

            if (!tat.ResolvedOn.HasValue)
            {
                return "In Progress " + tat.ProcessingStart.Value.ToString("dd-MMM-yyyy HH:mm")
                    + " · awaiting Resolved";
            }

            if (!tat.ResolutionBusinessHours.HasValue)
            {
                return "In Progress " + tat.ProcessingStart.Value.ToString("dd-MMM-yyyy HH:mm")
                    + " → Resolved " + tat.ResolvedOn.Value.ToString("dd-MMM-yyyy HH:mm");
            }

            return FormatBusinessHours(tat.ResolutionBusinessHours.Value) + " business hours"
                + "\nIn Progress " + tat.ProcessingStart.Value.ToString("dd-MMM-yyyy HH:mm")
                + " → Resolved " + tat.ResolvedOn.Value.ToString("dd-MMM-yyyy HH:mm");
        }

        private static string FormatSlaClock(TicketSlaClockDto clock)
        {
            if (clock == null)
            {
                return "—";
            }

            var lines = new List<string> { DescribeSlaState(clock) };
            lines.Add("Due " + clock.TargetDue.ToString("dd-MMM-yyyy HH:mm"));
            if (!clock.StoppedAt.HasValue
                && !clock.PausedAt.HasValue
                && clock.RemainingBusinessHours.HasValue)
            {
                lines.Add(FormatBusinessHours(clock.RemainingBusinessHours.Value) + " business hours left");
            }

            if (clock.WarningDue.HasValue && !clock.StoppedAt.HasValue)
            {
                lines.Add("Warning " + clock.WarningDue.Value.ToString("dd-MMM-yyyy HH:mm"));
            }

            if (clock.PausedAt.HasValue)
            {
                lines.Add("Paused " + clock.PausedAt.Value.ToString("dd-MMM-yyyy HH:mm"));
            }

            if (clock.StoppedAt.HasValue)
            {
                var reason = FriendlyStopReason(clock.StopReason);
                lines.Add("Stopped " + clock.StoppedAt.Value.ToString("dd-MMM-yyyy HH:mm")
                    + (reason.Length == 0 ? "" : " · " + reason));
            }

            return string.Join("\n", lines);
        }

        private static string DescribeSlaState(TicketSlaClockDto clock)
        {
            if (clock.StoppedAt.HasValue)
            {
                if (string.Equals(clock.StopReason, SlaClockService.StopReasonResolved, StringComparison.OrdinalIgnoreCase))
                {
                    return "Resolved";
                }

                if (string.Equals(clock.StopReason, SlaClockService.StopReasonResponseEvent, StringComparison.OrdinalIgnoreCase))
                {
                    return "Response recorded";
                }

                return "Stopped";
            }

            if (clock.PausedAt.HasValue)
            {
                return "Paused";
            }

            if (string.Equals(clock.BreachState, "Breached", StringComparison.OrdinalIgnoreCase))
            {
                return "Breached";
            }

            if (string.Equals(clock.BreachState, "Warning", StringComparison.OrdinalIgnoreCase))
            {
                return "At risk";
            }

            return "On track";
        }

        private static string FriendlyStopReason(string stopReason)
        {
            if (string.Equals(stopReason, SlaClockService.StopReasonResolved, StringComparison.OrdinalIgnoreCase))
            {
                return "resolved";
            }

            if (string.Equals(stopReason, SlaClockService.StopReasonResponseEvent, StringComparison.OrdinalIgnoreCase))
            {
                return "response recorded";
            }

            return stopReason ?? string.Empty;
        }

        private static string FormatBusinessHours(double hours)
        {
            if (hours <= 0)
            {
                return "0";
            }

            return hours.ToString("0.#");
        }

        protected string MailTiming(object sentOnText, object errorMessage)
        {
            var sent = Convert.ToString(sentOnText);
            var error = Convert.ToString(errorMessage);
            var timing = string.Empty;
            if (!string.IsNullOrWhiteSpace(sent))
            {
                timing = "Sent " + sent.Trim();
            }

            if (!string.IsNullOrWhiteSpace(error))
            {
                if (timing.Length > 0)
                {
                    timing += " · ";
                }

                timing += error.Trim();
            }

            return timing;
        }

        protected bool IsRequesterMessage(object createdByCode)
        {
            return !string.IsNullOrEmpty(_requesterCode)
                && string.Equals(Convert.ToString(createdByCode), _requesterCode, StringComparison.OrdinalIgnoreCase);
        }

        protected string CommentRoleLabel(object createdByCode, object isInternal)
        {
            if (isInternal is bool && (bool)isInternal)
            {
                return "Internal note";
            }

            return IsRequesterMessage(createdByCode) ? "Requester" : "Agent";
        }

        protected string AttachmentFileUrl(object id, bool inline)
        {
            var url = ResolveUrl("~/ITSM/UI/DownloadAttachment.ashx?id=" + id);
            return inline ? url + "&inline=1" : url;
        }

        protected string AttachmentPreviewMarkup(object id, object fileName)
        {
            var name = Convert.ToString(fileName) ?? string.Empty;
            if (!AttachmentAccessRules.IsImageFile(name))
            {
                var icon = AttachmentAccessRules.IsPdfFile(name) ? "fa-file-pdf-o" : "fa-file-o";
                return "<div class=\"attach-fileicon\"><i class=\"fa " + icon + "\"></i></div>";
            }

            var url = AttachmentFileUrl(id, true);
            var script = "return itsmOpenAttachment("
                + JsString(url) + "," + JsString(name) + "," + JsString("image") + ");";
            return "<button type=\"button\" class=\"attach-thumb-btn\" onclick=\""
                + HttpUtility.HtmlAttributeEncode(script) + "\">"
                + "<img class=\"attach-thumb\" alt=\"\" src=\""
                + HttpUtility.HtmlAttributeEncode(url)
                + "\" /></button>";
        }

        protected string AttachmentOpenButton(object id, object fileName)
        {
            var name = Convert.ToString(fileName) ?? string.Empty;
            if (!AttachmentAccessRules.CanPreviewInline(name))
            {
                return string.Empty;
            }

            var kind = AttachmentAccessRules.IsImageFile(name) ? "image" : "pdf";
            var script = "return itsmOpenAttachment("
                + JsString(AttachmentFileUrl(id, true)) + ","
                + JsString(name) + ","
                + JsString(kind) + ");";
            return "<button type=\"button\" class=\"btn btn-primary btn-xs\" onclick=\""
                + HttpUtility.HtmlAttributeEncode(script) + "\">View</button>";
        }

        private static string JsString(string value)
        {
            var builder = new StringBuilder();
            builder.Append('"');
            if (value != null)
            {
                foreach (var ch in value)
                {
                    if (ch == '\\' || ch == '"')
                    {
                        builder.Append('\\');
                        builder.Append(ch);
                    }
                    else if (ch == '<' )
                    {
                        builder.Append("\\u003c");
                    }
                    else if (ch != '\r' && ch != '\n')
                    {
                        builder.Append(ch);
                    }
                }
            }

            builder.Append('"');
            return builder.ToString();
        }

        private void OpenConversation()
        {
            ClientScript.RegisterStartupScript(
                GetType(),
                "ItsmOpenConversation",
                "itsmToggleChat(true);",
                true);
        }

        private void ShowNotFound()
        {
            pnlNotFound.Visible = true;
            pnlTicketContent.Visible = false;
            pnlTenantBadge.Visible = false;
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = Enc(message);
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
