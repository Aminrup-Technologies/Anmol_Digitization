<%-- ========================================================================
     File:    RoutingDryRun.aspx
     Layer:   UI — Presentation
     When:    2026-12-21
     What:    Routing Dry Run. Pick a requester, Type, Parent Category, Category
              and optional Sub-Category and see exactly what Create Ticket would
              do: creation checks, the routing trace (agent / group / company
              default), the destination, the approval plan and the first status.
     Why:     Lets an ITSM admin verify routing and approval configuration
              without raising a ticket. READ ONLY: nothing is saved, no ticket
              number is consumed, and no approval, audit, notification or SLA
              record is written. The result comes from the same decision code
              as ticket creation (TicketCreationPlanner).
     Access:  Permission ITSM.ApprovalConfig.Manage (ITSM admins), same as the
              other ITSM configuration pages. The simulated employee must belong
              to the signed-in admin's company.
     ======================================================================== --%>
<%@ Page Title="ITSM | Routing Dry Run" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="RoutingDryRun.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.RoutingDryRun" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-flask"></i> ITSM Routing Dry Run</h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <p class="text-muted">
                            Choose what a requester would select on Create Ticket. Nothing is saved: no ticket,
                            ticket number, approval, notification or audit record is created.
                        </p>

                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>

                        <div class="row">
                            <div class="col-md-4 col-sm-6 col-xs-12 form-group">
                                <label>Simulate as (employee)</label>
                                <%-- When: 2026-12-22. Search & Select Employee by name or employee code
                                     (shared EmployeePicker). Defaults to the signed-in admin. The service
                                     still refuses a requester from another company. --%>
                                <uc:EmployeePicker ID="pickRequester" runat="server" ActiveOnly="true"
                                    Placeholder="Search employee by name or employee code" />
                            </div>
                            <div class="col-md-2 col-sm-6 col-xs-12 form-group">
                                <label for="<%= ddlRequestType.ClientID %>">1. Type</label>
                                <asp:DropDownList ID="ddlRequestType" runat="server" CssClass="form-control input-sm"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlRequestType_SelectedIndexChanged" />
                            </div>
                            <div class="col-md-2 col-sm-6 col-xs-12 form-group">
                                <label for="<%= ddlParentCategory.ClientID %>">2. Parent Category</label>
                                <asp:DropDownList ID="ddlParentCategory" runat="server" CssClass="form-control input-sm"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlParentCategory_SelectedIndexChanged" />
                            </div>
                            <div class="col-md-2 col-sm-6 col-xs-12 form-group">
                                <label for="<%= ddlCategory.ClientID %>">3. Category</label>
                                <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-control input-sm"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlCategory_SelectedIndexChanged" />
                            </div>
                            <div class="col-md-2 col-sm-6 col-xs-12 form-group">
                                <label for="<%= ddlItem.ClientID %>">4. Sub-Category (optional)</label>
                                <asp:DropDownList ID="ddlItem" runat="server" CssClass="form-control input-sm" />
                            </div>
                        </div>

                        <asp:Panel ID="pnlServiceBranch" runat="server" CssClass="row" Visible="false">
                            <div class="col-md-4 col-sm-6 col-xs-12 form-group">
                                <label for="<%= ddlServiceBranch.ClientID %>">Service branch</label>
                                <asp:DropDownList ID="ddlServiceBranch" runat="server" CssClass="form-control input-sm" />
                            </div>
                        </asp:Panel>

                        <div style="margin-bottom: 15px;">
                            <asp:Button ID="btnRun" runat="server" Text="Run dry run"
                                CssClass="btn btn-primary btn-sm" OnClick="btnRun_Click" />
                        </div>

                        <asp:Literal ID="litResult" runat="server" Mode="PassThrough" />
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
