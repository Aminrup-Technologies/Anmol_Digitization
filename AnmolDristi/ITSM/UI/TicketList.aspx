<%-- ========================================================================
     File:    TicketList.aspx
     Layer:   UI — Presentation
     When:    2026-08-21
     What:    Agent ticket queues bound to TicketListItemDto. Session gate is
              WORKMAN + USERID + BRANCH. Queues are not filtered by actor company.
     Why:     Shared-service agents work tickets across companies. Ticket.CompanyId
              is the tenant; BranchId remains a routing filter only.
     When:    2026-12-02
     What:    Focused CSS media queries for phone/tablet queue shell (tabs,
              filters, horizontal table scroll). Server-control IDs unchanged.
     Why:     Tester Finding 3 — dense desktop-first GridView/tabs blocked
              usable phone access after AUTH-1 discovery is fixed.
     When:    2026-12-02 (final correction)
     What:    GridView scrolls inside .queue-table-wrap only; readable column
              min-widths; nowrap cells; edge fade cue; no page-level X scroll.
     Why:     At 360px, fixed % columns still crushed text into vertical glyphs.
     ======================================================================== --%>
<%@ Page Title="ITSM | Ticket Queue" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="TicketList.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.TicketList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .queue-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; margin-bottom: 15px; }
        .queue-filters { display: flex; flex-wrap: wrap; gap: 10px; align-items: flex-end; margin-bottom: 15px; }
        .queue-filters .form-group { margin-bottom: 0; }
        .badge-priority { display: inline-block; padding: 2px 8px; border-radius: 3px; font-size: 11px; font-weight: 600; color: #fff; }
        .badge-p1 { background: #dc3545; }
        .badge-p2 { background: #fd7e14; }
        .badge-p3 { background: #ffc107; color: #333; }
        .badge-p4 { background: #28a745; }
        .badge-status { display: inline-block; padding: 2px 8px; border-radius: 3px; font-size: 11px; font-weight: 600; }
        .badge-queue { background: #17a2b8; color: #fff; }
        .badge-progress { background: #007bff; color: #fff; }
        .badge-resolved { background: #6f42c1; color: #fff; }
        .badge-closed { background: #6c757d; color: #fff; }
        .badge-pending { background: #ffc107; color: #333; }
        .badge-hold { background: #e83e8c; color: #fff; }
        .badge-cancelled { background: #343a40; color: #fff; }
        .ticket-link { color: #007bff; text-decoration: none; font-weight: 600; }
        .ticket-link:hover { text-decoration: underline; }
        .queue-table-wrap {
            position: relative;
            display: block;
            width: 100%;
            max-width: 100%;
            overflow-x: auto;
            overflow-y: hidden;
            -webkit-overflow-scrolling: touch;
            overscroll-behavior-x: contain;
        }
        .gvQueue { width: 100%; table-layout: fixed; }
        .gvQueue th { background: #f8f9fa; border-bottom: 2px solid #dee2e6; font-size: 13px; }
        .gvQueue td { vertical-align: middle; font-size: 13px; word-wrap: break-word; }
        .gvQueue tr:hover { background: #f0f4ff; }
        .gvQueue .col-ticket { width: 8%; }
        .gvQueue .col-title { width: 16%; }
        .gvQueue .col-type { width: 9%; }
        .gvQueue .col-badge { width: 8%; }
        .gvQueue .col-person { width: 8%; }
        .gvQueue .col-when { width: 9%; }
        .gvQueue .col-sla { width: 8%; }
        .gvQueue .col-title span { display: block; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }

        /* Phone + phablet (covers 360×800, 390×844, 430×932) */
        @media (max-width: 767px) {
            /* Confine overflow to the GridView scroller — not the page. */
            .right_col,
            .x_panel,
            .x_content {
                max-width: 100%;
                overflow-x: hidden;
            }
            .queue-header {
                flex-direction: column;
                align-items: stretch;
            }
            .queue-header h2 {
                font-size: 16px;
                margin: 0;
            }
            .queue-header .btn {
                display: inline-block;
                margin: 8px 0 0 0 !important;
            }
            .nav.nav-tabs {
                display: flex;
                flex-wrap: wrap;
                gap: 4px;
                border-bottom: 1px solid #ddd;
            }
            .nav.nav-tabs > li {
                float: none;
                margin-bottom: 0;
            }
            .nav.nav-tabs > li > a {
                display: block;
                padding: 8px 10px;
                font-size: 12px;
                white-space: nowrap;
                border-radius: 4px 4px 0 0;
            }
            .queue-filters {
                flex-direction: column;
                align-items: stretch;
            }
            .queue-filters .form-group {
                width: 100%;
            }
            .queue-filters .form-control {
                width: 100%;
                max-width: 100%;
            }
            .queue-filters .form-group .btn {
                width: auto;
            }
            .queue-table-wrap {
                border: 1px solid #e9ecef;
                border-radius: 4px;
                /* Right-edge fade: more columns exist beyond the fold. */
                background:
                    linear-gradient(#fff 33%, rgba(255, 255, 255, 0)),
                    linear-gradient(rgba(255, 255, 255, 0), #fff 66%) 0 100%,
                    radial-gradient(farthest-side at 0 50%, rgba(15, 23, 42, 0.14), transparent),
                    radial-gradient(farthest-side at 100% 50%, rgba(15, 23, 42, 0.22), transparent) 100% 0;
                background-color: #fff;
                background-repeat: no-repeat;
                background-attachment: local, local, scroll, scroll;
                background-size: 100% 28px, 100% 28px, 16px 100%, 22px 100%;
            }
            .queue-table-wrap::after {
                content: "";
                pointer-events: none;
                position: absolute;
                top: 0;
                right: 0;
                bottom: 0;
                width: 28px;
                border-radius: 0 4px 4px 0;
                background: linear-gradient(to left, rgba(255, 255, 255, 0.95), rgba(255, 255, 255, 0));
                z-index: 2;
            }
            /* Keep every column; force readable widths + horizontal swipe. */
            .gvQueue {
                width: max-content;
                min-width: 980px;
                max-width: none;
                table-layout: fixed;
                border-collapse: collapse;
            }
            .gvQueue th,
            .gvQueue td {
                font-size: 12px;
                white-space: nowrap;
                word-break: normal;
                overflow-wrap: normal;
                word-wrap: normal;
                vertical-align: middle;
                padding: 8px 10px;
            }
            .gvQueue .col-ticket { width: 118px; min-width: 118px; }
            .gvQueue .col-title { width: 200px; min-width: 200px; }
            .gvQueue .col-type { width: 96px; min-width: 96px; }
            .gvQueue .col-badge { width: 112px; min-width: 112px; }
            .gvQueue .col-person { width: 120px; min-width: 120px; }
            .gvQueue .col-when { width: 140px; min-width: 140px; }
            .gvQueue .col-sla { width: 120px; min-width: 120px; }
            .gvQueue .col-title span {
                max-width: 180px;
            }
        }

        /* Tablet (covers 768×1024) */
        @media (min-width: 768px) and (max-width: 1024px) {
            .x_content {
                max-width: 100%;
                overflow-x: hidden;
            }
            .queue-filters .form-group {
                flex: 1 1 160px;
                min-width: 140px;
            }
            .queue-table-wrap {
                border: 1px solid #e9ecef;
                border-radius: 4px;
                box-shadow: inset -10px 0 8px -8px rgba(15, 23, 42, 0.18);
            }
            .gvQueue {
                width: max-content;
                min-width: 1040px;
                max-width: none;
                table-layout: fixed;
            }
            .gvQueue th,
            .gvQueue td {
                font-size: 12px;
                white-space: nowrap;
                word-break: normal;
                overflow-wrap: normal;
                word-wrap: normal;
                padding: 8px 10px;
            }
            .gvQueue .col-ticket { width: 120px; min-width: 120px; }
            .gvQueue .col-title { width: 220px; min-width: 220px; }
            .gvQueue .col-type { width: 100px; min-width: 100px; }
            .gvQueue .col-badge { width: 112px; min-width: 112px; }
            .gvQueue .col-person { width: 120px; min-width: 120px; }
            .gvQueue .col-when { width: 140px; min-width: 140px; }
            .gvQueue .col-sla { width: 120px; min-width: 120px; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <div class="queue-header">
                            <h2><i class="fa fa-list"></i> ITSM Ticket Queue</h2>
                            <div>
                                <asp:Label ID="lblTicketCount" runat="server" CssClass="label label-default"
                                    Style="font-size: 13px;"></asp:Label>
                                <a href="CreateTicket.aspx" class="btn btn-success btn-sm" style="margin-left: 8px;">
                                    <i class="fa fa-plus"></i> New Ticket
                                </a>
                            </div>
                        </div>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>

                        <!-- Queue Tabs
                             MyQueue / AllOpen: visible when ITSM.Queue.View permission is granted.
                             MyTickets: visible to all authenticated employees.
                             Approvals: visible when ITSM.Approval.View permission is granted.
                             Server-side visibility ensures tabs cannot be exposed via URL manipulation.
                             -->
                        <ul class="nav nav-tabs" role="tablist">
                            <li id="tabMyQueue" runat="server" visible="false" role="presentation" class="active">
                                <asp:LinkButton ID="lnkMyQueue" runat="server" OnClick="lnkMyQueue_Click"
                                    Text="My Queue" />
                            </li>
                            <li id="tabUnassigned" runat="server" role="presentation">
                                <asp:LinkButton ID="lnkUnassigned" runat="server" OnClick="lnkUnassigned_Click"
                                    Text="Unassigned" />
                            </li>
                            <li id="tabAllOpen" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkAllOpen" runat="server" OnClick="lnkAllOpen_Click"
                                    Text="All Open" />
                            </li>
                            <li id="tabMyTickets" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkMyTickets" runat="server" OnClick="lnkMyTickets_Click"
                                    Text="My Tickets" />
                            </li>
                            <li id="tabApprovals" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkApprovals" runat="server" OnClick="lnkApprovals_Click"
                                    Text="Pending Approvals" />
                            </li>
                        </ul>

                        <!-- Server-Side Filters -->
                        <div class="queue-filters" style="margin-top: 15px;">
                            <div class="form-group">
                                <label>Status</label>
                                <asp:DropDownList ID="ddlFilterStatus" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="Filter_Changed">
                                    <asp:ListItem Text="All Statuses" Value="" />
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label>Priority</label>
                                <asp:DropDownList ID="ddlFilterPriority" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="Filter_Changed">
                                    <asp:ListItem Text="All Priorities" Value="" />
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label>Branch</label>
                                <asp:DropDownList ID="ddlFilterBranch" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="Filter_Changed">
                                    <asp:ListItem Text="All Branches" Value="" />
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label>Search</label>
                                <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control input-sm"
                                    placeholder="Ticket #, title..." MaxLength="100" />
                            </div>
                            <div class="form-group" style="padding-top: 22px;">
                                <asp:Button ID="btnSearch" runat="server" Text="Search"
                                    CssClass="btn btn-primary btn-sm"
                                    OnClick="btnSearch_Click" />
                                <asp:Button ID="btnClearFilter" runat="server" Text="Clear"
                                    CssClass="btn btn-default btn-sm" CausesValidation="false"
                                    OnClick="btnClearFilter_Click" />
                            </div>
                        </div>

                        <!-- Ticket Grid -->
                        <div class="queue-table-wrap">
                        <asp:GridView ID="gvTickets" runat="server"
                            CssClass="table table-striped table-bordered gvQueue"
                            AutoGenerateColumns="false"
                            EmptyDataText="No tickets found for the selected filters."
                            AllowPaging="true" PageSize="25"
                            OnPageIndexChanging="gvTickets_PageIndexChanging"
                            OnRowDataBound="gvTickets_RowDataBound">
                            <Columns>
                                <asp:TemplateField HeaderText="Ticket #" HeaderStyle-CssClass="col-ticket" ItemStyle-CssClass="col-ticket">
                                    <ItemTemplate>
                                        <a href='TicketDetail.aspx?id=<%# Eval("Id") %>' class="ticket-link">
                                            <%# System.Web.HttpUtility.HtmlEncode(Eval("TicketNumber")) %>
                                        </a>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Title" HeaderStyle-CssClass="col-title" ItemStyle-CssClass="col-title">
                                    <ItemTemplate>
                                        <span title="<%# System.Web.HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("Title"))) %>">
                                            <%# System.Web.HttpUtility.HtmlEncode(Eval("Title")) %>
                                        </span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="RequestTypeName" HeaderText="Type"
                                    HeaderStyle-CssClass="col-type" ItemStyle-CssClass="col-type" />
                                <asp:TemplateField HeaderText="Priority" HeaderStyle-CssClass="col-badge" ItemStyle-CssClass="col-badge">
                                    <ItemTemplate>
                                        <asp:Label ID="lblPriorityBadge" runat="server" CssClass="badge-priority"
                                            Text='<%# System.Web.HttpUtility.HtmlEncode(Eval("PriorityName")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Status" HeaderStyle-CssClass="col-badge" ItemStyle-CssClass="col-badge">
                                    <ItemTemplate>
                                        <asp:Label ID="lblStatusBadge" runat="server" CssClass="badge-status"
                                            Text='<%# System.Web.HttpUtility.HtmlEncode(Eval("StatusName")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="RequesterName" HeaderText="Requester"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="AssigneeName" HeaderText="Assignee"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="CategoryName" HeaderText="Category"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="BranchName" HeaderText="Branch"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="CreatedOn" HeaderText="Created"
                                    DataFormatString="{0:dd-MMM-yyyy HH:mm}"
                                    HeaderStyle-CssClass="col-when" ItemStyle-CssClass="col-when" />
                                <asp:TemplateField HeaderText="SLA Resolution" HeaderStyle-CssClass="col-sla" ItemStyle-CssClass="col-sla">
                                    <ItemTemplate>
                                        <%# FormatSlaCell(Eval("SlaResolutionDue"), Eval("SlaResolutionState")) %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <PagerSettings Mode="NumericFirstLast" PageButtonCount="5"
                                FirstPageText="&laquo;" LastPageText="&raquo;" />
                            <PagerStyle CssClass="pagination-sm" />
                        </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
