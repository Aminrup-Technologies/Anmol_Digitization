// ========================================================================
// When: 2026-11-26 / 2026-11-29
// What: R7 SLA config UI. Permission ITSM.SlaConfig.Manage on load + mutate.
// Why:  Dedicated key — do not reuse ApprovalConfig.Manage.
//       No View-only mode: menu is Manage-gated in Dristi.Master.
//       Company resolved via ItsmTenantContext (no UI DbContext).
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class SlaConfig : BasePage
    {
        private const string ManagePermission = "ITSM.SlaConfig.Manage";
        private const string HourDraftKey = "SlaConfig.HourDraft";
        private const string HourCalendarTzKey = "SlaConfig.HourCalendarTz";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            if (!EnsureManagePermission())
            {
                return;
            }

            if (!IsPostBack)
            {
                BindDayDropdown();
                BindAll(reloadHoursFromStore: true);
            }
        }

        protected void btnCreateGeneric_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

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
                BindAll(reloadHoursFromStore: false);
                return;
            }

            ShowMessage(result.Message, true);
            BindAll(reloadHoursFromStore: false);
        }

        protected void btnCreateCalendar_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SlaPolicyAdminService().CreateCalendar(
                companyId, txtCalendarName.Text, "India Standard Time", CurrentEmployeeCode,
                SelectedScopeBranchId());
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtCalendarName.Text = string.Empty;
            ShowMessage(
                SelectedScopeBranchId().HasValue
                    ? "Branch calendar created. Hours were copied from the company default when one existed."
                    : "Calendar created with Mon–Fri 09:00–18:00 version 1.",
                true);
            BindAll(reloadHoursFromStore: false);
        }

        protected void btnCreatePolicy_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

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
                    CurrentEmployeeCode,
                    SelectedScopeBranchId());
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            var scopeBranchId = SelectedScopeBranchId();
            var message = editing
                ? result.Message
                : (scopeBranchId.HasValue
                    ? "Policy created for this branch."
                    : "Policy created with company-wide applicability.");
            ClearPolicyEditor();
            ShowMessage(message, true);
            BindAll(reloadHoursFromStore: false);
        }

        protected void ddlBranchScope_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();
            ClearPolicyEditor();
            hfHoursCalendarId.Value = string.Empty;
            BindAll(reloadHoursFromStore: true);
        }

        protected void btnEnsureBranchCalendar_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var branchId = SelectedScopeBranchId();
            if (!branchId.HasValue)
            {
                ShowMessage("Select an enrolled branch before creating its calendar.", false);
                return;
            }

            var result = new SlaPolicyAdminService().EnsureBranchCalendar(
                companyId, branchId.Value, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                BindAll(reloadHoursFromStore: false);
                return;
            }

            ShowMessage(
                string.IsNullOrEmpty(result.Message)
                    ? "Branch calendar is ready. Hours were copied from the company default when one existed."
                    : result.Message,
                true);
            BindAll(reloadHoursFromStore: true);
        }

        protected void btnCancelEdit_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();
            ClearPolicyEditor();
        }

        protected void gvCalendars_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SaveCalendar" && e.CommandName != "SelectCalendar")
            {
                return;
            }

            if (!EnsureManagePermission())
            {
                return;
            }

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

            if (e.CommandName == "SelectCalendar")
            {
                SelectCalendarForHoursAndHolidays(companyId, calendarId);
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
            BindAll(reloadHoursFromStore: false);
        }

        protected void btnAddHourRow_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            byte day;
            TimeSpan open;
            TimeSpan close;
            if (!byte.TryParse(ddlHourDay.SelectedValue, out day)
                || !TryParseTime(txtHourOpen.Text, out open)
                || !TryParseTime(txtHourClose.Text, out close))
            {
                ShowMessage("Day and times as HH:mm are required.", false);
                return;
            }

            var draft = GetHourDraft();
            draft.Add(new SlaHoursWindow
            {
                DayOfWeek = day,
                OpenTime = open,
                CloseTime = close
            });
            var timeZoneId = ViewState[HourCalendarTzKey] as string;
            if (string.IsNullOrWhiteSpace(timeZoneId))
            {
                draft.RemoveAt(draft.Count - 1);
                ShowMessage("Select a calendar with Hours / Holidays before editing intervals.", false);
                return;
            }

            var err = SlaBusinessTimeCalculator.ValidateWorkingCalendar(
                new SlaCalendarVersionDto
                {
                    TimeZoneId = timeZoneId,
                    Hours = draft
                });
            if (err != null)
            {
                draft.RemoveAt(draft.Count - 1);
                ShowMessage(err, false);
                return;
            }

            SetHourDraft(draft);
            BindHoursGrid();
            txtHourOpen.Text = string.Empty;
            txtHourClose.Text = string.Empty;
        }

        protected void btnSaveHours_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int companyId;
            int calendarId;
            if (!TryResolveCompany(out companyId) || !TrySelectedHoursCalendar(out calendarId))
            {
                return;
            }

            var draft = GetHourDraft();
            var result = new SlaPolicyAdminService().SaveBusinessHours(
                companyId, calendarId, draft, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(result.Message, true);
            SelectCalendarForHoursAndHolidays(companyId, calendarId);
            BindCalendarsOnly(companyId);
        }

        protected void gvHours_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveHour")
            {
                return;
            }

            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int index;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out index))
            {
                return;
            }

            var draft = GetHourDraft();
            if (index < 0 || index >= draft.Count)
            {
                return;
            }

            draft.RemoveAt(index);
            SetHourDraft(draft);
            BindHoursGrid();
        }

        protected void btnAddHoliday_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int companyId;
            int calendarId;
            if (!TryResolveCompany(out companyId) || !TrySelectedHoursCalendar(out calendarId))
            {
                return;
            }

            DateTime day;
            if (!DateTime.TryParseExact(
                (txtHolidayDate.Text ?? string.Empty).Trim(),
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out day))
            {
                ShowMessage("Holiday date must be yyyy-MM-dd.", false);
                return;
            }

            var result = new SlaPolicyAdminService().AddHoliday(
                companyId, calendarId, day, txtHolidayName.Text, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtHolidayDate.Text = string.Empty;
            txtHolidayName.Text = string.Empty;
            ShowMessage(result.Message, true);
            // Holidays saved; keep hour draft, refresh holiday grid + captions from store.
            RefreshHoursPanelWithoutDraftReset(companyId, calendarId);
            BindCalendarsOnly(companyId);
        }

        protected void gvHolidays_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveHoliday")
            {
                return;
            }

            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int holidayId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out holidayId))
            {
                return;
            }

            int companyId;
            int calendarId;
            if (!TryResolveCompany(out companyId) || !TrySelectedHoursCalendar(out calendarId))
            {
                return;
            }

            var result = new SlaPolicyAdminService().RemoveHoliday(
                companyId, calendarId, holidayId, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(result.Message, true);
            RefreshHoursPanelWithoutDraftReset(companyId, calendarId);
            BindCalendarsOnly(companyId);
        }

        protected void btnAddApplicability_Click(object sender, EventArgs e)
        {
            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            int policyId;
            if (!int.TryParse(ddlApplicabilityPolicy.SelectedValue, out policyId) || policyId <= 0)
            {
                ShowMessage("Select a policy for the applicability rule.", false);
                return;
            }

            var result = new SlaPolicyAdminService().AddApplicability(
                companyId,
                policyId,
                OptionalId(ddlApplicabilityBranch),
                OptionalId(ddlApplicabilityRequestType),
                OptionalId(ddlApplicabilityPriority),
                OptionalId(ddlApplicabilityCategory),
                OptionalId(ddlApplicabilitySubCategory),
                null,
                OptionalId(ddlApplicabilitySupportGroup),
                CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(result.Message, true);
            BindAll(reloadHoursFromStore: false);
        }

        protected void gvApplicabilities_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "RemoveApplicability")
            {
                return;
            }

            if (!EnsureManagePermission())
            {
                return;
            }

            ClearMessage();

            int applicabilityId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out applicabilityId))
            {
                return;
            }

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SlaPolicyAdminService().RemoveApplicability(
                companyId, applicabilityId, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(result.Message, true);
            BindAll(reloadHoursFromStore: false);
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

            if (!EnsureManagePermission())
            {
                return;
            }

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
            BindAll(reloadHoursFromStore: false);
        }

        /// <summary>
        /// When reloadHoursFromStore is false, preserves the ViewState hour draft across
        /// unrelated postbacks (add applicability, policy save, pause save, etc.).
        /// </summary>
        private void BindAll(bool reloadHoursFromStore)
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var admin = new SlaPolicyAdminService();
            BindBranchScope(companyId, admin);
            BindCalendarsOnly(companyId);

            var scoped = admin.IsBranchCalendarInstalled();
            var scopeBranchId = SelectedScopeBranchId();

            ddlCalendar.Items.Clear();
            ddlCalendar.Items.Add(new ListItem("-- select --", ""));
            foreach (var c in admin.ListCalendars(companyId, null, scoped).Where(x => x.IsActive))
            {
                ddlCalendar.Items.Add(new ListItem(c.Name, c.Id.ToString()));
            }

            gvPolicies.DataSource = admin.ListPolicies(companyId, scopeBranchId, scoped);
            gvPolicies.DataBind();

            if (scoped && scopeBranchId.HasValue)
            {
                var fallback = admin.ListPolicies(companyId, null, true);
                lblPolicyFallback.Text = fallback.Count == 0
                    ? "No company-wide policy is on file. A ticket for this branch needs a branch policy or a company fallback."
                    : "Company fallback: " + string.Join(", ", fallback.Select(p => p.Name))
                        + ". A branch policy wins when its applicability matches.";
                lblApplicabilityFallback.Text =
                    "Company-wide rules with no branch still apply when no rule for this branch wins.";
            }
            else
            {
                lblPolicyFallback.Text = string.Empty;
                lblApplicabilityFallback.Text = string.Empty;
            }

            BindApplicabilityLookups(companyId, admin);
            gvApplicabilities.DataSource = admin.ListApplicabilities(companyId, scopeBranchId, scoped);
            gvApplicabilities.DataBind();

            int selectedCalendarId;
            if (int.TryParse(hfHoursCalendarId.Value, out selectedCalendarId) && selectedCalendarId > 0)
            {
                if (reloadHoursFromStore)
                {
                    SelectCalendarForHoursAndHolidays(companyId, selectedCalendarId);
                }
                else
                {
                    RefreshHoursPanelWithoutDraftReset(companyId, selectedCalendarId);
                }
            }
            else if (reloadHoursFromStore)
            {
                hfHoursCalendarId.Value = string.Empty;
                ViewState[HourCalendarTzKey] = string.Empty;
                lblHoursCalendar.Text = "Select a calendar via Hours / Holidays.";
                SetHourDraft(new List<SlaHoursWindow>());
                BindHoursGrid();
                gvHolidays.DataSource = null;
                gvHolidays.DataBind();
            }
        }

        private void BindCalendarsOnly(int companyId)
        {
            var admin = new SlaPolicyAdminService();
            var scoped = admin.IsBranchCalendarInstalled();
            gvCalendars.DataSource = admin.ListCalendars(companyId, SelectedScopeBranchId(), scoped);
            gvCalendars.DataBind();
        }

        private void BindBranchScope(int companyId, SlaPolicyAdminService admin)
        {
            var installed = admin.IsBranchCalendarInstalled();
            ddlBranchScope.Enabled = installed;
            btnEnsureBranchCalendar.Visible = installed && SelectedScopeBranchId().HasValue;
            btnCreateGeneric.Visible = !SelectedScopeBranchId().HasValue;
            if (!installed)
            {
                lblBranchSchema.Text =
                    "Branch calendars are not installed yet. SLA stays company-wide until itsm.MST_SlaCalendar.BranchId exists.";
                ddlBranchScope.Items.Clear();
                ddlBranchScope.Items.Add(new ListItem("Company default", ""));
                return;
            }

            lblBranchSchema.Text = string.Empty;
            var selected = ddlBranchScope.SelectedValue;
            ddlBranchScope.Items.Clear();
            ddlBranchScope.Items.Add(new ListItem("Company default", ""));
            foreach (var branch in admin.ListBranchOptions(companyId))
            {
                ddlBranchScope.Items.Add(new ListItem(branch.Name, branch.Id.ToString()));
            }

            if (!string.IsNullOrEmpty(selected) && ddlBranchScope.Items.FindByValue(selected) != null)
            {
                ddlBranchScope.SelectedValue = selected;
            }

            btnEnsureBranchCalendar.Visible = SelectedScopeBranchId().HasValue;
            btnCreateGeneric.Visible = !SelectedScopeBranchId().HasValue;
        }

        private int? SelectedScopeBranchId()
        {
            int id;
            if (ddlBranchScope == null
                || string.IsNullOrWhiteSpace(ddlBranchScope.SelectedValue)
                || !int.TryParse(ddlBranchScope.SelectedValue, out id)
                || id <= 0)
            {
                return null;
            }

            return id;
        }

        private void BindApplicabilityLookups(int companyId, SlaPolicyAdminService admin)
        {
            BindLookup(ddlApplicabilityPolicy, admin.ListPolicies(companyId)
                .Select(p => new SlaLookupOptionDto { Id = p.Id, Name = p.Name })
                .ToList(), "-- policy --");
            BindLookup(ddlApplicabilityPriority, admin.ListPriorityOptions(), "-- any priority --");
            BindLookup(ddlApplicabilityCategory, admin.ListCategoryOptions(), "-- any category --");
            BindLookup(ddlApplicabilitySubCategory, admin.ListSubCategoryOptions(), "-- any sub-category --");
            BindLookup(ddlApplicabilityRequestType, admin.ListRequestTypeOptions(), "-- any request type --");
            BindLookup(ddlApplicabilityBranch, admin.ListBranchOptions(companyId), "-- any branch --");
            BindLookup(ddlApplicabilitySupportGroup, admin.ListSupportGroupOptions(companyId), "-- any support group --");

            var scopeBranchId = SelectedScopeBranchId();
            if (scopeBranchId.HasValue)
            {
                var value = scopeBranchId.Value.ToString();
                if (ddlApplicabilityBranch.Items.FindByValue(value) != null)
                {
                    ddlApplicabilityBranch.SelectedValue = value;
                }
            }
        }

        private static void BindLookup(DropDownList ddl, List<SlaLookupOptionDto> options, string emptyText)
        {
            ddl.Items.Clear();
            ddl.Items.Add(new ListItem(emptyText, ""));
            foreach (var option in options ?? new List<SlaLookupOptionDto>())
            {
                ddl.Items.Add(new ListItem(option.Name, option.Id.ToString()));
            }
        }

        private void BindDayDropdown()
        {
            ddlHourDay.Items.Clear();
            for (byte day = 0; day <= 6; day++)
            {
                ddlHourDay.Items.Add(new ListItem(((DayOfWeek)day).ToString(), day.ToString()));
            }

            ddlHourDay.SelectedValue = "1";
        }

        private void SelectCalendarForHoursAndHolidays(int companyId, int calendarId)
        {
            var panel = new SlaPolicyAdminService().GetCalendarHoursPanel(companyId, calendarId);
            if (panel == null)
            {
                ShowMessage("Calendar not found for this company.", false);
                return;
            }

            ApplyHoursPanelCaption(panel);
            var draft = (panel.Hours ?? new List<SlaBusinessHoursListItemDto>())
                .Select(h =>
                {
                    TimeSpan open;
                    TimeSpan close;
                    TryParseTime(h.OpenTime, out open);
                    TryParseTime(h.CloseTime, out close);
                    return new SlaHoursWindow
                    {
                        DayOfWeek = h.DayOfWeek,
                        OpenTime = open,
                        CloseTime = close
                    };
                })
                .ToList();
            SetHourDraft(draft);
            BindHoursGrid();

            gvHolidays.DataSource = new SlaPolicyAdminService().ListHolidays(companyId, calendarId);
            gvHolidays.DataBind();
        }

        private void RefreshHoursPanelWithoutDraftReset(int companyId, int calendarId)
        {
            var panel = new SlaPolicyAdminService().GetCalendarHoursPanel(companyId, calendarId);
            if (panel == null)
            {
                return;
            }

            ApplyHoursPanelCaption(panel);
            BindHoursGrid();
            gvHolidays.DataSource = new SlaPolicyAdminService().ListHolidays(companyId, calendarId);
            gvHolidays.DataBind();
        }

        private void ApplyHoursPanelCaption(SlaCalendarHoursPanelDto panel)
        {
            hfHoursCalendarId.Value = panel.CalendarId.ToString();
            ViewState[HourCalendarTzKey] = panel.TimeZoneId ?? string.Empty;
            lblHoursCalendar.Text = panel.CalendarName
                + " — version " + panel.VersionNumber
                + (panel.VersionIsImmutable
                    ? " (referenced by ticket clocks; save creates a new version)"
                    : " (editable in place)");
        }

        private void BindHoursGrid()
        {
            var draft = GetHourDraft();
            gvHours.DataSource = draft
                .Select((h, index) => new
                {
                    Index = index,
                    DayName = ((DayOfWeek)h.DayOfWeek).ToString(),
                    OpenTime = h.OpenTime.Hours.ToString("00") + ":" + h.OpenTime.Minutes.ToString("00"),
                    CloseTime = h.CloseTime.Hours.ToString("00") + ":" + h.CloseTime.Minutes.ToString("00")
                })
                .ToList();
            gvHours.DataBind();
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; SLA admin is blocked.", false);
                return false;
            }

            return true;
        }

        private bool TrySelectedHoursCalendar(out int calendarId)
        {
            calendarId = 0;
            if (!int.TryParse(hfHoursCalendarId.Value, out calendarId) || calendarId <= 0)
            {
                ShowMessage("Select a calendar with Hours / Holidays first.", false);
                return false;
            }

            return true;
        }

        private void BeginPolicyEdit(int companyId, int policyId)
        {
            BindAll(reloadHoursFromStore: false);
            var admin = new SlaPolicyAdminService();
            var item = admin
                .ListPolicies(companyId, SelectedScopeBranchId(), admin.IsBranchCalendarInstalled())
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

        private List<SlaHoursWindow> GetHourDraft()
        {
            return SlaBusinessTimeCalculator.DecodeHourDraft(ViewState[HourDraftKey] as string);
        }

        private void SetHourDraft(List<SlaHoursWindow> hours)
        {
            ViewState[HourDraftKey] = SlaBusinessTimeCalculator.EncodeHourDraft(hours);
        }

        /// <summary>
        /// Established RequirePermission redirect, then hard-stop so no BLL mutation runs.
        /// </summary>
        private bool EnsureManagePermission()
        {
            RequirePermission(ManagePermission);
            return HasPermission(ManagePermission);
        }

        private static int? OptionalId(DropDownList ddl)
        {
            int id;
            if (ddl == null || string.IsNullOrWhiteSpace(ddl.SelectedValue)
                || !int.TryParse(ddl.SelectedValue, out id)
                || id <= 0)
            {
                return null;
            }

            return id;
        }

        private static bool TryParseTime(string text, out TimeSpan value)
        {
            return TimeSpan.TryParseExact(
                (text ?? string.Empty).Trim(),
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out value);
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
