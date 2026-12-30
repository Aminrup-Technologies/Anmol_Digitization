<%@ Page Title="Edit Employee" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="EditEmployee.aspx.cs" Inherits="AnmolDristi.EditEmployee" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .remove-border {
            border: none !important;
        }

        /* Busy overlay shown while a postback is in flight */
        #eeBusy {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 19000;
            align-items: center;
            justify-content: center;
            background: rgba(255, 255, 255, 0.75);
        }

        #eeBusy.show {
            display: flex;
        }

        #eeBusy .ee-busy-box {
            padding: 16px 24px;
            background: #fff;
            border: 1px solid #E6E9ED;
            border-radius: 4px;
            box-shadow: 0 2px 8px rgba(0, 0, 0, 0.12);
            color: #2A3F54;
            font-size: 15px;
        }

        #eeBusy .ee-busy-box i {
            margin-right: 8px;
        }

        .ee-label {
            color: #0000ff;
            font-weight: bold;
            font-size: small;
            margin-bottom: 2px;
        }

        .ee-header {
            border-left: 4px solid #1ABB9C;
            background: #fff;
            padding: 12px 16px;
            margin-bottom: 12px;
        }

        .ee-header h4 {
            margin: 0 0 4px 0;
        }

        .ee-header .ee-meta {
            font-size: 12px;
            color: #555;
        }

        .ee-header .ee-meta span {
            margin-right: 18px;
            display: inline-block;
        }

        #eeTabs .nav-link {
            padding: 8px 15px;
            font-weight: 600;
        }

        #eeTabs .nav-link.active {
            border-top: 3px solid #1ABB9C;
        }

        .tab-pane {
            padding-top: 15px;
        }

        /* Unresolved organizational value (missing from master dropdown) */
        select.org-unresolved {
            border-color: #e6a817;
            background-color: #fff8e6;
        }

        .ee-table {
            font-size: 12px;
        }

        .ee-table th {
            background: #f5f7fa;
            white-space: nowrap;
        }

        .ee-ua {
            display: inline-block;
            max-width: 260px;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            vertical-align: bottom;
        }

        .ee-scroll {
            max-height: 420px;
            overflow-y: auto;
        }

        /* Organogram */
        .org-chain, .org-tree, .org-tree ul {
            list-style: none;
            margin: 0;
            padding-left: 0;
        }

        .org-chain li {
            position: relative;
            padding: 6px 10px;
            margin-bottom: 14px;
            background: #fff;
            border: 1px solid #E6E9ED;
            border-radius: 4px;
            font-size: 13px;
        }

        .org-chain li:not(:last-child)::after {
            content: "\f107";
            font-family: FontAwesome;
            position: absolute;
            left: 50%;
            bottom: -17px;
            color: #9aa5b1;
        }

        .org-chain li.org-current {
            border-left: 4px solid #1ABB9C;
            background: #f4fbf9;
            font-weight: 600;
        }

        .org-tree ul {
            margin-left: 18px;
            padding-left: 12px;
            border-left: 1px dashed #c8d0d8;
        }

        .org-tree li {
            padding: 2px 0;
            font-size: 13px;
        }

        .org-tree summary {
            cursor: pointer;
        }

        .org-sub {
            color: #6c757d;
            font-size: 12px;
        }

        .org-inactive {
            opacity: .65;
        }

        .ee-section-title {
            font-size: 14px;
            font-weight: 600;
            margin: 14px 0 6px 0;
        }

        /* Console style for logs */
        .log-console {
            background-color: #f8f9fa;
            border: 1px solid #e9ecef;
            border-radius: 4px;
            padding: 15px;
            max-height: 500px;
            overflow-y: auto;
            font-family: Consolas, monospace;
            font-size: 13px;
            line-height: 1.6;
            color: #333;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="container">
            <div class="page-title">
                <div class="title_left">
                    <h3>User Administration</h3>
                </div>
            </div>

            <div class="clearfix"></div>

            <asp:HiddenField ID="hfActiveTab" runat="server" ClientIDMode="Static" Value="tab_profile" />

            <asp:Panel ID="pnlNotFound" runat="server" Visible="false" CssClass="alert alert-warning">
                Employee not found. Open this page from <a href="<%= ResolveUrl("~/viewusers.aspx") %>">Manage Users</a>.
            </asp:Panel>

            <asp:Panel ID="pnlEditor" runat="server">
                <div class="ee-header shadow-sm">
                    <h4>
                        <asp:Literal ID="lit_HeaderName" runat="server" Mode="Encode"></asp:Literal>
                        <small class="text-muted">(<asp:Literal ID="lit_HeaderCode" runat="server" Mode="Encode"></asp:Literal>)</small>
                        <asp:Literal ID="lit_StatusBadge" runat="server"></asp:Literal>
                        <asp:Literal ID="lit_OnlineBadge" runat="server"></asp:Literal>
                    </h4>
                    <div class="ee-meta">
                        <span><i class="fa fa-id-badge"></i> <asp:Literal ID="lit_HeaderDesignation" runat="server" Mode="Encode"></asp:Literal></span>
                        <span><i class="fa fa-sitemap"></i> Reports to: <asp:Literal ID="lit_HeaderManager" runat="server" Mode="Encode"></asp:Literal></span>
                        <span><i class="fa fa-level-up"></i> Skip-level: <asp:Literal ID="lit_HeaderManager2" runat="server" Mode="Encode"></asp:Literal></span>
                        <span><i class="fa fa-sign-in"></i> Last login: <asp:Literal ID="lit_LastLogin" runat="server" Mode="Encode"></asp:Literal></span>
                        <span><i class="fa fa-clock-o"></i> Last seen: <asp:Literal ID="lit_LastSeen" runat="server" Mode="Encode"></asp:Literal></span>
                        <span><i class="fa fa-shield"></i> DPDP consent: <asp:Literal ID="lit_Dpdp" runat="server" Mode="Encode"></asp:Literal></span>
                    </div>
                </div>

                <asp:Literal ID="lit_CompanyItTeamHint" runat="server"></asp:Literal>

                <div class="row">
                    <div class="col-md-12 col-sm-12">
                        <div class="x_panel">
                            <div class="x_content">

                                <ul class="nav nav-tabs bar_tabs" id="eeTabs" role="tablist">
                                    <li class="nav-item"><a class="nav-link active" href="#tab_profile" role="tab"><i class="fa fa-user"></i> Profile</a></li>
                                    <li class="nav-item"><a class="nav-link" href="#tab_roles" role="tab"><i class="fa fa-users"></i> Roles</a></li>
                                    <li class="nav-item"><a class="nav-link" href="#tab_perms" role="tab"><i class="fa fa-key"></i> Permissions</a></li>
                                    <li class="nav-item"><a class="nav-link" href="#tab_org" role="tab"><i class="fa fa-sitemap"></i> Organogram</a></li>
                                    <li class="nav-item"><a class="nav-link" href="#tab_sessions" role="tab"><i class="fa fa-desktop"></i> Sessions &amp; Security</a></li>
                                    <li class="nav-item"><a class="nav-link" href="#tab_audit" role="tab"><i class="fa fa-history"></i> Audit</a></li>
                                </ul>

                                <div class="tab-content" id="eeTabContent">

                                    <%-- ============================ PROFILE ============================ --%>
                                    <div id="tab_profile" class="tab-pane fade show active" role="tabpanel">
                                        <div class="row">
                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Employee Code :</div>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_EmpCode" runat="server" CssClass="form-control form-control-sm rounded" ReadOnly="true" BackColor="#f5f5f5"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Employee Name :</div>
                                                    <asp:RequiredFieldValidator ID="RFV_TB_EmpName" runat="server" ErrorMessage="Input Required" ControlToValidate="TB_EmpName" ValidationGroup="Submit" InitialValue="" Display="Dynamic" ForeColor="Red"></asp:RequiredFieldValidator>
                                                    <asp:RegularExpressionValidator ID="REV_TB_EmpName" runat="server" ControlToValidate="TB_EmpName" ForeColor="Red" ValidationGroup="Submit" ErrorMessage="Letters, spaces, . ' - only" ValidationExpression="^[A-Za-z][A-Za-z .'\-]*$" Display="Dynamic"></asp:RegularExpressionValidator>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_EmpName" runat="server" CssClass="form-control form-control-sm rounded" Placeholder="Employee Name" MaxLength="100"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Status :</div>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Status" runat="server" CssClass="form-control form-control-sm rounded"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Designation :</div>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Designation" runat="server" CssClass="form-control form-control-sm rounded"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-6">
                                                <div class="mb-3">
                                                    <div class="ee-label">Reporting Manager (Employee Code) :</div>
                                                    <div class="input-group input-group-sm">
                                                        <asp:TextBox ID="TB_ManagerCode" runat="server" CssClass="form-control form-control-sm" Placeholder="Manager employee code (blank = none)" MaxLength="50"></asp:TextBox>
                                                        <div class="input-group-append">
                                                            <asp:Button ID="Btn_LookupManager" runat="server" Text="Check" CssClass="btn btn-sm btn-secondary" CausesValidation="false" OnClick="Btn_LookupManager_Click" />
                                                        </div>
                                                    </div>
                                                    <small><asp:Literal ID="lit_ManagerLookup" runat="server"></asp:Literal></small>
                                                </div>
                                            </div>

                                            <div class="col-md-6">
                                                <div class="mb-3">
                                                    <div class="ee-label">Reporting Manager's Manager (skip-level) :</div>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_Manager2" runat="server" CssClass="form-control form-control-sm rounded" ReadOnly="true" BackColor="#f5f5f5" Placeholder="Filled in automatically from the reporting manager"></asp:TextBox>
                                                    </div>
                                                    <small class="text-muted">Follows the reporting manager's own manager; it is saved together with the reporting manager.</small>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Company Id</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Company" runat="server" ErrorMessage="Required" ForeColor="Red" ControlToValidate="DDL_Company" ValidationGroup="Submit" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Company" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Region</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Region" runat="server" ErrorMessage="Required" ForeColor="Red" ControlToValidate="DDL_Region" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Region" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Division</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Division" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_Division" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Division" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Department</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Department" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_Department" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Department" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Sub Department</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_SubDepartment" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_SubDepartment" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_SubDepartment" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Category</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Category" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_Category" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Category" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Plant Name <span class="text-muted font-weight-normal">(QA/QC plant)</span></div>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Plant" runat="server" CssClass="form-control form-control-sm rounded" onchange="syncPlantExtras();"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Grade</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Grade" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_Grade" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Grade" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Branch Name</div>
                                                    <asp:RequiredFieldValidator ID="RFV_DDL_Branch" runat="server" ErrorMessage="*" ForeColor="Red" ControlToValidate="DDL_Branch" Display="Dynamic" InitialValue="0"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:DropDownList ID="DDL_Branch" runat="server" CssClass="form-control form-control-sm rounded" ValidationGroup="Submit"></asp:DropDownList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">DOJ :</div>
                                                    <asp:RequiredFieldValidator ID="RFV_TB_DOJ" runat="server" ErrorMessage="Date is required " ValidationGroup="Submit" ControlToValidate="TB_DOJ" InitialValue="" Display="Dynamic" ForeColor="Red"></asp:RequiredFieldValidator>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_DOJ" runat="server" CssClass="form-control form-control-sm rounded" TextMode="Date"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Email :</div>
                                                    <asp:RegularExpressionValidator ID="REV_TB_Email" runat="server" ControlToValidate="TB_Email" ValidationGroup="Submit" ForeColor="Red" ErrorMessage="Invalid email format" ValidationExpression="^[^\s@]+@[^\s@]+\.[^\s@]+$" Display="Dynamic"></asp:RegularExpressionValidator>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_Email" runat="server" CssClass="form-control form-control-sm rounded" Placeholder="Email" MaxLength="100"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Mobile :</div>
                                                    <asp:RequiredFieldValidator ID="RFV_TB_Mobile" runat="server" ErrorMessage="Mobile is required " ControlToValidate="TB_Mobile" ValidationGroup="Submit" InitialValue="" Display="Dynamic" ForeColor="Red"></asp:RequiredFieldValidator>
                                                    <asp:RegularExpressionValidator ID="REV_TB_Mobile" runat="server" ControlToValidate="TB_Mobile" ValidationGroup="Submit" ForeColor="Red" ErrorMessage="Not correct format (no. should start from 6-9)" ValidationExpression="^[6-9][0-9]{9}$" Display="Dynamic"></asp:RegularExpressionValidator>
                                                    <div class="input-group-sm">
                                                        <asp:TextBox ID="TB_Mobile" runat="server" CssClass="form-control form-control-sm rounded" Placeholder="Mobile no." MaxLength="10"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-3">
                                                <div class="mb-3">
                                                    <div class="ee-label">Gender :</div>
                                                    <div class="input-group-sm">
                                                        <asp:RadioButtonList ID="RBL_Gender" runat="server" CssClass="form-control form-control-sm rounded remove-border" RepeatLayout="Table" RepeatDirection="Horizontal" CellPadding="5" CellSpacing="5" RepeatColumns="2" Width="100%">
                                                            <asp:ListItem Text="Male" Value="1"></asp:ListItem>
                                                            <asp:ListItem Text="Female" Value="0"></asp:ListItem>
                                                        </asp:RadioButtonList>
                                                    </div>
                                                </div>
                                            </div>

                                            <%-- Plant Name lists MST_PlantDetails and is saved to USR_QcPlantScope/USR_QcPlantAccess (QC page auto-select); MST_UserMaster.PlantId stays HRMS-owned. --%>
                                            <div class="col-md-12">
                                                <asp:Literal ID="lit_QcNotice" runat="server"></asp:Literal>
                                                <div class="row">
                                                    <div class="col-md-7">
                                                        <table class="table table-sm table-bordered ee-table">
                                                            <tbody>
                                                                <tr>
                                                                    <td style="width: 32%;"><strong>HR plant</strong> <span class="text-muted">(HRMS, read-only)</span></td>
                                                                    <td><asp:Literal ID="lit_QcHrPlant" runat="server"></asp:Literal></td>
                                                                </tr>
                                                                <tr>
                                                                    <td><strong>Linked by SAP code</strong> <span class="text-muted">(MST_Plant to MST_PlantDetails)</span></td>
                                                                    <td><asp:Literal ID="lit_QcBridge" runat="server"></asp:Literal></td>
                                                                </tr>
                                                                <tr>
                                                                    <td><strong>In effect on QC pages</strong></td>
                                                                    <td><asp:Literal ID="lit_QcEffective" runat="server"></asp:Literal></td>
                                                                </tr>
                                                                <tr>
                                                                    <td><strong>Saved</strong></td>
                                                                    <td class="small"><asp:Literal ID="lit_QcUpdated" runat="server"></asp:Literal></td>
                                                                </tr>
                                                            </tbody>
                                                        </table>
                                                    </div>
                                                    <div class="col-md-5">
                                                        <div class="ee-label">Also works at <span class="text-muted font-weight-normal">(optional; needs a chosen Plant Name)</span></div>
                                                        <asp:CheckBoxList ID="CBL_QcPlants" runat="server" RepeatLayout="Table" RepeatDirection="Vertical" RepeatColumns="2" CssClass="small" CellPadding="2"></asp:CheckBoxList>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="col-md-12">
                                                <small class="text-muted"><i class="fa fa-lock"></i> Passwords are not edited here. Use <strong>Reset Password</strong> on Manage Users, which issues a hashed temporary password.</small>
                                                <div class="ln_solid"></div>
                                                <div class="text-right">
                                                    <asp:HyperLink ID="HL_Back" runat="server" NavigateUrl="~/viewusers.aspx" CssClass="btn btn-secondary btn-sm"><i class="fa fa-arrow-left"></i> BACK</asp:HyperLink>
                                                    <asp:Button ID="BtnReset" runat="server" Text="RESET" CssClass="btn btn-warning btn-sm" CausesValidation="false" OnClick="BtnReset_Click" />
                                                    <asp:Button ID="BtnSubmit" runat="server" Text="UPDATE DATA" CssClass="btn btn-success btn-sm" ValidationGroup="Submit" CausesValidation="true" OnClick="BtnSubmit_Click" OnClientClick="return confirm('Commit these changes?');" />
                                                </div>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- ============================ ROLES ============================ --%>
                                    <div id="tab_roles" class="tab-pane fade" role="tabpanel">
                                        <asp:Literal ID="lit_RolesNotice" runat="server"></asp:Literal>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_Roles" runat="server" AutoGenerateColumns="false" DataKeyNames="RoleId,IsAssigned"
                                                CssClass="table table-sm table-bordered table-hover ee-table" GridLines="None" UseAccessibleHeader="true">
                                                <Columns>
                                                    <asp:TemplateField HeaderText="Assigned">
                                                        <ItemStyle HorizontalAlign="Center" Width="80px" />
                                                        <ItemTemplate>
                                                            <asp:CheckBox ID="CB_Role" runat="server" Checked='<%# Eval("IsAssigned") %>' Enabled='<%# CanToggleRole((bool)Eval("IsSuperAdmin")) %>' />
                                                        </ItemTemplate>
                                                    </asp:TemplateField>
                                                    <asp:BoundField DataField="RoleName" HeaderText="Role" />
                                                    <asp:BoundField DataField="RoleKey" HeaderText="Role Key" />
                                                    <asp:TemplateField HeaderText="Type">
                                                        <ItemTemplate>
                                                            <%# (bool)Eval("IsSuperAdmin") ? "<span class='badge badge-danger'>SuperAdmin</span>" : ((bool)Eval("IsSystem") ? "<span class='badge badge-info'>System</span>" : "<span class='badge badge-light'>Custom</span>") %>
                                                        </ItemTemplate>
                                                    </asp:TemplateField>
                                                    <asp:BoundField DataField="AssignedBy" HeaderText="Assigned By" />
                                                    <asp:BoundField DataField="AssignedAtIST" HeaderText="Assigned On (IST)" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>
                                        <div class="text-right mt-2">
                                            <asp:Button ID="Btn_SaveRoles" runat="server" Text="SAVE ROLES" CssClass="btn btn-success btn-sm" CausesValidation="false" OnClick="Btn_SaveRoles_Click" OnClientClick="return confirm('Apply these role changes? The user\'s open session will reload its permissions within about a minute.');" />
                                        </div>
                                    </div>

                                    <%-- ============================ PERMISSIONS ============================ --%>
                                    <div id="tab_perms" class="tab-pane fade" role="tabpanel">
                                        <div class="d-flex justify-content-between align-items-center mb-2">
                                            <div><asp:Literal ID="lit_PermSummary" runat="server" Mode="Encode"></asp:Literal></div>
                                            <input type="text" id="eePermFilter" class="form-control form-control-sm" style="max-width: 260px;" placeholder="Filter permissions / controls..." />
                                        </div>
                                        <div class="ee-section-title">Effective permissions (from all assigned roles)</div>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_Permissions" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-bordered table-hover ee-table ee-filterable"
                                                GridLines="None" UseAccessibleHeader="true" EmptyDataText="This user holds no permissions.">
                                                <Columns>
                                                    <asp:BoundField DataField="PermissionKey" HeaderText="Permission Key" />
                                                    <asp:BoundField DataField="PermissionName" HeaderText="Name" />
                                                    <asp:BoundField DataField="PermissionType" HeaderText="Type" />
                                                    <asp:BoundField DataField="PagePath" HeaderText="Page" />
                                                    <asp:BoundField DataField="GrantedBy" HeaderText="Granted By Role(s)" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>
                                        <div class="ee-section-title">UI controls unlocked (UiControlMap)</div>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_UiControls" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-bordered table-hover ee-table ee-filterable"
                                                GridLines="None" UseAccessibleHeader="true" EmptyDataText="No mapped UI controls are unlocked.">
                                                <Columns>
                                                    <asp:BoundField DataField="PagePath" HeaderText="Page" />
                                                    <asp:BoundField DataField="ControlId" HeaderText="Control" />
                                                    <asp:BoundField DataField="PermissionKey" HeaderText="Via Permission" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>
                                    </div>

                                    <%-- ============================ ORGANOGRAM ============================ --%>
                                    <div id="tab_org" class="tab-pane fade" role="tabpanel">
                                        <asp:Literal ID="lit_OrgNotice" runat="server"></asp:Literal>
                                        <div class="row">
                                            <div class="col-lg-4 col-md-5">
                                                <div class="ee-section-title">Reports up to</div>
                                                <asp:Literal ID="lit_OrgChain" runat="server"></asp:Literal>
                                            </div>
                                            <div class="col-lg-8 col-md-7">
                                                <div class="ee-section-title">Reportees <small class="text-muted"><asp:Literal ID="lit_OrgSummary" runat="server" Mode="Encode"></asp:Literal></small></div>
                                                <div class="ee-scroll" style="max-height: 560px;">
                                                    <asp:Literal ID="lit_OrgTree" runat="server"></asp:Literal>
                                                </div>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- ============================ SESSIONS & SECURITY ============================ --%>
                                    <div id="tab_sessions" class="tab-pane fade" role="tabpanel">
                                        <asp:Literal ID="lit_SessionsNotice" runat="server"></asp:Literal>

                                        <div class="ee-section-title" style="margin-top: 0;">Actions the user must complete</div>
                                        <asp:Literal ID="lit_ActionsNotice" runat="server"></asp:Literal>
                                        <table class="table table-sm table-bordered ee-table">
                                            <tbody>
                                                <tr>
                                                    <td style="width: 28%;"><strong>Password change</strong></td>
                                                    <td><asp:Literal ID="lit_PwdState" runat="server"></asp:Literal></td>
                                                    <td class="text-right" style="width: 240px;">
                                                        <asp:Button ID="Btn_ForcePwd" runat="server" Text="Require password change" CssClass="btn btn-warning btn-sm" CausesValidation="false" OnClick="Btn_ForcePwd_Click" OnClientClick="return confirm('Require this user to change their password? They will be taken to a change-password page on their next page load or sign-in.');" />
                                                        <asp:Button ID="Btn_CancelPwd" runat="server" Text="Cancel request" CssClass="btn btn-secondary btn-sm" CausesValidation="false" OnClick="Btn_CancelPwd_Click" />
                                                    </td>
                                                </tr>
                                                <tr>
                                                    <td><strong>DPDP consent</strong></td>
                                                    <td><asp:Literal ID="lit_ConsentState" runat="server"></asp:Literal></td>
                                                    <td class="text-right">
                                                        <asp:Button ID="Btn_Reconsent" runat="server" Text="Re-request DPDP consent" CssClass="btn btn-warning btn-sm" CausesValidation="false" OnClick="Btn_Reconsent_Click" OnClientClick="return confirm('Ask this user to confirm their DPDP consent again? They will be taken to a consent page on their next page load or sign-in.');" />
                                                        <asp:Button ID="Btn_CancelConsent" runat="server" Text="Cancel request" CssClass="btn btn-secondary btn-sm" CausesValidation="false" OnClick="Btn_CancelConsent_Click" />
                                                    </td>
                                                </tr>
                                            </tbody>
                                        </table>

                                        <div class="ee-section-title">Sessions</div>
                                        <div class="mb-2">
                                            <asp:Button ID="Btn_RefreshPerms" runat="server" Text="Refresh permissions now" CssClass="btn btn-info btn-sm" CausesValidation="false" OnClick="Btn_RefreshPerms_Click" />
                                            <asp:Button ID="Btn_ForceLogoutAll" runat="server" Text="Force logout (all sessions)" CssClass="btn btn-danger btn-sm" CausesValidation="false" OnClick="Btn_ForceLogoutAll_Click" OnClientClick="return confirm('End every active session for this user? They will be sent to the login page on their next request.');" />
                                        </div>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_Sessions" runat="server" AutoGenerateColumns="false" DataKeyNames="ActiveSessionId" OnRowCommand="GV_Sessions_RowCommand"
                                                CssClass="table table-sm table-bordered table-hover ee-table" GridLines="None" UseAccessibleHeader="true" EmptyDataText="No portal sessions recorded for this user.">
                                                <Columns>
                                                    <asp:TemplateField HeaderText="State">
                                                        <ItemTemplate>
                                                            <%# (bool)Eval("IsOnline") ? "<span class='badge badge-success'>Online</span>" : ((bool)Eval("IsActive") ? "<span class='badge badge-warning'>Active (idle)</span>" : "<span class='badge badge-secondary'>Ended</span>") %>
                                                        </ItemTemplate>
                                                    </asp:TemplateField>
                                                    <asp:BoundField DataField="LoginTime" HeaderText="Login" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="LastHeartbeat" HeaderText="Last Heartbeat" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="LogoutTime" HeaderText="Logout" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="ClientIP" HeaderText="IP" />
                                                    <asp:BoundField DataField="HostName" HeaderText="Host" />
                                                    <asp:TemplateField HeaderText="Browser">
                                                        <ItemTemplate>
                                                            <span class="ee-ua" title="<%#: Eval("BrowserInfo") %>"><%#: Eval("BrowserInfo") %></span>
                                                        </ItemTemplate>
                                                    </asp:TemplateField>
                                                    <asp:TemplateField HeaderText="">
                                                        <ItemTemplate>
                                                            <asp:LinkButton ID="LB_EndSession" runat="server" CommandName="EndSession" CommandArgument='<%# Eval("ActiveSessionId") %>'
                                                                Visible='<%# (bool)Eval("IsActive") %>' CausesValidation="false" CssClass="btn btn-sm btn-outline-danger py-0"
                                                                OnClientClick="return confirm('End this session?');">End</asp:LinkButton>
                                                        </ItemTemplate>
                                                    </asp:TemplateField>
                                                </Columns>
                                            </asp:GridView>
                                        </div>
                                    </div>

                                    <%-- ============================ AUDIT ============================ --%>
                                    <div id="tab_audit" class="tab-pane fade" role="tabpanel">
                                        <div class="ee-section-title">Role changes</div>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_RoleAudit" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-bordered ee-table"
                                                GridLines="None" UseAccessibleHeader="true" EmptyDataText="No role changes recorded.">
                                                <Columns>
                                                    <asp:BoundField DataField="ChangedAtIST" HeaderText="When (IST)" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="ActionType" HeaderText="Action" />
                                                    <asp:BoundField DataField="RoleName" HeaderText="Role" />
                                                    <asp:BoundField DataField="ChangedBy" HeaderText="By" />
                                                    <asp:BoundField DataField="Details" HeaderText="Details" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>

                                        <div class="ee-section-title">Required actions (password change, DPDP consent)</div>
                                        <asp:Literal ID="lit_ActionHistoryNotice" runat="server"></asp:Literal>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_Actions" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-bordered ee-table"
                                                GridLines="None" UseAccessibleHeader="true" EmptyDataText="No required actions recorded.">
                                                <Columns>
                                                    <asp:BoundField DataField="RequestedOn" HeaderText="Requested" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:TemplateField HeaderText="Action">
                                                        <ItemTemplate><%#: DescribeActionType(Eval("ActionType")) %></ItemTemplate>
                                                    </asp:TemplateField>
                                                    <asp:BoundField DataField="Outcome" HeaderText="Status" />
                                                    <asp:BoundField DataField="CompletedOn" HeaderText="Closed" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="RequestedBy" HeaderText="By (Code)" />
                                                    <asp:BoundField DataField="RequestedByName" HeaderText="By (Name)" />
                                                    <asp:BoundField DataField="CompletedNote" HeaderText="Note" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>

                                        <div class="ee-section-title">Session actions (refresh requests and forced logouts)</div>
                                        <asp:Literal ID="lit_SignalsNotice" runat="server"></asp:Literal>
                                        <div class="ee-scroll">
                                            <asp:GridView ID="GV_Signals" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-bordered ee-table"
                                                GridLines="None" UseAccessibleHeader="true" EmptyDataText="No session actions recorded.">
                                                <Columns>
                                                    <asp:BoundField DataField="RequestedOn" HeaderText="When" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                                    <asp:BoundField DataField="SignalType" HeaderText="Action" />
                                                    <asp:BoundField DataField="Reason" HeaderText="Reason" />
                                                    <asp:BoundField DataField="RequestedBy" HeaderText="By (Code)" />
                                                    <asp:BoundField DataField="RequestedByName" HeaderText="By (Name)" />
                                                </Columns>
                                            </asp:GridView>
                                        </div>

                                        <div class="ee-section-title">Profile edits and admin actions (file log)</div>
                                        <div class="log-console">
                                            <asp:Literal ID="lit_AuditLogs" runat="server"></asp:Literal>
                                        </div>
                                    </div>

                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </div>

    <div id="eeBusy" role="status" aria-live="polite">
        <div class="ee-busy-box"><i class="fa fa-spinner fa-spin" aria-hidden="true"></i><span id="eeBusyText">Working...</span></div>
    </div>

    <script type="text/javascript">
        (function () {
            // ---- Busy spinner -------------------------------------------------
            function setBusy(on, text) {
                var el = document.getElementById('eeBusy');
                if (!el) return;
                var label = document.getElementById('eeBusyText');
                if (label && text) label.textContent = text;
                if (on) el.classList.add('show'); else el.classList.remove('show');
            }

            function busyText(source) {
                var id = (source && (source.id || source.name)) || '';
                if (id.indexOf('Btn_SaveRoles') >= 0) return 'Saving roles...';
                if (id.indexOf('BtnSubmit') >= 0) return 'Saving changes...';
                if (id.indexOf('Btn_LookupManager') >= 0) return 'Looking up manager...';
                if (id.indexOf('Btn_RefreshPerms') >= 0) return 'Requesting refresh...';
                if (id.indexOf('Btn_ForcePwd') >= 0) return 'Requesting password change...';
                if (id.indexOf('Btn_Reconsent') >= 0) return 'Requesting DPDP consent...';
                if (id.indexOf('Btn_CancelPwd') >= 0 || id.indexOf('Btn_CancelConsent') >= 0) return 'Cancelling request...';
                if (id.indexOf('ForceLogout') >= 0 || id.indexOf('GV_Sessions') >= 0) return 'Ending session...';
                if (id.indexOf('BtnReset') >= 0) return 'Reloading...';
                return 'Working...';
            }

            // Buttons: the browser fires "submit" only when validation and confirm() allowed it.
            // (WebForms runs its own validator in the form's onsubmit first; a failed check sets defaultPrevented.)
            document.addEventListener('submit', function (e) {
                if (e.defaultPrevented) return;
                var active = document.activeElement;
                setBusy(true, busyText(e.submitter || active));
            });

            // Link buttons and auto-postbacks call __doPostBack, which does not raise "submit".
            document.addEventListener('DOMContentLoaded', function () {
                if (typeof window.__doPostBack !== 'function') return;
                var original = window.__doPostBack;
                window.__doPostBack = function (target, argument) {
                    setBusy(true, busyText({ id: target || '' }));
                    return original.apply(this, arguments);
                };
            });

            // Coming back with the browser Back button must not leave the overlay stuck on.
            window.addEventListener('pageshow', function () { setBusy(false); });

            // "Also works at" only applies to a chosen plant; disabled boxes are not posted.
            window.syncPlantExtras = function () {
                var ddl = document.getElementById('<%= DDL_Plant.ClientID %>');
                var box = document.getElementById('<%= CBL_QcPlants.ClientID %>');
                if (!ddl || !box || ddl.disabled) return;
                var specific = ddl.value !== 'auto' && ddl.value !== 'any';
                var inputs = box.querySelectorAll('input[type=checkbox]');
                for (var i = 0; i < inputs.length; i++) inputs[i].disabled = !specific;
                box.style.opacity = specific ? '' : '0.5';
            };
            document.addEventListener('DOMContentLoaded', window.syncPlantExtras);

            function showTab(id) {
                var link = document.querySelector('#eeTabs a[href="#' + id + '"]');
                var pane = document.getElementById(id);
                if (!link || !pane) return false;

                var links = document.querySelectorAll('#eeTabs .nav-link');
                for (var i = 0; i < links.length; i++) links[i].classList.remove('active');
                var panes = document.querySelectorAll('#eeTabContent > .tab-pane');
                for (var j = 0; j < panes.length; j++) { panes[j].classList.remove('active'); panes[j].classList.remove('show'); }

                link.classList.add('active');
                pane.classList.add('active');
                pane.classList.add('show');

                var hf = document.getElementById('hfActiveTab');
                if (hf) hf.value = id;
                return true;
            }

            function filterTables(term) {
                term = (term || '').toLowerCase();
                var rows = document.querySelectorAll('#tab_perms table.ee-filterable tr');
                for (var i = 0; i < rows.length; i++) {
                    if (rows[i].querySelector('th')) continue;
                    var text = (rows[i].textContent || '').toLowerCase();
                    rows[i].style.display = (!term || text.indexOf(term) >= 0) ? '' : 'none';
                }
            }

            document.addEventListener('DOMContentLoaded', function () {
                var links = document.querySelectorAll('#eeTabs .nav-link');
                for (var i = 0; i < links.length; i++) {
                    links[i].addEventListener('click', function (e) {
                        e.preventDefault();
                        showTab(this.getAttribute('href').substring(1));
                    });
                }

                var hf = document.getElementById('hfActiveTab');
                if (hf && hf.value) showTab(hf.value);

                var filter = document.getElementById('eePermFilter');
                if (filter) filter.addEventListener('input', function () { filterTables(this.value); });
            });
        })();
    </script>
</asp:Content>
