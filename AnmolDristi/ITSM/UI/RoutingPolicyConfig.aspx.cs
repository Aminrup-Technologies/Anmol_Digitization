// ========================================================================
// When: 2026-12-21
// What: Routing Policy admin: the 12-step routing order for "All types" or
//       one request type, and the request type × Parent Category grid of
//       where branch routing applies.
// Why:  Branch routing layer, design §3.3, §4.3, §4.5 (O-4 option B).
//       Reuses ITSM.ApprovalConfig.Manage (O-5). The editor is held in
//       ViewState; nothing is written until Save. The applicability grid is
//       plain HTML selects read from the form, so no dynamic controls need
//       recreating on postback.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class RoutingPolicyConfig : BasePage
    {
        private const string ManagePermission = "ITSM.ApprovalConfig.Manage";
        private const string EditorStateKey = "RoutingPolicyEditor";
        private const string FieldPrefix = "brApp_";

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
                BindScopes();
                LoadPolicy();
                BindApplicability();
            }
        }

        protected void ddlScope_SelectedIndexChanged(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessages();
            LoadPolicy();
        }

        protected void rptSteps_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            var up = string.Equals(e.CommandName, "Up", StringComparison.Ordinal);
            var down = string.Equals(e.CommandName, "Down", StringComparison.Ordinal);
            if (!up && !down)
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessages();
            var steps = ReadEditor();
            int index;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture), out index))
            {
                return;
            }

            var target = up ? index - 1 : index + 1;
            if (index < 0 || index >= steps.Count || target < 0 || target >= steps.Count)
            {
                return;
            }

            var moved = steps[index];
            steps[index] = steps[target];
            steps[target] = moved;
            BindEditor(steps);
        }

        protected void btnSavePolicy_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessages();
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var steps = ReadEditor();
            var result = new RoutingPolicyAdminService().SavePolicy(
                companyId, SelectedRequestTypeId(), steps, CurrentEmployeeCode);
            if (!result.Success)
            {
                BindEditor(steps);
                ShowMessage(result.Error, false);
                return;
            }

            LoadPolicy();
            ShowMessage("Routing order saved for " + ddlScope.SelectedItem.Text + ".", true);
        }

        protected void btnResetDefault_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessages();
            BindEditor(RoutingPolicyAdminService.DefaultStepDtos());
            ShowMessage("The editor now shows the built-in default order. Select Save order to keep it.", true);
        }

        protected void btnDeletePolicy_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessages();
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new RoutingPolicyAdminService().DeletePolicy(companyId, SelectedRequestTypeId());
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            LoadPolicy();
            ShowMessage("Saved order removed for " + ddlScope.SelectedItem.Text + ".", true);
        }

        protected void btnSaveApplicability_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessages();
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var service = new RoutingPolicyAdminService();
            var typeIds = service.ListRequestTypes().Select(t => t.Id).ToList();
            var settings = new List<ApplicabilitySetting>();
            foreach (var row in service.GetApplicability(companyId))
            {
                AddPostedSetting(settings, row.CategoryId, null);
                foreach (var typeId in typeIds)
                {
                    AddPostedSetting(settings, row.CategoryId, typeId);
                }
            }

            var result = service.SaveApplicability(companyId, settings, CurrentEmployeeCode);
            BindApplicability();
            if (!result.Success)
            {
                ShowApplicabilityMessage(result.Error, false);
                return;
            }

            ShowApplicabilityMessage("Applicability saved.", true);
        }

        private void AddPostedSetting(List<ApplicabilitySetting> settings, int categoryId, int? requestTypeId)
        {
            var posted = Request.Form[FieldName(categoryId, requestTypeId)];
            if (posted == null)
            {
                return;
            }

            bool? applies = null;
            if (posted == "1")
            {
                applies = true;
            }
            else if (posted == "0")
            {
                applies = false;
            }

            settings.Add(new ApplicabilitySetting
            {
                CategoryId = categoryId,
                RequestTypeId = requestTypeId,
                BranchRoutingApplies = applies
            });
        }

        private void BindScopes()
        {
            ddlScope.Items.Clear();
            ddlScope.Items.Add(new ListItem("All types (company order)", string.Empty));
            foreach (var type in new RoutingPolicyAdminService().ListRequestTypes())
            {
                ddlScope.Items.Add(new ListItem(type.Text, type.Id.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private int? SelectedRequestTypeId()
        {
            int id;
            return int.TryParse(ddlScope.SelectedValue, out id) && id > 0 ? (int?)id : null;
        }

        private void LoadPolicy()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                BindEditor(new List<RoutingPolicyStepDto>());
                btnSavePolicy.Enabled = false;
                btnDeletePolicy.Visible = false;
                return;
            }

            var requestTypeId = SelectedRequestTypeId();
            var view = new RoutingPolicyAdminService().GetPolicy(companyId, requestTypeId);
            BindEditor(view.Steps);
            btnDeletePolicy.Visible = view.IsSaved || view.SavedListInvalid;
            lblSource.Text = HttpUtility.HtmlEncode(SourceText(requestTypeId.HasValue, view));
            lblSource.ForeColor = view.SavedListInvalid ? Color.Firebrick : Color.Empty;
        }

        private static string SourceText(bool forRequestType, RoutingPolicyView view)
        {
            string text;
            if (view.IsSaved)
            {
                text = forRequestType
                    ? "This request type has its own saved order, shown below."
                    : "Your company's saved order for all request types, shown below.";
            }
            else if (forRequestType)
            {
                text = string.Equals(view.EffectiveSource, RoutingPolicyRules.SourceCompany, StringComparison.Ordinal)
                    ? "No order is saved for this request type. Its tickets use the All types order, shown below. Save to give it its own order."
                    : "No order is saved for this request type or for All types. Its tickets use the built-in default, shown below. Save to give it its own order.";
            }
            else
            {
                text = "No company order is saved. Tickets use the built-in default, shown below. Save to keep a company order.";
            }

            if (view.SavedListInvalid)
            {
                text += " A saved order exists but is incomplete, so it is ignored. Save to replace it or remove it.";
            }

            return text;
        }

        private void BindEditor(List<RoutingPolicyStepDto> steps)
        {
            for (var i = 0; i < steps.Count; i++)
            {
                steps[i].StepOrder = i + 1;
            }

            ViewState[EditorStateKey] = string.Join(";", steps.Select(s =>
                s.Kind + "|" + s.Scope + "|" + s.Level + "|" + (s.IsActive ? "1" : "0")));
            rptSteps.DataSource = steps;
            rptSteps.DataBind();
        }

        /// <summary>Editor rows in their current order with the posted Active boxes.</summary>
        private List<RoutingPolicyStepDto> ReadEditor()
        {
            var steps = new List<RoutingPolicyStepDto>();
            var state = ViewState[EditorStateKey] as string;
            if (string.IsNullOrEmpty(state))
            {
                return steps;
            }

            foreach (var entry in state.Split(';'))
            {
                var parts = entry.Split('|');
                if (parts.Length != 4)
                {
                    continue;
                }

                steps.Add(new RoutingPolicyStepDto
                {
                    StepOrder = steps.Count + 1,
                    Kind = parts[0],
                    Scope = parts[1],
                    Level = parts[2],
                    IsActive = parts[3] == "1"
                });
            }

            for (var i = 0; i < steps.Count && i < rptSteps.Items.Count; i++)
            {
                var box = rptSteps.Items[i].FindControl("chkActive") as CheckBox;
                if (box != null)
                {
                    steps[i].IsActive = box.Checked;
                }
            }

            return steps;
        }

        private void BindApplicability()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                litApplicability.Text = string.Empty;
                btnSaveApplicability.Enabled = false;
                return;
            }

            var service = new RoutingPolicyAdminService();
            var types = service.ListRequestTypes();
            var rows = service.GetApplicability(companyId);
            if (rows.Count == 0)
            {
                litApplicability.Text = "<p>No active Parent Category was found.</p>";
                btnSaveApplicability.Enabled = false;
                return;
            }

            var html = new StringBuilder();
            html.Append("<table class=\"table table-bordered table-condensed\"><thead><tr><th>Parent Category</th><th>All types</th>");
            foreach (var type in types)
            {
                html.Append("<th>").Append(HttpUtility.HtmlEncode(type.Text)).Append("</th>");
            }

            html.Append("</tr></thead><tbody>");
            foreach (var row in rows)
            {
                html.Append("<tr><td>").Append(HttpUtility.HtmlEncode(row.CategoryName)).Append("</td><td>");
                AppendSelect(html, FieldName(row.CategoryId, null), row.AllTypes, "No setting (applies)");
                html.Append("</td>");
                foreach (var type in types)
                {
                    bool? value;
                    row.ByRequestType.TryGetValue(type.Id, out value);
                    html.Append("<td>");
                    AppendSelect(html, FieldName(row.CategoryId, type.Id), value, "Same as All types");
                    html.Append("</td>");
                }

                html.Append("</tr>");
            }

            html.Append("</tbody></table>");
            litApplicability.Text = html.ToString();
            btnSaveApplicability.Enabled = true;
        }

        private static void AppendSelect(StringBuilder html, string name, bool? value, string noneText)
        {
            html.Append("<select class=\"form-control input-sm\" name=\"").Append(name).Append("\">");
            AppendOption(html, string.Empty, noneText, !value.HasValue);
            AppendOption(html, "1", "On", value.HasValue && value.Value);
            AppendOption(html, "0", "Off", value.HasValue && !value.Value);
            html.Append("</select>");
        }

        private static void AppendOption(StringBuilder html, string value, string text, bool selected)
        {
            html.Append("<option value=\"").Append(value).Append("\"")
                .Append(selected ? " selected=\"selected\"" : string.Empty)
                .Append(">").Append(HttpUtility.HtmlEncode(text)).Append("</option>");
        }

        private static string FieldName(int categoryId, int? requestTypeId)
        {
            return FieldPrefix
                + categoryId.ToString(CultureInfo.InvariantCulture) + "_"
                + (requestTypeId.HasValue ? requestTypeId.Value.ToString(CultureInfo.InvariantCulture) : "0");
        }

        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; Routing Policy admin is blocked.", false);
                return false;
            }

            return true;
        }

        private void ClearMessages()
        {
            lblMessage.Text = string.Empty;
            lblApplicabilityMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(message);
            lblMessage.ForeColor = success ? Color.Green : Color.Firebrick;
        }

        private void ShowApplicabilityMessage(string message, bool success)
        {
            lblApplicabilityMessage.Text = HttpUtility.HtmlEncode(message);
            lblApplicabilityMessage.ForeColor = success ? Color.Green : Color.Firebrick;
        }
    }
}
