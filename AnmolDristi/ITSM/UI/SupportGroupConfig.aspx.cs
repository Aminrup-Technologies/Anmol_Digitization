// ========================================================================
// When: 2026-11-26
// What: R6 support group admin UI. Permission ITSM.ApprovalConfig.Manage
//       (no group-specific key in catalog). Session BRANCH = legacy Branch_ID.
// Why: Closest existing admin permission already granted to ITSMAdmin.
// When: 2026-12-04
// What: Phase E company-wide routing. The USERID and BRANCH session gate and
//       the permission are unchanged, but BRANCH no longer scopes anything:
//       groups, members, the member picker and mappings are company-wide.
//       Adds the company default group flag (chkIsCompanyDefault) and an
//       optional Sub-Category (Item) level on the mapping form.
// Why: Owner-confirmed company-wide category routing (R-1, R-5). A Pan India
//       group needs members from several branches of one company.
// When: 2026-12-21
// What: Branch routing layer. The mapping form gains a scope list
//       (Company-wide or one enrolled service branch), shown only when the
//       company has an enrolled branch; the grid shows each row's scope.
//       Groups and members stay company-wide (O-10).
// Why:  docs/itsm_branch_routing_layer_design.md §3.2, §4.2.
// ========================================================================

using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class SupportGroupConfig : BasePage
    {
        private const string ManagePermission = "ITSM.ApprovalConfig.Manage";
        private const string VS_GROUP_ID = "_sgId";

        protected void Page_Load(object sender, EventArgs e)
        {
            // Project rule: the session must carry USERID and BRANCH. BRANCH is
            // a login gate only; it is not used to filter groups or members.
            if (Session["USERID"] == null || Session["BRANCH"] == null)
            {
                RedirectToLogin();
                return;
            }

            RequirePermission(ManagePermission);

            if (!IsPostBack)
            {
                BindGroups();
                BindParentCategories();
                BindEmployeeDropdown();
                BindBranchScopes();
            }
            else
            {
                RestoreSelectedGroupPanel();
            }
        }

        protected void btnCreateGroup_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SupportGroupAdminService().CreateGroup(
                companyId, txtNewGroupName.Text, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtNewGroupName.Text = string.Empty;
            ShowMessage("Group created (inactive until a Team Leader is set and activated).", true);
            BindGroups();
            SelectGroup(result.Id.Value);
        }

        protected void gvGroups_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int groupId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out groupId))
            {
                return;
            }

            if (e.CommandName == "SelectGroup")
            {
                SelectGroup(groupId);
                return;
            }

            if (e.CommandName != "ToggleActive")
            {
                return;
            }

            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            var groups = new SupportGroupAdminService().ListGroups(companyId);
            var current = groups.FirstOrDefault(g => g.Id == groupId);
            if (current == null)
            {
                ShowMessage("Group not found.", false);
                return;
            }

            var result = new SupportGroupAdminService().SetGroupActive(
                companyId, groupId, !current.IsActive, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(current.IsActive ? "Group deactivated." : "Group activated.", true);
            BindGroups();
            SelectGroup(groupId);
        }

        protected void btnSaveCompanyDefault_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int groupId;
            int companyId;
            if (!TryGetSelectedGroupId(out groupId) || !TryResolveCompany(out companyId))
            {
                return;
            }

            var makeDefault = chkIsCompanyDefault.Checked;
            var result = new SupportGroupAdminService().SetCompanyDefault(
                companyId, groupId, makeDefault, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                BindGroupDetail(groupId);
                return;
            }

            ShowMessage(
                makeDefault
                    ? "Company default group saved. Any other default was cleared."
                    : "Company default flag cleared.",
                true);
            BindGroups();
            BindGroupDetail(groupId);
        }

        protected void btnSaveMember_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int groupId;
            int companyId;
            if (!TryGetSelectedGroupId(out groupId) || !TryResolveCompany(out companyId))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(ddlMember.SelectedValue))
            {
                ShowMessage("Select an employee.", false);
                return;
            }

            var result = new SupportGroupAdminService().UpsertMember(
                companyId,
                groupId,
                ddlMember.SelectedValue,
                chkIsTeamLeader.Checked,
                chkMemberActive.Checked,
                CurrentEmployeeCode);

            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage("Member saved.", true);
            BindGroupDetail(groupId);
            BindGroups();
        }

        protected void ddlParentCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindCategoryDropdown();
        }

        protected void ddlCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            BindItemDropdown();
        }

        protected void btnSaveMapping_Click(object sender, EventArgs e)
        {
            RequirePermission(ManagePermission);
            ClearMessage();

            int groupId;
            int companyId;
            int categoryId;
            if (!TryGetSelectedGroupId(out groupId) || !TryResolveCompany(out companyId))
            {
                return;
            }

            if (!int.TryParse(ddlParentCategory.SelectedValue, out categoryId))
            {
                ShowMessage("Select a Parent Category.", false);
                return;
            }

            int? subCategoryId = null;
            int parsedSub;
            if (!string.IsNullOrWhiteSpace(ddlCategory.SelectedValue)
                && int.TryParse(ddlCategory.SelectedValue, out parsedSub))
            {
                subCategoryId = parsedSub;
            }

            int? itemId = null;
            int parsedItem;
            if (!string.IsNullOrWhiteSpace(ddlItem.SelectedValue)
                && int.TryParse(ddlItem.SelectedValue, out parsedItem))
            {
                itemId = parsedItem;
            }

            if (itemId.HasValue && !subCategoryId.HasValue)
            {
                ShowMessage("Select a Category before a Sub-Category.", false);
                return;
            }

            int? branchId = null;
            int parsedBranch;
            if (ddlMappingBranch.Visible
                && int.TryParse(ddlMappingBranch.SelectedValue, out parsedBranch)
                && parsedBranch > 0)
            {
                branchId = parsedBranch;
            }

            var result = new SupportGroupAdminService().SaveMapping(
                companyId, groupId, categoryId, subCategoryId, itemId, CurrentEmployeeCode, branchId);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage("Mapping saved.", true);
            BindGroupDetail(groupId);
        }

        protected void gvMappings_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "DeactivateMapping")
            {
                return;
            }

            RequirePermission(ManagePermission);
            ClearMessage();

            int mappingId;
            int companyId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out mappingId)
                || !TryResolveCompany(out companyId))
            {
                return;
            }

            var result = new SupportGroupAdminService().DeactivateMapping(
                companyId, mappingId, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowMessage(result.Error, false);
                return;
            }

            int groupId;
            if (TryGetSelectedGroupId(out groupId))
            {
                BindGroupDetail(groupId);
            }

            ShowMessage("Mapping deactivated.", true);
        }

        private void BindGroups()
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                gvGroups.DataSource = null;
                gvGroups.DataBind();
                return;
            }

            gvGroups.DataSource = new SupportGroupAdminService().ListGroups(companyId);
            gvGroups.DataBind();
        }

        private void SelectGroup(int groupId)
        {
            ViewState[VS_GROUP_ID] = groupId;
            hfSelectedGroupId.Value = groupId.ToString(CultureInfo.InvariantCulture);
            BindGroupDetail(groupId);
        }

        private void RestoreSelectedGroupPanel()
        {
            int groupId;
            if (TryGetSelectedGroupId(out groupId))
            {
                pnlGroupDetail.Visible = true;
            }
        }

        private void BindGroupDetail(int groupId)
        {
            int companyId;
            if (!TryResolveCompany(out companyId))
            {
                pnlGroupDetail.Visible = false;
                return;
            }

            var service = new SupportGroupAdminService();
            var group = service.ListGroups(companyId).FirstOrDefault(g => g.Id == groupId);
            if (group == null)
            {
                pnlGroupDetail.Visible = false;
                return;
            }

            pnlGroupDetail.Visible = true;
            litSelectedGroup.Text = group.Name;
            chkIsCompanyDefault.Checked = group.IsCompanyDefault;
            ViewState[VS_GROUP_ID] = groupId;
            hfSelectedGroupId.Value = groupId.ToString(CultureInfo.InvariantCulture);

            gvMembers.DataSource = service.ListMembers(companyId, groupId);
            gvMembers.DataBind();
            gvMappings.DataSource = service.ListMappings(companyId, groupId);
            gvMappings.DataBind();
        }

        private void BindBranchScopes()
        {
            ddlMappingBranch.Items.Clear();
            ddlMappingBranch.Items.Add(new ListItem("Company-wide", string.Empty));
            int companyId;
            if (TryResolveCompany(out companyId))
            {
                foreach (var branch in new ServiceBranchLookupService().ListEnrolled(companyId))
                {
                    ddlMappingBranch.Items.Add(new ListItem(
                        "Branch: " + branch.Name,
                        branch.BranchId.ToString(CultureInfo.InvariantCulture)));
                }
            }

            ddlMappingBranch.Visible = ddlMappingBranch.Items.Count > 1;
        }

        private void BindEmployeeDropdown()
        {
            int companyId;
            ddlMember.Items.Clear();
            ddlMember.Items.Add(new ListItem("-- Select employee --", string.Empty));
            if (!TryResolveCompany(out companyId))
            {
                return;
            }

            // Company-wide: active employees of any branch.
            ddlMember.DataSource = new SupportGroupAdminService()
                .ListCompanyActiveAgents(companyId);
            ddlMember.DataTextField = "EmployeeName";
            ddlMember.DataValueField = "EmployeeCode";
            ddlMember.DataBind();
        }

        private void BindParentCategories()
        {
            var hierarchy = new TicketMasterDataService().GetCategoryHierarchy(0);
            ddlParentCategory.Items.Clear();
            ddlParentCategory.Items.Add(new ListItem("-- Parent Category --", string.Empty));
            foreach (var cat in hierarchy)
            {
                ddlParentCategory.Items.Add(new ListItem(cat.Name, cat.Id.ToString(CultureInfo.InvariantCulture)));
            }

            BindCategoryDropdown();
        }

        private void BindCategoryDropdown()
        {
            ddlCategory.Items.Clear();
            ddlCategory.Items.Add(new ListItem("-- Category (optional) --", string.Empty));

            int parentId;
            if (int.TryParse(ddlParentCategory.SelectedValue, out parentId))
            {
                var parent = new TicketMasterDataService()
                    .GetCategoryHierarchy(0)
                    .FirstOrDefault(c => c.Id == parentId);
                if (parent != null && parent.SubCategories != null)
                {
                    foreach (var sub in parent.SubCategories)
                    {
                        ddlCategory.Items.Add(new ListItem(sub.Name, sub.Id.ToString(CultureInfo.InvariantCulture)));
                    }
                }
            }

            BindItemDropdown();
        }

        private void BindItemDropdown()
        {
            ddlItem.Items.Clear();
            ddlItem.Items.Add(new ListItem("-- Sub-Category (optional) --", string.Empty));

            int parentId;
            int subCategoryId;
            if (!int.TryParse(ddlParentCategory.SelectedValue, out parentId)
                || !int.TryParse(ddlCategory.SelectedValue, out subCategoryId))
            {
                return;
            }

            var parent = new TicketMasterDataService()
                .GetCategoryHierarchy(0)
                .FirstOrDefault(c => c.Id == parentId);
            if (parent == null || parent.SubCategories == null)
            {
                return;
            }

            var category = parent.SubCategories.FirstOrDefault(s => s.Id == subCategoryId);
            if (category == null || category.Items == null)
            {
                return;
            }

            foreach (var item in category.Items)
            {
                ddlItem.Items.Add(new ListItem(item.Name, item.Id.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private bool TryGetSelectedGroupId(out int groupId)
        {
            if (ViewState[VS_GROUP_ID] != null && int.TryParse(ViewState[VS_GROUP_ID].ToString(), out groupId))
            {
                return true;
            }

            return int.TryParse(hfSelectedGroupId.Value, out groupId);
        }

        // Company scope only. The session BRANCH key is checked at Page_Load
        // as a login gate and is deliberately not read here.
        private bool TryResolveCompany(out int companyId)
        {
            companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);

            if (companyId <= 0)
            {
                ShowMessage("Your user has no CompanyId; support group admin is blocked.", false);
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
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
