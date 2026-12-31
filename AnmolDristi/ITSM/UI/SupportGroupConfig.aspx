<%-- ========================================================================
     File:    SupportGroupConfig.aspx
     Layer:   UI — Presentation
     When:    2026-11-26
     What:    R6 support group admin (groups, members, taxonomy mappings).
     Why:     CategoryConfig does not exist on Aug26 tip; this page uses the
              closest existing admin permission ITSM.ApprovalConfig.Manage.
              Session gate is USERID + BRANCH (legacy Branch_ID).
     When:    2026-12-04
     What:    Phase E company-wide routing. Groups, members and mappings are
              company-wide (no branch column, any-branch member picker). The
              group detail adds the company default flag (chkIsCompanyDefault)
              and the mapping form gains an optional Sub-Category (Item) level.
     Why:     Owner-confirmed company-wide category routing. The company
              default group receives tickets that match no agent or group.
     When:    2026-12-31
     What:    Save Member uses the shared EmployeePicker (search by name or
              employee code), same control as Category Config and Company IT Team.
     Why:     The previous company-wide employee dropdown was long to scan.
              Save still requires an Active same-company employee for an
              active membership.
     When:    2026-12-31
     What:    Each panel title has an info icon. Hover, focus, or click shows
              what that panel maintains.
     Why:     The page has four admin panels and no panel-level help.
     ======================================================================== --%>
<%@ Page Title="ITSM | Support Groups" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="SupportGroupConfig.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.SupportGroupConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .itsm-panelinfo {
            margin-left: 6px;
            padding: 0 2px;
            border: 0;
            background: transparent;
            color: #73879C;
            font-size: 14px;
            line-height: 1;
            vertical-align: baseline;
        }
        .itsm-panelinfo:focus { outline: 1px solid #2A3F54; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-users"></i> ITSM Support Groups (R6)
                            <button type="button" class="itsm-panelinfo" data-toggle="tooltip"
                                data-trigger="hover focus click" data-placement="top" data-container="body"
                                title="Company-wide groups for this company. Create Group adds an inactive group. Select opens members and mappings. A group can be activated only after it has an active Team Leader. Deactivate is refused while unresolved tickets still reference the group."
                                aria-label="Company-wide groups for this company. Create Group adds an inactive group. Select opens members and mappings. A group can be activated only after it has an active Team Leader. Deactivate is refused while unresolved tickets still reference the group.">
                                <i class="fa fa-info-circle" aria-hidden="true"></i>
                            </button>
                        </h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <asp:HiddenField ID="hfSelectedGroupId" runat="server" />

                        <div class="form-inline" style="margin-bottom: 12px;">
                            <asp:TextBox ID="txtNewGroupName" runat="server" CssClass="form-control input-sm"
                                MaxLength="100" placeholder="New group name" Width="260px" />
                            <asp:Button ID="btnCreateGroup" runat="server" Text="Create Group"
                                CssClass="btn btn-success btn-sm" OnClick="btnCreateGroup_Click" />
                        </div>

                        <asp:GridView ID="gvGroups" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" DataKeyNames="Id"
                            OnRowCommand="gvGroups_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="Name" HeaderText="Group" />
                                <asp:TemplateField HeaderText="Scope">
                                    <ItemTemplate>Company-wide</ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Company Default">
                                    <ItemTemplate>
                                        <%# (bool)Eval("IsCompanyDefault") ? "Yes" : "No" %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="TeamLeaderName" HeaderText="Team Leader" />
                                <asp:BoundField DataField="ActiveMemberCount" HeaderText="Active Members" />
                                <asp:TemplateField HeaderText="Active">
                                    <ItemTemplate>
                                        <%# (bool)Eval("IsActive") ? "Yes" : "No" %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Actions">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSelect" runat="server" CommandName="SelectGroup"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-xs btn-primary"
                                            Text="Select" />
                                        <asp:LinkButton ID="lnkToggle" runat="server" CommandName="ToggleActive"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-xs btn-default"
                                            Text='<%# (bool)Eval("IsActive") ? "Deactivate" : "Activate" %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <asp:Panel ID="pnlGroupDetail" runat="server" Visible="false">
                    <div class="x_panel">
                        <div class="x_title">
                            <h3><i class="fa fa-flag"></i> Company Default Group
                                <button type="button" class="itsm-panelinfo" data-toggle="tooltip"
                                    data-trigger="hover focus click" data-placement="top" data-container="body"
                                    title="The company default group receives a ticket when no eligible support agent or fallback group mapping matches its category. Only one active group per company can be the default. Saving this flag clears it on every other group. The group must be active and have an active Team Leader."
                                    aria-label="The company default group receives a ticket when no eligible support agent or fallback group mapping matches its category. Only one active group per company can be the default. Saving this flag clears it on every other group. The group must be active and have an active Team Leader.">
                                    <i class="fa fa-info-circle" aria-hidden="true"></i>
                                </button>
                            </h3>
                            <div class="clearfix"></div>
                        </div>
                        <div class="x_content">
                            <p>
                                The company default group receives a ticket when no eligible support agent
                                or fallback group mapping matches its category. Only one active group per
                                company can be the default; saving this flag clears it on every other group.
                                The group must be active (it needs an active Team Leader).
                            </p>
                            <div class="form-inline">
                                <asp:CheckBox ID="chkIsCompanyDefault" runat="server"
                                    Text="This group is the company default" />
                                <asp:Button ID="btnSaveCompanyDefault" runat="server" Text="Save Default"
                                    CssClass="btn btn-primary btn-sm" OnClick="btnSaveCompanyDefault_Click" />
                            </div>
                        </div>
                    </div>

                    <div class="x_panel">
                        <div class="x_title">
                            <h3><i class="fa fa-user"></i> Members —
                                <asp:Literal ID="litSelectedGroup" runat="server" />
                                <button type="button" class="itsm-panelinfo" data-toggle="tooltip"
                                    data-trigger="hover focus click" data-placement="top" data-container="body"
                                    title="Search by name or employee code. A member may belong to any branch of this company. One active Team Leader is allowed. An active membership needs an Active employee. Save Member adds or updates that person on the selected group."
                                    aria-label="Search by name or employee code. A member may belong to any branch of this company. One active Team Leader is allowed. An active membership needs an Active employee. Save Member adds or updates that person on the selected group.">
                                    <i class="fa fa-info-circle" aria-hidden="true"></i>
                                </button>
                            </h3>
                            <div class="clearfix"></div>
                        </div>
                        <div class="x_content">
                            <div class="form-inline" style="margin-bottom: 10px;">
                                <%-- When: 2026-12-31. Search & Select Employee by name or employee code
                                     (shared EmployeePicker). The server still checks the employee
                                     belongs to the signed-in company, and is Active when membership
                                     is saved active. --%>
                                <div style="display: inline-block; min-width: 360px; vertical-align: middle;">
                                    <uc:EmployeePicker ID="pickMember" runat="server" ActiveOnly="true"
                                        Placeholder="Search employee by name or employee code" />
                                </div>
                                <asp:CheckBox ID="chkIsTeamLeader" runat="server" Text="Team Leader" />
                                <asp:CheckBox ID="chkMemberActive" runat="server" Text="Active" Checked="true" />
                                <asp:Button ID="btnSaveMember" runat="server" Text="Save Member"
                                    CssClass="btn btn-primary btn-sm" OnClick="btnSaveMember_Click" />
                            </div>
                            <asp:GridView ID="gvMembers" runat="server" CssClass="table table-bordered"
                                AutoGenerateColumns="false">
                                <Columns>
                                    <asp:BoundField DataField="EmployeeName" HeaderText="Name" />
                                    <asp:BoundField DataField="EmployeeCode" HeaderText="Code" />
                                    <asp:TemplateField HeaderText="Team Leader">
                                        <ItemTemplate><%# (bool)Eval("IsTeamLeader") ? "Yes" : "No" %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Active">
                                        <ItemTemplate><%# (bool)Eval("IsActive") ? "Yes" : "No" %></ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>

                    <div class="x_panel">
                        <div class="x_title">
                            <h3><i class="fa fa-sitemap"></i> Taxonomy Mappings
                                <button type="button" class="itsm-panelinfo" data-toggle="tooltip"
                                    data-trigger="hover focus click" data-placement="top" data-container="body"
                                    title="Used when no eligible support agent mapping matches. Leave Category blank for Parent Category level, and leave Sub-Category blank for Category level. Scope is Company-wide, or one enrolled service branch when that list is shown. Deactivate stops new tickets from using the row."
                                    aria-label="Used when no eligible support agent mapping matches. Leave Category blank for Parent Category level, and leave Sub-Category blank for Category level. Scope is Company-wide, or one enrolled service branch when that list is shown. Deactivate stops new tickets from using the row.">
                                    <i class="fa fa-info-circle" aria-hidden="true"></i>
                                </button>
                            </h3>
                            <div class="clearfix"></div>
                        </div>
                        <div class="x_content">
                            <div class="form-inline" style="margin-bottom: 10px;">
                                <asp:DropDownList ID="ddlMappingBranch" runat="server" CssClass="form-control input-sm"
                                    Width="200px" Visible="false"
                                    ToolTip="Company-wide, or one service branch enrolled on the Company Branches page" />
                                <asp:DropDownList ID="ddlParentCategory" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlParentCategory_SelectedIndexChanged" Width="220px">
                                    <asp:ListItem Text="-- Parent Category --" Value="" />
                                </asp:DropDownList>
                                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlCategory_SelectedIndexChanged" Width="220px">
                                    <asp:ListItem Text="-- Category (optional) --" Value="" />
                                </asp:DropDownList>
                                <asp:DropDownList ID="ddlItem" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" Width="220px">
                                    <asp:ListItem Text="-- Sub-Category (optional) --" Value="" />
                                </asp:DropDownList>
                                <asp:Button ID="btnSaveMapping" runat="server" Text="Save Mapping"
                                    CssClass="btn btn-primary btn-sm" OnClick="btnSaveMapping_Click"
                                    ToolTip="Leave Category blank for Parent Category level; leave Sub-Category blank for Category level" />
                            </div>
                            <asp:GridView ID="gvMappings" runat="server" CssClass="table table-bordered"
                                AutoGenerateColumns="false" DataKeyNames="Id"
                                OnRowCommand="gvMappings_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="BranchName" HeaderText="Scope" />
                                    <asp:BoundField DataField="LevelLabel" HeaderText="Level" />
                                    <asp:BoundField DataField="CategoryName" HeaderText="Parent Category" />
                                    <asp:BoundField DataField="SubCategoryName" HeaderText="Category" />
                                    <asp:BoundField DataField="ItemName" HeaderText="Sub-Category" />
                                    <asp:TemplateField HeaderText="Active">
                                        <ItemTemplate><%# (bool)Eval("IsActive") ? "Yes" : "No" %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Action">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="lnkDeactivate" runat="server" CommandName="DeactivateMapping"
                                                CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-xs btn-warning"
                                                Text="Deactivate" Visible='<%# (bool)Eval("IsActive") %>' />
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </asp:Panel>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        function initSupportGroupPanelInfo() {
            if (!window.jQuery || !jQuery.fn || !jQuery.fn.tooltip) {
                return;
            }

            jQuery('.itsm-panelinfo').tooltip({
                container: 'body',
                trigger: 'hover focus click',
                placement: 'top'
            });
        }

        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', initSupportGroupPanelInfo);
        } else {
            initSupportGroupPanelInfo();
        }
    </script>
</asp:Content>
