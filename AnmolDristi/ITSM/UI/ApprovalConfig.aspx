<%-- ========================================================================
     File:    ApprovalConfig.aspx
     Layer:   UI — Presentation
     When:    2026-08-24
     What:    ITSM admin page for request-type approval flags and IT Head
              configuration. Uses Gentelella x_panel layout per Dristi.Master.
     Why:     AdminLTE classes (box, content-header) do not exist in the
              Gentelella theme. Structure normalized to TicketList reference.
     ======================================================================== --%>
<%@ Page Title="ITSM Approval Configuration" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="ApprovalConfig.aspx.cs" Inherits="AnmolDristi.ITSM.UI.ApprovalConfig" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">

                <!-- Page Header -->
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-cogs"></i> ITSM Approval Configuration</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                    </div>
                </div>

                <!-- Request Type Approval Flags -->
                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-approval-policy"><i class="fa fa-list"></i> Request Type Approval Policy</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:GridView ID="gvRequestTypes" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false" OnRowCommand="gvRequestTypes_RowCommand"
                            DataKeyNames="Id">
                            <Columns>
                                <asp:BoundField DataField="Code" HeaderText="Code" ItemStyle-Width="80px" />
                                <asp:BoundField DataField="Name" HeaderText="Request Type" />
                                <asp:TemplateField HeaderText="Manager Approval" ItemStyle-Width="150px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkManager" runat="server"
                                            Checked='<%# Eval("RequiresManagerApproval") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="IT Head Approval" ItemStyle-Width="150px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkItHead" runat="server"
                                            Checked='<%# Eval("RequiresItHeadApproval") %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Action" ItemStyle-Width="100px" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkSave" runat="server" CommandName="SaveFlags"
                                            CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-primary btn-xs"
                                            Text="Save" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <!-- IT Head Approver Configuration -->
                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-it-head"><i class="fa fa-user-secret"></i> IT Head Approver</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Panel ID="pnlCurrentItHead" runat="server">
                            <div class="form-group">
                                <label>Currently Configured IT Head:</label>
                                <asp:Label ID="lblCurrentItHead" runat="server" CssClass="form-control-static" />
                                <asp:Label ID="lblCurrentItHeadStatus" runat="server" CssClass="label label-info" />
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlNoItHead" runat="server" Visible="false">
                            <div class="alert alert-warning">
                                No IT Head approver is currently configured. IT Head approval will fail for request types that require it.
                            </div>
                        </asp:Panel>

                        <div class="form-group">
                            <label>Select Active Employee as IT Head:</label>
                            <asp:DropDownList ID="ddlItHead" runat="server" CssClass="form-control"
                                AppendDataBoundItems="true">
                                <asp:ListItem Value="" Text="-- Select Employee --" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator ID="rfvItHead" runat="server"
                                ControlToValidate="ddlItHead" ValidationGroup="ItHead"
                                ErrorMessage="Please select an employee." Display="Dynamic"
                                ForeColor="Red" />
                        </div>

                        <asp:Button ID="btnSetItHead" runat="server" Text="Set as IT Head"
                            CssClass="btn btn-primary" ValidationGroup="ItHead"
                            OnClick="btnSetItHead_Click" />
                    </div>
                </div>

                <!-- Configuration History -->
                <div class="x_panel">
                    <div class="x_title">
                        <h3><i class="fa fa-history"></i> IT Head Configuration History</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:GridView ID="gvItHeadHistory" runat="server" CssClass="table table-bordered table-striped"
                            AutoGenerateColumns="false">
                            <Columns>
                                <asp:BoundField DataField="ItHeadApproverCode" HeaderText="Employee Code" />
                                <asp:BoundField DataField="ItHeadApproverName" HeaderText="Employee Name" />
                                <asp:BoundField DataField="ItHeadApproverStatus" HeaderText="Status" />
                                <asp:TemplateField HeaderText="Active" ItemStyle-HorizontalAlign="Center">
                                    <ItemTemplate>
                                        <asp:Label ID="lblActive" runat="server"
                                            CssClass='<%# (bool)Eval("IsActive") ? "label label-success" : "label label-default" %>'
                                            Text='<%# (bool)Eval("IsActive") ? "Yes" : "No" %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>

                <%-- When: 2026-12-28. QA owner: second approver of SKU and tare
                     weight requests (request type MD), one per company. --%>
                <div class="x_panel">
                    <div class="x_title">
                        <h3 id="itsm-qa-owner"><i class="fa fa-user-circle"></i> QA Owner (SKU Requests)</h3>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Panel ID="pnlQaOwnerNotInstalled" runat="server" Visible="false">
                            <div class="alert alert-warning">
                                SKU requests are not installed in this database yet. Run the ITSM SKU request script first.
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlQaOwner" runat="server">
                            <p>
                                SKU and tare weight requests go to the requester's Reporting Manager, then to this QA owner.
                                The SKU master is updated on the last approval. This is set for your own company.
                                After a change, requests already waiting stay with the earlier QA owner: open the ticket
                                and re-route the QA Owner step.
                            </p>
                            <div class="form-group">
                                <label>Current QA owner:</label>
                                <asp:Label ID="lblQaOwner" runat="server" CssClass="form-control-static" />
                            </div>
                            <div class="form-group" style="max-width: 480px;">
                                <label>Select QA owner:</label>
                                <uc:EmployeePicker ID="pickQaOwner" runat="server" ActiveOnly="true" RequireEmail="true"
                                    Placeholder="Search by name or employee code" />
                            </div>
                            <asp:Button ID="btnSetQaOwner" runat="server" Text="Set as QA owner"
                                CssClass="btn btn-primary" CausesValidation="false" OnClick="btnSetQaOwner_Click" />
                            <asp:HyperLink ID="lnkQaDelegation" runat="server" CssClass="btn btn-default"
                                NavigateUrl="~/ITSM/UI/ApprovalDelegation.aspx" Text="QA owner delegation" />
                            <asp:GridView ID="gvQaOwners" runat="server" CssClass="table table-bordered table-striped"
                                AutoGenerateColumns="false" Style="margin-top: 12px;" EmptyDataText="No QA owner has been set.">
                                <Columns>
                                    <asp:BoundField DataField="OwnerCode" HeaderText="Employee Code" />
                                    <asp:BoundField DataField="OwnerName" HeaderText="Employee Name" />
                                    <asp:BoundField DataField="OwnerStatus" HeaderText="Status" />
                                    <asp:CheckBoxField DataField="IsActive" HeaderText="Active" ReadOnly="true" />
                                    <asp:BoundField DataField="CreatedOn" HeaderText="Set On" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                    <asp:BoundField DataField="CreatedByCode" HeaderText="Set By" />
                                    <asp:BoundField DataField="EndedOn" HeaderText="Ended On" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                    <asp:BoundField DataField="EndedByCode" HeaderText="Ended By" />
                                </Columns>
                            </asp:GridView>
                        </asp:Panel>
                    </div>
                </div>

            </div>
        </div>
    </div>
</asp:Content>
