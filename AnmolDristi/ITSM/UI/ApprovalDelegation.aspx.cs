// ========================================================================
// When: 2026-12-28
// What: QA owner delegation page. See ApprovalDelegation.aspx.
// Why:  The QA owner sets their own delegate, so the page is open to them as
//       well as to ITSM admins (ITSM.ApprovalConfig.Manage). The service
//       checks the owner again on every change.
// ========================================================================

using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class ApprovalDelegation : BasePage
    {
        private const string ManagePermission = "ITSM.ApprovalConfig.Manage";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            if (!CanUsePage())
            {
                pnlDelegation.Visible = false;
                RequirePermission(ManagePermission);
                return;
            }

            if (!IsPostBack)
            {
                Bind();
            }
        }

        protected void btnDelegate_Click(object sender, EventArgs e)
        {
            int companyId;
            if (!CanUsePage() || !TryResolveCompany(out companyId))
            {
                return;
            }

            Show(
                new MasterDataApprovalAdminService().Delegate(
                    companyId,
                    pickDelegate.SelectedCode,
                    ReadDate(txtFrom.Text),
                    ReadDate(txtTo.Text),
                    txtReason.Text,
                    CurrentEmployeeCode,
                    HasPermission(ManagePermission)),
                "Delegation saved.");
        }

        protected void gvDelegations_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int companyId;
            int delegationId;
            if (e.CommandName != "EndDelegation"
                || !CanUsePage()
                || !int.TryParse(Convert.ToString(e.CommandArgument), out delegationId)
                || !TryResolveCompany(out companyId))
            {
                return;
            }

            var row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
            var reason = (TextBox)row.FindControl("txtEndReason");
            Show(
                new MasterDataApprovalAdminService().EndDelegation(
                    companyId, delegationId, reason.Text, CurrentEmployeeCode, HasPermission(ManagePermission)),
                "Delegation ended.");
        }

        private bool CanUsePage()
        {
            return HasPermission(ManagePermission)
                || new MasterDataApprovalAdminService().IsCurrentOwner(CurrentEmployeeCode);
        }

        private void Bind()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                pnlDelegation.Visible = false;
                return;
            }

            var service = new MasterDataApprovalAdminService();
            if (!service.IsInstalled())
            {
                pnlDelegation.Visible = false;
                ShowMessage("SKU requests are not installed in this database yet.", false);
                return;
            }

            var owner = service.ListOwners(companyId).FirstOrDefault(o => o.IsActive);
            lblOwner.Text = owner == null
                ? "Not set. An ITSM administrator sets it on Approval Config."
                : HttpUtility.HtmlEncode(owner.OwnerName + " (" + owner.OwnerCode + ")");
            btnDelegate.Enabled = owner != null;
            gvDelegations.DataSource = service.ListDelegations(companyId, DateTime.Today);
            gvDelegations.DataBind();
        }

        private void Show(TicketUpdateResult result, string success)
        {
            ShowMessage(result.Success ? success : result.Error, result.Success);
            if (!result.Success)
            {
                return;
            }

            pickDelegate.Clear();
            txtFrom.Text = string.Empty;
            txtTo.Text = string.Empty;
            txtReason.Text = string.Empty;
            Bind();
        }

        private static DateTime? ReadDate(string text)
        {
            DateTime value;
            return DateTime.TryParseExact(
                    (text ?? string.Empty).Trim(), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out value)
                ? value
                : (DateTime?)null;
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId > 0)
            {
                return true;
            }

            ShowMessage("Your user has no CompanyId, so a delegation cannot be set.", false);
            return false;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(message);
            lblMessage.ForeColor = success ? Color.Green : Color.Firebrick;
        }
    }
}
