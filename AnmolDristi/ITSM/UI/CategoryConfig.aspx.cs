// ========================================================================
// When: 2026-11-25
// What: Category administration page. Session gate plus
//       ITSM.CategoryConfig.Manage on load and on every add or save.
// Why:  Phase 1B R1. The catalog is global. This page does not create
//       tickets and does not write ticket status or audit rows.
// When: 2026-11-26
// What: Page_Load requires USERID and the login branch id. Save reads
//       the order box. The browser filter is not a server event.
//       Support agent mapping uses the same permission and session keys.
// Why:  Display order is saved only by the existing Save and Add buttons.
//       Search must not post back. BRANCH is the BranchId from login;
//       this application has no Session key named BranchID. Mapping
//       writes stay on the signed-in branch and company.
// When: 2026-12-04
// What: Phase E company-wide routing. Page_Load still requires the USERID
//       and BRANCH session keys (project rule) but BRANCH no longer scopes
//       any mapping. Agent mappings use GetForCompany; the branch default
//       is gone. A Support Group Fallback Mapping panel writes company group
//       mappings through SupportGroupAdminService; it additionally needs
//       ITSM.ApprovalConfig.Manage, which owns support groups.
// Why:  Owner-confirmed company-wide category routing.
// When: 2026-12-14
// What: Request Type parents panel. Save writes parent-only availability
//       rows and leaves category, sub-category, routing, and approval alone.
// Why:  TAX-DISP-1 / C5. Admins choose which parent categories each request
//       type may use on Create Ticket.
// When: 2026-12-21
// What: Branch routing layer. Agent and group mapping rows show a Scope
//       column, and the add bars gain a scope list (Company-wide or one
//       enrolled service branch) that appears only when the company has an
//       enrolled branch. Branch and agent checks are in the BLL.
// Why:  docs/itsm_branch_routing_layer_design.md §3.2, §4.2 (O-3).
// When: 2026-12-31
// What: Support Agent Mapping keeps the default that a branch mapping
//       names an agent based in that branch. After the override columns
//       exist, this page can record a case-by-case override with a reason.
// Why:  Chat request to allow a branch mapping for an agent based elsewhere.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.UI
{
    public partial class CategoryConfig : BasePage
    {
        private const string ManagePermission = "ITSM.CategoryConfig.Manage";
        private const string GroupManagePermission = "ITSM.ApprovalConfig.Manage";

        private List<CatalogOptionDto> _parentCategoryOptions = new List<CatalogOptionDto>();
        private List<CatalogOptionDto> _categoryOptions = new List<CatalogOptionDto>();
        protected void Page_Load(object sender, EventArgs e)
        {
            // Catalog lists are not stored in ViewState. GridView keeps the
            // posted row editors (id, name, order, active, parent id).
            if (!HasSignedInUserAndBranch())
            {
                RedirectToLogin();
                return;
            }

            if (!DemandManagePermission())
            {
                return;
            }

            pnlGroupFallback.Visible = HasPermission(GroupManagePermission);

            if (!IsPostBack)
            {
                BindAll();
            }
        }

        protected void btnAddParent_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            var result = new CategoryAdministrationService()
                .AddParentCategory(txtNewParentName.Text, CurrentEmployeeCode);
            if (!result.Succeeded)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtNewParentName.Text = string.Empty;
            ShowMessage("Parent category added.", true);
            BindAll();
        }

        protected void btnAddCategory_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            int parentId;
            if (!int.TryParse(ddlNewCategoryParent.SelectedValue, out parentId))
            {
                ShowMessage("Select a parent category.", false);
                return;
            }

            var result = new CategoryAdministrationService()
                .AddCategory(parentId, txtNewCategoryName.Text, CurrentEmployeeCode);
            if (!result.Succeeded)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtNewCategoryName.Text = string.Empty;
            ShowMessage("Category added.", true);
            BindAll();
        }

        protected void btnAddSubCategory_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            int categoryId;
            if (!int.TryParse(ddlNewSubCategoryParent.SelectedValue, out categoryId))
            {
                ShowMessage("Select a category.", false);
                return;
            }

            var result = new CategoryAdministrationService()
                .AddSubCategory(categoryId, txtNewSubCategoryName.Text, CurrentEmployeeCode);
            if (!result.Succeeded)
            {
                ShowMessage(result.Error, false);
                return;
            }

            txtNewSubCategoryName.Text = string.Empty;
            ShowMessage("Sub-category added.", true);
            BindAll();
        }

        protected void gvParents_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Save")
            {
                return;
            }

            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            var row = FindCommandRow(gvParents, e);
            if (row == null)
            {
                ShowMessage("Unable to read the catalog row.", false);
                return;
            }

            int id;
            string name;
            bool isActive;
            int sortOrder;
            string sortError;
            if (!TryReadId(e, out id) || !TryReadEditableRow(row, out name, out isActive))
            {
                ShowMessage("Unable to read the catalog row.", false);
                return;
            }

            if (!TryReadSortOrder(row, out sortOrder, out sortError))
            {
                ShowMessage(sortError, false);
                return;
            }

            var result = new CategoryAdministrationService()
                .SaveParentCategory(id, name, isActive, sortOrder, CurrentEmployeeCode);
            FinishSave(result, "Parent category saved.");
        }

        protected void gvCategories_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Save")
            {
                return;
            }

            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            SaveChildRow(gvCategories, e, true);
        }

        protected void gvSubCategories_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Save")
            {
                return;
            }

            if (!DemandManagePermission())
            {
                return;
            }

            ClearMessage();
            SaveChildRow(gvSubCategories, e, false);
        }

        protected void gvChild_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var entry = e.Row.DataItem as CatalogEntryDto;
            if (entry == null)
            {
                return;
            }

            var options = sender == gvCategories
                ? _parentCategoryOptions
                : _categoryOptions;
            BindChildParentCell(e.Row, entry, options);
            StampCatalogRow(
                e.Row,
                sender == gvCategories ? "category" : "subcategory",
                entry);
        }

        protected void gvParents_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            var entry = e.Row.DataItem as CatalogEntryDto;
            if (entry == null)
            {
                return;
            }

            StampCatalogRow(e.Row, "parent", entry);
        }

        private void SaveChildRow(GridView grid, GridViewCommandEventArgs e, bool categoryLevel)
        {
            var row = FindCommandRow(grid, e);
            if (row == null)
            {
                ShowMessage("Unable to read the catalog row.", false);
                return;
            }

            int id;
            string name;
            bool isActive;
            int parentId;
            int sortOrder;
            string parentError = null;
            string sortError;
            if (!TryReadId(e, out id)
                || !TryReadEditableRow(row, out name, out isActive)
                || !TryReadParentId(row, out parentId, out parentError))
            {
                ShowMessage(parentError ?? "Unable to read the catalog row.", false);
                return;
            }

            if (!TryReadSortOrder(row, out sortOrder, out sortError))
            {
                ShowMessage(sortError, false);
                return;
            }

            var service = new CategoryAdministrationService();
            var result = categoryLevel
                ? service.SaveCategory(id, parentId, name, isActive, sortOrder, CurrentEmployeeCode)
                : service.SaveSubCategory(id, parentId, name, isActive, sortOrder, CurrentEmployeeCode);
            FinishSave(result, categoryLevel ? "Category saved." : "Sub-category saved.");
        }

        private void FinishSave(CatalogSaveResult result, string successMessage)
        {
            if (!result.Succeeded)
            {
                ShowMessage(result.Error, false);
                return;
            }

            ShowMessage(successMessage, true);
            BindAll();
        }

        private void BindAll()
        {
            var service = new CategoryAdministrationService();
            _parentCategoryOptions = service.GetActiveParentCategoryOptions();
            _categoryOptions = service.GetActiveCategoryOptions();

            BindAddList(ddlNewCategoryParent, _parentCategoryOptions, "-- Select parent category --");
            BindAddList(ddlNewSubCategoryParent, _categoryOptions, "-- Select category --");

            gvParents.DataSource = service.GetParentCategories();
            gvParents.DataBind();
            gvCategories.DataSource = service.GetCategories();
            gvCategories.DataBind();
            gvSubCategories.DataSource = service.GetSubCategories();
            gvSubCategories.DataBind();
            BindAvailability();
            BindMappings();
        }

        private void BindAvailability()
        {
            lblAvailabilityMessage.Text = string.Empty;
            var matrix = new TaxonomyAvailabilityAdminService().GetMatrix();
            var hasRows = matrix.RequestTypes.Count > 0 && matrix.Parents.Count > 0;
            pnlAvailabilityMatrix.Visible = hasRows;
            lblAvailabilityEmpty.Visible = !hasRows;
            if (!hasRows)
            {
                lblAvailabilityEmpty.Text = matrix.Parents.Count == 0
                    ? "Add a parent category before choosing request type parents."
                    : "No active request types are available.";
            }

            rptAvailability.DataSource = matrix.RequestTypes;
            rptAvailability.DataBind();
        }

        protected void rptAvailability_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var row = (TaxonomyRequestTypeAvailabilityRow)e.Item.DataItem;
            var cells = (Repeater)e.Item.FindControl("rptCells");
            cells.DataSource = row.Cells ?? new List<TaxonomyAvailabilityCell>();
            cells.DataBind();
        }

        protected void rptCells_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var cell = (TaxonomyAvailabilityCell)e.Item.DataItem;
            var categories = (Repeater)e.Item.FindControl("rptCategories");
            categories.DataSource = cell.Categories ?? new List<TaxonomyCategoryChoice>();
            categories.DataBind();
        }

        protected void rptCategories_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item
                && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            var category = (TaxonomyCategoryChoice)e.Item.DataItem;
            var items = (Repeater)e.Item.FindControl("rptItems");
            items.DataSource = category.Items ?? new List<TaxonomyItemChoice>();
            items.DataBind();
        }

        protected void btnSaveAvailability_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission())
            {
                return;
            }

            var selections = new List<TaxonomyParentSelection>();
            foreach (RepeaterItem item in rptAvailability.Items)
            {
                if (item.ItemType != ListItemType.Item
                    && item.ItemType != ListItemType.AlternatingItem)
                {
                    continue;
                }

                int requestTypeId;
                var requestTypeField = item.FindControl("hfRequestTypeId") as HiddenField;
                if (requestTypeField == null
                    || !int.TryParse(requestTypeField.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out requestTypeId))
                {
                    ShowAvailabilityMessage("Unable to read the request type catalog.", false);
                    return;
                }

                var cells = item.FindControl("rptCells") as Repeater;
                if (cells == null)
                {
                    ShowAvailabilityMessage("Unable to read the request type catalog.", false);
                    return;
                }

                foreach (RepeaterItem cell in cells.Items)
                {
                    if (cell.ItemType != ListItemType.Item
                        && cell.ItemType != ListItemType.AlternatingItem)
                    {
                        continue;
                    }

                    int categoryId;
                    var categoryField = cell.FindControl("hfCategoryId") as HiddenField;
                    var available = cell.FindControl("chkAvailable") as CheckBox;
                    if (categoryField == null
                        || available == null
                        || !int.TryParse(categoryField.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out categoryId))
                    {
                        ShowAvailabilityMessage("Unable to read the request type catalog.", false);
                        return;
                    }

                    var leaves = new List<TaxonomyLeafSelection>();
                    var branches = cell.FindControl("rptCategories") as Repeater;
                    if (branches != null)
                    {
                        foreach (RepeaterItem branch in branches.Items)
                        {
                            if (branch.ItemType != ListItemType.Item
                                && branch.ItemType != ListItemType.AlternatingItem)
                            {
                                continue;
                            }

                            int subCategoryId;
                            var subField = branch.FindControl("hfSubCategoryId") as HiddenField;
                            var categoryBox = branch.FindControl("chkCategory") as CheckBox;
                            if (subField == null
                                || categoryBox == null
                                || !int.TryParse(subField.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out subCategoryId))
                            {
                                ShowAvailabilityMessage("Unable to read the request type catalog.", false);
                                return;
                            }

                            var itemList = branch.FindControl("rptItems") as Repeater;
                            if (itemList == null || itemList.Items.Count == 0)
                            {
                                leaves.Add(new TaxonomyLeafSelection
                                {
                                    SubCategoryId = subCategoryId,
                                    IsSelected = categoryBox.Checked
                                });
                                continue;
                            }

                            foreach (RepeaterItem leaf in itemList.Items)
                            {
                                if (leaf.ItemType != ListItemType.Item
                                    && leaf.ItemType != ListItemType.AlternatingItem)
                                {
                                    continue;
                                }

                                int itemId;
                                var itemField = leaf.FindControl("hfItemId") as HiddenField;
                                var itemBox = leaf.FindControl("chkItem") as CheckBox;
                                if (itemField == null
                                    || itemBox == null
                                    || !int.TryParse(itemField.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out itemId))
                                {
                                    ShowAvailabilityMessage("Unable to read the request type catalog.", false);
                                    return;
                                }

                                leaves.Add(new TaxonomyLeafSelection
                                {
                                    SubCategoryId = subCategoryId,
                                    ItemId = itemId,
                                    IsSelected = itemBox.Checked
                                });
                            }
                        }
                    }

                    selections.Add(new TaxonomyParentSelection
                    {
                        RequestTypeId = requestTypeId,
                        CategoryId = categoryId,
                        IsAvailable = available.Checked,
                        Leaves = leaves
                    });
                }
            }

            var result = new TaxonomyAvailabilityAdminService()
                .SaveCatalog(selections, CurrentEmployeeCode);
            if (!result.Succeeded)
            {
                ShowAvailabilityMessage(result.Error, false);
                return;
            }

            BindAll();
            ShowAvailabilityMessage("Request type catalog saved.", true);
        }

        protected void btnAddMapping_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission())
            {
                return;
            }

            ClearMappingMessage();

            int? categoryId;
            int? subCategoryId;
            int? itemId;
            string selectionError;
            if (!TryReadNewMappingTarget(out categoryId, out subCategoryId, out itemId, out selectionError))
            {
                ShowMappingMessage(selectionError, false);
                return;
            }

            var result = new SupportMappingAdminService().Add(
                CurrentEmployeeCode,
                categoryId,
                subCategoryId,
                itemId,
                pickMappingAgent.SelectedCode,
                SelectedBranchScope(ddlMappingBranch),
                pnlMappingHomeBranchOverride.Visible && chkAllowOtherHomeBranch.Checked,
                txtOtherHomeBranchReason.Text);
            if (!result.Succeeded)
            {
                ShowMappingMessage(result.Error, false);
                return;
            }

            pickMappingAgent.Clear();
            chkAllowOtherHomeBranch.Checked = false;
            txtOtherHomeBranchReason.Text = string.Empty;
            ShowMappingMessage("Support agent mapping saved.", true);
            BindAll();
        }

        protected void gvMappings_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "Save")
            {
                return;
            }

            if (!DemandManagePermission())
            {
                return;
            }

            ClearMappingMessage();
            int id;
            if (!TryReadId(e, out id))
            {
                ShowMappingMessage("Unable to read the mapping row.", false);
                return;
            }

            var row = FindCommandRow(gvMappings, e);
            var agentPicker = row == null ? null : row.FindControl("pickAgent") as global::AnmolDristi.Controls.EmployeePicker;
            var activeBox = row == null ? null : row.FindControl("chkActive") as CheckBox;
            var overrideBox = row == null ? null : row.FindControl("chkAllowOtherHomeBranch") as CheckBox;
            var overrideReason = row == null ? null : row.FindControl("txtOtherHomeBranchReason") as TextBox;
            if (agentPicker == null || activeBox == null)
            {
                ShowMappingMessage("Unable to read the mapping row.", false);
                return;
            }

            var result = new SupportMappingAdminService().Save(
                CurrentEmployeeCode,
                id,
                agentPicker.SelectedCode,
                activeBox.Checked,
                overrideBox != null && overrideBox.Checked,
                overrideReason == null ? null : overrideReason.Text);
            if (!result.Succeeded)
            {
                ShowMappingMessage(result.Error, false);
                return;
            }

            ShowMappingMessage("Support agent mapping saved.", true);
            BindAll();
        }

        protected void gvMappings_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            var entry = (SupportMappingRowDto)e.Row.DataItem;
            // The picker shows the saved agent (any status) and searches by name or code to change it.
            var agentPicker = (global::AnmolDristi.Controls.EmployeePicker)e.Row.FindControl("pickAgent");
            agentPicker.SetSelectedCode(entry.AgentCode);

            e.Row.Attributes["data-parent-id"] = entry.CategoryId.HasValue
                ? entry.CategoryId.Value.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            e.Row.Attributes["data-category-id"] = entry.SubCategoryId.HasValue
                ? entry.SubCategoryId.Value.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            e.Row.Attributes["data-agent"] = EmployeeLabel(entry.AgentName, entry.AgentCode);
            e.Row.Attributes["data-active"] = entry.IsActive ? "1" : "0";

            var overrideBox = e.Row.FindControl("chkAllowOtherHomeBranch") as CheckBox;
            var overrideReason = e.Row.FindControl("txtOtherHomeBranchReason") as TextBox;
            var branchRow = entry.BranchId.HasValue;
            if (overrideBox != null)
            {
                overrideBox.Visible = branchRow;
            }

            if (overrideReason != null)
            {
                overrideReason.Visible = branchRow;
            }
        }

        private void BindMappings()
        {
            var page = new SupportMappingAdminService().GetForCompany(CurrentEmployeeCode);
            if (!string.IsNullOrEmpty(page.Error))
            {
                ShowMappingMessage(page.Error, false);
            }

            BindBranchScopes(ddlMappingBranch, page.Branches);
            phMappingBranchNote.Visible = ddlMappingBranch.Visible;
            pnlMappingHomeBranchOverride.Visible =
                ddlMappingBranch.Visible && page.OverrideColumnsInstalled;
            if (gvMappings.Columns.Count > 7)
            {
                gvMappings.Columns[7].Visible = page.OverrideColumnsInstalled;
            }
            BindMappingChoices(ddlMappingParent, page.Parents, "-- Select parent category --");
            BindMappingChoices(ddlMappingCategory, page.Categories, "-- Parent category only --");
            BindMappingChoices(ddlMappingSubCategory, page.SubCategories, "-- Category only --");
            BindGroupMappings(page);
            gvMappings.DataSource = page.Rows ?? new List<SupportMappingRowDto>();
            gvMappings.DataBind();
        }

        /// <summary>
        /// Company-wide plus each enrolled service branch. Hidden when the
        /// company has none, so the page behaves as before enrolment.
        /// </summary>
        private static void BindBranchScopes(DropDownList list, IList<ServiceBranchOptionDto> branches)
        {
            var previous = list.SelectedValue;
            list.Items.Clear();
            list.Items.Add(new ListItem("Company-wide", string.Empty));
            if (branches != null)
            {
                foreach (var branch in branches)
                {
                    list.Items.Add(new ListItem(
                        "Branch: " + branch.Name,
                        branch.BranchId.ToString(CultureInfo.InvariantCulture)));
                }
            }

            list.Visible = list.Items.Count > 1;
            var keep = list.Items.FindByValue(previous ?? string.Empty);
            if (keep != null)
            {
                list.ClearSelection();
                keep.Selected = true;
            }
        }

        private static int? SelectedBranchScope(DropDownList list)
        {
            int branchId;
            if (list.Visible && int.TryParse(list.SelectedValue, out branchId) && branchId > 0)
            {
                return branchId;
            }

            return null;
        }

        private static void BindMappingChoices(
            DropDownList list,
            IList<MappingChoiceDto> choices,
            string placeholder)
        {
            list.Items.Clear();
            list.Items.Add(new ListItem(placeholder, string.Empty));
            if (choices == null)
            {
                return;
            }

            foreach (var choice in choices)
            {
                var item = new ListItem(choice.Name, choice.Id.ToString(CultureInfo.InvariantCulture));
                if (choice.ParentId > 0)
                {
                    item.Attributes["data-parent"] = choice.ParentId.ToString(CultureInfo.InvariantCulture);
                }

                list.Items.Add(item);
            }
        }

        private bool TryReadNewMappingTarget(
            out int? categoryId,
            out int? subCategoryId,
            out int? itemId,
            out string error)
        {
            return TryReadTarget(
                ddlMappingParent,
                ddlMappingCategory,
                ddlMappingSubCategory,
                out categoryId,
                out subCategoryId,
                out itemId,
                out error);
        }

        private static bool TryReadTarget(
            DropDownList parentList,
            DropDownList categoryList,
            DropDownList subCategoryList,
            out int? categoryId,
            out int? subCategoryId,
            out int? itemId,
            out string error)
        {
            categoryId = null;
            subCategoryId = null;
            itemId = null;
            error = null;

            int parentId;
            if (!int.TryParse(parentList.SelectedValue, out parentId) || parentId <= 0)
            {
                error = "Select a parent category.";
                return false;
            }

            categoryId = parentId;
            int categorySelection;
            if (int.TryParse(categoryList.SelectedValue, out categorySelection) && categorySelection > 0)
            {
                subCategoryId = categorySelection;
            }

            int subCategorySelection;
            if (int.TryParse(subCategoryList.SelectedValue, out subCategorySelection) && subCategorySelection > 0)
            {
                if (!subCategoryId.HasValue)
                {
                    error = "Select a category before a sub-category.";
                    return false;
                }

                itemId = subCategorySelection;
            }

            return true;
        }

        // What: Support Group Fallback Mapping panel (company-wide).
        // Why:  Phase E. Shown and writable only with the group-owner
        //       permission as well as the category permission.
        protected void btnAddGroupMapping_Click(object sender, EventArgs e)
        {
            if (!DemandManagePermission() || !DemandGroupPermission())
            {
                return;
            }

            ClearGroupMappingMessage();
            int? categoryId;
            int? subCategoryId;
            int? itemId;
            string selectionError;
            if (!TryReadTarget(
                ddlGroupMapParent,
                ddlGroupMapCategory,
                ddlGroupMapSubCategory,
                out categoryId,
                out subCategoryId,
                out itemId,
                out selectionError))
            {
                ShowGroupMappingMessage(selectionError, false);
                return;
            }

            int groupId;
            if (!int.TryParse(ddlGroupMapGroup.SelectedValue, out groupId) || groupId <= 0)
            {
                ShowGroupMappingMessage("Select an active support group.", false);
                return;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            var result = new SupportGroupAdminService().SaveMapping(
                companyId,
                groupId,
                categoryId.Value,
                subCategoryId,
                itemId,
                CurrentEmployeeCode,
                SelectedBranchScope(ddlGroupMapBranch));
            if (!result.Success)
            {
                ShowGroupMappingMessage(result.Error, false);
                return;
            }

            ShowGroupMappingMessage("Support group fallback mapping saved.", true);
            BindAll();
        }

        protected void gvGroupMappings_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "DeactivateGroupMapping")
            {
                return;
            }

            if (!DemandManagePermission() || !DemandGroupPermission())
            {
                return;
            }

            ClearGroupMappingMessage();
            int id;
            if (!TryReadId(e, out id))
            {
                ShowGroupMappingMessage("Unable to read the mapping row.", false);
                return;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(CurrentEmployeeCode);
            var result = new SupportGroupAdminService().DeactivateMapping(
                companyId, id, CurrentEmployeeCode);
            if (!result.Success)
            {
                ShowGroupMappingMessage(result.Error, false);
                return;
            }

            ShowGroupMappingMessage("Support group fallback mapping deactivated.", true);
            BindAll();
        }

        private void BindGroupMappings(SupportMappingPageDto page)
        {
            if (!pnlGroupFallback.Visible)
            {
                return;
            }

            BindBranchScopes(ddlGroupMapBranch, page.Branches);
            BindMappingChoices(ddlGroupMapParent, page.Parents, "-- Select parent category --");
            BindMappingChoices(ddlGroupMapCategory, page.Categories, "-- Parent category only --");
            BindMappingChoices(ddlGroupMapSubCategory, page.SubCategories, "-- Category only --");

            ddlGroupMapGroup.Items.Clear();
            ddlGroupMapGroup.Items.Add(new ListItem("-- Select support group --", string.Empty));
            var companyId = page.CompanyId;
            var service = new SupportGroupAdminService();
            foreach (var entry in service.ListGroups(companyId))
            {
                if (!entry.IsActive)
                {
                    continue;
                }

                ddlGroupMapGroup.Items.Add(new ListItem(
                    entry.IsCompanyDefault ? entry.Name + " (company default)" : entry.Name,
                    entry.Id.ToString(CultureInfo.InvariantCulture)));
            }

            gvGroupMappings.DataSource = service.ListCompanyMappings(companyId);
            gvGroupMappings.DataBind();
        }

        private bool DemandGroupPermission()
        {
            RequirePermission(GroupManagePermission);
            return HasPermission(GroupManagePermission);
        }

        private void ClearGroupMappingMessage()
        {
            lblGroupMappingMessage.Text = string.Empty;
        }

        private void ShowGroupMappingMessage(string message, bool success)
        {
            lblGroupMappingMessage.Text = message ?? string.Empty;
            lblGroupMappingMessage.ForeColor = success ? Color.Green : Color.Red;
        }

        private static string EmployeeLabel(string name, string code)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return code ?? string.Empty;
            }

            return name + " (" + code + ")";
        }

        private void ClearMappingMessage()
        {
            lblMappingMessage.Text = string.Empty;
        }

        private void ShowMappingMessage(string message, bool success)
        {
            lblMappingMessage.Text = message ?? string.Empty;
            lblMappingMessage.ForeColor = success ? Color.Green : Color.Red;
        }

        private static void BindAddList(DropDownList list, IList<CatalogOptionDto> options, string placeholder)
        {
            list.Items.Clear();
            list.Items.Add(new ListItem(placeholder, string.Empty));
            foreach (var option in options)
            {
                list.Items.Add(new ListItem(
                    option.Name,
                    option.Id.ToString(CultureInfo.InvariantCulture)));
            }
        }

        private static void BindChildParentCell(
            GridViewRow row,
            CatalogEntryDto entry,
            IList<CatalogOptionDto> options)
        {
            var label = row.FindControl("lblParent") as Label;
            var dropdown = row.FindControl("ddlParent") as DropDownList;
            if (label == null || dropdown == null)
            {
                return;
            }

            if (entry.IsReferenced)
            {
                label.Visible = true;
                label.Text = FormatParent(entry.ParentName, entry.ParentIsActive);
                dropdown.Visible = false;
                return;
            }

            label.Visible = false;
            dropdown.Visible = true;
            dropdown.Items.Clear();

            var found = false;
            if (options != null)
            {
                foreach (var option in options)
                {
                    dropdown.Items.Add(new ListItem(
                        option.Name,
                        option.Id.ToString(CultureInfo.InvariantCulture)));
                    if (option.Id == entry.ParentId)
                    {
                        found = true;
                    }
                }
            }

            if (!found)
            {
                var inactiveName = string.IsNullOrEmpty(entry.ParentName)
                    ? "Current parent (inactive)"
                    : entry.ParentName + " (inactive)";
                dropdown.Items.Insert(0, new ListItem(
                    inactiveName,
                    entry.ParentId.ToString(CultureInfo.InvariantCulture)));
            }

            dropdown.SelectedValue = entry.ParentId.ToString(CultureInfo.InvariantCulture);
        }

        private static string FormatParent(string name, bool parentIsActive)
        {
            var text = HttpUtility.HtmlEncode(name ?? string.Empty);
            return parentIsActive ? text : text + " (inactive)";
        }

        private static GridViewRow FindCommandRow(GridView grid, GridViewCommandEventArgs e)
        {
            var source = e.CommandSource as Control;
            if (source == null)
            {
                return null;
            }

            var row = source.NamingContainer as GridViewRow;
            if (row == null || row.RowIndex < 0 || row.RowIndex >= grid.Rows.Count)
            {
                return null;
            }

            return grid.Rows[row.RowIndex];
        }

        private static bool TryReadId(GridViewCommandEventArgs e, out int id)
        {
            return int.TryParse(Convert.ToString(e.CommandArgument), out id);
        }

        private static bool TryReadEditableRow(GridViewRow row, out string name, out bool isActive)
        {
            name = null;
            isActive = false;
            var textBox = row.FindControl("txtName") as TextBox;
            var checkBox = row.FindControl("chkActive") as CheckBox;
            if (textBox == null || checkBox == null)
            {
                return false;
            }

            name = textBox.Text;
            isActive = checkBox.Checked;
            return true;
        }

        private static bool TryReadSortOrder(GridViewRow row, out int sortOrder, out string error)
        {
            sortOrder = 0;
            error = null;
            var textBox = row.FindControl("txtSortOrder") as TextBox;
            if (textBox == null)
            {
                error = "Unable to read the display order.";
                return false;
            }

            var text = (textBox.Text ?? string.Empty).Trim();
            if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out sortOrder)
                || sortOrder < 0
                || sortOrder > 999999)
            {
                error = "Enter a whole number from 0 through 999999 for the display order.";
                return false;
            }

            return true;
        }

        private static void StampCatalogRow(GridViewRow row, string level, CatalogEntryDto entry)
        {
            if (row.RowType != DataControlRowType.DataRow)
            {
                return;
            }

            row.Attributes["data-level"] = level;
            row.Attributes["data-id"] = entry.Id.ToString(CultureInfo.InvariantCulture);
            row.Attributes["data-name"] = entry.Name ?? string.Empty;
            row.Attributes["data-active"] = entry.IsActive ? "1" : "0";
            row.Attributes["data-root-id"] = entry.RootCategoryId.ToString(CultureInfo.InvariantCulture);
            if (level != "parent")
            {
                row.Attributes["data-parent-id"] = entry.ParentId.ToString(CultureInfo.InvariantCulture);
                row.Attributes["data-parent-name"] = entry.ParentName ?? string.Empty;
            }
        }

        private bool HasSignedInUserAndBranch()
        {
            if (Session["WORKMAN"] == null
                || string.IsNullOrWhiteSpace(Convert.ToString(Session["WORKMAN"])))
            {
                return false;
            }

            int userId;
            int branchId;
            return Session["USERID"] != null
                && int.TryParse(
                    Convert.ToString(Session["USERID"]),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out userId)
                && userId > 0
                && Session["BRANCH"] != null
                && int.TryParse(
                    Convert.ToString(Session["BRANCH"]),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out branchId)
                && branchId > 0;
        }

        private static bool TryReadParentId(GridViewRow row, out int parentId, out string error)
        {
            parentId = 0;
            error = null;
            // A referenced row does not render the parent dropdown, so its items
            // are absent on postback. Read the dropdown only when it posted a choice.
            // Otherwise keep the hidden parent id. The service still refuses a move
            // when the row is referenced.
            var dropdown = row.FindControl("ddlParent") as DropDownList;
            if (dropdown != null
                && dropdown.Visible
                && dropdown.Items.Count > 0
                && int.TryParse(dropdown.SelectedValue, out parentId))
            {
                return true;
            }

            var hidden = row.FindControl("hfParentId") as HiddenField;
            if (hidden != null && int.TryParse(hidden.Value, out parentId))
            {
                return true;
            }

            error = "Unable to read the parent entry.";
            return false;
        }

        private bool DemandManagePermission()
        {
            RequirePermission(ManagePermission);
            return HasPermission(ManagePermission);
        }

        private void ClearMessage()
        {
            lblMessage.Text = string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblMessage.Text = message ?? string.Empty;
            lblMessage.ForeColor = success ? Color.Green : Color.Red;
        }

        private void ShowAvailabilityMessage(string message, bool success)
        {
            lblAvailabilityMessage.Text = message ?? string.Empty;
            lblAvailabilityMessage.ForeColor = success ? Color.Green : Color.Red;
        }
    }
}
