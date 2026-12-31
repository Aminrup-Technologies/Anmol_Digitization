<%-- ========================================================================
     File:    CategoryConfig.aspx
     Layer:   UI — Presentation
     When:    2026-11-25
     What:    ITSM admin page for the global catalog. Parent Category is
              itsm.MST_Category, Category is itsm.MST_SubCategory, and
              Sub-Category is itsm.MST_Item. Sub-Category stays optional
              on ticket create. Entries are deactivated, not deleted.
     Why:     Phase 1B R1. Administration is a separate page from ticket
              create so existing selection control IDs stay in place.
              The page requires ITSM.CategoryConfig.Manage.
     When:    2026-11-26
     What:    Browser filter for the loaded grids, and an Order box on
              each row. Save still posts the name, order, and active flag.
              Search does not post back. Deactivate asks before posting.
              A separate panel edits itsm.MST_SupportMapping for the
              signed-in branch. The same Manage permission is required.
     Why:     Display order is shared with Create Ticket. Typing must not
              save or delete a row. Mapping uses the existing dispatch
              table and does not change ticket assignment.
     When:    2026-12-04
     What:    Phase E company-wide routing. The agent mapping panel is now
              company-wide (no branch, no branch default) and a new Support
              Group Fallback Mapping panel maps a Parent Category, Category
              or Sub-Category to an active company support group. The group
              panel also needs ITSM.ApprovalConfig.Manage, which owns groups.
     Why:     Owner-confirmed company-wide category routing. Agent beats
              group; the company default group is set on SupportGroupConfig.
     ======================================================================== --%>
<%@ Page Title="ITSM Category Configuration" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="CategoryConfig.aspx.cs" Inherits="AnmolDristi.ITSM.UI.CategoryConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Resources/select2/dist/css/select2.min.css") %>" rel="stylesheet" />
    <style type="text/css">
        .itsm-colhead { white-space: nowrap; }
        .itsm-colinfo {
            margin-left: 4px;
            padding: 0 2px;
            border: 0;
            background: transparent;
            color: #73879C;
            font-size: 13px;
            line-height: 1;
            vertical-align: baseline;
        }
        .itsm-colinfo:focus { outline: 1px solid #2A3F54; }
        .itsm-master-steps {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin: 0 0 14px;
            padding: 0;
            list-style: none;
        }
        .itsm-master-steps li {
            padding: 6px 10px;
            color: #2A3F54;
            background: #f7f7f7;
            border: 1px solid #E6E9ED;
            border-radius: 4px;
            font-size: 13px;
        }
        .itsm-master-steps li span {
            margin-right: 6px;
            color: #1ABB9C;
            font-weight: bold;
        }
        .rt-parent-card {
            margin-bottom: 16px;
            background: #fff;
            border: 1px solid #E6E9ED;
            border-radius: 4px;
        }
        .rt-parent-card-head {
            padding: 12px 14px;
            background: #f7f7f7;
            border-bottom: 1px solid #E6E9ED;
        }
        .rt-parent-card-head strong { color: #2A3F54; }
        .rt-hidden-note {
            display: inline-block;
            margin-left: 6px;
            color: #c47b00;
            font-size: 12px;
            font-weight: normal;
        }
        .rt-selected-summary {
            margin-top: 4px;
            color: #73879C;
            font-size: 12px;
        }
        .rt-parent-filter { margin-bottom: 8px; }
        .rt-parent-list {
            max-height: 520px;
            overflow: auto;
            padding: 0 14px 8px;
        }
        .rt-parent-choice {
            padding: 7px 2px;
            border-bottom: 1px solid #f2f2f2;
        }
        .rt-parent-line { display: flex; align-items: center; }
        .rt-parent-choice label,
        .rt-category-choice label,
        .rt-item-choice label {
            margin: 0 0 0 8px;
            font-weight: normal;
            cursor: pointer;
        }
        .rt-branch-list { margin: 4px 0 4px 22px; }
        .rt-category-choice { padding: 4px 0; }
        .rt-item-choice { margin-left: 18px; padding: 2px 0; }
        .rt-parent-choice.is-inactive { color: #888; }
        .rt-availability-tools { margin-bottom: 12px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <itsm:Dialog runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">

                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-sitemap"></i> ITSM Category Configuration</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <ol class="itsm-master-steps">
                            <li><span>1</span>Parent Category</li>
                            <li><span>2</span>Category, under a parent</li>
                            <li><span>3</span>Sub-Category, optional on a ticket</li>
                            <li><span>4</span>Request type, which parents Create Ticket may use</li>
                        </ol>
                        <p>
                            The catalog is shared by every company. Deactivate an entry to hide it from new tickets.
                            Existing tickets keep the entry they already stored. A category or sub-category that is
                            already used by a ticket or a support mapping cannot be moved to another parent.
                            Search and the parent and category lists only hide rows already on this page. They do not
                            save or remove entries. Order is a whole number from 0 through 999999. Lower numbers appear
                            first, and the same number stays in id order. Save stores the name, the order, and whether
                            the entry is active.
                        </p>
                        <div class="form-inline" id="catalogFilterBar" style="margin-bottom: 4px;">
                            <label for="txtCatalogFilter">Search</label>
                            <input type="text" id="txtCatalogFilter" class="form-control" maxlength="100"
                                placeholder="Type to narrow the catalog" autocomplete="off"
                                style="margin: 0 12px 8px 6px;" />
                            <label for="ddlFilterParent">Parent category</label>
                            <select id="ddlFilterParent" class="form-control" style="margin: 0 12px 8px 6px;">
                                <option value="">All parent categories</option>
                            </select>
                            <label for="ddlFilterCategory">Category</label>
                            <select id="ddlFilterCategory" class="form-control" style="margin: 0 0 8px 6px;">
                                <option value="">All categories</option>
                            </select>
                        </div>
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-parent-categories"><i class="fa fa-folder"></i> Parent Categories</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:TextBox ID="txtNewParentName" runat="server" MaxLength="100"
                                CssClass="form-control" placeholder="New parent category" />
                            <asp:Button ID="btnAddParent" runat="server" Text="Add parent category"
                                CssClass="btn btn-primary" CausesValidation="false"
                                OnClick="btnAddParent_Click" />
                        </div>
                        <asp:GridView ID="gvParents" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvParents_RowCommand"
                            OnRowDataBound="gvParents_RowDataBound"
                            EmptyDataText="No parent categories have been added.">
                            <Columns>
                                <asp:TemplateField HeaderText="Parent Category">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtName" runat="server" MaxLength="100" CssClass="form-control"
                                            Text='<%# Eval("Name") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="90px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Order
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999."
                                                aria-label="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtSortOrder" runat="server" MaxLength="6" CssClass="form-control"
                                            Text='<%# Eval("SortOrder") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="80px" ItemStyle-HorizontalAlign="Center">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Active
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category."
                                                aria-label="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkActive" runat="server" Checked='<%# Eval("IsActive") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="130px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">In use
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this parent category id only. Child rows are not counted. Not Referenced means the current check found no matching ticket or support mapping."
                                                aria-label="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this parent category id only. Child rows are not counted. Not Referenced means the current check found no matching ticket or support mapping.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:Label ID="lblInUse" runat="server" Style="white-space:nowrap;" Text='<%# (bool)Eval("IsReferenced") ? "Referenced" : "Not Referenced" %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="90px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSaveParent" runat="server" CommandName="Save"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-primary btn-xs"
                                            CausesValidation="false" Text="Save"
                                            OnClientClick="return ITSM.CategoryConfig.confirmSave(this);" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <p id="catalogEmptyParents" style="display: none; margin-top: 8px;">No parent categories match this filter.</p>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-categories"><i class="fa fa-folder-open"></i> Categories</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlNewCategoryParent" runat="server" CssClass="form-control" />
                            <asp:TextBox ID="txtNewCategoryName" runat="server" MaxLength="100"
                                CssClass="form-control" placeholder="New category" />
                            <asp:Button ID="btnAddCategory" runat="server" Text="Add category"
                                CssClass="btn btn-primary" CausesValidation="false"
                                OnClick="btnAddCategory_Click" />
                        </div>
                        <asp:GridView ID="gvCategories" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvCategories_RowCommand"
                            OnRowDataBound="gvChild_RowDataBound"
                            EmptyDataText="No categories have been added.">
                            <Columns>
                                <asp:TemplateField HeaderText="Parent Category">
                                    <ItemTemplate>
                                        <asp:HiddenField ID="hfParentId" runat="server" Value='<%# Eval("ParentId") %>' />
                                        <asp:Label ID="lblParent" runat="server" />
                                        <asp:DropDownList ID="ddlParent" runat="server" CssClass="form-control" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Category">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtName" runat="server" MaxLength="100" CssClass="form-control"
                                            Text='<%# Eval("Name") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="90px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Order
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999."
                                                aria-label="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtSortOrder" runat="server" MaxLength="6" CssClass="form-control"
                                            Text='<%# Eval("SortOrder") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="80px" ItemStyle-HorizontalAlign="Center">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Active
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category."
                                                aria-label="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkActive" runat="server" Checked='<%# Eval("IsActive") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="130px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">In use
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this category id or a sub-category under it, and Referenced keeps the parent from being changed. Not Referenced means the current check found no matching ticket or support mapping."
                                                aria-label="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this category id or a sub-category under it, and Referenced keeps the parent from being changed. Not Referenced means the current check found no matching ticket or support mapping.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:Label ID="lblInUse" runat="server" Style="white-space:nowrap;" Text='<%# (bool)Eval("IsReferenced") ? "Referenced" : "Not Referenced" %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="90px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSaveCategory" runat="server" CommandName="Save"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-primary btn-xs"
                                            CausesValidation="false" Text="Save"
                                            OnClientClick="return ITSM.CategoryConfig.confirmSave(this);" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <p id="catalogEmptyCategories" style="display: none; margin-top: 8px;">No categories match this filter.</p>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-sub-categories"><i class="fa fa-tag"></i> Sub-Categories</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>Sub-category is optional when a ticket is created.</p>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlNewSubCategoryParent" runat="server" CssClass="form-control" />
                            <asp:TextBox ID="txtNewSubCategoryName" runat="server" MaxLength="100"
                                CssClass="form-control" placeholder="New sub-category" />
                            <asp:Button ID="btnAddSubCategory" runat="server" Text="Add sub-category"
                                CssClass="btn btn-primary" CausesValidation="false"
                                OnClick="btnAddSubCategory_Click" />
                        </div>
                        <asp:GridView ID="gvSubCategories" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvSubCategories_RowCommand"
                            OnRowDataBound="gvChild_RowDataBound"
                            EmptyDataText="No sub-categories have been added.">
                            <Columns>
                                <asp:TemplateField HeaderText="Category">
                                    <ItemTemplate>
                                        <asp:HiddenField ID="hfParentId" runat="server" Value='<%# Eval("ParentId") %>' />
                                        <asp:Label ID="lblParent" runat="server" />
                                        <asp:DropDownList ID="ddlParent" runat="server" CssClass="form-control" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Sub-Category">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtName" runat="server" MaxLength="100" CssClass="form-control"
                                            Text='<%# Eval("Name") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="90px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Order
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999."
                                                aria-label="Listed by this number, lowest first. The same number is ordered by id. Save stores a whole number from 0 through 999999. A new row is one higher than the highest number in its list, or 0 if the list is empty, and stops at 999999.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtSortOrder" runat="server" MaxLength="6" CssClass="form-control"
                                            Text='<%# Eval("SortOrder") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="80px" ItemStyle-HorizontalAlign="Center">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">Active
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category."
                                                aria-label="Save writes this checkbox to the catalog row. Create Ticket includes the row only when it is active and its parents are active. Clearing it does not delete the row or change tickets or support mappings. An inactive parent blocks saving an active category. An inactive category or parent blocks saving an active sub-category.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkActive" runat="server" Checked='<%# Eval("IsActive") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField ItemStyle-Width="130px">
                                    <HeaderTemplate>
                                        <span class="itsm-colhead">In use
                                            <button type="button" class="itsm-colinfo" data-toggle="tooltip"
                                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                                title="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this sub-category id, and Referenced keeps the category from being changed. Not Referenced means the current check found no matching ticket or support mapping."
                                                aria-label="Referenced means the record is linked to existing tickets or support mappings, and existing reference rules may restrict changes to this record or its parent. This check counts this sub-category id, and Referenced keeps the category from being changed. Not Referenced means the current check found no matching ticket or support mapping.">
                                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                                            </button>
                                        </span>
                                    </HeaderTemplate>
                                    <ItemTemplate>
                                        <asp:Label ID="lblInUse" runat="server" Style="white-space:nowrap;" Text='<%# (bool)Eval("IsReferenced") ? "Referenced" : "Not Referenced" %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="90px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSaveSubCategory" runat="server" CommandName="Save"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-primary btn-xs"
                                            CausesValidation="false" Text="Save"
                                            OnClientClick="return ITSM.CategoryConfig.confirmSave(this);" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <p id="catalogEmptySubCategories" style="display: none; margin-top: 8px;">No sub-categories match this filter.</p>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-request-type-parents"><i class="fa fa-check-square-o"></i> Request Type Parents</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Tick a parent, then tick the categories and sub-categories that request type may use.
                            A parent with every box ticked keeps the whole shared list under it.
                            Clear a sub-category to hide it from that request type only. Another request type can keep
                            the same parent with a different list. A request type with no parent ticked is hidden
                            from Create Ticket. Saving does not change support group routing, approval, or tickets
                            that already stored a category.
                        </p>
                        <asp:Label ID="lblAvailabilityMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <asp:Panel ID="pnlAvailabilityMatrix" runat="server">
                            <div class="rt-availability-tools">
                                <label style="font-weight: normal;">
                                    <input type="checkbox" id="chkShowInactiveParents" />
                                    Show inactive parents
                                </label>
                            </div>
                            <div class="row">
                                <asp:Repeater ID="rptAvailability" runat="server"
                                    OnItemDataBound="rptAvailability_ItemDataBound">
                                    <ItemTemplate>
                                        <div class="col-md-4 col-sm-6 col-xs-12">
                                            <div class="rt-parent-card">
                                                <div class="rt-parent-card-head">
                                                    <asp:HiddenField ID="hfRequestTypeId" runat="server"
                                                        Value='<%# Eval("RequestTypeId") %>' />
                                                    <strong><%# Eval("DisplayName") %></strong>
                                                    <asp:Literal runat="server"
                                                        Visible='<%# !(bool)Eval("IsVisibleOnCreate") %>'
                                                        Text="&lt;span class=&quot;rt-hidden-note&quot;&gt;Hidden on Create Ticket&lt;/span&gt;"
                                                        Mode="PassThrough" />
                                                    <div class="rt-selected-summary"><%# Eval("SelectedSummary") %></div>
                                                </div>
                                                <div style="padding: 10px 14px 0;">
                                                    <input type="text" class="form-control input-sm rt-parent-filter"
                                                        placeholder="Find a parent" autocomplete="off" />
                                                </div>
                                                <div class="rt-parent-list">
                                                    <asp:Repeater ID="rptCells" runat="server"
                                                        OnItemDataBound="rptCells_ItemDataBound">
                                                        <ItemTemplate>
                                                            <div class='rt-parent-choice<%# (bool)Eval("ParentIsActive") ? "" : " is-inactive" %>'>
                                                                <div class="rt-parent-line">
                                                                    <asp:HiddenField ID="hfCategoryId" runat="server"
                                                                        Value='<%# Eval("CategoryId") %>' />
                                                                    <asp:CheckBox ID="chkAvailable" runat="server"
                                                                        CssClass="rt-parent-box"
                                                                        Checked='<%# (bool)Eval("IsAvailable") %>'
                                                                        Text='<%# Eval("ChoiceText") %>' />
                                                                </div>
                                                                <div class="rt-branch-list"
                                                                    style='<%# (bool)Eval("IsAvailable") ? "" : "display:none;" %>'>
                                                                    <asp:Repeater ID="rptCategories" runat="server"
                                                                        OnItemDataBound="rptCategories_ItemDataBound">
                                                                        <ItemTemplate>
                                                                            <div class="rt-category-choice">
                                                                                <asp:HiddenField ID="hfSubCategoryId" runat="server"
                                                                                    Value='<%# Eval("SubCategoryId") %>' />
                                                                                <asp:CheckBox ID="chkCategory" runat="server"
                                                                                    CssClass="rt-category-box"
                                                                                    Checked='<%# (bool)Eval("IsSelected") %>'
                                                                                    Text='<%# Eval("Name") %>' />
                                                                                <asp:Repeater ID="rptItems" runat="server">
                                                                                    <ItemTemplate>
                                                                                        <div class="rt-item-choice">
                                                                                            <asp:HiddenField ID="hfItemId" runat="server"
                                                                                                Value='<%# Eval("ItemId") %>' />
                                                                                            <asp:CheckBox ID="chkItem" runat="server"
                                                                                                CssClass="rt-item-box"
                                                                                                Checked='<%# (bool)Eval("IsSelected") %>'
                                                                                                Text='<%# Eval("Name") %>' />
                                                                                        </div>
                                                                                    </ItemTemplate>
                                                                                </asp:Repeater>
                                                                            </div>
                                                                        </ItemTemplate>
                                                                    </asp:Repeater>
                                                                </div>
                                                            </div>
                                                        </ItemTemplate>
                                                    </asp:Repeater>
                                                </div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                            <asp:Button ID="btnSaveAvailability" runat="server"
                                Text="Save request type catalog" CssClass="btn btn-primary"
                                CausesValidation="false" OnClick="btnSaveAvailability_Click" />
                        </asp:Panel>
                        <asp:Label ID="lblAvailabilityEmpty" runat="server" Visible="false"></asp:Label>
                        <script type="text/javascript">
                            (function () {
                                function cards() {
                                    return document.querySelectorAll('.rt-parent-card');
                                }

                                function showInactive() {
                                    var toggle = document.getElementById('chkShowInactiveParents');
                                    return !!(toggle && toggle.checked);
                                }

                                function boxInput(marker) {
                                    if (!marker) return null;
                                    if (marker.type === 'checkbox') return marker;
                                    return marker.querySelector('input[type="checkbox"]');
                                }

                                function hasClass(el, name) {
                                    var node = el;
                                    while (node) {
                                        var text = node.className;
                                        if (typeof text === 'string' && text.indexOf(name) >= 0) return node;
                                        node = node.parentNode;
                                    }
                                    return null;
                                }

                                function apply(card) {
                                    var filter = card.querySelector('.rt-parent-filter');
                                    var query = filter ? filter.value.replace(/^\s+|\s+$/g, '').toLowerCase() : '';
                                    var choices = card.querySelectorAll('.rt-parent-choice');
                                    var selected = [];
                                    for (var i = 0; i < choices.length; i++) {
                                        var choice = choices[i];
                                        var box = boxInput(choice.querySelector('.rt-parent-box'));
                                        var parentLabel = choice.querySelector('.rt-parent-line label');
                                        var label = parentLabel
                                            ? (parentLabel.innerText || '').replace(/\s+/g, ' ').replace(/^\s+|\s+$/g, '')
                                            : '';
                                        var inactive = choice.className.indexOf('is-inactive') >= 0;
                                        var matches = !query || label.toLowerCase().indexOf(query) >= 0;
                                        var visible = matches && (!inactive || showInactive() || (box && box.checked));
                                        choice.style.display = visible ? 'block' : 'none';
                                        var branch = choice.querySelector('.rt-branch-list');
                                        if (branch) branch.style.display = (box && box.checked) ? '' : 'none';
                                        if (box && box.checked) {
                                            selected.push(label.replace(' (inactive)', ''));
                                        }
                                    }

                                    var summary = card.querySelector('.rt-selected-summary');
                                    if (!summary) {
                                        return;
                                    }

                                    summary.textContent = selected.length === 0
                                        ? 'None selected'
                                        : selected.length + ' selected: ' + selected.join(', ');
                                }

                                function refresh() {
                                    var list = cards();
                                    for (var i = 0; i < list.length; i++) {
                                        apply(list[i]);
                                    }
                                }

                                function categoryBlock(target) {
                                    var block = target;
                                    while (block && block.className.indexOf('rt-category-choice') < 0) {
                                        block = block.parentNode;
                                    }
                                    return block;
                                }

                                var list = cards();
                                for (var c = 0; c < list.length; c++) {
                                    (function (card) {
                                        card.addEventListener('change', function (event) {
                                            var target = event.target;
                                            if (target && hasClass(target, 'rt-category-box')) {
                                                var block = categoryBlock(target);
                                                if (block) {
                                                    var categoryBox = boxInput(block.querySelector('.rt-category-box'));
                                                    var items = block.querySelectorAll('.rt-item-box input[type="checkbox"]');
                                                    for (var i = 0; i < items.length; i++) items[i].checked = !!(categoryBox && categoryBox.checked);
                                                }
                                            }
                                            if (target && hasClass(target, 'rt-item-box')) {
                                                var itemBlock = categoryBlock(target);
                                                if (itemBlock) {
                                                    var itemBoxes = itemBlock.querySelectorAll('.rt-item-box input[type="checkbox"]');
                                                    var categoryInput = boxInput(itemBlock.querySelector('.rt-category-box'));
                                                    var allChecked = itemBoxes.length > 0;
                                                    for (var n = 0; n < itemBoxes.length; n++) {
                                                        if (!itemBoxes[n].checked) allChecked = false;
                                                    }
                                                    if (categoryInput && itemBoxes.length > 0) categoryInput.checked = allChecked;
                                                }
                                            }
                                            apply(card);
                                        });
                                        var filter = card.querySelector('.rt-parent-filter');
                                        if (filter) {
                                            filter.addEventListener('input', function () { apply(card); });
                                        }
                                    })(list[c]);
                                }

                                var toggle = document.getElementById('chkShowInactiveParents');
                                if (toggle) {
                                    toggle.addEventListener('change', refresh);
                                }

                                refresh();
                            })();
                        </script>
                    </div>
                </div>

                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-agent-mapping"><i class="fa fa-user"></i> Support Agent Mapping</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Company-wide mappings apply whichever branch raises the ticket.
                            A row names one active employee of your company in any branch.
                            Choose a parent category, and a category or sub-category only when that
                            level needs its own agent. An existing active row for the same selection is rejected.
                            A support agent mapping is used before any support group mapping.
                            Deactivate a row to stop new tickets from using it. Existing tickets keep their assignee.
                            The support agent lists can be searched by name or code. The agent, parent, and category filters only hide rows already on this page.
                        </p>
                        <asp:PlaceHolder ID="phMappingBranchNote" runat="server" Visible="false">
                            <p>
                                <strong>Scope:</strong> a Company-wide row serves every ticket. A row for one service branch serves
                                tickets raised for that branch, and must name an agent based in that branch.
                                The Routing Policy page decides whether branch rows are tried before company-wide rows.
                                By default the agent must be based in that branch. An admin who can save this page
                                may override that rule for one mapping and must enter a reason.
                            </p>
                        </asp:PlaceHolder>
                        <asp:Label ID="lblMappingMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlMappingBranch" runat="server" CssClass="form-control" Visible="false" />
                            <asp:DropDownList ID="ddlMappingParent" runat="server" CssClass="form-control" />
                            <asp:DropDownList ID="ddlMappingCategory" runat="server" CssClass="form-control" />
                            <asp:DropDownList ID="ddlMappingSubCategory" runat="server" CssClass="form-control" />
                            <%-- When: 2026-12-22. Search & Select Employee by name or employee code
                                 (shared EmployeePicker, same control as VMS_OrganizationDetails).
                                 The server still checks the agent is an active employee of the company,
                                 and for a branch scope that the agent is based in that branch unless a
                                 home-branch override with a reason is saved. --%>
                            <div style="display: inline-block; min-width: 340px; vertical-align: middle;">
                                <uc:EmployeePicker ID="pickMappingAgent" runat="server" ActiveOnly="true"
                                    Placeholder="Search support agent by name or employee code" />
                            </div>
                            <asp:Button ID="btnAddMapping" runat="server" Text="Add mapping"
                                CssClass="btn btn-primary" CausesValidation="false"
                                OnClick="btnAddMapping_Click" />
                        </div>
                        <asp:Panel ID="pnlMappingHomeBranchOverride" runat="server" Visible="false"
                            CssClass="form-inline" style="margin-bottom: 12px;">
                            <asp:CheckBox ID="chkAllowOtherHomeBranch" runat="server"
                                Text="Allow an agent based in another branch" />
                            <asp:TextBox ID="txtOtherHomeBranchReason" runat="server" CssClass="form-control"
                                MaxLength="1000" Width="360px" placeholder="Reason for this override" />
                        </asp:Panel>
                        <div class="form-inline" id="mappingFilterBar" style="margin-bottom: 8px;">
                            <label for="txtMappingAgentFilter">Support agent</label>
                            <input type="text" id="txtMappingAgentFilter" class="form-control" maxlength="100"
                                placeholder="Name or code" autocomplete="off"
                                style="margin: 0 12px 8px 6px;" />
                            <label for="ddlMappingFilterParent">Parent category</label>
                            <select id="ddlMappingFilterParent" class="form-control" style="margin: 0 12px 8px 6px;">
                                <option value="">All parent categories</option>
                            </select>
                            <label for="ddlMappingFilterCategory">Category</label>
                            <select id="ddlMappingFilterCategory" class="form-control" style="margin: 0 0 8px 6px;">
                                <option value="">All categories</option>
                            </select>
                        </div>
                        <asp:GridView ID="gvMappings" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvMappings_RowCommand"
                            OnRowDataBound="gvMappings_RowDataBound"
                            EmptyDataText="No support agent mappings have been added for this company.">
                            <Columns>
                                <asp:BoundField DataField="BranchName" HeaderText="Scope" />
                                <asp:BoundField DataField="Scope" HeaderText="Level" />
                                <asp:BoundField DataField="CategoryName" HeaderText="Parent Category" />
                                <asp:BoundField DataField="SubCategoryName" HeaderText="Category" />
                                <asp:BoundField DataField="ItemName" HeaderText="Sub-Category" />
                                <asp:TemplateField HeaderText="Support Agent">
                                    <ItemTemplate>
                                        <%-- When: 2026-12-22. Same shared EmployeePicker as the Add mapping bar.
                                             Pre-filled with the row's saved agent in gvMappings_RowDataBound. --%>
                                        <div style="min-width: 280px;">
                                            <uc:EmployeePicker ID="pickAgent" runat="server" ActiveOnly="true"
                                                Placeholder="Search support agent by name or employee code" />
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Active" ItemStyle-Width="80px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkActive" runat="server" Checked='<%# Eval("IsActive") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Home-branch override">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkAllowOtherHomeBranch" runat="server"
                                            Text="Allow other home branch"
                                            Checked='<%# Eval("AllowOtherHomeBranch") %>' />
                                        <asp:TextBox ID="txtOtherHomeBranchReason" runat="server"
                                            CssClass="form-control" MaxLength="1000"
                                            Text='<%# Eval("OtherHomeBranchReason") %>'
                                            placeholder="Reason for this override" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="90px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSaveMapping" runat="server" CommandName="Save"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-primary btn-xs"
                                            CausesValidation="false" Text="Save"
                                            OnClientClick="return ITSM.CategoryConfig.confirmMappingSave(this);" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        <p id="mappingEmpty" style="display: none; margin-top: 8px;">No support agent mappings match this filter.</p>
                    </div>
                </div>

                <asp:Panel ID="pnlGroupFallback" runat="server" CssClass="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-group-fallback"><i class="fa fa-users"></i> Support Group Fallback Mapping</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p>
                            Used only when no eligible support agent is mapped. A row sends a parent category,
                            category, or sub-category to an active support group of your company, whichever
                            branch raises the ticket. One active row per selection. Groups, members and the
                            company default group are managed on the Support Groups page.
                        </p>
                        <asp:Label ID="lblGroupMappingMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:DropDownList ID="ddlGroupMapBranch" runat="server" CssClass="form-control" Visible="false" />
                            <asp:DropDownList ID="ddlGroupMapParent" runat="server" CssClass="form-control" />
                            <asp:DropDownList ID="ddlGroupMapCategory" runat="server" CssClass="form-control" />
                            <asp:DropDownList ID="ddlGroupMapSubCategory" runat="server" CssClass="form-control" />
                            <asp:DropDownList ID="ddlGroupMapGroup" runat="server" CssClass="form-control" />
                            <asp:Button ID="btnAddGroupMapping" runat="server" Text="Add group mapping"
                                CssClass="btn btn-primary" CausesValidation="false"
                                OnClick="btnAddGroupMapping_Click" />
                        </div>
                        <asp:GridView ID="gvGroupMappings" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvGroupMappings_RowCommand"
                            EmptyDataText="No support group fallback mappings have been added for this company.">
                            <Columns>
                                <asp:BoundField DataField="BranchName" HeaderText="Scope" />
                                <asp:BoundField DataField="LevelLabel" HeaderText="Level" />
                                <asp:BoundField DataField="CategoryName" HeaderText="Parent Category" />
                                <asp:BoundField DataField="SubCategoryName" HeaderText="Category" />
                                <asp:BoundField DataField="ItemName" HeaderText="Sub-Category" />
                                <asp:BoundField DataField="SupportGroupName" HeaderText="Fallback Support Group" />
                                <asp:TemplateField HeaderText="Active" ItemStyle-Width="80px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate><%# (bool)Eval("IsActive") ? "Yes" : "No" %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="110px">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkDeactivateGroupMapping" runat="server"
                                            CommandName="DeactivateGroupMapping"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-warning btn-xs"
                                            CausesValidation="false" Text="Deactivate"
                                            Visible='<%# (bool)Eval("IsActive") %>'
                                            OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Deactivate fallback group mapping', message: 'New tickets will no longer use it. Existing tickets keep their group.', okText: 'Deactivate', tone: 'danger' });" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </asp:Panel>

            </div>
        </div>
    </div>
    <script type="text/javascript">
        // When: 2026-11-26
        // What: Hide already-rendered catalog rows. Parent and category
        //       selects constrain children. A name match keeps its parent
        //       and its children. Nothing here posts or writes.
        // Why:  Search must not save, delete, or reorder stored rows.
        window.ITSM = window.ITSM || {};
        ITSM.CategoryConfig = (function () {
            var parentTableId = '<%= gvParents.ClientID %>';
            var categoryTableId = '<%= gvCategories.ClientID %>';
            var subCategoryTableId = '<%= gvSubCategories.ClientID %>';

            function rows(level) {
                var tableId = level === 'parent'
                    ? parentTableId
                    : (level === 'category' ? categoryTableId : subCategoryTableId);
                var table = document.getElementById(tableId);
                var list = [];
                if (!table) {
                    return list;
                }

                var all = table.getElementsByTagName('tr');
                for (var i = 0; i < all.length; i++) {
                    if (all[i].getAttribute('data-level') === level) {
                        list.push(all[i]);
                    }
                }

                return list;
            }

            function rowOf(button) {
                if (button && button.closest) {
                    return button.closest('tr');
                }

                var row = button;
                while (row && row.tagName !== 'TR') {
                    row = row.parentNode;
                }

                return row;
            }

            function confirmSave(button) {
                var row = rowOf(button);
                if (!row || row.getAttribute('data-active') !== '1') {
                    return true;
                }

                var box = row.querySelector('input[type="checkbox"]');
                if (box && !box.checked) {
                    return ItsmDialog.confirmClick(button, {
                        title: 'Deactivate this entry',
                        message: 'New tickets will not offer it. Existing tickets keep the entry they already stored.',
                        okText: 'Deactivate',
                        tone: 'danger'
                    });
                }

                return true;
            }

            function addOption(select, value, text) {
                var option = document.createElement('option');
                option.value = value;
                option.text = text;
                select.appendChild(option);
            }

            function fillParentFilter() {
                var select = document.getElementById('ddlFilterParent');
                var previous = select.value;
                var keep = false;
                select.innerHTML = '';
                addOption(select, '', 'All parent categories');
                var parents = rows('parent');
                for (var i = 0; i < parents.length; i++) {
                    var id = parents[i].getAttribute('data-id');
                    addOption(select, id, parents[i].getAttribute('data-name') || '');
                    if (id === previous) {
                        keep = true;
                    }
                }

                select.value = keep ? previous : '';
            }

            function fillCategoryFilter() {
                var select = document.getElementById('ddlFilterCategory');
                var previous = select.value;
                var parentId = document.getElementById('ddlFilterParent').value;
                var keep = false;
                select.innerHTML = '';
                addOption(select, '', 'All categories');
                var categories = rows('category');
                for (var i = 0; i < categories.length; i++) {
                    if (parentId && categories[i].getAttribute('data-root-id') !== parentId) {
                        continue;
                    }

                    var id = categories[i].getAttribute('data-id');
                    var parentName = categories[i].getAttribute('data-parent-name') || '';
                    var name = categories[i].getAttribute('data-name') || '';
                    addOption(select, id, parentName ? (parentName + ' / ' + name) : name);
                    if (id === previous) {
                        keep = true;
                    }
                }

                select.value = keep ? previous : '';
            }

            function key(row) {
                return row.getAttribute('data-level') + ':' + row.getAttribute('data-id');
            }

            function findRow(list, level, id) {
                for (var i = 0; i < list.length; i++) {
                    if (list[i].getAttribute('data-level') === level
                        && list[i].getAttribute('data-id') === id) {
                        return list[i];
                    }
                }

                return null;
            }

            function applyFilter() {
                var text = (document.getElementById('txtCatalogFilter').value || '').replace(/^\s+|\s+$/g, '').toLowerCase();
                var parentId = document.getElementById('ddlFilterParent').value;
                var categoryId = document.getElementById('ddlFilterCategory').value;
                var parents = rows('parent');
                var categories = rows('category');
                var items = rows('subcategory');
                var selectedCategory = categoryId ? findRow(categories, 'category', categoryId) : null;

                function selected(row) {
                    if (parentId) {
                        var level = row.getAttribute('data-level');
                        var matchesParent = level === 'parent'
                            ? row.getAttribute('data-id') === parentId
                            : row.getAttribute('data-root-id') === parentId;
                        if (!matchesParent) {
                            return false;
                        }
                    }

                    if (!categoryId) {
                        return true;
                    }

                    if (row.getAttribute('data-level') === 'subcategory') {
                        return row.getAttribute('data-parent-id') === categoryId;
                    }

                    if (row.getAttribute('data-level') === 'category') {
                        return row.getAttribute('data-id') === categoryId;
                    }

                    return selectedCategory
                        && row.getAttribute('data-id') === selectedCategory.getAttribute('data-root-id');
                }

                function nameMatches(row) {
                    var name = (row.getAttribute('data-name') || '').toLowerCase();
                    return name.indexOf(text) !== -1;
                }

                var candidate = [];
                function take(list) {
                    for (var i = 0; i < list.length; i++) {
                        if (selected(list[i])) {
                            candidate.push(list[i]);
                        }
                    }
                }

                take(parents);
                take(categories);
                take(items);

                var show = {};
                function mark(row) {
                    if (row) {
                        show[key(row)] = true;
                    }
                }

                function markChildrenOfParent(id) {
                    for (var i = 0; i < candidate.length; i++) {
                        var level = candidate[i].getAttribute('data-level');
                        if (level === 'category' && candidate[i].getAttribute('data-root-id') === id) {
                            mark(candidate[i]);
                            markItems(candidate[i].getAttribute('data-id'));
                        }
                    }
                }

                function markItems(categoryRowId) {
                    for (var i = 0; i < candidate.length; i++) {
                        if (candidate[i].getAttribute('data-level') === 'subcategory'
                            && candidate[i].getAttribute('data-parent-id') === categoryRowId) {
                            mark(candidate[i]);
                        }
                    }
                }

                if (!text) {
                    for (var i = 0; i < candidate.length; i++) {
                        mark(candidate[i]);
                    }
                } else {
                    for (var n = 0; n < candidate.length; n++) {
                        if (!nameMatches(candidate[n])) {
                            continue;
                        }

                        var row = candidate[n];
                        var level = row.getAttribute('data-level');
                        mark(row);
                        if (level === 'parent') {
                            markChildrenOfParent(row.getAttribute('data-id'));
                        } else if (level === 'category') {
                            mark(findRow(candidate, 'parent', row.getAttribute('data-root-id')));
                            markItems(row.getAttribute('data-id'));
                        } else {
                            var categoryRow = findRow(candidate, 'category', row.getAttribute('data-parent-id'));
                            mark(categoryRow);
                            if (categoryRow) {
                                mark(findRow(candidate, 'parent', categoryRow.getAttribute('data-root-id')));
                            }
                        }
                    }
                }

                paint(parents, show, 'catalogEmptyParents');
                paint(categories, show, 'catalogEmptyCategories');
                paint(items, show, 'catalogEmptySubCategories');
            }

            function paint(list, show, emptyId) {
                var any = false;
                for (var i = 0; i < list.length; i++) {
                    var visible = !!show[key(list[i])];
                    list[i].style.display = visible ? '' : 'none';
                    if (visible) {
                        any = true;
                    }
                }

                var empty = document.getElementById(emptyId);
                if (!empty) {
                    return;
                }

                empty.style.display = list.length > 0 && !any ? 'block' : 'none';
            }

            function init() {
                var search = document.getElementById('txtCatalogFilter');
                if (!search) {
                    return;
                }

                fillParentFilter();
                fillCategoryFilter();
                search.addEventListener('input', applyFilter);
                search.addEventListener('keydown', function (event) {
                    if (event.key === 'Enter' || event.keyCode === 13) {
                        event.preventDefault();
                    }
                });
                document.getElementById('ddlFilterParent').addEventListener('change', function () {
                    fillCategoryFilter();
                    applyFilter();
                });
                document.getElementById('ddlFilterCategory').addEventListener('change', applyFilter);
                applyFilter();
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', init);
            } else {
                init();
            }

            function mappingRows() {
                var table = document.getElementById('<%= gvMappings.ClientID %>');
                var list = [];
                if (!table) {
                    return list;
                }

                var all = table.getElementsByTagName('tr');
                for (var i = 0; i < all.length; i++) {
                    if (all[i].getAttribute('data-agent') !== null) {
                        list.push(all[i]);
                    }
                }

                return list;
            }

            function fillMappingParentFilter() {
                var select = document.getElementById('ddlMappingFilterParent');
                if (!select) {
                    return;
                }

                var previous = select.value;
                select.innerHTML = '';
                addOption(select, '', 'All parent categories');
                var seen = {};
                var rows = mappingRows();
                for (var i = 0; i < rows.length; i++) {
                    var id = rows[i].getAttribute('data-parent-id') || '';
                    if (!id || seen[id]) {
                        continue;
                    }

                    seen[id] = true;
                    var label = rows[i].cells && rows[i].cells.length > 2 ? rows[i].cells[2].innerText : id;
                    addOption(select, id, label || id);
                    if (id === previous) {
                        select.value = id;
                    }
                }
            }

            function fillMappingCategoryFilter() {
                var select = document.getElementById('ddlMappingFilterCategory');
                var parentSelect = document.getElementById('ddlMappingFilterParent');
                if (!select || !parentSelect) {
                    return;
                }

                var parentId = parentSelect.value;
                var previous = select.value;
                select.innerHTML = '';
                addOption(select, '', 'All categories');
                var seen = {};
                var rows = mappingRows();
                for (var i = 0; i < rows.length; i++) {
                    if (parentId && rows[i].getAttribute('data-parent-id') !== parentId) {
                        continue;
                    }

                    var id = rows[i].getAttribute('data-category-id') || '';
                    if (!id || seen[id]) {
                        continue;
                    }

                    seen[id] = true;
                    var label = rows[i].cells && rows[i].cells.length > 3 ? rows[i].cells[3].innerText : id;
                    addOption(select, id, label || id);
                }

                select.value = previous;
                if (select.value !== previous) {
                    select.value = '';
                }
            }

            function applyMappingFilter() {
                var search = document.getElementById('txtMappingAgentFilter');
                var parentSelect = document.getElementById('ddlMappingFilterParent');
                var categorySelect = document.getElementById('ddlMappingFilterCategory');
                if (!search || !parentSelect || !categorySelect) {
                    return;
                }

                var term = (search.value || '').toLowerCase();
                var parentId = parentSelect.value;
                var categoryId = categorySelect.value;
                var rows = mappingRows();
                var any = false;
                for (var i = 0; i < rows.length; i++) {
                    var agent = (rows[i].getAttribute('data-agent') || '').toLowerCase();
                    var parentOk = !parentId || rows[i].getAttribute('data-parent-id') === parentId;
                    var categoryOk = !categoryId || rows[i].getAttribute('data-category-id') === categoryId;
                    var visible = parentOk && categoryOk && agent.indexOf(term) >= 0;
                    rows[i].style.display = visible ? '' : 'none';
                    if (visible) {
                        any = true;
                    }
                }

                var empty = document.getElementById('mappingEmpty');
                if (empty) {
                    empty.style.display = rows.length > 0 && !any ? 'block' : 'none';
                }
            }

            function optionSnapshot(select) {
                var list = [];
                for (var i = 0; i < select.options.length; i++) {
                    list.push({
                        value: select.options[i].value,
                        text: select.options[i].text,
                        parent: select.options[i].getAttribute('data-parent') || ''
                    });
                }

                return list;
            }

            function rebuildOptions(select, source, parentId) {
                var current = select.value;
                select.innerHTML = '';
                for (var i = 0; i < source.length; i++) {
                    if (source[i].value && parentId && source[i].parent !== parentId) {
                        continue;
                    }

                    var option = document.createElement('option');
                    option.value = source[i].value;
                    option.text = source[i].text;
                    if (source[i].parent) {
                        option.setAttribute('data-parent', source[i].parent);
                    }

                    select.appendChild(option);
                }

                select.value = current;
                if (select.value !== current) {
                    select.value = '';
                }
            }

            // What: Parent -> Category -> Sub-Category cascade for the
            //       Support Group Fallback Mapping add form. Options are
            //       rebuilt in the browser only; the server revalidates.
            function wireGroupMappingCascade() {
                var parent = document.getElementById('<%= ddlGroupMapParent.ClientID %>');
                var category = document.getElementById('<%= ddlGroupMapCategory.ClientID %>');
                var subCategory = document.getElementById('<%= ddlGroupMapSubCategory.ClientID %>');
                if (!parent || !category || !subCategory) {
                    return;
                }

                var categories = optionSnapshot(category);
                var subCategories = optionSnapshot(subCategory);
                rebuildOptions(category, categories, parent.value);
                rebuildOptions(subCategory, subCategories, category.value);
                parent.addEventListener('change', function () {
                    rebuildOptions(category, categories, parent.value);
                    rebuildOptions(subCategory, subCategories, category.value);
                });
                category.addEventListener('change', function () {
                    rebuildOptions(subCategory, subCategories, category.value);
                });
            }

            function initMapping() {
                wireGroupMappingCascade();
                var agentSearch = document.getElementById('txtMappingAgentFilter');
                var parent = document.getElementById('<%= ddlMappingParent.ClientID %>');
                var category = document.getElementById('<%= ddlMappingCategory.ClientID %>');
                var subCategory = document.getElementById('<%= ddlMappingSubCategory.ClientID %>');
                if (!agentSearch || !parent || !category || !subCategory) {
                    return;
                }

                var categories = optionSnapshot(category);
                var subCategories = optionSnapshot(subCategory);
                fillMappingParentFilter();
                fillMappingCategoryFilter();
                rebuildOptions(category, categories, parent.value);
                rebuildOptions(subCategory, subCategories, category.value);
                agentSearch.addEventListener('input', applyMappingFilter);
                agentSearch.addEventListener('keydown', function (event) {
                    if (event.key === 'Enter' || event.keyCode === 13) {
                        event.preventDefault();
                    }
                });
                document.getElementById('ddlMappingFilterParent').addEventListener('change', function () {
                    fillMappingCategoryFilter();
                    applyMappingFilter();
                });
                document.getElementById('ddlMappingFilterCategory').addEventListener('change', applyMappingFilter);
                parent.addEventListener('change', function () {
                    rebuildOptions(category, categories, parent.value);
                    rebuildOptions(subCategory, subCategories, category.value);
                });
                category.addEventListener('change', function () {
                    rebuildOptions(subCategory, subCategories, category.value);
                });
                applyMappingFilter();
            }

            function confirmMappingSave(button) {
                var row = rowOf(button);
                if (!row || row.getAttribute('data-active') !== '1') {
                    return true;
                }

                var box = row.querySelector('input[id*="chkActive"]');
                if (box && !box.checked) {
                    return ItsmDialog.confirmClick(button, {
                        title: 'Deactivate support agent mapping',
                        message: 'New tickets will no longer use it. Existing tickets keep their assignee.',
                        okText: 'Deactivate',
                        tone: 'danger'
                    });
                }

                return true;
            }

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', initMapping);
            } else {
                initMapping();
            }

            return { confirmSave: confirmSave, confirmMappingSave: confirmMappingSave };
        })();

        // When: 2026-11-26
        // What: Turn the mapping agent lists into searchable Select2
        //       dropdowns after the master page loads jQuery.
        // Why:  The admin types a name or code inside the selector used
        //       to add or save a mapping. The underlying select still
        //       posts the employee code.
        function matchMappingAgent(params, data) {
            var term = (params.term || '').replace(/^\s+|\s+$/g, '').toLowerCase();
            if (!term) {
                return data;
            }

            if (!data || !data.id) {
                return null;
            }

            var text = (data.text || '').toLowerCase();
            return text.indexOf(term) >= 0 ? data : null;
        }

        function initMappingAgentSelects() {
            if (!window.jQuery || !jQuery.fn || !jQuery.fn.select2) {
                return;
            }

            jQuery('select.mapping-agent-select').each(function () {
                var list = jQuery(this);
                if (list.data('select2')) {
                    return;
                }

                list.select2({
                    width: '100%',
                    matcher: matchMappingAgent
                });
            });
        }

        function initColumnInfo() {
            if (!window.jQuery || !jQuery.fn || !jQuery.fn.tooltip) {
                return;
            }

            jQuery('.itsm-colinfo').tooltip({
                container: 'body',
                trigger: 'hover focus click',
                placement: 'top'
            });
        }

        function loadMappingAgentSearch() {
            if (window.jQuery && jQuery.fn && jQuery.fn.select2) {
                initMappingAgentSelects();
                return;
            }

            var script = document.createElement('script');
            script.src = '<%= ResolveUrl("~/Resources/select2/dist/js/select2.min.js") %>';
            script.onload = initMappingAgentSelects;
            document.body.appendChild(script);
        }

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', loadMappingAgentSearch);
            document.addEventListener('DOMContentLoaded', initColumnInfo);
        } else {
            loadMappingAgentSearch();
            initColumnInfo();
        }

    </script>
</asp:Content>
