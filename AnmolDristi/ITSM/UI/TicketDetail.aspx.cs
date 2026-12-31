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
// When: 2026-12-23
// What: Opening the page applies the 72-hour auto-close to an overdue
//       Resolved ticket (TicketClosureService.CloseIfDue, scheduled-job
//       actor). Page messages show in the ItsmDialog modal. While Resolved
//       the assignee may add further resolution notes (audit-backed, 1000
//       characters each) together with resolution files.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Script.Services;
using System.Web.Services;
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
                Response.Redirect("~/login.aspx?app=itsm", true);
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

        protected void btnRefreshTicket_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                ShowNotFound();
                return;
            }

            LoadTicket(ticketId);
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

            ApplyResult(result, ticketId, "Action executed successfully.");
        }

        protected void btnExportPng_Click(object sender, EventArgs e)
        {
            SendShareExport(false);
        }

        protected void btnExportPdf_Click(object sender, EventArgs e)
        {
            SendShareExport(true);
        }

        protected void btnUploadResolution_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var incoming = ReadResolutionAttachments();
            var note = txtResolutionNote.Text == null ? string.Empty : txtResolutionNote.Text.Trim();
            if (note.Length == 0 && incoming.Count == 0)
            {
                LoadTicket(ticketId);
                ShowMessage("Enter a resolution note or choose a file to add.", false);
                return;
            }

            var noteAdded = false;
            if (note.Length > 0)
            {
                var noteResult = new TicketUpdateService().AddResolutionNote(
                    ticketId,
                    note,
                    GetActorCode(),
                    GetRowVersion());
                if (!noteResult.Success)
                {
                    // Keep the typed note so it is not lost; files are not stored either.
                    LoadTicket(ticketId);
                    ShowMessage(noteResult.Error, false);
                    return;
                }

                noteAdded = true;
                txtResolutionNote.Text = string.Empty;
            }

            if (incoming.Count == 0)
            {
                LoadTicket(ticketId);
                ShowMessage("Resolution note added.", true);
                return;
            }

            var failures = new TicketAttachmentService().SaveResolutionFile(
                ticketId,
                GetActorCode(),
                Server.MapPath("~/UploadedFiles/ITSM"),
                incoming);
            if (failures.Count > 0)
            {
                Session[ItsmAttachmentFeedback.FailureSessionKey] =
                    new AttachmentFailureNotice
                    {
                        TicketId = ticketId,
                        Failures = failures
                    };
                if (noteAdded)
                {
                    ShowMessage("Resolution note added.", true);
                }

                LoadTicket(ticketId);
                return;
            }

            LoadTicket(ticketId);
            ShowMessage(
                (noteAdded ? "Resolution note added. " : string.Empty)
                + (incoming.Count == 1 ? "Resolution file stored." : "Resolution files stored."),
                true);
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

        protected void btnUpdateImpactUrgency_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(ddlImpact.SelectedValue)
                || string.IsNullOrWhiteSpace(ddlUrgency.SelectedValue))
            {
                ShowMessage("Select both Impact and Urgency.", false);
                return;
            }

            int ticketId;
            int impactId;
            int urgencyId;
            if (!TryGetTicketId(out ticketId)
                || !int.TryParse(ddlImpact.SelectedValue, out impactId)
                || !int.TryParse(ddlUrgency.SelectedValue, out urgencyId))
            {
                return;
            }

            var result = new TicketUpdateService().UpdateImpactUrgency(
                ticketId,
                impactId,
                urgencyId,
                GetActorCode(),
                txtImpactUrgencyReason.Text,
                GetRowVersion());

            if (result.Success)
            {
                txtImpactUrgencyReason.Text = string.Empty;
            }

            ApplyResult(result, ticketId, "Impact and Urgency updated. Audit Trail recorded the change.");
        }

        protected void btnUpdateCategory_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(ddlTaxonomyParent.SelectedValue)
                || string.IsNullOrWhiteSpace(ddlTaxonomyCategory.SelectedValue))
            {
                ShowMessage("Select Parent Category and Category.", false);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtCategoryReason.Text))
            {
                ShowMessage("Enter a reason for the category change.", false);
                return;
            }

            int ticketId;
            int parentId;
            int categoryId;
            if (!TryGetTicketId(out ticketId)
                || !int.TryParse(ddlTaxonomyParent.SelectedValue, out parentId)
                || !int.TryParse(ddlTaxonomyCategory.SelectedValue, out categoryId))
            {
                return;
            }

            int? itemId = null;
            int parsedItemId;
            if (!string.IsNullOrWhiteSpace(ddlTaxonomySubCategory.SelectedValue)
                && int.TryParse(ddlTaxonomySubCategory.SelectedValue, out parsedItemId)
                && parsedItemId > 0)
            {
                itemId = parsedItemId;
            }

            var result = new TicketUpdateService().UpdateCategory(
                ticketId,
                parentId,
                categoryId,
                itemId,
                GetActorCode(),
                txtCategoryReason.Text,
                GetRowVersion());

            if (result.Success)
            {
                txtCategoryReason.Text = string.Empty;
            }

            ApplyResult(result, ticketId, "Category updated. Audit Trail recorded the change.");
        }

        protected void ddlTaxonomyParent_SelectedIndexChanged(object sender, EventArgs e)
        {
            int parentId;
            int.TryParse(ddlTaxonomyParent.SelectedValue, out parentId);
            BindTaxonomyDropdowns(TaxonomyRequestTypeId, parentId, 0, null);
        }

        protected void ddlTaxonomyCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            int parentId;
            int categoryId;
            int.TryParse(ddlTaxonomyParent.SelectedValue, out parentId);
            int.TryParse(ddlTaxonomyCategory.SelectedValue, out categoryId);
            BindTaxonomyDropdowns(TaxonomyRequestTypeId, parentId, categoryId, null);
        }

        private int TaxonomyRequestTypeId
        {
            get
            {
                var value = ViewState["TaxonomyRequestTypeId"];
                return value is int ? (int)value : 0;
            }
            set { ViewState["TaxonomyRequestTypeId"] = value; }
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

        protected void btnRestartWorkflow_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            if (!HasPermission(WorkflowRetriggerRules.ManagePermission))
            {
                ShowMessage("You do not have permission to re-trigger the approval workflow.", false);
                LoadTicket(ticketId);
                return;
            }

            var result = new WorkflowRetriggerService().RestartFlow(
                ticketId,
                GetActorCode(),
                txtRetriggerReason.Text,
                GetRowVersion());
            if (result.Success)
            {
                txtRetriggerReason.Text = string.Empty;
            }

            ApplyResult(
                result,
                ticketId,
                "The approval workflow was restarted from step one. Approval requests were queued for the approvers.");
        }

        protected void btnRerouteStep_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            if (!HasPermission(WorkflowRetriggerRules.ManagePermission))
            {
                ShowMessage("You do not have permission to re-trigger the approval workflow.", false);
                LoadTicket(ticketId);
                return;
            }

            int approvalId;
            if (!int.TryParse(ddlRerouteStep.SelectedValue, out approvalId) || approvalId <= 0)
            {
                ShowMessage("Choose the pending approval step to re-route.", false);
                return;
            }

            var result = new WorkflowRetriggerService().RerouteStep(
                ticketId,
                approvalId,
                pickRerouteApprover.SelectedCode,
                GetActorCode(),
                txtRetriggerReason.Text,
                GetRowVersion());
            if (result.Success)
            {
                txtRetriggerReason.Text = string.Empty;
                pickRerouteApprover.Clear();
            }

            ApplyResult(
                result,
                ticketId,
                "The approval step was re-routed. The approval request was queued for the new approver.");
        }

        /// <summary>
        /// ITSM Admin re-trigger card: shown only with the permission, while the
        /// ticket is New or Pending Approval and nothing has been approved.
        /// </summary>
        private void BindWorkflowRetrigger(TicketDetailDto dto)
        {
            pnlWorkflowRetrigger.Visible = false;
            if (!HasPermission(WorkflowRetriggerRules.ManagePermission))
            {
                return;
            }

            var approvals = dto.Approvals ?? new List<TicketApprovalDto>();
            if (WorkflowRetriggerRules.EligibilityRefusal(
                    dto.StatusName,
                    dto.IsTerminal,
                    approvals.Select(a => a.ApprovalStatus)) != null)
            {
                return;
            }

            var preview = new WorkflowRetriggerService().PreviewRestart(dto.Id, GetActorCode());
            if (preview.Refusal != null)
            {
                return;
            }

            pnlWorkflowRetrigger.Visible = true;
            litRetriggerCurrent.Text = RetriggerStepsMarkup(preview.CurrentPending, "No approval step is pending.");
            litRetriggerPlanned.Text = preview.RestartRefusal != null
                ? "<p class=\"text-danger\" style=\"margin:0;\">" + Enc(preview.RestartRefusal) + "</p>"
                : RetriggerStepsMarkup(preview.Planned, "No approval step.");
            btnRestartWorkflow.Enabled = preview.RestartRefusal == null;

            var notes = new StringBuilder();
            if (preview.Notes.Count > 0)
            {
                notes.Append("<ul class=\"retrigger-notes\">");
                for (var i = 0; i < preview.Notes.Count; i++)
                {
                    notes.Append("<li>").Append(Enc(preview.Notes[i])).Append("</li>");
                }

                notes.Append("</ul>");
            }

            litRetriggerNotes.Text = notes.ToString();

            ddlRerouteStep.Items.Clear();
            for (var i = 0; i < preview.CurrentPending.Count; i++)
            {
                var step = preview.CurrentPending[i];
                ddlRerouteStep.Items.Add(new ListItem(
                    step.LevelLabel + " - " + AuditTrailDisplay.ActorLabel(step.ApproverName, step.ApproverCode),
                    step.ApprovalId.ToString(CultureInfo.InvariantCulture)));
            }

            pnlRerouteStep.Visible = preview.CurrentPending.Count > 0;
        }

        private static string RetriggerStepsMarkup(List<WorkflowRetriggerStep> steps, string emptyText)
        {
            if (steps == null || steps.Count == 0)
            {
                return "<p style=\"margin:0;\">" + Enc(emptyText) + "</p>";
            }

            var html = new StringBuilder("<ol class=\"retrigger-steps\">");
            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                html.Append("<li><strong>").Append(Enc(step.LevelLabel)).Append("</strong>: ")
                    .Append(Enc(AuditTrailDisplay.ActorLabel(step.ApproverName, step.ApproverCode)))
                    .Append("<br /><span class=\"retrigger-email\">")
                    .Append(Enc(string.IsNullOrWhiteSpace(step.ApproverEmail)
                        ? "No email in the employee master"
                        : step.ApproverEmail.Trim()))
                    .Append("</span></li>");
            }

            html.Append("</ol>");
            return html.ToString();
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

            // Only after the access check above: a viewer who cannot see the
            // ticket must not be able to trigger a write on it.
            if (CloseIfAutoCloseDue(dto))
            {
                dto = new TicketDetailService().GetTicketDetail(
                    ticketId,
                    GetActorCode(),
                    hasTicketViewPermission,
                    authorizedCompanyId);
                if (dto == null)
                {
                    ShowNotFound();
                    return;
                }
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
            BindProfilePanels(dto);
            lblCategory.Text = Enc(dto.CategoryName)
                + (string.IsNullOrEmpty(dto.SubCategoryName) ? "" : " > " + Enc(dto.SubCategoryName))
                + (string.IsNullOrEmpty(dto.ItemName) ? "" : " > " + Enc(dto.ItemName));
            // Lists still use the home branch. New SLA clocks use the service
            // branch when it is set, otherwise the home branch.
            lblBranch.Text = string.IsNullOrEmpty(dto.ServiceBranchName)
                ? Enc(dto.BranchName)
                : "Home: " + Enc(dto.BranchName) + "<br />Service: " + Enc(dto.ServiceBranchName);
            lblImpactBadge.Text = "Impact " + Enc(Fact(dto.ImpactName));
            lblImpactBadge.CssClass = FactClass(dto.ImpactName);
            lblUrgencyBadge.Text = "Urgency " + Enc(Fact(dto.UrgencyName));
            lblUrgencyBadge.CssClass = FactClass(dto.UrgencyName);
            lblImpactUrgency.Text = Enc(Fact(dto.ImpactName));
            lblImpactUrgency.CssClass = "fact-value fact-" + FactTone(dto.ImpactName);
            lblUrgency.Text = Enc(Fact(dto.UrgencyName));
            lblUrgency.CssClass = "fact-value fact-" + FactTone(dto.UrgencyName);
            lblCreatedOn.Text = dto.CreatedOn.ToString("dd-MMM-yyyy HH:mm");
            BindSlaClocks(dto.Id, dto.CompanyId, dto.CreatedOn, dto.StatusName, dto.AuditHistory, dto.RequestTypeCode);
            lblDescription.Text = Enc(string.IsNullOrEmpty(dto.Description)
                ? "(No description provided)"
                : dto.Description);

            pnlResolution.Visible = !string.IsNullOrEmpty(dto.ResolutionText);
            lblResolution.Text = Enc(dto.ResolutionText);
            var resolutionNotes = (dto.AuditHistory ?? new List<TicketAuditLogDto>())
                .Where(a => string.Equals(a.ActionType, ResolutionAttachmentRules.NoteAuditActionType, StringComparison.Ordinal)
                    && dto.ResolvedOn.HasValue
                    && a.ActionedOn >= dto.ResolvedOn.Value)
                .OrderBy(a => a.ActionedOn)
                .ToList();
            rptResolutionNotes.DataSource = resolutionNotes;
            rptResolutionNotes.DataBind();
            rptResolutionNotes.Visible = resolutionNotes.Count > 0;
            pnlResolutionUpload.Visible = ResolutionAttachmentRules.CanShowUploadPanel(
                dto.StatusName,
                ResolutionAttachmentRules.IsAssignee(GetActorCode(), dto.AssigneeCode));
            if (pnlResolutionUpload.Visible)
            {
                Page.Form.Enctype = "multipart/form-data";
            }

            lblStatusBadge.Text = Enc(dto.StatusName);
            lblStatusBadge.CssClass = StatusCss(dto.StatusName);
            lblPriorityBadge.Text = Enc(dto.PriorityName);
            lblPriorityBadge.CssClass = PriorityCss(dto.PriorityName);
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
            TaxonomyRequestTypeId = dto.RequestTypeId;
            BindTaxonomyDropdowns(dto.RequestTypeId, dto.CategoryId, dto.SubCategoryId, dto.ItemId);
            ShowTaxonomyHint(dto);
            BindImpactUrgencyDropdowns(dto);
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
            lblApprovalGate.Visible = false;
            if (string.Equals(dto.StatusName, "Pending Approval", StringComparison.OrdinalIgnoreCase))
            {
                pnlTakeOwnership.Visible = false;
                pnlAssigneeTools.Visible = false;
                pnlWorkActions.Visible = pnlStatusAction.Visible;
                lblApprovalGate.Visible = true;
                lblApprovalGate.Text = ApprovalGateText(dto, pnlStatusAction.Visible);
            }
            BindWorkflowRetrigger(dto);
            pnlActions.Visible = pnlWorkActions.Visible || pnlApprovalActions.Visible || lblApprovalGate.Visible
                || pnlWorkflowRetrigger.Visible;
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
            var steps = dto.MailSteps ?? new List<TicketMailStepDto>();
            var noticeCount = 0;
            for (var i = 0; i < steps.Count; i++)
            {
                if (steps[i].Notices != null)
                {
                    noticeCount += steps[i].Notices.Count;
                }
            }

            pnlMailEmpty.Visible = noticeCount == 0;
            lblMailEmpty.Text = "No mail has been queued for this ticket.";
            lblMailScope.Text = "Notices grouped by the notification matrix. Each card keeps the queued address and delivery status. Resend reuses only the subject and body; you choose To, CC, and BCC. Resend ignores the Off matrix.";
            lblMailCount.Text = noticeCount == 0 ? string.Empty : noticeCount.ToString();
            rptMailSteps.DataSource = steps;
            rptMailSteps.DataBind();
            var approvals = dto.Approvals ?? new List<TicketApprovalDto>();
            ApplyApprovalGaps(approvals);
            rptApprovals.Visible = approvals.Count > 0;
            rptApprovals.DataSource = approvals;
            rptApprovals.DataBind();
            ApplyAuditGaps(dto.AuditHistory);
            gvAudit.DataSource = dto.AuditHistory;
            gvAudit.DataBind();

            var attachments = dto.Attachments ?? new System.Collections.Generic.List<TicketAttachmentDto>();
            lblNoAttachments.Visible = attachments.Count == 0;
            rptAttachments.DataSource = attachments;
            rptAttachments.DataBind();
            ShowPendingAttachmentFailures(ticketId);
            var pairSideBySide = attachments.Count <= 2 && approvals.Count <= 3;
            pnlFilesApprovalsPair.CssClass = pairSideBySide
                ? "detail-pair is-side"
                : "detail-pair is-stack";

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
            var pickerGroupId = dto == null
                ? null
                : (dto.WorkingSupportGroupId.HasValue ? dto.WorkingSupportGroupId : dto.SupportGroupId);
            if (dto != null
                && pickerGroupId.HasValue
                && dto.CompanyId.HasValue)
            {
                // R6: group-scoped tickets offer active group members only.
                // HOD tickets also offer Team Leaders who have team members.
                ddlReassignTo.DataSource = listService.GetReassignTargets(
                    pickerGroupId.Value, dto.CompanyId.Value, GetActorCode(), dto.SupportGroupId);
            }
            else
            {
                ddlReassignTo.DataSource = listService.GetActiveAgents(GetActorCode());
            }

            ddlReassignTo.DataTextField = "EmployeeName";
            ddlReassignTo.DataValueField = "EmployeeCode";
            ddlReassignTo.DataBind();
            for (var i = 0; i < ddlReassignTo.Items.Count; i++)
            {
                var item = ddlReassignTo.Items[i];
                if (string.IsNullOrWhiteSpace(item.Value))
                {
                    continue;
                }

                item.Text = AuditTrailDisplay.ActorLabel(item.Text, item.Value);
            }
        }

        private static string ApprovalGateText(TicketDetailDto dto, bool canCancel)
        {
            if (dto.CanApprove)
            {
                return "Approve this request, or reject it with a reason. Status, ownership, reassignment, and priority stay closed until this approval is finished.";
            }

            if (dto.CanReject)
            {
                return "The reporting manager approves first. You can reject this ticket now. Approve opens after that approval. Status, ownership, reassignment, and priority stay closed until the ticket is approved or rejected.";
            }

            var waiting = WaitingApproverText(dto);
            var text = waiting
                + " Status, ownership, reassignment, and priority stay closed until the ticket is approved or rejected.";
            if (canCancel)
            {
                text += " You can still cancel the request.";
            }

            return text;
        }

        private static string WaitingApproverText(TicketDetailDto dto)
        {
            var rows = dto.Approvals ?? new List<TicketApprovalDto>();
            var manager = rows.FirstOrDefault(row =>
                string.Equals(row.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)
                && string.Equals(row.ApprovalLevel, "Manager", StringComparison.OrdinalIgnoreCase));
            var next = manager ?? rows.FirstOrDefault(row =>
                string.Equals(row.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(row.ApprovalLevel, "ItHead", StringComparison.OrdinalIgnoreCase)
                    || MasterDataApprovalRules.IsMasterOwnerLevel(row.ApprovalLevel)));
            if (next == null)
            {
                return "This ticket is waiting for approval.";
            }

            var role = string.Equals(next.ApprovalLevel, "ItHead", StringComparison.OrdinalIgnoreCase)
                ? "the IT Head"
                : MasterDataApprovalRules.IsMasterOwnerLevel(next.ApprovalLevel)
                    ? "the QA owner"
                    : "the reporting manager";
            var name = (next.ApproverName ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return "This ticket is waiting for " + role + ".";
            }

            return "This ticket is waiting for " + name + ", " + role + ".";
        }

        protected string ActingAsMarkup()
        {
            return AuditActorMarkup(CurrentEmployeeName, GetActorCode());
        }

        protected string AuditActorMarkup(object name, object code)
        {
            var actorName = (Convert.ToString(name) ?? string.Empty).Trim();
            var actorCode = (Convert.ToString(code) ?? string.Empty).Trim();
            if (actorName.Length == 0)
            {
                return "<span class=\"audit-code\">" + Enc(actorCode) + "</span>";
            }

            if (actorCode.Length == 0
                || string.Equals(actorName, actorCode, StringComparison.OrdinalIgnoreCase))
            {
                return "<span class=\"acting-name\">" + Enc(actorName) + "</span>";
            }

            return "<span class=\"acting-name\">" + Enc(actorName) + "</span>"
                + " <span class=\"audit-code\">" + Enc(actorCode) + "</span>";
        }

        protected string AuditGapMarkup(object gap)
        {
            var text = (Convert.ToString(gap) ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            return "<div class=\"audit-gap\">" + Enc(text) + " later</div>";
        }

        private static void ApplyAuditGaps(List<TicketAuditLogDto> history)
        {
            if (history == null)
            {
                return;
            }

            for (var i = 0; i < history.Count; i++)
            {
                history[i].GapText = i + 1 < history.Count
                    ? AuditTrailDisplay.GapLabel(history[i].ActionedOn, history[i + 1].ActionedOn)
                    : string.Empty;
            }
        }

        /// <summary>
        /// Wait from the previous live approver's action to this approver's
        /// action; blank until both have acted. Rows arrive in step order.
        /// </summary>
        private static void ApplyApprovalGaps(List<TicketApprovalDto> approvals)
        {
            if (approvals == null || approvals.Count == 0)
            {
                return;
            }

            var gaps = ApprovalHistoryDisplay.GapTexts(
                approvals,
                a => a.ApprovalStatus,
                a => a.ActionedOn);
            for (var i = 0; i < approvals.Count; i++)
            {
                approvals[i].GapText = gaps[i];
            }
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

        private void BindImpactUrgencyDropdowns(TicketDetailDto dto)
        {
            var master = new TicketMasterDataService();

            ddlImpact.Items.Clear();
            ddlImpact.AppendDataBoundItems = true;
            ddlImpact.Items.Add(new ListItem("-- Select Impact --", string.Empty));
            ddlImpact.DataSource = master.GetImpacts();
            ddlImpact.DataTextField = "Name";
            ddlImpact.DataValueField = "Id";
            ddlImpact.DataBind();
            if (dto != null && dto.ImpactId > 0)
            {
                var impactItem = ddlImpact.Items.FindByValue(dto.ImpactId.ToString());
                if (impactItem != null)
                {
                    ddlImpact.ClearSelection();
                    impactItem.Selected = true;
                }
            }

            ddlUrgency.Items.Clear();
            ddlUrgency.AppendDataBoundItems = true;
            ddlUrgency.Items.Add(new ListItem("-- Select Urgency --", string.Empty));
            ddlUrgency.DataSource = master.GetUrgencies();
            ddlUrgency.DataTextField = "Name";
            ddlUrgency.DataValueField = "Id";
            ddlUrgency.DataBind();
            if (dto != null && dto.UrgencyId > 0)
            {
                var urgencyItem = ddlUrgency.Items.FindByValue(dto.UrgencyId.ToString());
                if (urgencyItem != null)
                {
                    ddlUrgency.ClearSelection();
                    urgencyItem.Selected = true;
                }
            }
        }

        private const string DefaultProfilePhoto = "~/WebData/No_Image.jpg";
        private static readonly string[] ProfilePhotoExtensions = { ".jpg", ".jpeg", ".png" };

        // No employee photo store exists in the database. A photograph is
        // shown when a file named <EmployeeCode>.jpg/.jpeg/.png is placed in
        // ~/WebData/EmployeePhotos; otherwise the default profile picture.
        private string ResolveProfilePhotoUrl(string employeeCode)
        {
            var code = (employeeCode ?? string.Empty).Trim();
            var safe = code.Length > 0 && code.Length <= 50
                && code.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z')
                    || (c >= 'A' && c <= 'Z') || c == '-' || c == '_');
            if (safe)
            {
                foreach (var extension in ProfilePhotoExtensions)
                {
                    var virtualPath = "~/WebData/EmployeePhotos/" + code + extension;
                    if (System.IO.File.Exists(Server.MapPath(virtualPath)))
                    {
                        return ResolveUrl(virtualPath);
                    }
                }
            }

            return ResolveUrl(DefaultProfilePhoto);
        }

        // Fills the profile panels opened from the Assignee card (so the
        // requester sees the agent) and the Requester card (so the agent sees
        // the ticket creator). A card with no person gets no panel.
        private void BindProfilePanels(TicketDetailDto dto)
        {
            litProfilePanels.Text =
                BuildProfilePanel(dto.AssigneeCode, "assigneeProfileModal", "apTitleAssignee",
                    "Agent working on this ticket")
                + BuildProfilePanel(dto.RequesterCode, "requesterProfileModal", "apTitleRequester",
                    "Ticket requester");
        }

        private string BuildProfilePanel(string employeeCode, string modalId, string titleId, string eyebrow)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
            {
                return string.Empty;
            }

            var profile = new TicketDetailService().GetEmployeeProfile(employeeCode);
            if (profile == null)
            {
                return string.Empty;
            }

            var photo = ResolveProfilePhotoUrl(profile.EmployeeCode);
            var fallback = ResolveUrl(DefaultProfilePhoto);
            var name = Fact(profile.EmployeeName);
            var manager = string.IsNullOrWhiteSpace(profile.ReportingManagerName)
                ? "—"
                : Enc(profile.ReportingManagerName.Trim());
            var managerCode = string.IsNullOrWhiteSpace(profile.ReportingManagerCode)
                ? string.Empty
                : Enc(profile.ReportingManagerCode.Trim());

            var email = string.IsNullOrWhiteSpace(profile.Email) ? null : profile.Email.Trim();
            var mobile = string.IsNullOrWhiteSpace(profile.Mobile) ? null : profile.Mobile.Trim();
            var emailHtml = email == null
                ? "—"
                : "<a href=\"mailto:" + Enc(email) + "\">" + Enc(email) + "</a>";
            var mobileDigits = mobile == null
                ? null
                : new string(mobile.Where(c => (c >= '0' && c <= '9') || c == '+').ToArray());
            var mobileHtml = mobile == null
                ? "—"
                : (string.IsNullOrEmpty(mobileDigits)
                    ? Enc(mobile)
                    : "<a href=\"tel:" + Enc(mobileDigits) + "\">" + Enc(mobile) + "</a>");

            var html = new StringBuilder();
            html.Append("<div id=\"").Append(modalId).Append("\" class=\"ap-backdrop\" hidden=\"hidden\" role=\"dialog\" aria-modal=\"true\" aria-labelledby=\"")
                .Append(titleId).Append("\">");
            html.Append("<div class=\"ap-panel\">");
            html.Append("<button type=\"button\" class=\"ap-close\" aria-label=\"Close\">&times;</button>");
            html.Append("<div class=\"ap-head\">");
            html.Append("<img class=\"ap-photo\" src=\"").Append(Enc(photo)).Append("\" alt=\"Photograph of ")
                .Append(Enc(name)).Append("\" onerror=\"this.onerror=null;this.src='")
                .Append(Enc(fallback)).Append("';\" />");
            html.Append("<div><div class=\"ap-eyebrow\">").Append(Enc(eyebrow)).Append("</div>");
            html.Append("<h3 id=\"").Append(titleId).Append("\" class=\"ap-name\">").Append(Enc(name)).Append("</h3></div>");
            html.Append("</div>");
            html.Append("<dl class=\"ap-list\">");
            html.Append("<dt>Employee Code</dt><dd>").Append(Enc(Fact(profile.EmployeeCode))).Append("</dd>");
            html.Append("<dt>Email</dt><dd>").Append(emailHtml).Append("</dd>");
            html.Append("<dt>Mobile</dt><dd>").Append(mobileHtml).Append("</dd>");
            html.Append("<dt>Branch</dt><dd>").Append(Enc(Fact(profile.BranchName))).Append("</dd>");
            html.Append("<dt>Reporting Manager</dt><dd>").Append(manager)
                .Append(managerCode.Length > 0 ? " <span class=\"ap-code\">(" + managerCode + ")</span>" : string.Empty)
                .Append("</dd>");
            html.Append("</dl>");
            html.Append("</div></div>");
            return html.ToString();
        }

        private void ShowTaxonomyHint(TicketDetailDto dto)
        {
            var requestType = string.IsNullOrWhiteSpace(dto.RequestTypeName)
                ? "this request type"
                : dto.RequestTypeName.Trim();
            string hint = null;
            if (ddlTaxonomyParent.Items.Count <= 1)
            {
                hint = "No categories are available for " + requestType
                    + ". Ask the ITSM Admin to map categories to this request type.";
            }
            else
            {
                var itemMatches = !dto.ItemId.HasValue
                    || ddlTaxonomySubCategory.SelectedValue == dto.ItemId.Value.ToString();
                var currentListed = ddlTaxonomyParent.SelectedValue == dto.CategoryId.ToString()
                    && ddlTaxonomyCategory.SelectedValue == dto.SubCategoryId.ToString()
                    && itemMatches;
                if (!currentListed)
                {
                    var current = string.Join(" > ", new[] { dto.CategoryName, dto.SubCategoryName, dto.ItemName }
                        .Where(part => !string.IsNullOrWhiteSpace(part))
                        .Select(part => part.Trim()));
                    hint = "The current category"
                        + (current.Length > 0 ? " (" + current + ")" : string.Empty)
                        + " is not available for " + requestType
                        + ". Choose one of the categories listed for this request type.";
                }
            }

            lblTaxonomyHint.Text = hint == null ? string.Empty : Enc(hint);
            lblTaxonomyHint.Visible = hint != null;
        }

        private void BindTaxonomyDropdowns(int requestTypeId, int parentId, int categoryId, int? itemId)
        {
            var tree = new TicketMasterDataService().GetCategoryHierarchyForRequestType(requestTypeId);

            ddlTaxonomyParent.Items.Clear();
            ddlTaxonomyParent.Items.Add(new ListItem("-- Select Parent Category --", string.Empty));
            for (var i = 0; i < tree.Count; i++)
            {
                ddlTaxonomyParent.Items.Add(new ListItem(tree[i].Name, tree[i].Id.ToString()));
            }

            if (parentId > 0)
            {
                var parentItem = ddlTaxonomyParent.Items.FindByValue(parentId.ToString());
                if (parentItem != null)
                {
                    ddlTaxonomyParent.ClearSelection();
                    parentItem.Selected = true;
                }
                else
                {
                    parentId = 0;
                }
            }

            ddlTaxonomyCategory.Items.Clear();
            ddlTaxonomyCategory.Items.Add(new ListItem("-- Select Category --", string.Empty));
            TicketCategoryDto selectedParent = null;
            if (parentId > 0)
            {
                for (var i = 0; i < tree.Count; i++)
                {
                    if (tree[i].Id == parentId)
                    {
                        selectedParent = tree[i];
                        break;
                    }
                }
            }

            if (selectedParent != null && selectedParent.SubCategories != null)
            {
                for (var i = 0; i < selectedParent.SubCategories.Count; i++)
                {
                    var category = selectedParent.SubCategories[i];
                    ddlTaxonomyCategory.Items.Add(new ListItem(category.Name, category.Id.ToString()));
                }
            }

            if (categoryId > 0)
            {
                var categoryItem = ddlTaxonomyCategory.Items.FindByValue(categoryId.ToString());
                if (categoryItem != null)
                {
                    ddlTaxonomyCategory.ClearSelection();
                    categoryItem.Selected = true;
                }
                else
                {
                    categoryId = 0;
                }
            }

            ddlTaxonomySubCategory.Items.Clear();
            ddlTaxonomySubCategory.Items.Add(new ListItem("-- None --", string.Empty));
            TicketSubCategoryDto selectedCategory = null;
            if (selectedParent != null && selectedParent.SubCategories != null && categoryId > 0)
            {
                for (var i = 0; i < selectedParent.SubCategories.Count; i++)
                {
                    if (selectedParent.SubCategories[i].Id == categoryId)
                    {
                        selectedCategory = selectedParent.SubCategories[i];
                        break;
                    }
                }
            }

            if (selectedCategory != null && selectedCategory.Items != null)
            {
                for (var i = 0; i < selectedCategory.Items.Count; i++)
                {
                    var item = selectedCategory.Items[i];
                    ddlTaxonomySubCategory.Items.Add(new ListItem(item.Name, item.Id.ToString()));
                }
            }

            if (itemId.HasValue && itemId.Value > 0)
            {
                var subItem = ddlTaxonomySubCategory.Items.FindByValue(itemId.Value.ToString());
                if (subItem != null)
                {
                    ddlTaxonomySubCategory.ClearSelection();
                    subItem.Selected = true;
                }
            }
        }

        private static string Enc(string value)
        {
            return System.Web.HttpUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string Fact(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();
        }

        private static string FactTone(string value)
        {
            var text = value ?? string.Empty;
            if (text.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("critical", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf("halted", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "high";
            }

            if (text.IndexOf("medium", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "medium";
            }

            return "low";
        }

        private static string FactClass(string value)
        {
            return "badge-fact badge-fact-" + FactTone(value);
        }

        private static string PriorityCss(string priorityName)
        {
            var text = priorityName ?? string.Empty;
            if (text.StartsWith("P1", StringComparison.OrdinalIgnoreCase))
            {
                return "badge-priority badge-p1";
            }

            if (text.StartsWith("P2", StringComparison.OrdinalIgnoreCase))
            {
                return "badge-priority badge-p2";
            }

            if (text.StartsWith("P3", StringComparison.OrdinalIgnoreCase))
            {
                return "badge-priority badge-p3";
            }

            if (text.StartsWith("P4", StringComparison.OrdinalIgnoreCase))
            {
                return "badge-priority badge-p4";
            }

            return "badge-priority";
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

        private List<IncomingAttachment> ReadResolutionAttachments()
        {
            var incoming = new List<IncomingAttachment>();
            foreach (HttpPostedFile posted in fuResolutionAttachment.PostedFiles)
            {
                if (posted == null)
                {
                    continue;
                }

                if (posted.ContentLength <= 0 && string.IsNullOrWhiteSpace(posted.FileName))
                {
                    continue;
                }

                incoming.Add(new IncomingAttachment
                {
                    FileName = posted.FileName,
                    DeclaredLength = posted.ContentLength,
                    Content = posted.InputStream
                });
            }

            return incoming;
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

            ShowMessage(string.Join("\n", parts), false);
        }

        private void BindSlaClocks(
            int ticketId,
            int? companyId,
            DateTime createdOn,
            string currentStatus,
            List<TicketAuditLogDto> audits,
            string requestTypeCode)
        {
            var agentWork = MasterDataApprovalRules.AgentAssignmentExpected(requestTypeCode);
            lblSlaResponse.Text = "—";
            lblSlaResolution.Text = "—";
            litClosureClock.Text = RenderTatClock(TatClockFace.NotStarted());
            litResolutionClock.Text = RenderTatClock(TatClockFace.NotStarted());
            var journeyAudits = new List<TatMilestoneAudit>();
            if (audits != null)
            {
                foreach (var audit in audits)
                {
                    journeyAudits.Add(new TatMilestoneAudit
                    {
                        ActionType = audit.ActionType,
                        OldValue = audit.OldValue,
                        NewValue = audit.NewValue,
                        ActionedOn = audit.ActionedOn
                    });
                }
            }

            litJourney.Text = RenderJourney(TatMilestoneRail.Journey(createdOn, currentStatus, journeyAudits));
            if (!companyId.HasValue || companyId.Value <= 0)
            {
                litClosureMiles.Text = RenderMiles(TatMilestoneRail.Closure(null, null, null, null, false, false, false, DateTime.Now, agentWork));
                litResolutionMiles.Text = RenderMiles(TatMilestoneRail.Resolution(null, null, null, null, false, false, false, DateTime.Now, agentWork));
                return;
            }

            // Page-load monitor pass (background scheduler still deferred).
            new SlaMonitorService().RunMonitorPass(companyId.Value);

            // Product TAT: Closure = Assigned→Closed; Resolution = In Progress→Resolved.
            // Calculated via TicketTatRules; does not overwrite TicketSlaClock history.
            var tat = new TicketTatService().MeasureForTicket(ticketId, companyId.Value);
            var closureText = FormatClosureTat(tat, agentWork);
            var resolutionText = FormatResolutionTat(tat, agentWork);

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
                if (closureText == "—"
                    || closureText == "Not assigned yet"
                    || closureText == MasterDataApprovalRules.ClosureNoAgentText)
                {
                    lblSlaResponse.Text = Enc(
                        closureText == "Not assigned yet" || closureText == MasterDataApprovalRules.ClosureNoAgentText
                            ? closureText
                            : "No SLA policy was in force when this ticket was opened.");
                }
            }

            TicketSlaClockDto responseClock = null;
            TicketSlaClockDto resolutionClock = null;
            foreach (var clock in clocks)
            {
                if (responseClock == null
                    && string.Equals(clock.MetricCode, "Response", StringComparison.OrdinalIgnoreCase))
                {
                    responseClock = clock;
                }
                else if (resolutionClock == null
                    && string.Equals(clock.MetricCode, "Resolution", StringComparison.OrdinalIgnoreCase))
                {
                    resolutionClock = clock;
                }
            }

            litClosureClock.Text = RenderTatClock(BuildTatFace(
                responseClock,
                tat == null ? null : tat.ClosureBusinessHours));
            litResolutionClock.Text = RenderTatClock(BuildTatFace(
                resolutionClock,
                tat == null ? null : tat.ResolutionBusinessHours));

            var now = DateTime.Now;
            litClosureMiles.Text = RenderMiles(TatMilestoneRail.Closure(
                tat == null ? null : tat.AssignmentStart,
                tat == null ? null : tat.ClosedOn,
                responseClock == null ? null : responseClock.WarningDue,
                responseClock == null ? null : (DateTime?)responseClock.TargetDue,
                responseClock != null,
                responseClock != null && responseClock.StoppedAt.HasValue,
                responseClock != null && string.Equals(responseClock.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                now,
                agentWork));
            litResolutionMiles.Text = RenderMiles(TatMilestoneRail.Resolution(
                tat == null ? null : tat.ProcessingStart,
                tat == null ? null : tat.ResolvedOn,
                resolutionClock == null ? null : resolutionClock.WarningDue,
                resolutionClock == null ? null : (DateTime?)resolutionClock.TargetDue,
                resolutionClock != null,
                resolutionClock != null && resolutionClock.StoppedAt.HasValue,
                resolutionClock != null && string.Equals(resolutionClock.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                now,
                agentWork));
        }

        private static TatClockFace BuildTatFace(TicketSlaClockDto clock, double? measuredHours)
        {
            if (clock == null)
            {
                return measuredHours.HasValue
                    ? TatClockFace.Measured(measuredHours.Value, null, null)
                    : TatClockFace.NotStarted();
            }

            if (clock.StoppedAt.HasValue)
            {
                return measuredHours.HasValue
                    ? TatClockFace.Measured(measuredHours.Value, clock.BreachState, clock.WindowBusinessHours)
                    : TatClockFace.Stopped(clock.BreachState);
            }

            if (clock.PausedAt.HasValue)
            {
                return TatClockFace.Paused();
            }

            return TatClockFace.Running(
                clock.BreachState,
                clock.RemainingBusinessHours,
                clock.WindowBusinessHours);
        }

        private static string RenderMiles(IList<TatMilestoneMark> marks)
        {
            var html = new StringBuilder("<ol class=\"itsm-miles\">");
            if (marks != null)
            {
                foreach (var mark in marks)
                {
                    html.Append("<li class=\"itsm-mile ")
                        .Append(MilestoneState(mark.State))
                        .Append("\"><span class=\"itsm-dot\"></span><span class=\"itsm-mile-label\">")
                        .Append(HttpUtility.HtmlEncode(mark.Label))
                        .Append("</span><span class=\"itsm-mile-when\">")
                        .Append(HttpUtility.HtmlEncode(mark.WhenText))
                        .Append("</span></li>");
                }
            }

            html.Append("</ol>");
            return html.ToString();
        }

        private static string RenderJourney(IList<TatMilestoneMark> marks)
        {
            var html = new StringBuilder("<div class=\"itsm-path-rail\">");
            if (marks != null)
            {
                foreach (var mark in marks)
                {
                    html.Append("<div class=\"itsm-step ")
                        .Append(MilestoneState(mark.State))
                        .Append("\"><b>")
                        .Append(HttpUtility.HtmlEncode(mark.Label))
                        .Append("</b><span>")
                        .Append(HttpUtility.HtmlEncode(mark.WhenText))
                        .Append("</span></div>");
                }
            }

            html.Append("</div>");
            return html.ToString();
        }

        private static string MilestoneState(string state)
        {
            switch (state)
            {
                case "reached":
                case "current":
                case "waiting":
                case "alert":
                case "missed":
                case "held":
                    return state;
                default:
                    return "waiting";
            }
        }

        private static string RenderTatClock(TatClockFace face)
        {
            const double cx = 90;
            const double cy = 90;
            const double radius = 46;
            var circumference = 2 * Math.PI * radius;
            var dash = face.ShowHand ? face.ConsumedFraction * circumference : 0;
            var offset = circumference * 0.25;
            var theta = face.ConsumedFraction * 2 * Math.PI;
            var x1 = cx + (18 * Math.Sin(theta));
            var y1 = cy - (18 * Math.Cos(theta));
            var x2 = cx + (38 * Math.Sin(theta));
            var y2 = cy - (38 * Math.Cos(theta));
            var word = face.Figure.Length == 0 || !char.IsDigit(face.Figure[0]);
            var title = HttpUtility.HtmlEncode(face.Figure + " " + face.Unit);
            var figure = HttpUtility.HtmlEncode(face.Figure);
            var unit = HttpUtility.HtmlEncode(face.Unit);

            return "<div class=\"" + ClockCssClass(face.State) + "\" title=\"" + title + "\">"
                + "<svg viewBox=\"0 0 180 180\" class=\"tat-dial\" aria-hidden=\"true\">"
                + RenderDialMarks(face)
                + "<circle class=\"tat-ring\" cx=\"90\" cy=\"90\" r=\"46\" />"
                + "<circle class=\"tat-arc\" cx=\"90\" cy=\"90\" r=\"46\" stroke-dasharray=\""
                + dash.ToString("0.###", CultureInfo.InvariantCulture) + " "
                + circumference.ToString("0.###", CultureInfo.InvariantCulture)
                + "\" stroke-dashoffset=\""
                + offset.ToString("0.###", CultureInfo.InvariantCulture) + "\" />"
                + "<line class=\"tat-hand\" x1=\"" + x1.ToString("0.##", CultureInfo.InvariantCulture)
                + "\" y1=\"" + y1.ToString("0.##", CultureInfo.InvariantCulture)
                + "\" x2=\"" + x2.ToString("0.##", CultureInfo.InvariantCulture)
                + "\" y2=\"" + y2.ToString("0.##", CultureInfo.InvariantCulture)
                + "\"" + (face.ShowHand ? "" : " visibility=\"hidden\"") + " />"
                + RenderTraversedPop(face)
                + "</svg>"
                + "<div class=\"tat-readout\"><span class=\"tat-figure"
                + (word ? " tat-word" : "") + "\">" + figure + "</span>"
                + "<span class=\"tat-unit\">" + unit + "</span></div></div>";
        }

        private static string RenderDialMarks(TatClockFace face)
        {
            var html = new StringBuilder();
            var hot = face.HotMajor(4);
            for (var i = 0; i < 12; i++)
            {
                var angle = i / 12d * 2 * Math.PI;
                var major = i % 3 == 0;
                var inner = major ? 54d : 56d;
                var outer = major ? 68d : 63d;
                var slot = i / 3;
                var markHot = major && slot == hot;
                html.Append("<line class=\"tat-tick")
                    .Append(major ? " tat-tick-major" : "")
                    .Append(markHot ? " tat-tick-hot" : "")
                    .Append("\" x1=\"").Append(DialX(inner, angle))
                    .Append("\" y1=\"").Append(DialY(inner, angle))
                    .Append("\" x2=\"").Append(DialX(outer, angle))
                    .Append("\" y2=\"").Append(DialY(outer, angle))
                    .Append("\" />");
                if (!major || !face.HasScale)
                {
                    continue;
                }

                html.Append("<text class=\"tat-scale")
                    .Append(markHot ? " tat-scale-hot" : "")
                    .Append("\" x=\"").Append(DialX(78, angle))
                    .Append("\" y=\"").Append(DialY(78, angle))
                    .Append("\" text-anchor=\"middle\" dominant-baseline=\"central\">")
                    .Append(HttpUtility.HtmlEncode(face.MarkText(slot, 4)))
                    .Append("</text>");
            }

            return html.ToString();
        }

        private static string RenderTraversedPop(TatClockFace face)
        {
            if (!face.HasScale)
            {
                return string.Empty;
            }

            var angle = face.ConsumedFraction * 2 * Math.PI;
            var wide = face.TraversedText.Length > 3;
            return "<ellipse class=\"tat-pop\" cx=\"" + DialX(46, angle)
                + "\" cy=\"" + DialY(46, angle)
                + "\" rx=\"" + (wide ? "17" : "12")
                + "\" ry=\"11\" />"
                + "<text class=\"tat-pop-text\" x=\"" + DialX(46, angle)
                + "\" y=\"" + DialY(46, angle)
                + "\" text-anchor=\"middle\" dominant-baseline=\"central\">"
                + HttpUtility.HtmlEncode(face.TraversedText)
                + "</text>";
        }

        private static string DialX(double radius, double angle)
        {
            return (90 + (radius * Math.Sin(angle))).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string DialY(double radius, double angle)
        {
            return (90 - (radius * Math.Cos(angle))).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string ClockCssClass(string state)
        {
            switch (state)
            {
                case "on-track":
                case "at-risk":
                case "breached":
                case "paused":
                case "done":
                case "not-started":
                    return "tat-clock tat-" + state;
                default:
                    return "tat-clock tat-not-started";
            }
        }

        private static string FormatClosureTat(TicketTatMeasurement tat, bool agentWork)
        {
            if (tat == null)
            {
                return "—";
            }

            if (!tat.AssignmentStart.HasValue)
            {
                return agentWork ? "Not assigned yet" : MasterDataApprovalRules.ClosureNoAgentText;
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

        private static string FormatResolutionTat(TicketTatMeasurement tat, bool agentWork)
        {
            if (tat == null)
            {
                return "—";
            }

            if (!tat.ProcessingStart.HasValue)
            {
                return agentWork ? "Processing not started" : MasterDataApprovalRules.ResolutionNoAgentText;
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

        protected void rptMailSteps_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var step = e.Item.DataItem as TicketMailStepDto;
            var nested = e.Item.FindControl("rptMailNotices") as Repeater;
            if (step == null || nested == null)
            {
                return;
            }

            nested.DataSource = step.Notices ?? new List<TicketMailLogDto>();
            nested.DataBind();
        }

        protected void rptMailSteps_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            PrepareMailResend(e);
        }

        protected void rptMailNotices_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            PrepareMailResend(e);
        }

        private void PrepareMailResend(RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "PrepareResend", StringComparison.Ordinal))
            {
                return;
            }

            ClearMessage();
            int queueId;
            int ticketId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out queueId)
                || !TryGetTicketId(out ticketId))
            {
                ShowMessage("That notice could not be opened.", false);
                OpenMail();
                return;
            }

            var preview = ItsmMailResend.Describe(
                ticketId,
                queueId,
                GetActorCode(),
                HasPermission("ITSM.Ticket.View"));
            if (preview == null)
            {
                ShowMessage("That notice could not be opened for resend.", false);
                OpenMail();
                return;
            }

            ClearResendForm();
            hfResendQueueId.Value = queueId.ToString();
            lblResendSubject.Text = preview.Subject ?? string.Empty;
            pnlMailResend.Visible = true;
            OpenMail();
        }

        protected string MailStepStatusClass(object status)
        {
            var text = (Convert.ToString(status) ?? string.Empty).Trim();
            if (string.Equals(text, "Sent", StringComparison.OrdinalIgnoreCase))
            {
                return "is-sent";
            }

            if (string.Equals(text, "Failed", StringComparison.OrdinalIgnoreCase))
            {
                return "is-failed";
            }

            return "is-pending";
        }

        protected string ApprovalLevelLabel(object level)
        {
            var text = (Convert.ToString(level) ?? string.Empty).Trim();
            if (string.Equals(text, "ItHead", StringComparison.OrdinalIgnoreCase)
                || string.Equals(text, "ITHead", StringComparison.OrdinalIgnoreCase))
            {
                return "IT Head";
            }

            if (MasterDataApprovalRules.IsMasterOwnerLevel(text))
            {
                return MasterDataApprovalRules.MasterOwnerLabel;
            }

            if (string.Equals(text, "Manager", StringComparison.OrdinalIgnoreCase))
            {
                return "Manager";
            }

            return text.Length == 0 ? "Approval" : text;
        }

        protected string ApprovalCardClass(object status)
        {
            return ApprovalStatusClass(status);
        }

        protected string ApprovalStatusClass(object status)
        {
            var text = (Convert.ToString(status) ?? string.Empty).Trim();
            if (string.Equals(text, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                return "is-approved";
            }

            if (string.Equals(text, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                return "is-rejected";
            }

            if (WorkflowRetriggerRules.IsSuperseded(text))
            {
                return "is-superseded";
            }

            return "is-pending";
        }

        protected string ApprovalWhenText(object actionedOn, object status)
        {
            if (actionedOn != null && actionedOn != DBNull.Value)
            {
                DateTime when;
                if (DateTime.TryParse(Convert.ToString(actionedOn), out when))
                {
                    return when.ToString("dd-MMM-yyyy HH:mm");
                }
            }

            var text = (Convert.ToString(status) ?? string.Empty).Trim();
            if (string.Equals(text, "Pending", StringComparison.OrdinalIgnoreCase)
                || text.Length == 0)
            {
                return "Waiting";
            }

            return string.Empty;
        }

        protected string ApprovalCodeMarkup(object code)
        {
            var text = (Convert.ToString(code) ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            return "<span class=\"audit-code\">"
                + System.Web.HttpUtility.HtmlEncode(text)
                + "</span>";
        }

        protected string ApprovalCommentsMarkup(object comments)
        {
            var text = (Convert.ToString(comments) ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            return "<div class=\"approval-comments\">"
                + System.Web.HttpUtility.HtmlEncode(text)
                + "</div>";
        }

        protected string ApprovalGapMarkup(object gap)
        {
            var text = (Convert.ToString(gap) ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            var longGap = text.IndexOf("hour", StringComparison.OrdinalIgnoreCase) >= 0
                || text.IndexOf(" day", StringComparison.OrdinalIgnoreCase) >= 0;
            var css = longGap ? "approval-gap approval-gap-long" : "approval-gap";
            return "<div class=\"" + css + "\">"
                + Enc(text) + " after previous approver"
                + "</div>";
        }

        protected void btnReviewResend_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int queueId;
            int ticketId;
            if (!int.TryParse(hfResendQueueId.Value, out queueId) || !TryGetTicketId(out ticketId))
            {
                ShowMessage("Choose a notice to resend.", false);
                OpenMail();
                return;
            }

            ItsmMailResend.Draft draft;
            var error = ItsmMailResend.BuildDraft(
                ticketId,
                queueId,
                GetActorCode(),
                HasPermission("ITSM.Ticket.View"),
                txtResendTo.Text,
                txtResendCc.Text,
                txtResendBcc.Text,
                out draft);
            if (error != null)
            {
                ShowMessage(error, false);
                pnlMailResend.Visible = true;
                pnlMailResendConfirm.Visible = false;
                OpenMail();
                return;
            }

            hfResendToCodes.Value = draft.ToCodes ?? string.Empty;
            hfResendCcCodes.Value = draft.CcCodes ?? string.Empty;
            hfResendBccCodes.Value = draft.BccCodes ?? string.Empty;
            lblResendConfirmSubject.Text = draft.Subject ?? string.Empty;
            lblResendConfirmTo.Text = draft.ToLine ?? string.Empty;
            lblResendConfirmCc.Text = FormatResendPeople(draft.Cc);
            lblResendConfirmBcc.Text = FormatResendPeople(draft.Bcc);
            pnlMailResend.Visible = false;
            pnlMailResendConfirm.Visible = true;
            OpenMail();
        }

        protected void btnEditResend_Click(object sender, EventArgs e)
        {
            ClearMessage();
            pnlMailResendConfirm.Visible = false;
            pnlMailResend.Visible = true;
            OpenMail();
        }

        protected void btnSendResend_Click(object sender, EventArgs e)
        {
            ClearMessage();
            int queueId;
            int ticketId;
            if (!int.TryParse(hfResendQueueId.Value, out queueId) || !TryGetTicketId(out ticketId))
            {
                ShowMessage("Choose a notice to resend.", false);
                OpenMail();
                return;
            }

            if (string.IsNullOrWhiteSpace(lblResendConfirmTo.Text)
                || !pnlMailResendConfirm.Visible)
            {
                ShowMessage("Review the recipients before queueing the resend.", false);
                pnlMailResend.Visible = true;
                pnlMailResendConfirm.Visible = false;
                OpenMail();
                return;
            }

            var error = ItsmMailResend.Queue(
                ticketId,
                queueId,
                GetActorCode(),
                HasPermission("ITSM.Ticket.View"),
                hfResendToCodes.Value,
                hfResendCcCodes.Value,
                hfResendBccCodes.Value);
            if (error != null)
            {
                ShowMessage(error, false);
                pnlMailResendConfirm.Visible = true;
                pnlMailResend.Visible = false;
                OpenMail();
                return;
            }

            ClearResendForm();
            ShowMessage("The notice was queued again.", true);
            LoadTicket(ticketId);
            OpenMail();
        }

        protected void btnCancelResend_Click(object sender, EventArgs e)
        {
            ClearResendForm();
            OpenMail();
        }

        private void ClearResendForm()
        {
            hfResendQueueId.Value = string.Empty;
            hfResendToCodes.Value = string.Empty;
            hfResendCcCodes.Value = string.Empty;
            hfResendBccCodes.Value = string.Empty;
            txtResendTo.Text = string.Empty;
            txtResendCc.Text = string.Empty;
            txtResendBcc.Text = string.Empty;
            lblResendSubject.Text = string.Empty;
            lblResendConfirmSubject.Text = string.Empty;
            lblResendConfirmTo.Text = string.Empty;
            lblResendConfirmCc.Text = string.Empty;
            lblResendConfirmBcc.Text = string.Empty;
            pnlMailResend.Visible = false;
            pnlMailResendConfirm.Visible = false;
        }

        private static string FormatResendPeople(IList<ItsmMailResend.Person> people)
        {
            if (people == null || people.Count == 0)
            {
                return "none";
            }

            var lines = new List<string>();
            for (var i = 0; i < people.Count; i++)
            {
                lines.Add(people[i].Line);
            }

            return string.Join("; ", lines);
        }

        protected string MailAddress(object value)
        {
            var text = (Convert.ToString(value) ?? string.Empty).Trim();
            return text.Length == 0 ? "not stored" : text;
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

        private void OpenMail()
        {
            ClientScript.RegisterStartupScript(
                GetType(),
                "ItsmOpenMail",
                "itsmToggleMail(true);",
                true);
        }

        private void SendShareExport(bool pdf)
        {
            int ticketId;
            if (!TryGetTicketId(out ticketId))
            {
                return;
            }

            var dto = new TicketDetailService().GetTicketDetail(
                ticketId,
                GetActorCode(),
                HasPermission("ITSM.Ticket.View"),
                ItsmTenantContext.ResolveCompanyId(GetActorCode()));
            if (dto == null)
            {
                ShowNotFound();
                return;
            }

            TicketTatMeasurement tat = null;
            IList<TicketSlaClockDto> clocks = null;
            if (dto.CompanyId.HasValue && dto.CompanyId.Value > 0)
            {
                tat = new TicketTatService().MeasureForTicket(dto.Id, dto.CompanyId.Value);
                clocks = new SlaClockService().GetClocksForTicket(dto.Id, dto.CompanyId.Value);
            }

            var bytes = pdf
                ? TicketShareExport.ToPdf(dto, tat, clocks)
                : TicketShareExport.ToPng(dto, tat, clocks);
            var extension = pdf ? "pdf" : "png";
            Response.Clear();
            AcknowledgeDownloadToken();
            Response.ContentType = pdf ? "application/pdf" : "image/png";
            Response.AddHeader(
                "Content-Disposition",
                "attachment; filename=\"" + TicketShareExport.FileName(dto.TicketNumber, extension) + "\"");
            Response.BinaryWrite(bytes);
            Response.Flush();
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
        }

        // ItsmProcessingOverlay polls for this cookie; it must stay readable
        // by script and must not be Secure on plain HTTP or the browser drops it.
        private void AcknowledgeDownloadToken()
        {
            var token = Request.Form["__itsmDownloadToken"];
            if (string.IsNullOrEmpty(token) || token.Length > 40
                || !token.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')))
            {
                return;
            }

            Response.Cookies.Add(new HttpCookie("itsmDownload", token)
            {
                HttpOnly = false,
                Secure = Request.IsSecureConnection,
                Path = "/"
            });
        }

        private void ShowNotFound()
        {
            pnlNotFound.Visible = true;
            pnlTicketContent.Visible = false;
            pnlTenantBadge.Visible = false;
        }

        private readonly List<KeyValuePair<string, string>> _pendingNotices =
            new List<KeyValuePair<string, string>>();

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
            _pendingNotices.Clear();
        }

        private void ShowMessage(string message, bool success)
        {
            ShowNotice(message, success ? "success" : "danger");
        }

        /// <summary>
        /// Queues a message for the ItsmDialog modal. Several messages in one
        /// request are shown together; the most severe tone sets the dialog.
        /// </summary>
        private void ShowNotice(string message, string tone)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            _pendingNotices.Add(new KeyValuePair<string, string>(message.Trim(), tone));
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            if (_pendingNotices.Count == 0)
            {
                return;
            }

            var tone = _pendingNotices.Any(n => n.Value == "danger") ? "danger"
                : _pendingNotices.Any(n => n.Value == "warning") ? "warning"
                : _pendingNotices.Any(n => n.Value == "info") ? "info"
                : "success";
            var title = tone == "danger" ? "Action not completed"
                : tone == "warning" ? "Please note"
                : tone == "info" ? "Notice"
                : "Done";
            var message = string.Join("\n\n", _pendingNotices.Select(n => n.Key).Distinct());
            var script = "if (window.ItsmDialog) { ItsmDialog.alert({ title: '"
                + HttpUtility.JavaScriptStringEncode(title)
                + "', message: '"
                + HttpUtility.JavaScriptStringEncode(message)
                + "', tone: '"
                + tone
                + "' }); }";
            ClientScript.RegisterStartupScript(GetType(), "ItsmPageNotice", script, true);
        }

        /// <summary>
        /// Applies the 72-hour auto-close when this Resolved ticket is past its
        /// window. Uses the scheduled job's actor so the audit and requester
        /// notice match an unattended run. Never blocks the page from loading.
        /// </summary>
        private bool CloseIfAutoCloseDue(TicketDetailDto dto)
        {
            var now = DateTime.Now;
            var skip = AutoCloseRules.SkipReason(
                new AutoCloseCandidate
                {
                    TicketId = dto.Id,
                    StatusName = dto.StatusName,
                    CompanyId = dto.CompanyId,
                    ResolvedOn = dto.ResolvedOn
                },
                now);
            if (skip != null)
            {
                return false;
            }

            try
            {
                var row = new TicketClosureService().CloseIfDue(
                    dto.Id,
                    now,
                    TicketClosureService.DefaultActorCode);
                if (row != null && row.Outcome == AutoCloseRules.OutcomeClosed)
                {
                    ShowNotice(
                        "This ticket was closed automatically because 72 hours have passed since it was resolved.",
                        "info");
                    return true;
                }

                // A concurrent reopen or close won; reload so the page shows it.
                return row != null && row.Reason == TicketClosureService.ReasonConcurrentUpdate;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM on-view auto-close failed for ticket " + dto.Id
                    + " (" + ex.GetType().Name + ").");
                return false;
            }
        }

        [WebMethod(EnableSession = true)]
        [ScriptMethod(ResponseFormat = ResponseFormat.Json)]
        public static List<ResendEmployeeSuggestion> SearchResendEmployees(int ticketId, string keyword)
        {
            var empty = new List<ResendEmployeeSuggestion>();
            var context = HttpContext.Current;
            if (context == null || context.Session == null)
            {
                return empty;
            }

            if (context.Session["WORKMAN"] == null
                || context.Session["USERID"] == null
                || context.Session["BRANCH"] == null)
            {
                return empty;
            }

            var actorCode = Convert.ToString(context.Session["WORKMAN"]) ?? string.Empty;
            if (ticketId <= 0 || string.IsNullOrWhiteSpace(actorCode))
            {
                return empty;
            }

            var hasTicketViewPermission = SessionHasPermission(context, "ITSM.Ticket.View");
            var authorizedCompanyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            var detail = new TicketDetailService().GetTicketDetail(
                ticketId,
                actorCode,
                hasTicketViewPermission,
                authorizedCompanyId);
            if (detail == null || !detail.CompanyId.HasValue || detail.CompanyId.Value <= 0)
            {
                return empty;
            }

            var people = ItsmMailResend.SearchPeople(detail.CompanyId.Value, keyword, 20);
            var results = new List<ResendEmployeeSuggestion>();
            for (var i = 0; i < people.Count; i++)
            {
                results.Add(new ResendEmployeeSuggestion
                {
                    Code = people[i].Code ?? string.Empty,
                    Name = people[i].Name ?? string.Empty,
                    Email = people[i].Email ?? string.Empty
                });
            }

            return results;
        }

        public sealed class ResendEmployeeSuggestion
        {
            public string Code { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }
        }
    }
}
