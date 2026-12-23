// ========================================================================
// When: 2026-12-21
// What: Routing Dry Run page. Read only: it calls RoutingDryRunService and
//       renders the result. It never saves anything.
// Why:  See RoutingDryRun.aspx. Access is ITSM.ApprovalConfig.Manage (same
//       gate as the other ITSM configuration pages). The simulated employee
//       list is limited to the admin's own company, and the service refuses
//       any employee outside it.
// All dynamic text is HTML-encoded before it is written to the literal.
// When: 2026-12-21 (branch routing layer, Phase 5)
// What: Service branch selector (shown when the company has enrolled
//       branches; the default simulates the Create Ticket pre-selection), a
//       Scope column in the trace, and the routing order source and branch
//       applicability in the summary.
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
    public partial class RoutingDryRun : BasePage
    {
        private const string ManagePermission = "ITSM.ApprovalConfig.Manage";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            RequirePermission(ManagePermission);
            if (!HasPermission(ManagePermission))
            {
                return;
            }

            if (!IsPostBack)
            {
                BindRequesters();
                BindRequestTypes();
                BindParentCategories(false);
                BindServiceBranches();
            }
        }

        protected void ddlRequestType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!HasPermission(ManagePermission))
            {
                return;
            }

            lblMessage.Text = string.Empty;
            litResult.Text = string.Empty;
            BindParentCategories(true);
        }

        protected void ddlParentCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!HasPermission(ManagePermission))
            {
                return;
            }

            lblMessage.Text = string.Empty;
            litResult.Text = string.Empty;
            BindCategoryDropdown(LoadSelectedTypeHierarchy(), null, null);
        }

        protected void ddlCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!HasPermission(ManagePermission))
            {
                return;
            }

            lblMessage.Text = string.Empty;
            litResult.Text = string.Empty;
            BindItemDropdown(FindSelectedCategory(LoadSelectedTypeHierarchy()), null);
        }

        protected void btnRun_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            if (!HasPermission(ManagePermission))
            {
                return;
            }

            lblMessage.Text = string.Empty;
            litResult.Text = string.Empty;

            int requestTypeId;
            int categoryId;
            int subCategoryId;
            if (string.IsNullOrWhiteSpace(pickRequester.SelectedCode))
            {
                ShowMessage("Select the employee to simulate.", false);
                return;
            }

            if (!int.TryParse(ddlRequestType.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out requestTypeId))
            {
                ShowMessage("Select a Type.", false);
                return;
            }

            if (!int.TryParse(ddlParentCategory.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out categoryId))
            {
                ShowMessage("Select a Parent Category.", false);
                return;
            }

            if (!int.TryParse(ddlCategory.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out subCategoryId))
            {
                ShowMessage("Select a Category.", false);
                return;
            }

            int? itemId = null;
            int parsedItem;
            if (int.TryParse(ddlItem.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedItem))
            {
                itemId = parsedItem;
            }

            int? serviceBranchId = null;
            int parsedBranch;
            if (pnlServiceBranch.Visible
                && int.TryParse(ddlServiceBranch.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsedBranch)
                && parsedBranch > 0)
            {
                serviceBranchId = parsedBranch;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            var result = new RoutingDryRunService().Run(
                companyId,
                pickRequester.SelectedCode,
                requestTypeId,
                categoryId,
                subCategoryId,
                itemId,
                serviceBranchId);

            litResult.Text = Render(result);
        }

        // ── Binding ───────────────────────────────────────────────────────

        private void BindRequesters()
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; the routing dry run is blocked.", false);
                return;
            }

            // Default to the signed-in admin; the picker searches by name or code to change it.
            pickRequester.SetSelectedCode(CurrentEmployeeCode);
        }

        private void BindServiceBranches()
        {
            ddlServiceBranch.Items.Clear();
            ddlServiceBranch.Items.Add(new ListItem("Default: as Create Ticket pre-selects (home branch)", string.Empty));
            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            if (companyId > 0)
            {
                foreach (var branch in new RoutingDryRunService().ListServiceBranches(companyId))
                {
                    ddlServiceBranch.Items.Add(new ListItem(branch.Text, branch.Value));
                }
            }

            pnlServiceBranch.Visible = ddlServiceBranch.Items.Count > 1;
        }

        private void BindRequestTypes()
        {
            ddlRequestType.Items.Clear();
            ddlRequestType.Items.Add(new ListItem("-- Select Type --", string.Empty));
            foreach (var type in new RoutingDryRunService().ListRequestTypes())
            {
                ddlRequestType.Items.Add(new ListItem(type.Text, type.Value));
            }
        }

        private List<TicketCategoryDto> LoadSelectedTypeHierarchy()
        {
            int requestTypeId;
            if (!int.TryParse(ddlRequestType.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out requestTypeId)
                || requestTypeId <= 0)
            {
                return new List<TicketCategoryDto>();
            }

            return new TicketMasterDataService().GetCategoryHierarchyForRequestType(requestTypeId);
        }

        private void BindParentCategories(bool preserveSelection)
        {
            var previousParent = preserveSelection ? ddlParentCategory.SelectedValue : null;
            var previousCategory = preserveSelection ? ddlCategory.SelectedValue : null;
            var previousItem = preserveSelection ? ddlItem.SelectedValue : null;

            ddlParentCategory.Items.Clear();

            int requestTypeId;
            if (!int.TryParse(ddlRequestType.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out requestTypeId)
                || requestTypeId <= 0)
            {
                ddlParentCategory.Items.Add(new ListItem("-- Select Type first --", string.Empty));
                ddlParentCategory.Enabled = false;
                BindCategoryDropdown(null, null, null);
                return;
            }

            var hierarchy = new TicketMasterDataService().GetCategoryHierarchyForRequestType(requestTypeId);
            if (hierarchy.Count == 0)
            {
                ddlParentCategory.Items.Add(new ListItem("-- No Parent Categories mapped --", string.Empty));
                ddlParentCategory.Enabled = false;
                BindCategoryDropdown(null, null, null);
                ShowMessage("No Parent Categories are mapped to the selected Type in Taxonomy Availability.", false);
                return;
            }

            ddlParentCategory.Items.Add(new ListItem("-- Select Parent Category --", string.Empty));
            foreach (var parent in hierarchy)
            {
                ddlParentCategory.Items.Add(new ListItem(
                    parent.Name, parent.Id.ToString(CultureInfo.InvariantCulture)));
            }

            ddlParentCategory.Enabled = true;
            if (!string.IsNullOrEmpty(previousParent)
                && ddlParentCategory.Items.FindByValue(previousParent) != null)
            {
                ddlParentCategory.SelectedValue = previousParent;
            }

            BindCategoryDropdown(hierarchy, previousCategory, previousItem);
        }

        private void BindCategoryDropdown(
            List<TicketCategoryDto> hierarchy,
            string previousCategory,
            string previousItem)
        {
            ddlCategory.Items.Clear();
            ddlCategory.Items.Add(new ListItem("-- Select Category --", string.Empty));

            int parentId;
            if (hierarchy == null
                || !int.TryParse(ddlParentCategory.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out parentId))
            {
                ddlCategory.Enabled = false;
                BindItemDropdown(null, null);
                return;
            }

            var parent = hierarchy.FirstOrDefault(c => c.Id == parentId);
            if (parent != null && parent.SubCategories != null)
            {
                foreach (var category in parent.SubCategories)
                {
                    ddlCategory.Items.Add(new ListItem(
                        category.Name, category.Id.ToString(CultureInfo.InvariantCulture)));
                }
            }

            ddlCategory.Enabled = ddlCategory.Items.Count > 1;
            if (!string.IsNullOrEmpty(previousCategory)
                && ddlCategory.Items.FindByValue(previousCategory) != null)
            {
                ddlCategory.SelectedValue = previousCategory;
            }

            BindItemDropdown(FindSelectedCategory(hierarchy), previousItem);
        }

        private TicketSubCategoryDto FindSelectedCategory(List<TicketCategoryDto> hierarchy)
        {
            int parentId;
            int subCategoryId;
            if (hierarchy == null
                || !int.TryParse(ddlParentCategory.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out parentId)
                || !int.TryParse(ddlCategory.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out subCategoryId))
            {
                return null;
            }

            var parent = hierarchy.FirstOrDefault(c => c.Id == parentId);
            if (parent == null || parent.SubCategories == null)
            {
                return null;
            }

            return parent.SubCategories.FirstOrDefault(s => s.Id == subCategoryId);
        }

        private void BindItemDropdown(TicketSubCategoryDto selectedCategory, string previousItem)
        {
            ddlItem.Items.Clear();
            ddlItem.Items.Add(new ListItem("-- None --", string.Empty));

            if (selectedCategory == null)
            {
                ddlItem.Enabled = false;
                return;
            }

            if (selectedCategory.Items != null)
            {
                foreach (var item in selectedCategory.Items)
                {
                    ddlItem.Items.Add(new ListItem(
                        item.Name, item.Id.ToString(CultureInfo.InvariantCulture)));
                }
            }

            ddlItem.Enabled = true;
            if (!string.IsNullOrEmpty(previousItem)
                && ddlItem.Items.FindByValue(previousItem) != null)
            {
                ddlItem.SelectedValue = previousItem;
            }
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = HttpUtility.HtmlEncode(message);
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }

        // ── Rendering (every dynamic value goes through H) ────────────────

        private static string H(string value)
        {
            return HttpUtility.HtmlEncode(value ?? string.Empty);
        }

        private static string StatusLabel(string status)
        {
            switch (status)
            {
                case "Pass": return "<span class=\"label label-success\">Pass</span>";
                case "Blocked": return "<span class=\"label label-danger\">Blocked</span>";
                default: return "<span class=\"label label-info\">Info</span>";
            }
        }

        private static string StateLabel(string state)
        {
            switch (state)
            {
                case "Wins": return "<span class=\"label label-success\">Wins</span>";
                case "Skipped": return "<span class=\"label label-warning\">Skipped</span>";
                case "No mapping": return "<span class=\"label label-default\">No mapping</span>";
                case "Switched off": return "<span class=\"label label-warning\">Switched off</span>";
                default: return "<span class=\"label label-default\">" + H(state) + "</span>";
            }
        }

        private static string Render(RoutingDryRunResult r)
        {
            var sb = new StringBuilder();

            // Verdict first.
            if (r.WouldCreate)
            {
                sb.Append("<div class=\"alert alert-success\"><strong>Ticket creation would succeed.</strong> ");
                if (r.HasDestination)
                {
                    sb.Append("Destination: ");
                    sb.Append(H(r.DestinationKind == "Agent"
                        ? "agent " + r.AssigneeText
                        : "support group queue " + r.GroupText));
                    sb.Append(". First status: ").Append(H(r.InitialStatus)).Append(".");
                }

                sb.Append("</div>");
            }
            else
            {
                sb.Append("<div class=\"alert alert-danger\"><strong>Ticket creation would be refused");
                sb.Append(string.IsNullOrEmpty(r.BlockStage) ? string.Empty : " at: " + H(r.BlockStage));
                sb.Append(".</strong> ").Append(H(r.BlockMessage)).Append("</div>");
            }

            // What was simulated.
            sb.Append("<table class=\"table table-condensed\"><tbody>");
            AppendRow(sb, "Simulated as", r.RequesterText);
            AppendRow(sb, "Type", r.RequestTypeText);
            AppendRow(sb, "Parent Category", r.ParentCategoryName);
            AppendRow(sb, "Category", r.CategoryName);
            AppendRow(sb, "Sub-Category", string.IsNullOrEmpty(r.SubCategoryName) ? "(none)" : r.SubCategoryName);
            AppendRow(sb, "Service branch", r.ServiceBranchText);
            if (!string.IsNullOrEmpty(r.PolicySourceText))
            {
                AppendRow(sb, "Routing order", r.PolicySourceText);
                AppendRow(sb, "Branch routing", r.BranchRoutingText);
            }

            sb.Append("</tbody></table>");

            // A. Checks.
            sb.Append("<h4>A. Creation checks</h4>");
            sb.Append("<table class=\"table table-bordered table-condensed\"><thead><tr>");
            sb.Append("<th style=\"width:180px\">Check</th><th style=\"width:90px\">Result</th><th>Detail</th></tr></thead><tbody>");
            foreach (var stage in r.Stages)
            {
                sb.Append("<tr><td>").Append(H(stage.Stage)).Append("</td><td>")
                    .Append(StatusLabel(stage.Status)).Append("</td><td>")
                    .Append(H(stage.Detail)).Append("</td></tr>");
            }

            sb.Append("</tbody></table>");

            // B. Routing trace.
            if (r.Levels.Count > 0)
            {
                sb.Append("<h4>B. Routing trace</h4>");
                sb.Append("<p class=\"text-muted\">First eligible match wins, top to bottom, in the routing order above. "
                    + "The company default group is the last resort.</p>");
                sb.Append("<table class=\"table table-bordered table-condensed\"><thead><tr>");
                sb.Append("<th style=\"width:40px\">#</th><th style=\"width:130px\">Kind</th>"
                    + "<th style=\"width:130px\">Scope</th>"
                    + "<th style=\"width:150px\">Level</th><th style=\"width:110px\">State</th><th>Result / why</th></tr></thead><tbody>");
                foreach (var level in r.Levels)
                {
                    sb.Append(level.State == "Wins" ? "<tr class=\"success\">" : "<tr>");
                    sb.Append("<td>").Append(level.Order).Append("</td><td>").Append(H(level.Kind))
                        .Append("</td><td>").Append(H(level.Scope))
                        .Append("</td><td>").Append(H(level.Level)).Append("</td><td>")
                        .Append(StateLabel(level.State)).Append("</td><td>");
                    if (!string.IsNullOrEmpty(level.Result))
                    {
                        sb.Append("<strong>").Append(H(level.Result)).Append("</strong>");
                    }

                    foreach (var note in level.Notes)
                    {
                        sb.Append("<div class=\"text-muted\">").Append(H(note)).Append("</div>");
                    }

                    sb.Append("</td></tr>");
                }

                sb.Append("</tbody></table>");
            }

            if (!r.WouldCreate || !r.HasDestination)
            {
                return sb.ToString();
            }

            // C. Destination.
            sb.Append("<h4>C. Destination</h4><table class=\"table table-condensed\"><tbody>");
            AppendRow(sb, "Routed to", r.DestinationKind);
            AppendRow(sb, "Assignee", r.AssigneeText);
            if (!string.IsNullOrEmpty(r.GroupText))
            {
                AppendRow(sb, "Support group", r.GroupText + (r.ViaCompanyDefault ? " (company default group)" : string.Empty));
                AppendRow(sb, "Team Leader", r.TeamLeaderText);
                AppendRow(sb, "Active members", r.GroupActiveMemberCount.ToString(CultureInfo.InvariantCulture));
            }

            sb.Append("</tbody></table>");

            // D. Approvals and first status.
            sb.Append("<h4>D. Approvals and first status</h4>");
            if (r.Approvers.Count == 0)
            {
                sb.Append("<p>No approval is required.</p>");
            }
            else
            {
                sb.Append("<table class=\"table table-bordered table-condensed\"><thead><tr>"
                    + "<th style=\"width:120px\">Approval</th><th>Approver</th><th>Note</th></tr></thead><tbody>");
                foreach (var approver in r.Approvers)
                {
                    sb.Append("<tr><td>").Append(H(approver.Level)).Append("</td><td>")
                        .Append(H(approver.Approver)).Append("</td><td>")
                        .Append(H(approver.Note)).Append("</td></tr>");
                }

                sb.Append("</tbody></table>");
            }

            sb.Append("<p>First status: <strong>").Append(H(r.InitialStatus)).Append("</strong></p>");

            // E. What happens next.
            sb.Append("<h4>E. What happens next</h4><ul>");
            foreach (var step in r.NextSteps)
            {
                sb.Append("<li>").Append(H(step)).Append("</li>");
            }

            foreach (var notice in r.Notifications)
            {
                sb.Append("<li>").Append(H(notice)).Append("</li>");
            }

            sb.Append("</ul>");
            return sb.ToString();
        }

        private static void AppendRow(StringBuilder sb, string label, string value)
        {
            sb.Append("<tr><th style=\"width:180px\">").Append(H(label)).Append("</th><td>")
                .Append(H(value)).Append("</td></tr>");
        }
    }
}
