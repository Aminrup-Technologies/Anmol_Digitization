// ========================================================================
// When: 2026-11-26
// What: R7 SLA config UI. Permission ITSM.SlaConfig.Manage on load + mutate.
// Why:  Dedicated key — do not reuse ApprovalConfig.Manage.
// ========================================================================

using System;
using System.Data.Entity;
using System.Drawing;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.UI
{
    public partial class SlaConfig : BasePage
    {
        private const string ManagePermission = "ITSM.SlaConfig.Manage";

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
                BindAll();
            }
        }

        protected void btnCreateGeneric_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SlaPolicyAdminService().EnsureGenericExample(companyId, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                BindAll();
                return;
            }

            ShowMessage(result.Message, true);
            BindAll();
        }

        protected void btnCreateCalendar_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SlaPolicyAdminService().CreateCalendar(
                companyId, txtCalendarName.Text, "India Standard Time", CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtCalendarName.Text = string.Empty;
            ShowMessage("Calendar created with Mon–Fri 09:00–18:00 version 1.", true);
            BindAll();
        }

        protected void btnCreatePolicy_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            int calendarId;
            int responseHours;
            int resolutionHours;
            int warningPercent;
            if (!int.TryParse(ddlCalendar.SelectedValue, out calendarId)
                || !int.TryParse(txtResponseHours.Text, out responseHours)
                || !int.TryParse(txtResolutionHours.Text, out resolutionHours)
                || !int.TryParse(txtWarningPercent.Text, out warningPercent))
            {
                ShowMessage("Calendar and numeric targets are required.", false);
                return;
            }

            int editingId;
            var editing = int.TryParse(hfPolicyId.Value, out editingId) && editingId > 0;
            var admin = new SlaPolicyAdminService();
            var result = editing
                ? admin.UpdatePolicy(
                    companyId,
                    editingId,
                    txtPolicyName.Text,
                    calendarId,
                    responseHours,
                    resolutionHours,
                    warningPercent,
                    chkPolicyActive.Checked,
                    CurrentEmployeeCode)
                : admin.CreatePolicy(
                    companyId,
                    txtPolicyName.Text,
                    calendarId,
                    responseHours,
                    resolutionHours,
                    warningPercent,
                    CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            var message = editing
                ? result.Message
                : "Policy created with company-wide applicability.";
            ClearPolicyEditor();
            ShowMessage(message, true);
            BindAll();
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();
            ClearPolicyEditor();
        }

        protected void gvCalendars_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SaveCalendar")
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessage();

            int calendarId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out calendarId))
            {
                return;
            }

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var row = (GridViewRow)((Control)e.CommandSource).NamingContainer;
            var nameBox = row.FindControl("txtRowCalendarName") as TextBox;
            var activeBox = row.FindControl("chkCalendarActive") as CheckBox;
            var result = new SlaPolicyAdminService().UpdateCalendar(
                companyId,
                calendarId,
                nameBox == null ? string.Empty : nameBox.Text,
                activeBox != null && activeBox.Checked,
                CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(result.Message, true);
            BindAll();
        }

        protected void gvPolicies_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var item = e.Row.DataItem as SlaPolicyListItemDto;
            var txt = e.Row.FindControl("txtPauseStatuses") as TextBox;
            if (item != null && txt != null)
            {
                txt.Text = item.PauseStatusNames ?? string.Empty;
            }
        }

        protected void gvPolicies_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SavePause" && e.CommandName != "EditPolicy")
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessage();

            int policyId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out policyId))
            {
                return;
            }

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            if (e.CommandName == "EditPolicy")
            {
                BeginPolicyEdit(companyId, policyId);
                return;
            }

            var row = ((GridViewRow)((Control)e.CommandSource).NamingContainer);
            var txt = row.FindControl("txtPauseStatuses") as TextBox;
            var raw = txt == null ? string.Empty : txt.Text;
            var names = raw.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries);

            var result = new SlaPolicyAdminService().SetPauseStatuses(
                companyId, policyId, names, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage("Pause statuses saved (empty = nothing pauses).", true);
            BindAll();
        }

        private void BindAll()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var admin = new SlaPolicyAdminService();
            var calendars = admin.ListCalendars(companyId);
            gvCalendars.DataSource = calendars;
            gvCalendars.DataBind();

            ddlCalendar.Items.Clear();
            ddlCalendar.Items.Add(new ListItem("-- select --", ""));
            foreach (var c in calendars.Where(x => x.IsActive))
            {
                ddlCalendar.Items.Add(new ListItem(c.Name, c.Id.ToString()));
            }

            gvPolicies.DataSource = admin.ListPolicies(companyId);
            gvPolicies.DataBind();
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = 0;
            var code = CurrentEmployeeCode;
            if (string.IsNullOrWhiteSpace(code))
            {
                ShowMessage("Session employee code is missing.", false);
                return false;
            }

            using (var context = new ItsmDbContext())
            {
                var cid = context.UserMasters
                    .AsNoTracking()
                    .Where(u => u.EmployeeCode == code)
                    .Select(u => u.CompanyId)
                    .FirstOrDefault();
                if (!cid.HasValue || cid.Value <= 0)
                {
                    ShowMessage("Your user has no CompanyId; SLA admin is blocked.", false);
                    return false;
                }

                companyId = cid.Value;
                return true;
            }
        }

        private void BeginPolicyEdit(int companyId, int policyId)
        {
            BindAll();
            var item = new SlaPolicyAdminService()
                .ListPolicies(companyId)
                .FirstOrDefault(p => p.Id == policyId);
            if (item == null)
            {
                ShowMessage("Policy not found for this company.", false);
                return;
            }

            hfPolicyId.Value = item.Id.ToString();
            txtPolicyName.Text = item.Name;
            txtResponseHours.Text = item.ResponseHours.ToString();
            txtResolutionHours.Text = item.ResolutionHours.ToString();
            txtWarningPercent.Text = item.WarningPercent.ToString();
            chkPolicyActive.Checked = item.IsActive;
            var calendarValue = item.CalendarId.ToString();
            if (ddlCalendar.Items.FindByValue(calendarValue) == null)
            {
                ddlCalendar.Items.Add(new ListItem(item.CalendarName, calendarValue));
            }

            ddlCalendar.SelectedValue = calendarValue;
            lblEditMode.Text = "Editing " + item.Name + ".";
        }

        private void ClearPolicyEditor()
        {
            hfPolicyId.Value = string.Empty;
            txtPolicyName.Text = string.Empty;
            txtResponseHours.Text = "4";
            txtResolutionHours.Text = "24";
            txtWarningPercent.Text = "80";
            chkPolicyActive.Checked = true;
            lblEditMode.Text = string.Empty;
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string text, bool success)
        {
            lblMessage.Text = text;
            lblMessage.ForeColor = success ? Color.DarkGreen : Color.DarkRed;
        }
    }
}
