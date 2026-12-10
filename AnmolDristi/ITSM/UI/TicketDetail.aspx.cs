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
// When: 2026-11-09
// What: HTML-encode plain-text ticket fields before they are written to
//       labels. Comment and approval comment markup already encodes once.
// Why:  Label.Text is written raw. A stored description, title, resolution,
//       or feedback value could execute in the browser.
// When: 2026-11-12
// What: Map recognized ticket statuses to fixed CSS classes. Rejected uses
//       badge-status badge-rejected. Any other status uses badge-status.
//       The status text stays HTML-encoded.
// Why:  The badge class was built from StatusName. An unexpected status
//       could change the class. Recognized statuses keep the same classes.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class TicketDetail : BasePage
    {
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

        protected void ddlTargetStatus_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selectedText = ddlTargetStatus.SelectedItem != null
                ? ddlTargetStatus.SelectedItem.Text
                : string.Empty;
            divResolution.Visible = string.Equals(selectedText, "Resolved", StringComparison.OrdinalIgnoreCase);
        }

        protected void btnChangeStatus_Click(object sender, EventArgs e)
        {
            ClearMessage();
            if (string.IsNullOrWhiteSpace(ddlTargetStatus.SelectedValue))
            {
                ShowMessage("Please select a target status action.", false);
                return;
            }

            int ticketId;
            int targetStatusId;
            if (!TryGetTicketId(out ticketId) || !int.TryParse(ddlTargetStatus.SelectedValue, out targetStatusId))
            {
                ShowMessage("Invalid ticket or status.", false);
                return;
            }

            var result = new TicketUpdateService().ChangeStatus(
                ticketId,
                targetStatusId,
                GetActorCode(),
                txtResolution.Text,
                GetRowVersion());

            ApplyResult(result, ticketId, "Status updated successfully.");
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
                GetRowVersion());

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
            lblTenantBadge.Text = HttpUtility.HtmlEncode(
                FormatTenantBadge(dto.CompanyName, dto.CompanyId));

            lblTicketNumber.Text = HttpUtility.HtmlEncode("#" + dto.TicketNumber);
            lblTitle.Text = HttpUtility.HtmlEncode(dto.Title);
            lblRequestType.Text = HttpUtility.HtmlEncode(dto.RequestTypeName);
            lblRequester.Text = HttpUtility.HtmlEncode(dto.RequesterName);
            lblAssignee.Text = HttpUtility.HtmlEncode(dto.AssigneeName);
            lblCategory.Text = HttpUtility.HtmlEncode(dto.CategoryName
                + (string.IsNullOrEmpty(dto.SubCategoryName) ? "" : " > " + dto.SubCategoryName)
                + (string.IsNullOrEmpty(dto.ItemName) ? "" : " > " + dto.ItemName));
            lblBranch.Text = HttpUtility.HtmlEncode(dto.BranchName);
            lblImpactUrgency.Text = HttpUtility.HtmlEncode(dto.ImpactName + " / " + dto.UrgencyName);
            lblCreatedOn.Text = dto.CreatedOn.ToString("dd-MMM-yyyy HH:mm");
            lblDescription.Text = string.IsNullOrEmpty(dto.Description)
                ? "(No description provided)"
                : HttpUtility.HtmlEncode(dto.Description);

            pnlResolution.Visible = !string.IsNullOrEmpty(dto.ResolutionText);
            lblResolution.Text = HttpUtility.HtmlEncode(dto.ResolutionText ?? string.Empty);

            lblStatusBadge.Text = HttpUtility.HtmlEncode(dto.StatusName);
            lblStatusBadge.CssClass = ResolveStatusBadgeClass(dto.StatusName);
            lblPriorityBadge.Text = HttpUtility.HtmlEncode(dto.PriorityName);

            if (dto.CsatScore.HasValue)
            {
                pnlCsat.Visible = true;
                lblCsatScore.Text = dto.CsatScore.Value + " / 5";
                lblCsatFeedback.Text = string.IsNullOrEmpty(dto.CsatFeedback)
                    ? "(No feedback)"
                    : HttpUtility.HtmlEncode(dto.CsatFeedback);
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
                ddlTargetStatus.Items.Add(new ListItem(status.Name, status.Id.ToString()));
            }

            divResolution.Visible = false;
            txtResolution.Text = string.Empty;

            BindAgentDropdown();
            BindPriorityDropdown();

            pnlApprovalActions.Visible = dto.CanApprove;
            pnlWorkActions.Visible = !dto.IsTerminal && dto.StatusName != "Pending Approval";
            pnlActions.Visible = !dto.IsTerminal && (pnlWorkActions.Visible || pnlApprovalActions.Visible);
            chkInternal.Visible = dto.CanAddInternalNote;
            if (!dto.CanAddInternalNote)
            {
                chkInternal.Checked = false;
            }

            rptComments.DataSource = dto.Comments;
            rptComments.DataBind();
            rptApprovals.DataSource = dto.Approvals;
            rptApprovals.DataBind();
            gvAudit.DataSource = dto.AuditHistory;
            gvAudit.DataBind();

            hfRowVersion.Value = dto.RowVersion != null
                ? Convert.ToBase64String(dto.RowVersion)
                : string.Empty;
        }

        private static readonly Dictionary<string, string> StatusBadgeClasses =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "New", "badge-status badge-new" },
                { "Pending Approval", "badge-status badge-pending-approval" },
                { "In Progress", "badge-status badge-in-progress" },
                { "On Hold", "badge-status badge-on-hold" },
                { "Resolved", "badge-status badge-resolved" },
                { "Closed", "badge-status badge-closed" },
                { "Cancelled", "badge-status badge-cancelled" },
                { "Rejected", "badge-status badge-rejected" }
            };

        private static string ResolveStatusBadgeClass(string statusName)
        {
            string cssClass;
            if (statusName != null
                && StatusBadgeClasses.TryGetValue(statusName, out cssClass))
            {
                return cssClass;
            }

            return "badge-status";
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

        private void BindAgentDropdown()
        {
            ddlReassignTo.Items.Clear();
            ddlReassignTo.AppendDataBoundItems = true;
            ddlReassignTo.Items.Add(new ListItem("-- Select Agent --", string.Empty));
            ddlReassignTo.DataSource = new TicketListService().GetActiveAgents();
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

        private string GetActorCode()
        {
            return Session["WORKMAN"] != null ? Session["WORKMAN"].ToString() : string.Empty;
        }

        private bool TryGetTicketId(out int ticketId)
        {
            return int.TryParse(hfTicketId.Value, out ticketId);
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
            lblMessage.Text = HttpUtility.HtmlEncode(message ?? string.Empty);
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
