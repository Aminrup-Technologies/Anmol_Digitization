// ========================================================================
// When: 2026-12-21
// What: Company Branches admin: enrol or deactivate MST_Branch rows as the
//       signed-in company's ITSM service branches.
// Why:  Branch routing layer, decision O-1. Reuses ITSM.CategoryConfig.Manage
//       (O-5). Session BRANCH is a login gate only.
// ========================================================================

using System;
using System.Drawing;
using System.Globalization;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class CompanyBranchConfig : BasePage
    {
        private const string ManagePermission = "ITSM.CategoryConfig.Manage";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            RequirePermission(ManagePermission);

            if (!IsPostBack)
            {
                BindBranches();
            }
        }

        protected void gvBranches_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            var enrol = string.Equals(e.CommandName, "Enrol", StringComparison.Ordinal);
            var deactivate = string.Equals(e.CommandName, "Deactivate", StringComparison.Ordinal);
            if (!enrol && !deactivate)
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            int branchId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), out branchId))
            {
                ShowMessage("The branch was not found.", false);
                return;
            }

            var service = new CompanyBranchAdminService();
            var result = enrol
                ? service.Enrol(companyId, branchId, CurrentEmployeeCode)
                : service.Deactivate(companyId, branchId, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            if (enrol)
            {
                ShowMessage(
                    string.IsNullOrEmpty(result.Message) ? "Branch enrolled." : result.Message,
                    true);
            }
            else
            {
                ShowMessage("Branch deactivated.", true);
            }
            BindBranches();
        }

        protected void gvBranches_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var row = (CompanyBranchRowDto)e.Row.DataItem;
            e.Row.Attributes["data-branch"] = ((row.BranchName ?? string.Empty) + " "
                + row.BranchCode.ToString(CultureInfo.InvariantCulture) + " "
                + row.BranchId.ToString(CultureInfo.InvariantCulture)).ToLowerInvariant();
            e.Row.Attributes["data-enrolled"] = row.IsEnrolled ? "1" : "0";
        }

        private void BindBranches()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                gvBranches.DataSource = null;
                gvBranches.DataBind();
                return;
            }

            gvBranches.DataSource = new CompanyBranchAdminService().ListBranches(companyId);
            gvBranches.DataBind();
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; Company Branches admin is blocked.", false);
                return false;
            }

            return true;
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = message;
            lblMessage.ForeColor = success ? Color.Green : Color.Firebrick;
        }
    }
}
