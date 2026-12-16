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
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .queue-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; margin-bottom: 15px; }
        .queue-header .label {
            color: #1e293b;
            background: #e2e8f0;
            font-weight: 700;
            padding: 3px 8px;
            border-radius: 999px;
        }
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
        .gvQueue { width: max-content; min-width: 100%; table-layout: auto; }
        .gvQueue th { background: #f8f9fa; border-bottom: 2px solid #dee2e6; font-size: 13px; white-space: nowrap; }
        .gvQueue th a { color: #1e3a5f; text-decoration: none; }
        .gvQueue th a:hover { text-decoration: underline; }
        .gvQueue td { vertical-align: middle; font-size: 13px; white-space: nowrap; word-wrap: normal; }
        .gvQueue tr:hover { background: #f0f4ff; }
        .gvQueue th.col-sorted { background: #e8f0fe; box-shadow: inset 0 3px 0 #2f6fed; }
        .gvQueue td.col-sorted,
        .gvQueue.table-striped > tbody > tr:nth-child(odd) > td.col-sorted { background: #f3f7ff; }
        .gvQueue tr:hover td.col-sorted { background: #dbe7ff; }
        .queue-section {
            background: #fff;
            border: 1px solid #d5deea;
            border-top: 3px solid #2f6fed;
            border-radius: 6px;
            padding: 14px 16px 16px;
            margin-top: 16px;
        }
        .queue-section-filters { border-top-color: #0d9488; }
        .queue-section-title {
            font-size: 14px;
            font-weight: 600;
            color: #495057;
            margin: 0 0 10px 0;
        }
        /* Own bar, not .nav. Captions are the link Text. A LinkButton that
           contains a server control stores Text in view state and the next
           postback clears those children, which left every tab blank. */
        ul.queue-tabs {
            display: flex !important;
            flex-wrap: wrap;
            gap: 4px;
            list-style: none;
            margin: 0 0 4px;
            padding: 0;
            border-bottom: 1px solid #d5deea;
        }
        ul.queue-tabs > li {
            display: inline-flex !important;
            align-items: center;
            margin: 0;
            padding: 0 10px 0 0;
            background: #fff;
            border: 1px solid transparent;
            border-bottom: none;
            border-radius: 4px 4px 0 0;
            visibility: visible !important;
        }
        ul.queue-tabs > li > a,
        ul.queue-tabs > li > a:link,
        ul.queue-tabs > li > a:visited,
        ul.queue-tabs > li > a:hover,
        ul.queue-tabs > li > a:focus,
        ul.queue-tabs > li > a:active {
            display: inline-block !important;
            padding: 8px 4px 8px 12px;
            color: #1e293b !important;
            background: transparent;
            border: 0;
            font-size: 13px !important;
            font-weight: 600;
            line-height: 18px;
            text-decoration: none !important;
            text-indent: 0 !important;
            white-space: nowrap;
            opacity: 1 !important;
            visibility: visible !important;
        }
        ul.queue-tabs > li.is-on {
            border-top: 3px solid #2f6fed;
            background: #f4f8ff;
        }
        ul.queue-tabs > li.is-on > a,
        ul.queue-tabs > li.is-on > a:link,
        ul.queue-tabs > li.is-on > a:visited,
        ul.queue-tabs > li.is-on > a:hover,
        ul.queue-tabs > li.is-on > a:focus,
        ul.queue-tabs > li.is-on > a:active {
            color: #0f172a !important;
            font-weight: 700;
        }
        ul.queue-tabs > li.queue-tab-Unassigned.is-on { border-top-color: #d97706; background: #fff8eb; }
        ul.queue-tabs > li.queue-tab-AllOpen.is-on { border-top-color: #0d9488; background: #f0fdfa; }
        ul.queue-tabs > li.queue-tab-MyTickets.is-on { border-top-color: #16a34a; background: #f0fdf4; }
        ul.queue-tabs > li.queue-tab-Closed.is-on { border-top-color: #334155; background: #f8fafc; }
        ul.queue-tabs > li.queue-tab-Approvals.is-on { border-top-color: #6f42c1; background: #f6f0ff; }
        .queue-count {
            display: inline-block !important;
            min-width: 18px;
            margin: 0;
            padding: 0 6px;
            border-radius: 999px;
            background: #e2e8f0;
            color: #0f172a !important;
            font-size: 11px !important;
            font-weight: 700;
            line-height: 18px;
            text-align: center;
            visibility: visible !important;
        }
        ul.queue-tabs > li.is-on .queue-count {
            background: #0f172a;
            color: #fff !important;
        }
        .queue-section-grid.section-MyQueue { border-top-color: #2f6fed; }
        .queue-section-grid.section-Unassigned { border-top-color: #d97706; }
        .queue-section-grid.section-AllOpen { border-top-color: #0d9488; }
        .queue-section-grid.section-MyTickets { border-top-color: #16a34a; }
        .queue-section-grid.section-Closed { border-top-color: #334155; }
        .queue-section-grid.section-Approvals { border-top-color: #6f42c1; }
        .gvQueue .col-ticket { min-width: 118px; }
        .gvQueue .col-title { min-width: 220px; max-width: 280px; }
        .gvQueue .col-type { min-width: 156px; }
        .gvQueue .col-badge { min-width: 112px; }
        .gvQueue .col-person { min-width: 148px; }
        .gvQueue .col-when { min-width: 148px; }
        .gvQueue .col-sla { min-width: 188px; }
        .gvQueue .col-title span { display: block; max-width: 260px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }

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
            ul.queue-tabs > li > a,
            ul.queue-tabs > li > a:link,
            ul.queue-tabs > li > a:visited,
            ul.queue-tabs > li > a:hover,
            ul.queue-tabs > li > a:focus {
                padding: 8px 4px 8px 10px;
                font-size: 12px !important;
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
    <itsm:Processing runat="server" />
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
                        <ul class="queue-tabs" role="tablist">
                            <li id="tabMyQueue" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkMyQueue" runat="server" OnClick="lnkMyQueue_Click" CssClass="queue-tab-link" Text="My Queue" />
                                <span class="queue-count"><asp:Literal ID="litMyQueueCount" runat="server" Text="0" /></span>
                            </li>
                            <li id="tabUnassigned" runat="server" role="presentation">
                                <asp:LinkButton ID="lnkUnassigned" runat="server" OnClick="lnkUnassigned_Click" CssClass="queue-tab-link" Text="Unassigned" />
                                <span class="queue-count"><asp:Literal ID="litUnassignedCount" runat="server" Text="0" /></span>
                            </li>
                            <li id="tabAllOpen" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkAllOpen" runat="server" OnClick="lnkAllOpen_Click" CssClass="queue-tab-link" Text="All Open" />
                                <span class="queue-count"><asp:Literal ID="litAllOpenCount" runat="server" Text="0" /></span>
                            </li>
                            <li id="tabMyTickets" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkMyTickets" runat="server" OnClick="lnkMyTickets_Click" CssClass="queue-tab-link" Text="My Tickets" />
                                <span class="queue-count"><asp:Literal ID="litMyTicketsCount" runat="server" Text="0" /></span>
                            </li>
                            <li id="tabClosed" runat="server" role="presentation">
                                <asp:LinkButton ID="lnkClosed" runat="server" OnClick="lnkClosed_Click" CssClass="queue-tab-link" Text="Closed" />
                                <span class="queue-count"><asp:Literal ID="litClosedCount" runat="server" Text="0" /></span>
                            </li>
                            <li id="tabApprovals" runat="server" visible="false" role="presentation">
                                <asp:LinkButton ID="lnkApprovals" runat="server" OnClick="lnkApprovals_Click" CssClass="queue-tab-link" Text="Pending Approvals" />
                                <span class="queue-count"><asp:Literal ID="litApprovalsCount" runat="server" Text="0" /></span>
                            </li>
                        </ul>

                        <!-- Server-Side Filters -->
                        <div class="queue-section queue-section-filters">
                            <div class="queue-section-title">Filters</div>
                        <div class="queue-filters">
                            <div class="form-group">
                                <label>Status</label>
                                <asp:DropDownList ID="ddlFilterStatus" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="Filter_Changed">
                                    <asp:ListItem Text="All Statuses" Value="" />
                                </asp:DropDownList>
                            </div>
                            <div class="form-group">
                                <label>Request Type</label>
                                <asp:DropDownList ID="ddlFilterRequestType" runat="server" CssClass="form-control input-sm"
                                    AppendDataBoundItems="true" AutoPostBack="true"
                                    OnSelectedIndexChanged="Filter_Changed">
                                    <asp:ListItem Text="All Request Types" Value="" />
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
                        </div>

                        <!-- Ticket Grid -->
                        <div id="queueGridSection" runat="server" class="queue-section queue-section-grid section-MyTickets">
                        <div class="queue-table-wrap">
                        <asp:GridView ID="gvTickets" runat="server"
                            CssClass="table table-striped table-bordered gvQueue"
                            AutoGenerateColumns="false"
                            EmptyDataText="No tickets found for the selected filters."
                            AllowPaging="true" PageSize="25"
                            AllowSorting="true"
                            OnSorting="gvTickets_Sorting"
                            OnPageIndexChanging="gvTickets_PageIndexChanging"
                            OnRowCreated="gvTickets_RowCreated"
                            OnRowDataBound="gvTickets_RowDataBound">
                            <Columns>
                                <asp:TemplateField HeaderText="Ticket #" SortExpression="TicketNumber" HeaderStyle-CssClass="col-ticket" ItemStyle-CssClass="col-ticket">
                                    <ItemTemplate>
                                        <a href='TicketDetail.aspx?id=<%# Eval("Id") %>' class="ticket-link">
                                            <%# System.Web.HttpUtility.HtmlEncode(Eval("TicketNumber")) %>
                                        </a>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Title" SortExpression="Title" HeaderStyle-CssClass="col-title" ItemStyle-CssClass="col-title">
                                    <ItemTemplate>
                                        <span title="<%# System.Web.HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("Title"))) %>">
                                            <%# System.Web.HttpUtility.HtmlEncode(Eval("Title")) %>
                                        </span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="RequestTypeName" HeaderText="Type" SortExpression="RequestTypeName"
                                    HeaderStyle-CssClass="col-type" ItemStyle-CssClass="col-type" />
                                <asp:TemplateField HeaderText="Priority" SortExpression="Priority" HeaderStyle-CssClass="col-badge" ItemStyle-CssClass="col-badge">
                                    <ItemTemplate>
                                        <asp:Label ID="lblPriorityBadge" runat="server" CssClass="badge-priority"
                                            Text='<%# System.Web.HttpUtility.HtmlEncode(Eval("PriorityName")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Status" SortExpression="StatusName" HeaderStyle-CssClass="col-badge" ItemStyle-CssClass="col-badge">
                                    <ItemTemplate>
                                        <asp:Label ID="lblStatusBadge" runat="server" CssClass="badge-status"
                                            Text='<%# System.Web.HttpUtility.HtmlEncode(Eval("StatusName")) %>' />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="RequesterName" HeaderText="Requester" SortExpression="RequesterName"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="AssigneeName" HeaderText="Assignee" SortExpression="AssigneeName"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="CategoryName" HeaderText="Category" SortExpression="CategoryName"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="BranchName" HeaderText="Branch" SortExpression="BranchName"
                                    HeaderStyle-CssClass="col-person" ItemStyle-CssClass="col-person" />
                                <asp:BoundField DataField="CreatedOn" HeaderText="Created" SortExpression="CreatedOn"
                                    DataFormatString="{0:dd-MMM-yyyy HH:mm}"
                                    HeaderStyle-CssClass="col-when" ItemStyle-CssClass="col-when" />
                                <asp:TemplateField HeaderText="SLA Resolution" SortExpression="SlaResolutionDue" HeaderStyle-CssClass="col-sla" ItemStyle-CssClass="col-sla">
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
    </div>
</asp:Content>
