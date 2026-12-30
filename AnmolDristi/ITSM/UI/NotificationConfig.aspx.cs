// ========================================================================
// When: 2026-12-16
// What: Company and request-type notification on/off admin page.
// Why:  Owner-confirmed setup circle. Permission ITSM.NotificationConfig.Manage.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class NotificationConfig : BasePage
    {
        private const string ManagePermission = "ITSM.NotificationConfig.Manage";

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
                BindRequestTypes();
                BindApprovalTiming();
                BindCompanyMatrix();
                BindRequestTypeMatrix();
            }
        }

        protected void ddlRequestType_SelectedIndexChanged(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();
            BindRequestTypeMatrix();
        }

        protected void btnSaveApprovalTiming_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new ApprovalMailTimingService().Save(
                companyId, chkNotifyL2InParallel.Checked, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                BindApprovalTiming();
                return;
            }

            ShowMessage(
                chkNotifyL2InParallel.Checked
                    ? "Approval mail timing saved. L2 will be mailed in parallel with L1."
                    : "Approval mail timing saved. L2 will be mailed after L1 approves.",
                true);
            BindApprovalTiming();
        }

        protected void btnSaveCompany_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var values = ReadGrid(gvCompany);
            var result = new ItsmNotificationSettingsService().SaveMatrix(
                companyId, null, values, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage("Company notification matrix saved.", true);
            BindCompanyMatrix();
        }

        protected void btnSaveRequestType_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            int requestTypeId;
            if (!int.TryParse(ddlRequestType.SelectedValue, out requestTypeId) || requestTypeId <= 0)
            {
                ShowMessage("Select a request type.", false);
                return;
            }

            var values = ReadGrid(gvRequestType);
            var result = new ItsmNotificationSettingsService().SaveMatrix(
                companyId, requestTypeId, values, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage("Request-type notification matrix saved.", true);
            BindRequestTypeMatrix();
        }

        private void BindRequestTypes()
        {
            ddlRequestType.Items.Clear();
            var types = new ApprovalConfigurationService().GetRequestTypes();
            for (var i = 0; i < types.Count; i++)
            {
                var type = types[i];
                ddlRequestType.Items.Add(new ListItem(
                    type.Code + " - " + type.Name,
                    type.Id.ToString()));
            }

            if (ddlRequestType.Items.Count == 0)
            {
                ddlRequestType.Items.Add(new ListItem("-- No request types --", string.Empty));
            }
        }

        private void BindApprovalTiming()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                chkNotifyL2InParallel.Checked = false;
                chkNotifyL2InParallel.Enabled = false;
                btnSaveApprovalTiming.Enabled = false;
                return;
            }

            var state = new ApprovalMailTimingService().Load(companyId);
            if (!state.TableInstalled)
            {
                chkNotifyL2InParallel.Checked = false;
                chkNotifyL2InParallel.Enabled = false;
                btnSaveApprovalTiming.Enabled = false;
                ShowMessage(ApprovalMailTimingService.MissingTableMessage, false);
                return;
            }

            chkNotifyL2InParallel.Enabled = true;
            btnSaveApprovalTiming.Enabled = true;
            chkNotifyL2InParallel.Checked = state.NotifyLaterApproverInParallel;
        }

        private void BindCompanyMatrix()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                gvCompany.DataSource = null;
                gvCompany.DataBind();
                return;
            }

            gvCompany.DataSource = new ItsmNotificationSettingsService().LoadMatrix(companyId, null);
            gvCompany.DataBind();
        }

        private void BindRequestTypeMatrix()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                gvRequestType.DataSource = null;
                gvRequestType.DataBind();
                return;
            }

            int requestTypeId;
            if (!int.TryParse(ddlRequestType.SelectedValue, out requestTypeId) || requestTypeId <= 0)
            {
                gvRequestType.DataSource = null;
                gvRequestType.DataBind();
                return;
            }

            gvRequestType.DataSource = new ItsmNotificationSettingsService()
                .LoadMatrix(companyId, requestTypeId);
            gvRequestType.DataBind();
        }

        private static List<ItsmNotificationSettingDto> ReadGrid(GridView grid)
        {
            var values = new List<ItsmNotificationSettingDto>();
            if (grid == null || grid.Rows == null)
            {
                return values;
            }

            for (var i = 0; i < grid.Rows.Count; i++)
            {
                var row = grid.Rows[i];
                var key = Convert.ToString(grid.DataKeys[i].Value);
                var chk = row.FindControl("chkEnabled") as CheckBox;
                values.Add(new ItsmNotificationSettingDto
                {
                    EventKey = key,
                    IsEnabled = chk != null && chk.Checked
                });
            }

            return values;
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; notification config is blocked.", false);
                return false;
            }

            return true;
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.Text = text ?? string.Empty;
            lblMessage.ForeColor = success ? Color.DarkGreen : Color.DarkRed;
        }
    }
}
