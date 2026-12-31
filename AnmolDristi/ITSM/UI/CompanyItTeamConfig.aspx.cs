// ========================================================================
// When: 2026-12-14
// What: Company-Wide IT Team admin for the signed-in company.
// Why:  C2 / C6. Membership is separate from ITSM_Manager and Support Group.
//       The page reuses ITSM.CategoryConfig.Manage so no new permission is
//       registered. Session BRANCH is a login gate only.
// When: 2026-12-31
// What: Add member reads the shared EmployeePicker instead of a company
//       employee dropdown. CompanyItTeamAdminService still requires Active
//       and same-company.
// ========================================================================

using System;
using System.Drawing;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class CompanyItTeamConfig : BasePage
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

            BindRoleHint();

            if (!IsPostBack)
            {
                BindMembers();
            }
        }

        protected void btnAdd_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(pickEmployee.SelectedCode))
            {
                ShowMessage("Select an employee.", false);
                return;
            }

            var result = new CompanyItTeamAdminService().AddOrActivate(
                companyId, pickEmployee.SelectedCode, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            pickEmployee.Clear();
            ShowMessage(CompanyItTeamDashboardHint.AfterMemberSaved, true);
            BindMembers();
        }

        protected void gvMembers_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int membershipId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out membershipId))
            {
                ShowMessage("Membership was not found.", false);
                return;
            }

            var service = new CompanyItTeamAdminService();
            CompanyItTeamAdminResult result;
            if (string.Equals(e.CommandName, "Deactivate", StringComparison.OrdinalIgnoreCase))
            {
                result = service.Deactivate(membershipId, CurrentEmployeeCode);
            }
            else if (string.Equals(e.CommandName, "Activate", StringComparison.OrdinalIgnoreCase))
            {
                result = service.Activate(membershipId, CurrentEmployeeCode);
            }
            else
            {
                return;
            }

            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(
                string.Equals(e.CommandName, "Deactivate", StringComparison.OrdinalIgnoreCase)
                    ? "Member deactivated."
                    : CompanyItTeamDashboardHint.AfterMemberActivated,
                true);
            BindMembers();
        }

        private void BindRoleHint()
        {
            litRoleHint.Text = "<div class='alert alert-info'>"
                + HttpUtility.HtmlEncode(CompanyItTeamDashboardHint.AdminPageHint)
                + "</div>";
        }

        private void BindMembers()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                gvMembers.DataSource = null;
                gvMembers.DataBind();
                return;
            }

            gvMembers.DataSource = new CompanyItTeamAdminService().ListMembers(companyId);
            gvMembers.DataBind();
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; Company IT Team admin is blocked.", false);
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
