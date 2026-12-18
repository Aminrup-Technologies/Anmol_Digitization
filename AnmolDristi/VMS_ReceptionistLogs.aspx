<%@ Page Title="Visitor Logs & Reports" Language="C#" MasterPageFile="~/Dristi.Master" AutoEventWireup="true" CodeBehind="VMS_ReceptionistLogs.aspx.cs" Inherits="AnmolDristi.VMS_ReceptionistLogs" %>

<%@ Register Src="~/Controls/VmsProcessingOverlay.ascx" TagPrefix="vms" TagName="Processing" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <style type="text/css">
        :root {
            --vms-accent: #1ABB9C;
            --vms-ink: #2A3F54;
            --vms-muted: #73879C;
            --vms-line: #E6EAEE;
            --vms-soft: #F7F9FB;
            --vms-card: #FFFFFF;
        }

        .vms-logs-page .x_panel {
            border: 0;
            border-radius: 12px;
            box-shadow: 0 8px 24px rgba(42, 63, 84, 0.06);
            overflow: hidden;
        }

        .vms-logs-page .x_title {
            border-bottom: 1px solid var(--vms-line);
            padding: 16px 20px 12px;
            margin-bottom: 0;
        }

        .vms-logs-page .x_title h2 {
            margin: 0;
            font-size: 20px;
            font-weight: 700;
            color: var(--vms-ink);
        }

        .vms-logs-page .x_title h2 small {
            display: block;
            margin-top: 4px;
            font-size: 12px;
            font-weight: 500;
            color: var(--vms-muted);
        }

        .vms-logs-page .x_content {
            padding: 16px 20px 20px;
        }

        .vms-filter-bar {
            display: flex;
            flex-wrap: wrap;
            gap: 12px;
            align-items: flex-end;
            background: linear-gradient(180deg, #FFFFFF 0%, var(--vms-soft) 100%);
            border: 1px solid var(--vms-line);
            border-radius: 12px;
            padding: 14px;
            margin-bottom: 16px;
        }

        .vms-filter-bar .vms-field {
            flex: 1 1 160px;
            min-width: 140px;
        }

        .vms-filter-bar .vms-field-wide {
            flex: 1.4 1 220px;
        }

        .vms-filter-bar .vms-actions {
            flex: 0 1 auto;
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
        }

        .vms-filter-bar label {
            display: block;
            margin: 0 0 6px;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-transform: uppercase;
            color: var(--vms-muted);
        }

        .vms-filter-bar .form-control {
            border-radius: 8px;
            border-color: #D7DEE5;
            box-shadow: none;
            height: 38px;
        }

        .vms-filter-bar .btn {
            border-radius: 8px;
            height: 38px;
            padding: 0 16px;
            font-weight: 600;
        }

        .vms-chart-card {
            background: var(--vms-card);
            border: 1px solid var(--vms-line);
            border-radius: 12px;
            padding: 14px 16px 10px;
            margin-bottom: 16px;
        }

        .vms-chart-card h4 {
            margin: 0 0 10px;
            font-size: 14px;
            font-weight: 700;
            color: var(--vms-ink);
        }

        .vms-chart-wrap {
            position: relative;
            width: 100%;
            height: 260px;
        }

        .vms-grid-shell {
            border: 1px solid var(--vms-line);
            border-radius: 12px;
            background: var(--vms-card);
            overflow: hidden;
        }

        .vms-grid-shell .table-responsive {
            margin: 0;
            max-width: 100%;
            overflow-x: auto;
            -webkit-overflow-scrolling: touch;
        }

        .vms-logs-grid {
            margin: 0 !important;
            width: 100%;
            min-width: 720px;
            border: 0 !important;
        }

        .vms-logs-grid > tbody > tr > th,
        .vms-logs-grid > tbody > tr > td,
        .vms-logs-grid > thead > tr > th {
            border-color: var(--vms-line) !important;
            vertical-align: top !important;
            padding: 12px 10px !important;
        }

        .vms-logs-grid > tbody > tr > th {
            background: var(--vms-soft) !important;
            color: var(--vms-muted);
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.03em;
            text-transform: uppercase;
            white-space: nowrap;
            position: sticky;
            top: 0;
            z-index: 2;
        }

        .vms-logs-grid > tbody > tr:hover > td {
            background: #FBFDFF;
        }

        .vms-visitor {
            display: flex;
            gap: 12px;
            align-items: stretch;
            min-width: 220px;
        }

        .vms-visitor img {
            width: auto;
            height: auto;
            min-width: 72px;
            max-width: 96px;
            align-self: stretch;
            aspect-ratio: 1 / 1;
            border-radius: 12px;
            object-fit: cover;
            border: 1px solid var(--vms-line);
            flex: 0 0 auto;
            background: #EEF2F6;
        }

        .vms-visitor-head {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 6px;
            margin-bottom: 2px;
        }

        .vms-visitor strong {
            color: var(--vms-ink);
            font-size: 13px;
        }

        .vms-meta {
            display: block;
            color: var(--vms-muted);
            font-size: 11px;
            line-height: 1.45;
            word-break: break-word;
        }

        .vms-id-pill {
            display: inline-block;
            margin: 0;
            background: #EEF7F4;
            color: #148F77;
            border-radius: 999px;
            padding: 2px 8px;
            font-size: 11px;
            font-weight: 700;
        }

        .vms-email-logs-btn {
            margin-left: 2px;
            border-radius: 7px !important;
        }

        .email-body-preview {
            background: #f9f9f9;
            padding: 10px;
            border: 1px solid #ddd;
            font-size: 12px;
            max-height: 250px;
            overflow-y: auto;
            border-radius: 4px;
            margin-top: 10px;
        }

        .vms-status {
            display: inline-block;
            border-radius: 999px;
            padding: 4px 10px;
            font-size: 11px;
            font-weight: 700;
            background: #EEF2F6;
            color: var(--vms-ink);
            white-space: nowrap;
        }

        .vms-status-active { background: #E8F8F5; color: #0E8C74; }
        .vms-status-out { background: #EEF3F8; color: #4A6274; }
        .vms-status-scheduled { background: #FFF6E8; color: #B06B00; }
        .vms-status-noshow { background: #FDECEC; color: #B03A2E; }

        .vms-stack-sep {
            border-top: 1px solid var(--vms-line);
            margin-top: 8px;
            padding-top: 8px;
        }

        .vms-status-actions {
            min-width: 108px;
            text-align: center;
        }

        .vms-status-actions .vms-action-btns {
            display: flex;
            flex-wrap: wrap;
            justify-content: center;
            gap: 4px;
        }

        .vms-status-actions .btn {
            margin: 0;
            border-radius: 7px;
        }

        .schedule-summary { font-size: 12px; color: var(--vms-ink); font-weight: 600; margin-bottom: 6px; }
        .day-window { margin-top: 4px; max-width: 100%; }
        .day-window-title { font-size: 10px; font-weight: 700; color: var(--vms-muted); margin-bottom: 4px; text-transform: uppercase; }
        .day-window-table { width: 100%; border-collapse: collapse; font-size: 11px; }
        .day-window-table th { text-align: left; color: #888; font-weight: 600; padding: 2px 6px 4px 0; border-bottom: 1px solid #eee; }
        .day-window-table td { padding: 4px 6px 4px 0; color: #333; border-bottom: 1px solid #f3f3f3; vertical-align: middle; white-space: nowrap; }
        .badge { padding: 3px 8px; border-radius: 10px; font-weight: 600; font-size: 10px; color: #fff; }
        .badge-pending { background-color: #f0ad4e; }
        .badge-approved { background-color: #1ABB9C; }
        .badge-rejected { background-color: #d9534f; }

        .vms-att {
            min-width: 260px;
            max-width: 340px;
        }

        .vms-att-scroll {
            max-height: 220px;
            overflow: auto;
            border: 1px solid var(--vms-line);
            border-radius: 10px;
            background: #fff;
        }

        .vms-att-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 11px;
            margin: 0;
        }

        .vms-att-table th {
            position: sticky;
            top: 0;
            background: var(--vms-soft);
            color: var(--vms-muted);
            font-weight: 700;
            text-align: left;
            padding: 7px 8px;
            border-bottom: 1px solid var(--vms-line);
            white-space: nowrap;
        }

        .vms-att-table td {
            padding: 7px 8px;
            border-bottom: 1px solid #F1F4F7;
            vertical-align: top;
            color: var(--vms-ink);
        }

        .vms-att-table tr.is-focus td {
            background: #F0FAF7;
        }

        .vms-att-day {
            font-weight: 700;
            white-space: nowrap;
        }

        .vms-att-status {
            display: block;
            font-size: 10px;
            font-weight: 600;
            color: var(--vms-muted);
            margin-top: 2px;
        }

        .vms-att-time {
            font-weight: 700;
            white-space: nowrap;
        }

        .vms-att-blank {
            color: #B7C0CA;
            font-weight: 600;
        }

        .vms-att-suggest {
            display: block;
            margin-top: 3px;
            font-size: 10px;
            color: #5B7C99;
            white-space: nowrap;
        }

        .vms-att-single {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 8px;
            min-width: 200px;
        }

        .vms-att-chip {
            border: 1px solid var(--vms-line);
            border-radius: 10px;
            padding: 8px 10px;
            background: var(--vms-soft);
        }

        .vms-att-chip span {
            display: block;
            font-size: 10px;
            font-weight: 700;
            text-transform: uppercase;
            color: var(--vms-muted);
            margin-bottom: 3px;
        }

        .vms-att-chip strong {
            font-size: 13px;
            color: var(--vms-ink);
        }

        .vms-schedule-col {
            min-width: 220px;
            max-width: 300px;
        }

        .vms-schedule-meta {
            display: flex;
            flex-wrap: wrap;
            gap: 6px 12px;
            font-size: 11px;
            line-height: 1.4;
            color: var(--vms-muted);
        }

        .vms-schedule-meta b {
            color: var(--vms-ink);
        }

        .vms-schedule-meta .vms-att-date {
            font-weight: 700;
            color: var(--vms-ink);
            font-size: 12px;
        }

        .vms-branch-host {
            min-width: 140px;
        }

        .vms-branch-host .vms-req-date {
            display: block;
            font-size: 11px;
            font-weight: 600;
            color: var(--vms-muted);
        }

        .vms-branch-host .vms-req-date b {
            color: var(--vms-ink);
        }

        .vms-branch-host .vms-host-name {
            display: block;
            color: var(--vms-ink);
            font-size: 13px;
        }

        .vms-visitor-contact.vms-stack-sep {
            margin-top: 6px;
            padding-top: 6px;
        }

        .vms-col-host-extra,
        .vms-col-branch-id {
            display: block;
        }

        @media (max-width: 991px) {
            .vms-logs-page .x_content { padding: 12px; }
            .vms-chart-wrap { height: 220px; }
            .vms-logs-grid { min-width: 640px; }
            .vms-visitor img { min-width: 64px; max-width: 84px; }
            .day-window { max-width: 220px; }
        }

        @media (max-width: 767px) {
            .vms-filter-bar { padding: 12px; }
            .vms-filter-bar .vms-field,
            .vms-filter-bar .vms-field-wide,
            .vms-filter-bar .vms-actions {
                flex: 1 1 100%;
            }
            .vms-filter-bar .vms-actions .btn {
                flex: 1 1 auto;
            }
            .vms-chart-wrap { height: 200px; }
            .vms-att { max-width: none; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <vms:Processing runat="server" />
    <div class="right_col vms-logs-page" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2>
                            <i class="fa fa-address-book"></i> Visitor Logs &amp; Reports
                            <small>Attendance, schedule window, and desk actions in one responsive view</small>
                        </h2>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <div class="vms-filter-bar">
                            <div class="vms-field">
                                <label for="<%= ddlBranch.ClientID %>">Branch</label>
                                <asp:DropDownList ID="ddlBranch" runat="server" CssClass="form-control"></asp:DropDownList>
                            </div>
                            <div class="vms-field">
                                <label for="<%= txtFromDate.ClientID %>">From</label>
                                <asp:TextBox ID="txtFromDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                            </div>
                            <div class="vms-field">
                                <label for="<%= txtToDate.ClientID %>">To</label>
                                <asp:TextBox ID="txtToDate" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                            </div>
                            <div class="vms-field vms-field-wide">
                                <label for="<%= ddlStatus.ClientID %>">Status</label>
                                <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-control">
                                    <asp:ListItem Text="Default (Excl. Cancelled/Rejected)" Value="ActiveDefault" Selected="True"></asp:ListItem>
                                    <asp:ListItem Text="Scheduled (Awaiting Check-In)" Value="Scheduled"></asp:ListItem>
                                    <asp:ListItem Text="Checked-In (Inside Premises)" Value="Checked-In"></asp:ListItem>
                                    <asp:ListItem Text="Checked-Out" Value="Checked-Out"></asp:ListItem>
                                    <asp:ListItem Text="No-Show (Did Not Arrive)" Value="NoShow"></asp:ListItem>
                                    <asp:ListItem Text="Cancelled / Rejected" Value="Cancelled"></asp:ListItem>
                                    <asp:ListItem Text="All Records (Include Cancelled)" Value="All"></asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <div class="vms-actions">
                                <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn btn-primary" OnClick="btnSearch_Click" />
                                <asp:Button ID="btnExport" runat="server" Text="Export Excel" CssClass="btn btn-success" OnClick="btnExport_Click" data-vms-download="true" />
                            </div>
                        </div>

                        <div class="vms-chart-card">
                            <h4><i class="fa fa-bar-chart"></i> Physical Attendance (By Category)</h4>
                            <div class="vms-chart-wrap">
                                <canvas id="visitorTrendChart"></canvas>
                            </div>
                        </div>

                        <div class="vms-grid-shell">
                            <asp:UpdatePanel ID="UpdatePanelGrid" runat="server">
                                <ContentTemplate>
                                    <div class="table-responsive">
                                        <asp:GridView ID="gvVisitorLogs" runat="server" AutoGenerateColumns="False"
                                            CssClass="table table-striped table-bordered vms-logs-grid"
                                            OnRowCommand="gvVisitorLogs_RowCommand"
                                            OnRowDataBound="gvVisitorLogs_RowDataBound"
                                            DataKeyNames="LogID">
                                            <Columns>
                                                <asp:TemplateField HeaderText="Visitor" ItemStyle-CssClass="vms-col-visitor">
                                                    <ItemTemplate>
                                                        <div class="vms-visitor">
                                                            <img src='<%# string.IsNullOrEmpty(Eval("PhotoPath").ToString()) ? "WebData/No_Image.jpg" : Eval("PhotoPath") %>' alt="Photo" />
                                                            <div>
                                                                <div class="vms-visitor-head">
                                                                    <span class="vms-id-pill">#<%# Eval("LogID") %></span>
                                                                    <asp:LinkButton ID="btnViewEmails" runat="server"
                                                                        CommandName="ViewEmails"
                                                                        CommandArgument='<%# Eval("LogID") %>'
                                                                        CssClass="btn btn-info btn-xs vms-email-logs-btn"
                                                                        ToolTip="View Email Logs for this visit">
                                                                        <i class="fa fa-envelope"></i> Logs
                                                                    </asp:LinkButton>
                                                                    <strong><%# Eval("VisitorName") %></strong>
                                                                    <span class="label label-info"><%# Eval("PassCategory") %></span>
                                                                </div>
                                                                <div class="vms-visitor-contact vms-stack-sep">
                                                                    <span class="vms-meta"><i class="fa fa-phone"></i> <%# Eval("VisitorMobile") %></span>
                                                                    <span class="vms-meta"><i class="fa fa-briefcase"></i> <%# Eval("VisitorCompany") %></span>
                                                                </div>
                                                            </div>
                                                        </div>
                                                    </ItemTemplate>
                                                </asp:TemplateField>

                                                <asp:TemplateField HeaderText="Branch / Host" ItemStyle-CssClass="vms-col-branch-host">
                                                    <ItemTemplate>
                                                        <div class="vms-branch-host">
                                                            <span class="vms-req-date"><b>Req</b> <%# Eval("CreatedDate", "{0:dd MMM yyyy HH:mm}") %></span>
                                                            <div class="vms-stack-sep">
                                                                <strong><%# Eval("Branch_Description") %></strong>
                                                                <span class="vms-meta vms-col-branch-id"><i class="fa fa-building"></i> <%# Eval("Branch_ID") %></span>
                                                            </div>
                                                            <div class="vms-stack-sep">
                                                                <strong class="vms-host-name"><%# Eval("HostName") %></strong>
                                                                <span class="vms-meta"><i class="fa fa-user"></i> <%# Eval("HostEmployeeCode") %></span>
                                                                <span class="vms-meta vms-col-host-extra"><i class="fa fa-phone"></i> <%# Eval("HostMobile") %></span>
                                                            </div>
                                                        </div>
                                                    </ItemTemplate>
                                                </asp:TemplateField>

                                                <asp:TemplateField HeaderText="Schedule" ItemStyle-CssClass="vms-col-schedule">
                                                    <ItemTemplate>
                                                        <div class="vms-schedule-col">
                                                            <div class="vms-schedule-meta">
                                                                <span class="vms-att-date"><%# Eval("AttendanceDate") != DBNull.Value ? Convert.ToDateTime(Eval("AttendanceDate")).ToString("dd MMM yyyy") : "--" %></span>
                                                                <span><b>App</b> <%# Eval("ApprovedOn") != DBNull.Value ? Eval("ApprovedOn", "{0:dd MMM HH:mm}") : "Pending" %></span>
                                                            </div>
                                                            <div class="vms-stack-sep">
                                                                <asp:Literal ID="litDayWindow" runat="server"></asp:Literal>
                                                            </div>
                                                        </div>
                                                    </ItemTemplate>
                                                </asp:TemplateField>

                                                <asp:TemplateField HeaderText="In / Out">
                                                    <ItemTemplate>
                                                        <asp:Literal ID="litAttendance" runat="server"></asp:Literal>
                                                    </ItemTemplate>
                                                </asp:TemplateField>

                                                <asp:TemplateField HeaderText="Status / Actions" ItemStyle-Width="120px" ItemStyle-CssClass="vms-col-status-actions">
                                                    <ItemTemplate>
                                                        <div class="vms-status-actions">
                                                            <span class='vms-status <%# GetCycleStatusCss(Eval("CycleStatus")) %>'><%# Eval("CycleStatus") %></span>
                                                            <div class="vms-action-btns vms-stack-sep">
                                                                <asp:LinkButton ID="lnkView" runat="server" CommandName="ViewDetails" CommandArgument='<%# Eval("LogID") %>' CssClass="btn btn-info btn-xs" ToolTip="View Details"><i class="fa fa-eye"></i></asp:LinkButton>

                                                                <asp:LinkButton ID="lnkApprove" runat="server" CommandName="ApproveVisit" CommandArgument='<%# Eval("LogID") %>'
                                                                    CssClass="btn btn-success btn-xs" ToolTip="Force Approve"
                                                                    Visible='<%# Eval("ApprovalStatus").ToString() == "Pending" %>'
                                                                    OnClientClick="return confirm('Are you sure you want to approve this visitor?');">
                                                                    <i class="fa fa-check"></i>
                                                                </asp:LinkButton>

                                                                <asp:LinkButton ID="lnkCheckIn" runat="server" CommandName="CheckInVisit" CommandArgument='<%# Eval("LogID") %>'
                                                                    CssClass="btn btn-primary btn-xs" ToolTip="Manual Check-In"
                                                                    Visible='<%# Eval("VisitStatus").ToString() == "Scheduled" && Eval("ApprovalStatus").ToString() == "Approved" %>'
                                                                    OnClientClick="return confirm('Are you sure you want to manually Check-In this visitor?');">
                                                                    <i class="fa fa-sign-in"></i>
                                                                </asp:LinkButton>

                                                                <asp:LinkButton ID="lnkCheckOut" runat="server" CommandName="CheckOutVisit" CommandArgument='<%# Eval("LogID") %>'
                                                                    CssClass="btn btn-warning btn-xs" ToolTip="Manual Check-Out"
                                                                    Visible='<%# Eval("VisitStatus").ToString() == "Checked-In" && Convert.ToString(Eval("CycleStatus")) == "Active" %>'
                                                                    OnClientClick="return confirm('Are you sure you want to manually Check-Out this visitor?');">
                                                                    <i class="fa fa-sign-out"></i>
                                                                </asp:LinkButton>
                                                            </div>
                                                        </div>
                                                    </ItemTemplate>
                                                </asp:TemplateField>
                                            </Columns>
                                            <EmptyDataTemplate>
                                                <div class="alert alert-warning" style="margin:12px;">No records found for the selected criteria.</div>
                                            </EmptyDataTemplate>
                                        </asp:GridView>
                                    </div>
                                </ContentTemplate>
                                <Triggers>
                                    <asp:AsyncPostBackTrigger ControlID="btnSearch" EventName="Click" />
                                </Triggers>
                            </asp:UpdatePanel>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <div class="modal fade" id="emailLogsModal" tabindex="-1" role="dialog" aria-hidden="true">
        <div class="modal-dialog modal-lg">
            <div class="modal-content">
                <div class="modal-header" style="background: #2A3F54; color: #fff;">
                    <button type="button" class="close" data-dismiss="modal" style="color: #fff; opacity: 0.9;">&times;</button>
                    <h4 class="modal-title">
                        <i class="fa fa-envelope"></i> Email Delivery Logs
                        <asp:Label ID="lblEmailLogVisitId" runat="server" CssClass="label label-default" style="margin-left:8px;"></asp:Label>
                    </h4>
                </div>
                <div class="modal-body" style="background: #f4f6f9;">
                    <asp:UpdatePanel ID="upEmailLogs" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <asp:Repeater ID="rptEmailLogs" runat="server">
                                <HeaderTemplate><ul class="list-group"></HeaderTemplate>
                                <ItemTemplate>
                                    <li class="list-group-item" style="margin-bottom: 10px; border-radius: 5px; box-shadow: 0 1px 3px rgba(0,0,0,0.08);">
                                        <div class="row">
                                            <div class="col-md-7 col-sm-7 col-xs-12">
                                                <strong>To:</strong> <span class="text-primary"><%# Eval("RecipientName") %></span> (<%# Eval("RecipientEmail") %>)<br />
                                                <strong>Subject:</strong> <%# Eval("Subject") %>
                                            </div>
                                            <div class="col-md-5 col-sm-5 col-xs-12 text-right">
                                                <span class='label <%# Eval("Status").ToString() == "Sent" || Eval("Status").ToString() == "Processed" ? "label-success" : (Eval("Status").ToString() == "Failed" ? "label-danger" : "label-warning") %>'>
                                                    <%# Eval("Status") %>
                                                </span>
                                                <div style="margin-top: 8px; font-size: 11px; color: #73879C; text-align: right; line-height: 1.5;">
                                                    <div><i class="fa fa-clock-o"></i> Queued: <b><%# Eval("CreatedOn", "{0:dd MMM yyyy, hh:mm tt}") %></b></div>
                                                    <div><i class="fa fa-paper-plane"></i> Sent: <b><%# Eval("SentOn") != DBNull.Value ? Eval("SentOn", "{0:dd MMM yyyy, hh:mm tt}") : "<span style='color:#f0ad4e;'>Pending Dispatch...</span>" %></b></div>
                                                </div>
                                            </div>
                                        </div>
                                        <div class="email-body-preview">
                                            <%# Eval("Body") %>
                                        </div>
                                    </li>
                                </ItemTemplate>
                                <FooterTemplate></ul></FooterTemplate>
                            </asp:Repeater>
                            <asp:Label ID="lblNoEmails" runat="server" Visible="false" CssClass="alert alert-warning" style="display:block; text-align:center;">
                                <i class="fa fa-info-circle"></i> No emails found for this visit.
                            </asp:Label>
                        </ContentTemplate>
                    </asp:UpdatePanel>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-default" data-dismiss="modal">Close</button>
                </div>
            </div>
        </div>
    </div>

    <div class="modal fade" id="detailsModal" tabindex="-1" role="dialog" aria-hidden="true">
        <div class="modal-dialog modal-lg">
            <div class="modal-content">
                <asp:UpdatePanel ID="UpdatePanelModal" runat="server">
                    <ContentTemplate>
                        <div class="modal-header">
                            <button type="button" class="close" data-dismiss="modal"><span aria-hidden="true">×</span></button>
                            <h4 class="modal-title">Visitor Pass Details</h4>
                        </div>
                        <div class="modal-body">
                            <div class="row">
                                <div class="col-md-4 col-sm-4 col-xs-12 text-center" style="margin-bottom:16px;">
                                    <asp:Image ID="imgMdlVisitor" runat="server" CssClass="img-responsive img-thumbnail"
                                        Style="width: 100%; max-width: 220px; border-radius: 10px; box-shadow: 0 4px 8px rgba(0,0,0,0.08);" />
                                    <br />
                                    <br />
                                    <span class="label label-primary" style="font-size: 13px; padding: 5px 12px;">Status:
                                        <asp:Label ID="lblMdlStatusBadge" runat="server"></asp:Label>
                                    </span>
                                </div>

                                <div class="col-md-4 col-sm-4 col-xs-12">
                                    <h5 style="border-bottom: 2px solid #eee; padding-bottom: 5px; color: #1ABB9C;">Visitor Info</h5>
                                    <p><strong>Name:</strong> <asp:Label ID="lblMdlName" runat="server"></asp:Label></p>
                                    <p><strong>Mobile:</strong> <asp:Label ID="lblMdlMobile" runat="server"></asp:Label></p>
                                    <p><strong>Email:</strong> <asp:Label ID="lblMdlEmail" runat="server"></asp:Label></p>
                                    <p><strong>Company:</strong> <asp:Label ID="lblMdlCompany" runat="server"></asp:Label></p>
                                    <p><strong>Category:</strong> <asp:Label ID="lblMdlCategory" runat="server"></asp:Label></p>
                                </div>

                                <div class="col-md-4 col-sm-4 col-xs-12">
                                    <h5 style="border-bottom: 2px solid #eee; padding-bottom: 5px; color: #1ABB9C;">Visit Info</h5>
                                    <p><strong>Host Code:</strong> <asp:Label ID="lblMdlHost" runat="server"></asp:Label></p>
                                    <p><strong>Purpose:</strong> <asp:Label ID="lblMdlPurpose" runat="server"></asp:Label></p>
                                    <p><strong>Valid From:</strong> <asp:Label ID="lblMdlValidFrom" runat="server"></asp:Label></p>
                                    <p><strong>Valid Upto:</strong> <asp:Label ID="lblMdlValid" runat="server"></asp:Label></p>
                                    <p><strong>Status:</strong> <asp:Label ID="lblMdlStatus" runat="server"></asp:Label></p>
                                    <p><strong>Meal Required:</strong> <asp:Label ID="lblMdlMeal" runat="server"></asp:Label></p>
                                </div>
                            </div>
                            <div class="row" style="margin-top: 15px;">
                                <div class="col-md-12">
                                    <h5 style="border-bottom: 2px solid #eee; padding-bottom: 5px; color: #1ABB9C;">Visit Schedule</h5>
                                    <asp:Literal ID="litMdlVisitDays" runat="server"></asp:Literal>
                                </div>
                            </div>
                        </div>
                        <div class="modal-footer">
                            <button type="button" class="btn btn-default" data-dismiss="modal">Close</button>
                        </div>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        var myChart = null;

        function renderChart(labels, internalData, meetingData, deliveryData, serviceData, interviewData) {
            try {
                var canvas = document.getElementById('visitorTrendChart');
                if (!canvas) return;
                var ctx = canvas.getContext('2d');

                if (myChart != null) {
                    myChart.destroy();
                }

                myChart = new Chart(ctx, {
                    type: 'bar',
                    data: {
                        labels: JSON.parse(labels),
                        datasets: [
                            {
                                label: 'Internal (Work Here)',
                                data: JSON.parse(internalData),
                                backgroundColor: 'rgba(26, 187, 156, 0.85)',
                                borderWidth: 0,
                                borderRadius: 4
                            },
                            {
                                label: 'Meetings',
                                data: JSON.parse(meetingData),
                                backgroundColor: 'rgba(52, 152, 219, 0.85)',
                                borderWidth: 0,
                                borderRadius: 4
                            },
                            {
                                label: 'Deliveries',
                                data: JSON.parse(deliveryData),
                                backgroundColor: 'rgba(243, 156, 18, 0.85)',
                                borderWidth: 0,
                                borderRadius: 4
                            },
                            {
                                label: 'Services',
                                data: JSON.parse(serviceData),
                                backgroundColor: 'rgba(91, 124, 153, 0.85)',
                                borderWidth: 0,
                                borderRadius: 4
                            },
                            {
                                label: 'Interviews',
                                data: JSON.parse(interviewData),
                                backgroundColor: 'rgba(231, 76, 60, 0.85)',
                                borderWidth: 0,
                                borderRadius: 4
                            }
                        ]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        plugins: {
                            legend: {
                                position: 'bottom',
                                labels: { boxWidth: 12, font: { size: 11 } }
                            }
                        },
                        scales: {
                            x: {
                                stacked: true,
                                ticks: {
                                    autoSkip: true,
                                    maxRotation: 45,
                                    minRotation: 0
                                },
                                grid: { display: false }
                            },
                            y: {
                                stacked: true,
                                beginAtZero: true,
                                ticks: { stepSize: 1 },
                                grid: { color: 'rgba(115,135,156,0.12)' }
                            }
                        }
                    }
                });
            } catch (error) {
                console.error("Chart Rendering Error: ", error);
            }
        }

        function showModal() {
            $('#detailsModal').modal('show');
        }

        function showEmailLogsModal() {
            $('#emailLogsModal').modal('show');
        }
    </script>
</asp:Content>
