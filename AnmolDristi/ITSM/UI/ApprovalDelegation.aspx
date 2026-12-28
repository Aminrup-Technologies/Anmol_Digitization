<%-- ========================================================================
     File:    ApprovalDelegation.aspx
     Layer:   UI - Presentation
     When:    2026-12-28
     What:    The QA owner names an employee who may approve SKU and tare
              weight requests on their behalf for a period.
     Why:     Requests must not wait while the QA owner is away. The owner can
              still act; whoever acts first decides. Every row is kept.
     Access:  The current QA owner, or ITSM.ApprovalConfig.Manage.
     ======================================================================== --%>
<%@ Page Title="ITSM | QA Owner Delegation" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="ApprovalDelegation.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.ApprovalDelegation" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-exchange"></i> QA Owner Delegation</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <asp:Panel ID="pnlDelegation" runat="server">
                            <p>
                                The delegate can approve or reject SKU and tare weight requests waiting for the QA owner,
                                from the first to the last day, both included. The QA owner can still act, and the first
                                action counts. A delegate cannot decide a request they raised, or one they already
                                approved as Reporting Manager.
                            </p>
                            <p><strong>Current QA owner:</strong> <asp:Label ID="lblOwner" runat="server" /></p>
                            <div class="row">
                                <div class="col-md-4 col-sm-6 form-group">
                                    <label>Delegate</label>
                                    <uc:EmployeePicker ID="pickDelegate" runat="server" ActiveOnly="true" RequireEmail="true"
                                        Placeholder="Search by name or employee code" />
                                </div>
                                <div class="col-md-2 col-sm-3 form-group">
                                    <label for="<%= txtFrom.ClientID %>">First day</label>
                                    <asp:TextBox ID="txtFrom" runat="server" TextMode="Date" CssClass="form-control" />
                                </div>
                                <div class="col-md-2 col-sm-3 form-group">
                                    <label for="<%= txtTo.ClientID %>">Last day</label>
                                    <asp:TextBox ID="txtTo" runat="server" TextMode="Date" CssClass="form-control" />
                                </div>
                                <div class="col-md-4 col-sm-12 form-group">
                                    <label for="<%= txtReason.ClientID %>">Reason</label>
                                    <asp:TextBox ID="txtReason" runat="server" MaxLength="400" CssClass="form-control" />
                                </div>
                            </div>
                            <asp:Button ID="btnDelegate" runat="server" Text="Save delegation"
                                CssClass="btn btn-primary btn-sm" OnClick="btnDelegate_Click" />

                            <h4 style="margin-top: 20px;">History</h4>
                            <div class="table-responsive">
                                <asp:GridView ID="gvDelegations" runat="server" AutoGenerateColumns="false"
                                    CssClass="table table-striped" GridLines="None"
                                    EmptyDataText="No delegation has been set."
                                    OnRowCommand="gvDelegations_RowCommand">
                                    <Columns>
                                        <asp:BoundField DataField="State" HeaderText="State" />
                                        <asp:BoundField DataField="OwnerName" HeaderText="QA Owner" />
                                        <asp:BoundField DataField="DelegateName" HeaderText="Delegate" />
                                        <asp:BoundField DataField="DelegateCode" HeaderText="Code" />
                                        <asp:BoundField DataField="FromDate" HeaderText="First Day" DataFormatString="{0:dd-MMM-yyyy}" />
                                        <asp:BoundField DataField="ToDate" HeaderText="Last Day" DataFormatString="{0:dd-MMM-yyyy}" />
                                        <asp:BoundField DataField="Reason" HeaderText="Reason" />
                                        <asp:BoundField DataField="CreatedByCode" HeaderText="Set By" />
                                        <asp:BoundField DataField="CreatedOn" HeaderText="Set On" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                        <asp:BoundField DataField="EndedByCode" HeaderText="Ended By" />
                                        <asp:BoundField DataField="EndedOn" HeaderText="Ended On" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                        <asp:BoundField DataField="EndReason" HeaderText="End Reason" />
                                        <asp:TemplateField HeaderText="End Now">
                                            <ItemTemplate>
                                                <asp:Panel ID="pnlEnd" runat="server" Visible='<%# (bool)Eval("CanEnd") %>'>
                                                    <asp:TextBox ID="txtEndReason" runat="server" MaxLength="400"
                                                        CssClass="form-control input-sm" placeholder="Reason" />
                                                    <asp:LinkButton ID="lnkEnd" runat="server" CommandName="EndDelegation"
                                                        CommandArgument='<%# Eval("Id") %>' CssClass="btn btn-warning btn-xs"
                                                        Text="End" />
                                                </asp:Panel>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </asp:Panel>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
