<%@ Page Title="Organization Details" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="VMS_OrganizationDetails.aspx.cs" Inherits="AnmolDristi.VMS_OrganizationDetails" ValidateRequest="false" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<%@ Register Src="~/Controls/VmsProcessingOverlay.ascx" TagPrefix="vms" TagName="Processing" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .required {
            color: red;
        }

        .help-block {
            font-size: 12px;
            color: #73879C;
        }

        .preview-box {
            padding: 20px;
            border-radius: 8px;
            margin-bottom: 20px;
        }
        
        .preview-visitor {
            border: 1px solid #ddd;
            background-color: #fcfcfc;
        }
        
        .preview-security {
            border: 2px dashed red;
            background-color: #fff9f9;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <vms:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2>Organization Details <small>Manage Office Configurations</small></h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">

                        <asp:Panel ID="pnlList" runat="server">
                            <div class="table-responsive">
                                <asp:GridView ID="gvOffices" runat="server" AutoGenerateColumns="False" CssClass="table table-striped jambo_table bulk_action" OnRowCommand="gvOffices_RowCommand" DataKeyNames="Branch_ID">
                                    <Columns>
                                        <asp:BoundField DataField="Branch_ID" HeaderText="Branch ID" />
                                        <asp:BoundField DataField="Branch_Description" HeaderText="ERP Branch Name" />
                                        <asp:BoundField DataField="AliasName" HeaderText="VMS Alias (Public Name)" />
                                        <asp:BoundField DataField="FullAddress" HeaderText="Office Details" />
                                        
                                        <asp:TemplateField HeaderText="Action">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="btnEdit" runat="server" CommandName="EditOffice" CommandArgument='<%# Eval("Branch_ID") %>' CssClass="btn btn-info btn-xs"><i class="fa fa-pencil"></i> Edit Details</asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>

                                        <asp:TemplateField HeaderText="Reception Kiosk">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="btnGenerateQR" runat="server" CommandName="GenerateQR" data-vms-download="true"
                                                    CommandArgument='<%# Eval("Branch_ID") + "|" + Eval("AliasName") + "|" + Eval("FullAddress") + "|" + Eval("Branch_Description") %>'
                                                    CssClass="btn btn-danger btn-xs"><i class="fa fa-file-pdf-o"></i> Visitor QR
                                                </asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>

                                        <asp:TemplateField HeaderText="Security Gate">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="btnGenerateGateQR" runat="server" CommandName="GenerateGateQR" data-vms-download="true"
                                                    CommandArgument='<%# Eval("Branch_ID") + "|" + Eval("AliasName") + "|" + Eval("FullAddress") + "|" + Eval("Branch_Description") %>'
                                                    CssClass="btn btn-warning btn-xs"><i class="fa fa-qrcode"></i> Gate QR
                                                </asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlEdit" runat="server" Visible="false">
                            <h4>Configuring:
                                <asp:Label ID="lblCurrentBranch" runat="server" Font-Bold="true" ForeColor="#1ABB9C"></asp:Label></h4>
                            <asp:HiddenField ID="hfBranchID" runat="server" />
                            <br />

                            <div class="" role="tabpanel" data-example-id="togglable-tabs">
                                <ul id="orgEditTabs" class="nav nav-tabs bar_tabs" role="tablist">
                                    <li role="presentation" class="active">
                                        <a href="#tab_general_policy" id="general-policy-tab" role="tab" data-toggle="tab" aria-expanded="true">General &amp; Policy</a>
                                    </li>
                                    <li role="presentation">
                                        <a href="#tab_hosts_comms" id="hosts-comms-tab" role="tab" data-toggle="tab" aria-expanded="false">Hosts &amp; Communications</a>
                                    </li>
                                    <li role="presentation">
                                        <a href="#tab_branch_contacts" id="branch-contacts-tab" role="tab" data-toggle="tab" aria-expanded="false">Branch Contacts</a>
                                    </li>
                                    <li role="presentation">
                                        <a href="#tab_office_timings" id="office-timings-tab" role="tab" data-toggle="tab" aria-expanded="false">Office Timings</a>
                                    </li>
                                    <li role="presentation">
                                        <a href="#tab_qr_previews" id="qr-previews-tab" role="tab" data-toggle="tab" aria-expanded="false">QR Previews</a>
                                    </li>
                                </ul>

                                <div id="orgEditTabContent" class="tab-content">

                                    <%-- Tab 1: General & Policy --%>
                                    <div role="tabpanel" class="tab-pane fade active in" id="tab_general_policy" aria-labelledby="general-policy-tab">
                                        <div class="form-horizontal form-label-left" style="margin-top: 20px;">
                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">Alias Company Name <span class="required">*</span></label>
                                                <div class="col-md-6 col-sm-6 col-xs-12">
                                                    <asp:TextBox ID="txtAlias" runat="server" CssClass="form-control" placeholder="e.g. Anmol Industries Limited - Greater Noida"></asp:TextBox>
                                                    <span class="help-block">Use a hyphen (-) to separate lines. e.g., "Anmol Industries Limited - Corporate Office, Kolkata"</span>
                                                </div>
                                            </div>

                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">Country and Timezone <span class="required">*</span></label>
                                                <div class="col-md-6 col-sm-6 col-xs-12">
                                                    <asp:DropDownList ID="ddlTimeZone" runat="server" CssClass="form-control">
                                                        <asp:ListItem Text="+05:30 India Time" Value="+05:30"></asp:ListItem>
                                                    </asp:DropDownList>
                                                </div>
                                            </div>

                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">Office Details (Address)</label>
                                                <div class="col-md-6 col-sm-6 col-xs-12">
                                                    <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="4" placeholder="Enter the full physical address of this plant..."></asp:TextBox>
                                                </div>
                                            </div>

                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">DOs &amp; DONTs / Visitor Policy</label>
                                                <div class="col-md-6 col-sm-6 col-xs-12">
                                                    <span class="help-block">This policy will be shown to the visitor immediately after successful registration and printed on their pass.</span>
                                                    <asp:TextBox ID="txtPolicy" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="10" placeholder="1. Suit Up! Wear hair net...&#10;2. No Smoking or Gutkha allowed inside the premises..."></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- Tab 2: Hosts & Communications --%>
                                    <div role="tabpanel" class="tab-pane fade" id="tab_hosts_comms" aria-labelledby="hosts-comms-tab">
                                        <div class="form-horizontal form-label-left" style="margin-top: 20px;">
                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">Pre-configured Default Hosts</label>
                                                <div class="col-md-6 col-sm-6 col-xs-12">
                                                    <uc:EmployeePicker ID="pickPreconfiguredHosts" runat="server" Multiple="true" ActiveOnly="true" Placeholder="Search active employees by name or code" />
                                                    <span class="help-block">Type at least 2 characters of a name or employee code and pick one or more default branch hosts. Saved with <strong>Save Details</strong>.</span>
                                                </div>
                                            </div>

                                            <div class="form-group">
                                                <label class="control-label col-md-3 col-sm-3 col-xs-12">Escalation Threshold (Minutes)</label>
                                                <div class="col-md-3 col-sm-3 col-xs-12">
                                                    <asp:TextBox ID="txtEscalationTimeout" runat="server" CssClass="form-control" TextMode="Number" Text="15"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- Tab 2b: Branch Contacts (saved immediately per Add/Remove) --%>
                                    <div role="tabpanel" class="tab-pane fade" id="tab_branch_contacts" aria-labelledby="branch-contacts-tab">
                                        <div style="margin-top: 20px;">
                                            <p class="text-muted">
                                                <i class="fa fa-info-circle"></i> Tag branch contacts used for manual admin notifications from <strong>Admin Pending &rarr; Notify</strong>. Active <strong>Security</strong> emails also receive CC copies of new visitor requests for this branch. Adding or removing a contact saves immediately.
                                            </p>

                                            <asp:Panel ID="pnlContactsTableMissing" runat="server" Visible="false" CssClass="alert alert-warning">
                                                <i class="fa fa-exclamation-triangle"></i> <strong>Database deployment pending:</strong> <code>dbo.VMS_BranchContacts</code> is not yet created in this database. Run the approved deployment script before adding contacts.
                                            </asp:Panel>

                                            <asp:Label ID="lblContactMsg" runat="server" Font-Bold="true" Style="display: block; margin-bottom: 12px;"></asp:Label>

                                            <div class="row">
                                                <%-- Factory Manager --%>
                                                <div class="col-md-6 col-sm-12 col-xs-12">
                                                    <div class="x_panel">
                                                        <div class="x_title">
                                                            <h2><i class="fa fa-industry"></i> Factory Manager <small>Employee Code</small></h2>
                                                            <div class="clearfix"></div>
                                                        </div>
                                                        <div class="x_content">
                                                            <div class="row" style="margin-bottom: 10px;">
                                                                <div class="col-xs-9" style="padding-right: 4px;">
                                                                    <uc:EmployeePicker ID="pickFactoryManager" runat="server" ActiveOnly="true" RequireEmail="true" Placeholder="Search by name or employee code" />
                                                                </div>
                                                                <div class="col-xs-3" style="padding-left: 4px;">
                                                                    <asp:LinkButton ID="btnAddFactoryManager" runat="server" CssClass="btn btn-success btn-block" OnClick="btnAddFactoryManager_Click"><i class="fa fa-plus"></i> Add</asp:LinkButton>
                                                                </div>
                                                            </div>
                                                            <asp:GridView ID="gvFactoryManagers" runat="server" AutoGenerateColumns="False" CssClass="table table-striped table-bordered table-condensed"
                                                                OnRowCommand="gvBranchContacts_RowCommand" EmptyDataText="No Factory Manager tagged for this branch.">
                                                                <Columns>
                                                                    <asp:BoundField DataField="EmployeeCode" HeaderText="Emp Code" />
                                                                    <asp:BoundField DataField="EmployeeName" HeaderText="Name" NullDisplayText="(Not Found)" />
                                                                    <asp:BoundField DataField="Email" HeaderText="Email" NullDisplayText="(No Email)" />
                                                                    <asp:TemplateField HeaderText="Status" ItemStyle-Width="90px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <span class='<%# Convert.ToBoolean(Eval("IsDeliverable")) ? "label label-success" : "label label-warning" %>'>
                                                                                <%# Convert.ToBoolean(Eval("IsDeliverable")) ? "Active" : "Unavailable" %>
                                                                            </span>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                    <asp:TemplateField HeaderText="Action" ItemStyle-Width="75px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <asp:LinkButton ID="btnRemoveContact" runat="server" CommandName="RemoveContact" CommandArgument='<%# Eval("ContactId") %>'
                                                                                CssClass="btn btn-danger btn-xs" OnClientClick="return confirm('Remove this Factory Manager contact?');"><i class="fa fa-times"></i></asp:LinkButton>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                </Columns>
                                                            </asp:GridView>
                                                        </div>
                                                    </div>
                                                </div>

                                                <%-- HR Head --%>
                                                <div class="col-md-6 col-sm-12 col-xs-12">
                                                    <div class="x_panel">
                                                        <div class="x_title">
                                                            <h2><i class="fa fa-users"></i> HR Head <small>Employee Code</small></h2>
                                                            <div class="clearfix"></div>
                                                        </div>
                                                        <div class="x_content">
                                                            <div class="row" style="margin-bottom: 10px;">
                                                                <div class="col-xs-9" style="padding-right: 4px;">
                                                                    <uc:EmployeePicker ID="pickHrHead" runat="server" ActiveOnly="true" RequireEmail="true" Placeholder="Search by name or employee code" />
                                                                </div>
                                                                <div class="col-xs-3" style="padding-left: 4px;">
                                                                    <asp:LinkButton ID="btnAddHrHead" runat="server" CssClass="btn btn-success btn-block" OnClick="btnAddHrHead_Click"><i class="fa fa-plus"></i> Add</asp:LinkButton>
                                                                </div>
                                                            </div>
                                                            <asp:GridView ID="gvHrHeads" runat="server" AutoGenerateColumns="False" CssClass="table table-striped table-bordered table-condensed"
                                                                OnRowCommand="gvBranchContacts_RowCommand" EmptyDataText="No HR Head tagged for this branch.">
                                                                <Columns>
                                                                    <asp:BoundField DataField="EmployeeCode" HeaderText="Emp Code" />
                                                                    <asp:BoundField DataField="EmployeeName" HeaderText="Name" NullDisplayText="(Not Found)" />
                                                                    <asp:BoundField DataField="Email" HeaderText="Email" NullDisplayText="(No Email)" />
                                                                    <asp:TemplateField HeaderText="Status" ItemStyle-Width="90px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <span class='<%# Convert.ToBoolean(Eval("IsDeliverable")) ? "label label-success" : "label label-warning" %>'>
                                                                                <%# Convert.ToBoolean(Eval("IsDeliverable")) ? "Active" : "Unavailable" %>
                                                                            </span>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                    <asp:TemplateField HeaderText="Action" ItemStyle-Width="75px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <asp:LinkButton ID="btnRemoveContact" runat="server" CommandName="RemoveContact" CommandArgument='<%# Eval("ContactId") %>'
                                                                                CssClass="btn btn-danger btn-xs" OnClientClick="return confirm('Remove this HR Head contact?');"><i class="fa fa-times"></i></asp:LinkButton>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                </Columns>
                                                            </asp:GridView>
                                                        </div>
                                                    </div>
                                                </div>
                                            </div>

                                            <div class="row">
                                                <%-- Receptionists --%>
                                                <div class="col-md-6 col-sm-12 col-xs-12">
                                                    <div class="x_panel">
                                                        <div class="x_title">
                                                            <h2><i class="fa fa-desktop"></i> Receptionists <small>Employee Code</small></h2>
                                                            <div class="clearfix"></div>
                                                        </div>
                                                        <div class="x_content">
                                                            <div class="row" style="margin-bottom: 10px;">
                                                                <div class="col-xs-9" style="padding-right: 4px;">
                                                                    <uc:EmployeePicker ID="pickReceptionist" runat="server" ActiveOnly="true" RequireEmail="true" Placeholder="Search by name or employee code" />
                                                                </div>
                                                                <div class="col-xs-3" style="padding-left: 4px;">
                                                                    <asp:LinkButton ID="btnAddReceptionist" runat="server" CssClass="btn btn-success btn-block" OnClick="btnAddReceptionist_Click"><i class="fa fa-plus"></i> Add</asp:LinkButton>
                                                                </div>
                                                            </div>
                                                            <asp:GridView ID="gvReceptionists" runat="server" AutoGenerateColumns="False" CssClass="table table-striped table-bordered table-condensed"
                                                                OnRowCommand="gvBranchContacts_RowCommand" EmptyDataText="No Receptionist tagged for this branch.">
                                                                <Columns>
                                                                    <asp:BoundField DataField="EmployeeCode" HeaderText="Emp Code" />
                                                                    <asp:BoundField DataField="EmployeeName" HeaderText="Name" NullDisplayText="(Not Found)" />
                                                                    <asp:BoundField DataField="Email" HeaderText="Email" NullDisplayText="(No Email)" />
                                                                    <asp:TemplateField HeaderText="Status" ItemStyle-Width="90px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <span class='<%# Convert.ToBoolean(Eval("IsDeliverable")) ? "label label-success" : "label label-warning" %>'>
                                                                                <%# Convert.ToBoolean(Eval("IsDeliverable")) ? "Active" : "Unavailable" %>
                                                                            </span>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                    <asp:TemplateField HeaderText="Action" ItemStyle-Width="75px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <asp:LinkButton ID="btnRemoveContact" runat="server" CommandName="RemoveContact" CommandArgument='<%# Eval("ContactId") %>'
                                                                                CssClass="btn btn-danger btn-xs" OnClientClick="return confirm('Remove this Receptionist contact?');"><i class="fa fa-times"></i></asp:LinkButton>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                </Columns>
                                                            </asp:GridView>
                                                        </div>
                                                    </div>
                                                </div>

                                                <%-- Security Email Addresses --%>
                                                <div class="col-md-6 col-sm-12 col-xs-12">
                                                    <div class="x_panel">
                                                        <div class="x_title">
                                                            <h2><i class="fa fa-shield"></i> Security Email Addresses <small>Gate &amp; Visit CC</small></h2>
                                                            <div class="clearfix"></div>
                                                        </div>
                                                        <div class="x_content">
                                                            <div class="row" style="margin-bottom: 6px;">
                                                                <div class="col-xs-9" style="padding-right: 4px;">
                                                                    <uc:EmployeePicker ID="pickSecurity" runat="server" ActiveOnly="true" RequireEmail="true" Placeholder="Search employee by name or code" />
                                                                </div>
                                                                <div class="col-xs-3" style="padding-left: 4px;">
                                                                    <asp:LinkButton ID="btnAddSecurityEmail" runat="server" CssClass="btn btn-success btn-block" OnClick="btnAddSecurityEmail_Click"><i class="fa fa-plus"></i> Add</asp:LinkButton>
                                                                </div>
                                                            </div>
                                                            <asp:TextBox ID="txtAddSecurityEmail" runat="server" CssClass="form-control" MaxLength="200" placeholder="or type a shared gate email, e.g. security.gate@anmolindustries.com" Style="margin-bottom: 4px;"></asp:TextBox>
                                                            <span class="help-block" style="margin-bottom: 10px;">Pick an employee (their email is saved) <em>or</em> type a shared mailbox, then click Add. Used for manual gate notifications and automatic CC on new visitor registrations at this branch.</span>
                                                            <asp:GridView ID="gvSecurityContacts" runat="server" AutoGenerateColumns="False" CssClass="table table-striped table-bordered table-condensed"
                                                                OnRowCommand="gvBranchContacts_RowCommand" EmptyDataText="No Security email configured for this branch.">
                                                                <Columns>
                                                                    <asp:BoundField DataField="Email" HeaderText="Email Address" />
                                                                    <asp:BoundField DataField="CreatedOn" HeaderText="Added On" DataFormatString="{0:dd MMM yyyy}" ItemStyle-Width="110px" />
                                                                    <asp:TemplateField HeaderText="Action" ItemStyle-Width="75px" ItemStyle-CssClass="text-center">
                                                                        <ItemTemplate>
                                                                            <asp:LinkButton ID="btnRemoveContact" runat="server" CommandName="RemoveContact" CommandArgument='<%# Eval("ContactId") %>'
                                                                                CssClass="btn btn-danger btn-xs" OnClientClick="return confirm('Remove this Security email address?');"><i class="fa fa-times"></i></asp:LinkButton>
                                                                        </ItemTemplate>
                                                                    </asp:TemplateField>
                                                                </Columns>
                                                            </asp:GridView>
                                                        </div>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- Tab 3: Office Timings --%>
                                    <div role="tabpanel" class="tab-pane fade" id="tab_office_timings" aria-labelledby="office-timings-tab">
                                        <div class="form-horizontal form-label-left" style="margin-top: 20px;">
                                            <p class="text-muted"><i class="fa fa-info-circle"></i> Edit timings of all your offices for all days of the week. Passes will only be valid during these operational hours.</p>

                                            <div class="table-responsive">
                                                <table class="table table-striped jambo_table">
                                                    <thead>
                                                        <tr class="headings">
                                                            <th>Day of the Week</th>
                                                            <th>Saved Status</th>
                                                            <th>Day Status</th>
                                                            <th>Open Time</th>
                                                            <th>Close Time</th>
                                                        </tr>
                                                    </thead>
                                                    <tbody>
                                                        <asp:Repeater ID="rptTimings" runat="server">
                                                            <ItemTemplate>
                                                                <tr>
                                                                    <td>
                                                                        <strong>
                                                                            <asp:Label ID="lblDay" runat="server" Text='<%# Eval("DayOfWeek") %>'></asp:Label></strong>
                                                                        <asp:HiddenField ID="hfDay" runat="server" Value='<%# Eval("DayOfWeek") %>' />
                                                                    </td>
                                                                    <td>
                                                                        <asp:Label ID="lblSavedStatus" runat="server" CssClass='<%# Eval("SavedStatusCss") %>' Text='<%# Eval("SavedStatus") %>'></asp:Label>
                                                                    </td>
                                                                    <td>
                                                                        <asp:DropDownList ID="ddlDayState" runat="server" CssClass="form-control" SelectedValue='<%# Eval("DayState") %>'>
                                                                            <asp:ListItem Value="" Text="Not Configured"></asp:ListItem>
                                                                            <asp:ListItem Value="CLOSED" Text="Closed"></asp:ListItem>
                                                                            <asp:ListItem Value="OPEN" Text="Open"></asp:ListItem>
                                                                        </asp:DropDownList>
                                                                    </td>
                                                                    <td>
                                                                        <asp:TextBox ID="txtOpenTime" runat="server" CssClass="form-control" TextMode="Time" Text='<%# Eval("OpenTime") %>'></asp:TextBox>
                                                                    </td>
                                                                    <td>
                                                                        <asp:TextBox ID="txtCloseTime" runat="server" CssClass="form-control" TextMode="Time" Text='<%# Eval("CloseTime") %>'></asp:TextBox>
                                                                    </td>
                                                                </tr>
                                                            </ItemTemplate>
                                                        </asp:Repeater>
                                                    </tbody>
                                                </table>
                                            </div>
                                        </div>
                                    </div>

                                    <%-- Tab 4: QR Previews (read-only live preview) --%>
                                    <div role="tabpanel" class="tab-pane fade" id="tab_qr_previews" aria-labelledby="qr-previews-tab">
                                        <div class="row" style="margin-top: 20px;">
                                            
                                            <div class="col-md-6 col-sm-6 col-xs-12 text-center">
                                                <div class="preview-box preview-visitor">
                                                    <h3 style="font-weight: bold; color: #333;">WELCOME VISITORS</h3>
                                                    <p class="text-muted">Scan the QR &amp; generate your pass</p>
                                                    
                                                    <asp:Image ID="imgPreviewVisitor" runat="server" Width="220px" Height="220px" />
                                                    
                                                    <h4 style="font-weight: bold; margin-top: 15px;">
                                                        <asp:Label ID="lblPreviewVisitorAlias" runat="server"></asp:Label>
                                                    </h4>
                                                    <p class="text-muted" style="font-size: 11px;">Powered by Anmol-IT</p>
                                                </div>
                                            </div>
                                            
                                            <div class="col-md-6 col-sm-6 col-xs-12 text-center">
                                                <div class="preview-box preview-security">
                                                    <h3 style="font-weight: bold; color: red;">SECURITY DESK ONLY</h3>
                                                    <p class="text-muted" style="font-weight: bold;">Guards: Scan this QR to open Pass Scanner</p>
                                                    
                                                    <asp:Image ID="imgPreviewSecurity" runat="server" Width="220px" Height="220px" />
                                                    
                                                    <h4 style="font-weight: bold; margin-top: 15px; color: #333;">
                                                        <asp:Label ID="lblPreviewSecurityAlias" runat="server"></asp:Label>
                                                    </h4>
                                                    <p style="color: red; font-size: 11px; font-weight: bold;">RESTRICTED ACCESS - INTERNAL USE ONLY</p>
                                                </div>
                                            </div>

                                        </div>
                                        <div class="text-center" style="margin-top: 10px;">
                                            <p class="text-info"><i class="fa fa-info-circle"></i> <em>Previews are generated based on the currently saved configuration. Save changes to update the live preview.</em></p>
                                        </div>
                                    </div>

                                </div>
                            </div>

                            <%-- Shared actions: save settings from all tabs at once --%>
                            <div class="ln_solid"></div>
                            <div class="form-group">
                                <div class="col-md-12 col-sm-12 col-xs-12 text-center">
                                    <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-primary" Text="Cancel" OnClick="btnCancel_Click" />
                                    <asp:Button ID="btnSave" runat="server" CssClass="btn btn-success" Text="Update Details" OnClick="btnSave_Click" />
                                </div>
                            </div>
                            <div class="text-center">
                                <asp:Label ID="lblMsg" runat="server" Font-Bold="true"></asp:Label>
                            </div>

                        </asp:Panel>

                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>