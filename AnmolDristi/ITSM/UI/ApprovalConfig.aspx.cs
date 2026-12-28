// ========================================================================
// When: 2026-08-22
// What: Enforce ITSM approval-configuration permission on page load and
//       every mutation handler.
// Why: Session authentication alone must not grant approval-policy control.
//      Configuration changes are privileged administrative operations.
// When: 2026-12-28
// What: QA owner section for SKU and tare weight requests. The MD request
//       type is left out of the flags grid: its route is fixed in code.
// ========================================================================

using System;
using System.Linq;
using System.Web.UI;
using System.Drawing;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class ApprovalConfig : BasePage
    {
        private const string ManagePermission = "ITSM.ApprovalConfig.Manage";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["WORKMAN"] == null
                || Session["USERID"] == null
                || Session["BRANCH"] == null)
            {
                Response.Redirect("~/login.aspx?app=itsm", true);
                return;
            }

            RequirePermission(ManagePermission);

            if (!IsPostBack)
            {
                BindRequestTypes();
                BindItHeadSection();
                BindQaOwnerSection();
            }
        }

        protected void btnSetQaOwner_Click(object sender, EventArgs e)
        {
            if (!HasPermission(ManagePermission))
            {
                RequirePermission(ManagePermission);
                return;
            }

            ClearMessage();
            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId, so the QA owner cannot be set.", false);
                return;
            }

            try
            {
                var result = new MasterDataApprovalAdminService().SetOwner(
                    companyId, pickQaOwner.SelectedCode, CurrentEmployeeCode);
                if (!result.Success)
                {
                    ShowMessage(result.Error, false);
                    return;
                }

                Cache.Remove(Dristi.QaOwnerCacheKey);
                pickQaOwner.Clear();
                ShowMessage("QA owner updated.", true);
                BindQaOwnerSection();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ITSM QA owner update failed." + Environment.NewLine + ex);
                ShowMessage("The QA owner could not be updated.", false);
            }
        }

        private void BindQaOwnerSection()
        {
            var service = new MasterDataApprovalAdminService();
            var installed = service.IsInstalled();
            pnlQaOwner.Visible = installed;
            pnlQaOwnerNotInstalled.Visible = !installed;
            if (!installed)
            {
                return;
            }

            var owners = service.ListOwners(ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode));
            var current = owners.FirstOrDefault(o => o.IsActive);
            lblQaOwner.Text = current == null
                ? "Not set. SKU requests are refused until a QA owner is set."
                : System.Web.HttpUtility.HtmlEncode(current.OwnerName + " (" + current.OwnerCode + ")");
            gvQaOwners.DataSource = owners;
            gvQaOwners.DataBind();
        }

        protected void gvRequestTypes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SaveFlags")
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessage();

            int requestTypeId;
            if (!int.TryParse(e.CommandArgument.ToString(), out requestTypeId))
            {
                ShowMessage("Invalid request type.", false);
                return;
            }

            int rowIndex = ((GridViewRow)((Control)e.CommandSource).NamingContainer).RowIndex;
            var row = gvRequestTypes.Rows[rowIndex];
            var chkManager = row.FindControl("chkManager") as CheckBox;
            var chkItHead = row.FindControl("chkItHead") as CheckBox;

            if (chkManager == null || chkItHead == null)
            {
                ShowMessage("Unable to read approval settings.", false);
                return;
            }

            try
            {
                var service = new ApprovalConfigurationService();
                var who1Normalized = service.UpdateRequestTypeApproval(
                    requestTypeId,
                    chkManager.Checked,
                    chkItHead.Checked,
                    CurrentEmployeeCode);

                ShowMessage(
                    who1Normalized
                        ? "Approval policy updated. Change Requests use IT Head/HOD only (Manager Approval cleared)."
                        : "Approval policy updated.",
                    true);
                BindRequestTypes();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM approval policy update failed." + Environment.NewLine + ex);
                ShowMessage("The approval policy could not be updated.", false);
            }
        }

        protected void btnSetItHead_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            if (string.IsNullOrWhiteSpace(ddlItHead.SelectedValue))
            {
                return;
            }

            try
            {
                var service = new ApprovalConfigurationService();
                service.SetActiveItHead(
                    ddlItHead.SelectedValue,
                    CurrentEmployeeCode);

                ShowMessage("IT Head approver updated successfully.", true);
                BindItHeadSection();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError(
                    "ITSM IT Head update failed." + Environment.NewLine + ex);
                ShowMessage("The IT Head approver could not be updated.", false);
            }
        }

        private void BindRequestTypes()
        {
            var service = new ApprovalConfigurationService();
            gvRequestTypes.DataSource = service.GetRequestTypes()
                .Where(r => !MasterDataApprovalRules.IsMasterData(r.Code))
                .ToList();
            gvRequestTypes.DataBind();
        }

        private void BindItHeadSection()
        {
            var service = new ApprovalConfigurationService();
            var current = service.GetActiveItHead();

            if (current != null)
            {
                pnlCurrentItHead.Visible = true;
                pnlNoItHead.Visible = false;
                lblCurrentItHead.Text = current.ItHeadApproverCode
                    + " — " + current.ItHeadApproverName;
                lblCurrentItHeadStatus.Text = current.ItHeadApproverStatus;
            }
            else
            {
                pnlCurrentItHead.Visible = false;
                pnlNoItHead.Visible = true;
            }

            ddlItHead.Items.Clear();
            ddlItHead.AppendDataBoundItems = true;
            ddlItHead.Items.Add(new ListItem("-- Select Employee --", string.Empty));
            ddlItHead.DataSource = service.GetActiveEmployees();
            ddlItHead.DataTextField = "EmployeeName";
            ddlItHead.DataValueField = "EmployeeCode";
            ddlItHead.DataBind();

            gvItHeadHistory.DataSource = service.GetAllItHeadConfigs();
            gvItHeadHistory.DataBind();
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = message;
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
