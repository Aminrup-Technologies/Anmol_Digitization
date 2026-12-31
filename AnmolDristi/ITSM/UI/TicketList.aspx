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
     When:    2026-12-31
     What:    Authorized ticket views are tabs with counts. Branch filter lists
              only active enrolled company branches.
     Why:     View counts stay visible without opening a dropdown, and the
              Branch list matches Company Branches enrolled and activated.
     When:    2026-12-31
     What:    Request Type, Priority, and Branch are multi-select lists with
              Select All and Clear All. Empty means All.
     Why:     Queue filters need the same quick select and clear actions as
              the dashboard lists.
     When:    2026-12-31
     What:    Compact queue header, view tabs, and filters so the ticket grid
              starts higher on the page.
     Why:     The Views and Filters card, empty message row, and stacked labels
              used more vertical space than the queue needed.
     ======================================================================== --%>
<%@ Page Title="ITSM | Ticket Queue" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="TicketList.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.TicketList" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .itsm-draft-btn, .itsm-draft-btn:visited {
            background: #D97706; border: 1px solid #D97706; color: #fff; font-weight: 600;
        }
        .itsm-draft-btn:hover, .itsm-draft-btn:focus, .itsm-draft-btn:active {
            background: #B45309; border-color: #B45309; color: #fff; text-decoration: none;
        }
        .itsm-draft-btn--outline, .itsm-draft-btn--outline:visited {
            background: #fff; color: #B45309;
        }
        .queue-page .x_panel { padding: 8px 12px 10px; margin-bottom: 10px; }
        .queue-page .x_title { margin: 0 0 6px 0; padding: 0 0 6px 0; min-height: 0; }
        .queue-page .x_title h2 { margin: 0; font-size: 18px; line-height: 28px; }
        .queue-page .x_content { padding: 0; margin-top: 0; }
        .queue-page .queue-message { display: block; margin: 0 0 6px 0; }
        .queue-page .queue-message:empty { display: none; margin: 0; }
        .queue-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px; margin-bottom: 0; }
        .queue-header .label {
            color: #1e293b;
            background: #e2e8f0;
            font-weight: 700;
            padding: 3px 8px;
            border-radius: 999px;
        }
        .queue-filters { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin-bottom: 0; }
        .queue-filters .form-group { margin-bottom: 0; position: relative; }
        .queue-filters .form-group > label {
            position: absolute;
            width: 1px;
            height: 1px;
            padding: 0;
            margin: -1px;
            overflow: hidden;
            clip: rect(0, 0, 0, 0);
            border: 0;
        }
        .queue-filter-actions { display: flex; align-items: center; gap: 8px; padding-top: 0; }
        .queue-section-filters { overflow: visible; }
        .queue-ms { position: relative; }
        .queue-ms-toggle {
            position: relative;
            text-align: left;
            background: #fff;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            padding-right: 22px;
            margin: 0;
            width: 100%;
            min-width: 160px;
        }
        .queue-ms-toggle:after {
            content: "";
            position: absolute;
            right: 10px;
            top: 12px;
            border-left: 4px solid transparent;
            border-right: 4px solid transparent;
            border-top: 5px solid #64748b;
        }
        .queue-ms-panel {
            position: absolute;
            z-index: 40;
            left: 0;
            right: 0;
            min-width: 220px;
            top: calc(100% + 4px);
            background: #fff;
            border: 1px solid #d7dee8;
            border-radius: 8px;
            box-shadow: 0 8px 20px rgba(15, 23, 42, 0.12);
            padding: 8px;
        }
        .queue-ms-actions {
            display: flex;
            gap: 12px;
            margin-bottom: 6px;
        }
        .queue-ms-actions button {
            border: 0;
            background: transparent;
            color: #1d4ed8;
            font-size: 12px;
            font-weight: 650;
            padding: 0;
            margin: 0 !important;
        }
        .queue-ms-options {
            max-height: 180px;
            overflow: auto;
        }
        .queue-ms-options label {
            display: flex;
            align-items: flex-start;
            gap: 6px;
            font-weight: 400;
            font-size: 13px;
            color: #1f2937;
            margin: 0 0 4px;
        }
        .queue-ms-list {
            position: absolute;
            left: -9999px;
            width: 1px;
            height: 1px;
            min-height: 0;
            margin: 0;
            padding: 0;
            overflow: hidden;
            border: 0;
        }
        .queue-ms-native .queue-ms-list {
            position: static;
            left: auto;
            width: 100%;
            height: auto;
            min-height: 88px;
            padding: 6px 12px;
            border: 1px solid #d7dee8;
        }
        .queue-ms-native .queue-ms-toggle,
        .queue-ms-native .queue-ms-panel { display: none; }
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
        .gvQueue th a:hover { text-decoration: none; color: #2f6fed; }
        /* Sort affordance: every sortable header shows a muted two-way icon; the active one shows the direction. */
        .gvQueue th.sortable { cursor: pointer; }
        .gvQueue th.sortable a { display: inline-block; }
        .gvQueue th.sortable a::after {
            content: "\f0dc";
            font-family: FontAwesome;
            font-weight: normal;
            font-size: 12px;
            margin-left: 7px;
            color: #9aa8bd;
            transition: color .15s ease;
        }
        .gvQueue th.sortable:hover a::after { color: #2f6fed; }
        .gvQueue th.sort-asc a::after { content: "\f0de"; color: #2f6fed; }
        .gvQueue th.sort-desc a::after { content: "\f0dd"; color: #2f6fed; }
        .gvQueue th.col-sl, .gvQueue td.col-sl { width: 56px; min-width: 56px; text-align: center; color: #6c7a8d; }
        .gvQueue td.col-sl { font-variant-numeric: tabular-nums; font-weight: 600; }
        /* Filter-bar action buttons */
        .queue-actions { display: inline-flex; gap: 8px; align-items: center; }
        .queue-actions .btn-queue {
            display: inline-flex; align-items: center; gap: 6px;
            height: 30px; padding: 0 14px;
            border-radius: 15px; border: 1px solid transparent;
            font-size: 13px; font-weight: 600; line-height: 1;
            text-decoration: none; cursor: pointer;
            transition: background-color .15s ease, color .15s ease, border-color .15s ease, box-shadow .15s ease;
        }
        .queue-actions .btn-queue:focus { outline: 0; box-shadow: 0 0 0 3px rgba(47,111,237,.25); }
        .queue-actions .btn-queue-clear { background: #fff; color: #5b6b80; border-color: #c9d3e0; }
        .queue-actions .btn-queue-clear:hover { background: #f1f4f8; color: #2b3a4d; border-color: #aab7c8; }
        .queue-actions .btn-queue-refresh { background: #eaf1ff; color: #1f57c3; border-color: #b9cffb; }
        .queue-actions .btn-queue-refresh:hover { background: #2f6fed; color: #fff; border-color: #2f6fed; }
        .queue-actions .btn-queue .fa { font-size: 13px; }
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
            padding: 8px 10px 10px;
            margin-top: 8px;
        }
        .queue-section-filters { margin-top: 0; border-top-color: #0d9488; }
        .queue-section-title {
            font-size: 13px;
            font-weight: 600;
            color: #495057;
            margin: 0 0 6px 0;
        }
        .queue-views-wrap {
            display: block;
            width: 100%;
            max-width: 100%;
            margin: 0 0 8px 0;
        }
        ul.queue-views {
            display: flex !important;
            flex-wrap: wrap;
            align-items: stretch;
            gap: 6px;
            list-style: none;
            margin: 0;
            padding: 0;
        }
        ul.queue-views > li.view-item {
            display: inline-flex !important;
            align-items: center;
            gap: 6px;
            margin: 0;
            padding: 4px 10px;
            background: #fff;
            border: 1px solid #c9d3e0;
            border-radius: 999px;
            white-space: nowrap;
        }
        ul.queue-views > li.view-item:hover:not(.is-on) {
            background: #f0f4ff;
            border-color: #b9cffb;
        }
        ul.queue-views > li.view-item > a,
        ul.queue-views > li.view-item > a:link,
        ul.queue-views > li.view-item > a:visited,
        ul.queue-views > li.view-item > a:hover,
        ul.queue-views > li.view-item > a:focus,
        ul.queue-views > li.view-item > a:active {
            color: #1e3a5f !important;
            font-size: 13px !important;
            font-weight: 600;
            text-decoration: none !important;
        }
        ul.queue-views > li.view-item.is-on {
            background: #2f6fed;
            border-color: #2f6fed;
        }
        ul.queue-views > li.view-item.is-on > a,
        ul.queue-views > li.view-item.is-on > a:link,
        ul.queue-views > li.view-item.is-on > a:visited,
        ul.queue-views > li.view-item.is-on > a:hover,
        ul.queue-views > li.view-item.is-on > a:focus,
        ul.queue-views > li.view-item.is-on > a:active {
            color: #fff !important;
            font-weight: 700;
        }
        ul.queue-views > li.view-item.is-on .queue-count {
            background: #fff;
            color: #1f57c3 !important;
        }
        /* Own lifecycle stage bar, not .nav. Captions are the link Text;
           counts live in a sibling Literal so postback view state never
           clears tab labels. */
        .queue-stages-wrap {
            display: block;
            width: 100%;
            max-width: 100%;
            overflow-x: auto;
            overflow-y: hidden;
            -webkit-overflow-scrolling: touch;
            margin: 8px 0 0 0;
        }
        ul.queue-stages {
            display: flex !important;
            flex-wrap: nowrap;
            align-items: stretch;
            gap: 2px;
            list-style: none;
            margin: 0;
            padding: 0;
            width: max-content;
            min-width: 100%;
            border-bottom: 1px solid #d5deea;
        }
        ul.queue-stages > li.stage-sep {
            display: inline-flex !important;
            align-items: center;
            margin: 0;
            padding: 0 3px;
            color: #94a3b8;
            font-size: 14px;
            line-height: 1;
            user-select: none;
        }
        ul.queue-stages > li.stage-div {
            display: inline-block !important;
            width: 1px;
            align-self: stretch;
            background: #d5deea;
            margin: 6px 8px;
            padding: 0;
        }
        ul.queue-stages > li.stage-item {
            --stage-color: #2f6fed;
            --stage-tint: #f4f8ff;
            display: inline-flex !important;
            align-items: center;
            gap: 6px;
            margin: 0;
            padding: 0 10px;
            background: transparent;
            border: 1px solid transparent;
            border-bottom: none;
            border-top: 3px solid transparent;
            border-radius: 4px 4px 0 0;
            visibility: visible !important;
            white-space: nowrap;
        }
        ul.queue-stages > li.stage-item:hover:not(.is-na):not(.is-on) {
            background: #f0f4ff;
        }
        ul.queue-stages > li.stage-item .stage-dot {
            display: inline-block;
            width: 8px;
            height: 8px;
            border-radius: 50%;
            background: var(--stage-color);
            flex-shrink: 0;
        }
        ul.queue-stages > li.stage-item > a,
        ul.queue-stages > li.stage-item > a:link,
        ul.queue-stages > li.stage-item > a:visited,
        ul.queue-stages > li.stage-item > a:hover,
        ul.queue-stages > li.stage-item > a:focus,
        ul.queue-stages > li.stage-item > a:active {
            display: inline-block !important;
            padding: 6px 0;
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
        ul.queue-stages > li.stage-all { --stage-color: #2f6fed; --stage-tint: #f4f8ff; }
        ul.queue-stages > li.stage-pending { --stage-color: #e0a800; --stage-tint: #fffbeb; }
        ul.queue-stages > li.stage-new { --stage-color: #17a2b8; --stage-tint: #ecfeff; }
        ul.queue-stages > li.stage-progress { --stage-color: #007bff; --stage-tint: #eff6ff; }
        ul.queue-stages > li.stage-hold { --stage-color: #e83e8c; --stage-tint: #fdf2f8; }
        ul.queue-stages > li.stage-resolved { --stage-color: #6f42c1; --stage-tint: #f5f3ff; }
        ul.queue-stages > li.stage-closed { --stage-color: #6c757d; --stage-tint: #f8fafc; }
        ul.queue-stages > li.stage-cancelled,
        ul.queue-stages > li.stage-rejected { --stage-color: #343a40; --stage-tint: #f1f5f9; }
        ul.queue-stages > li.stage-other { --stage-color: #0d9488; --stage-tint: #f0fdfa; }

        ul.queue-stages > li.stage-item.is-on {
            border-top-color: var(--stage-color);
            border-left-color: #d5deea;
            border-right-color: #d5deea;
            background: var(--stage-tint);
            margin-bottom: -1px;
            padding-bottom: 1px;
        }
        ul.queue-stages > li.stage-item.is-on > a,
        ul.queue-stages > li.stage-item.is-on > a:link,
        ul.queue-stages > li.stage-item.is-on > a:visited,
        ul.queue-stages > li.stage-item.is-on > a:hover,
        ul.queue-stages > li.stage-item.is-on > a:focus,
        ul.queue-stages > li.stage-item.is-on > a:active {
            color: #0f172a !important;
            font-weight: 700;
        }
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
        ul.queue-stages > li.stage-item.is-on .queue-count {
            background: var(--stage-color);
            color: #fff !important;
        }
        ul.queue-stages > li.stage-pending.is-on .queue-count {
            background: #ffc107;
            color: #1e293b !important;
        }
        ul.queue-stages > li.stage-item.is-na {
            cursor: not-allowed;
        }
        ul.queue-stages > li.stage-item.is-na .stage-dot {
            background: #cbd5e1;
        }
        ul.queue-stages > li.stage-item.is-na > a,
        ul.queue-stages > li.stage-item.is-na > a:hover,
        ul.queue-stages > li.stage-item.is-na > a:focus {
            color: #94a3b8 !important;
            cursor: not-allowed !important;
            font-weight: 600;
        }
        ul.queue-stages > li.stage-item.is-na .queue-count {
            background: transparent;
            color: #94a3b8 !important;
        }
        .queue-section-grid {
            margin-top: 0;
            border-radius: 0 0 6px 6px;
            border-top: 3px solid #2f6fed;
        }
        .queue-section-grid.stage-border-all { border-top-color: #2f6fed; }
        .queue-section-grid.stage-border-pending { border-top-color: #e0a800; }
        .queue-section-grid.stage-border-new { border-top-color: #17a2b8; }
        .queue-section-grid.stage-border-progress { border-top-color: #007bff; }
        .queue-section-grid.stage-border-hold { border-top-color: #e83e8c; }
        .queue-section-grid.stage-border-resolved { border-top-color: #6f42c1; }
        .queue-section-grid.stage-border-closed { border-top-color: #6c757d; }
        .queue-section-grid.stage-border-cancelled,
        .queue-section-grid.stage-border-rejected { border-top-color: #343a40; }
        .queue-section-grid.stage-border-other { border-top-color: #0d9488; }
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
                margin: 6px 0 0 0 !important;
            }
            .queue-page .x_panel { padding: 8px; }
            ul.queue-stages > li.stage-item {
                padding: 0 8px;
            }
            ul.queue-stages > li.stage-item > a,
            ul.queue-stages > li.stage-item > a:link,
            ul.queue-stages > li.stage-item > a:visited,
            ul.queue-stages > li.stage-item > a:hover,
            ul.queue-stages > li.stage-item > a:focus {
                padding: 7px 0;
                font-size: 12px !important;
            }
            ul.queue-views > li.view-item {
                padding: 5px 10px;
            }
            ul.queue-views > li.view-item > a,
            ul.queue-views > li.view-item > a:link,
            ul.queue-views > li.view-item > a:visited,
            ul.queue-views > li.view-item > a:hover,
            ul.queue-views > li.view-item > a:focus {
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
            .queue-ms-toggle {
                min-width: 0;
            }
            .queue-ms-panel {
                min-width: 0;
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
    <itsm:Dialog runat="server" />
    <div class="right_col queue-page" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <div class="queue-header">
                            <h2><i class="fa fa-list"></i> ITSM Ticket Queue</h2>
                            <div>
                                <asp:Label ID="lblTicketCount" runat="server" CssClass="label label-default"
                                    Style="font-size: 13px;"></asp:Label>
                                <asp:LinkButton ID="btnRunClosure" runat="server" Visible="false"
                                    CssClass="btn btn-warning btn-sm" style="margin-left: 8px;"
                                    CausesValidation="false"
                                    ToolTip="Close every Resolved ticket whose 72-hour reopen window has ended (ITSM Admin)"
                                    OnClientClick="return ItsmDialog.confirmClick(this, { title: '72 Hours Closure (Manual)', message: 'Close every Resolved ticket in your company that has been Resolved for more than 72 hours?\nEach ticket is closed at its resolution time plus 72 hours, exactly as the scheduled job does, and the requester is notified.', okText: 'Run closure', tone: 'warning' });"
                                    OnClick="btnRunClosure_Click">
                                    <i class="fa fa-hourglass-end" aria-hidden="true"></i> 72 Hours Closure (Manual)
                                </asp:LinkButton>
                                <% if (ShowCrDraftsLink) { %>
                                <a href="CrDrafts.aspx" class="btn btn-sm itsm-draft-btn itsm-draft-btn--outline" style="margin-left: 8px;">
                                    <i class="fa fa-pencil-square-o"></i> My CR Drafts
                                </a>
                                <% } %>
                                <a href="CreateTicket.aspx" class="btn btn-success btn-sm" style="margin-left: 8px;">
                                    <i class="fa fa-plus"></i> New Ticket
                                </a>
                            </div>
                        </div>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            CssClass="queue-message"></asp:Label>

                        <!-- Authorized view tabs with counts
                             Tabs are populated server-side for authorized queues only
                             (AllOpen requires ITSM.Queue.View; Approvals follows AUTH-1).
                             BindQueue enforces the authorization gate on every postback. -->
                        <div class="queue-section queue-section-filters">
                            <div class="queue-views-wrap">
                                <ul class="queue-views" role="tablist" aria-label="Ticket views">
                                    <asp:Repeater ID="rptViews" runat="server"
                                        OnItemDataBound="rptViews_ItemDataBound"
                                        OnItemCommand="rptViews_ItemCommand">
                                        <ItemTemplate>
                                            <li id="liView" runat="server" role="presentation">
                                                <asp:LinkButton ID="lnkView" runat="server"
                                                    CommandName="SelectView"
                                                    CssClass="view-tab-link"
                                                    CausesValidation="false" />
                                                <span class="queue-count"><asp:Literal ID="litViewCount" runat="server" /></span>
                                            </li>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </ul>
                            </div>
                        <div class="queue-filters">
                            <div class="form-group">
                                <label>Request Type</label>
                                <div class="queue-ms queue-ms-native" data-all="All Request Types">
                                    <button type="button" class="queue-ms-toggle form-control input-sm" aria-haspopup="listbox" aria-expanded="false">All Request Types</button>
                                    <div class="queue-ms-panel" hidden>
                                        <div class="queue-ms-actions">
                                            <button type="button" class="queue-ms-all">Select All</button>
                                            <button type="button" class="queue-ms-clear">Clear All</button>
                                        </div>
                                        <div class="queue-ms-options"></div>
                                    </div>
                                    <asp:ListBox ID="ddlFilterRequestType" runat="server" SelectionMode="Multiple"
                                        CssClass="form-control input-sm queue-ms-list"></asp:ListBox>
                                </div>
                            </div>
                            <div class="form-group">
                                <label>Priority</label>
                                <div class="queue-ms queue-ms-native" data-all="All Priorities">
                                    <button type="button" class="queue-ms-toggle form-control input-sm" aria-haspopup="listbox" aria-expanded="false">All Priorities</button>
                                    <div class="queue-ms-panel" hidden>
                                        <div class="queue-ms-actions">
                                            <button type="button" class="queue-ms-all">Select All</button>
                                            <button type="button" class="queue-ms-clear">Clear All</button>
                                        </div>
                                        <div class="queue-ms-options"></div>
                                    </div>
                                    <asp:ListBox ID="ddlFilterPriority" runat="server" SelectionMode="Multiple"
                                        CssClass="form-control input-sm queue-ms-list"></asp:ListBox>
                                </div>
                            </div>
                            <div class="form-group">
                                <label>Branch</label>
                                <div class="queue-ms queue-ms-native" data-all="All Branches">
                                    <button type="button" class="queue-ms-toggle form-control input-sm" aria-haspopup="listbox" aria-expanded="false">All Branches</button>
                                    <div class="queue-ms-panel" hidden>
                                        <div class="queue-ms-actions">
                                            <button type="button" class="queue-ms-all">Select All</button>
                                            <button type="button" class="queue-ms-clear">Clear All</button>
                                        </div>
                                        <div class="queue-ms-options"></div>
                                    </div>
                                    <asp:ListBox ID="ddlFilterBranch" runat="server" SelectionMode="Multiple"
                                        CssClass="form-control input-sm queue-ms-list"></asp:ListBox>
                                </div>
                            </div>
                            <div class="form-group">
                                <label>Search</label>
                                <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control input-sm"
                                    placeholder="Ticket #, title..." MaxLength="100" />
                            </div>
                            <div class="form-group queue-filter-actions">
                                <asp:Button ID="btnSearch" runat="server" Text="Search"
                                    CssClass="btn btn-primary btn-sm"
                                    OnClick="btnSearch_Click" />
                                <span class="queue-actions">
                                    <asp:LinkButton ID="btnClearFilter" runat="server"
                                        CssClass="btn-queue btn-queue-clear" CausesValidation="false"
                                        ToolTip="Clear the filters and show all tickets in this view"
                                        OnClick="btnClearFilter_Click">
                                        <i class="fa fa-eraser" aria-hidden="true"></i> Clear
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnRefreshList" runat="server"
                                        CssClass="btn-queue btn-queue-refresh" CausesValidation="false"
                                        ToolTip="Reload the ticket list and tab counts (keeps your view, stage and filters)"
                                        OnClientClick="var i=this.getElementsByTagName('i')[0]; if(i){i.className='fa fa-refresh fa-spin';} return true;"
                                        OnClick="btnRefreshList_Click">
                                        <i class="fa fa-refresh" aria-hidden="true"></i> Refresh
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnApplyFilters" runat="server"
                                        CausesValidation="false"
                                        Style="display: none;"
                                        OnClick="Filter_Changed" />
                                </span>
                            </div>
                        </div>
                        </div>

                        <!-- Ticket Lifecycle Stage Tabs -->
                        <div class="queue-stages-wrap">
                            <ul class="queue-stages" role="tablist" aria-label="Ticket lifecycle stages">
                                <asp:Repeater ID="rptStages" runat="server"
                                    OnItemDataBound="rptStages_ItemDataBound"
                                    OnItemCommand="rptStages_ItemCommand">
                                    <ItemTemplate>
                                        <asp:PlaceHolder ID="phSep" runat="server">
                                            <li id="liSep" runat="server" aria-hidden="true"></li>
                                        </asp:PlaceHolder>
                                        <li id="liStage" runat="server" role="presentation">
                                            <span class="stage-dot" aria-hidden="true"></span>
                                            <asp:LinkButton ID="lnkStage" runat="server"
                                                CommandName="SelectStage"
                                                CssClass="stage-tab-link"
                                                CausesValidation="false" />
                                            <span class="queue-count"><asp:Literal ID="litStageCount" runat="server" /></span>
                                        </li>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </ul>
                        </div>

                        <!-- Ticket Grid -->
                        <div id="queueGridSection" runat="server" class="queue-section queue-section-grid stage-border-all">
                        <div class="queue-section-title"><asp:Literal ID="litQueueHeading" runat="server" /></div>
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
                                <asp:TemplateField HeaderText="Sl No" HeaderStyle-CssClass="col-sl" ItemStyle-CssClass="col-sl">
                                    <ItemTemplate><%# Container.DataItemIndex + 1 %></ItemTemplate>
                                </asp:TemplateField>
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
    <script type="text/javascript">
        (function () {
            function list(nodes) { return Array.prototype.slice.call(nodes); }
            function selectedKey(select) {
                return list(select.options).filter(function (o) { return o.selected; }).map(function (o) { return o.value; }).join(",");
            }
            function applyIfChanged(wrap) {
                var select = wrap.querySelector("select");
                if (!select) { return; }
                if (selectedKey(select) === (wrap.getAttribute("data-applied") || "")) { return; }
                var btn = document.getElementById("<%= btnApplyFilters.ClientID %>");
                if (btn) { btn.click(); }
            }
            function closeAll(except, apply) {
                list(document.querySelectorAll(".queue-ms")).forEach(function (wrap) {
                    if (wrap === except) { return; }
                    var panel = wrap.querySelector(".queue-ms-panel");
                    var toggle = wrap.querySelector(".queue-ms-toggle");
                    var wasOpen = panel && !panel.hidden;
                    if (panel) { panel.hidden = true; }
                    if (toggle) { toggle.setAttribute("aria-expanded", "false"); }
                    if (apply && wasOpen) { applyIfChanged(wrap); }
                });
            }
            function selectedLabels(select) {
                return list(select.options).filter(function (o) { return o.selected; }).map(function (o) { return o.text; });
            }
            function refresh(wrap) {
                var select = wrap.querySelector("select");
                var toggle = wrap.querySelector(".queue-ms-toggle");
                var allText = wrap.getAttribute("data-all") || "All";
                var labels = selectedLabels(select);
                toggle.textContent = labels.length === 0 ? allText : (labels.length === 1 ? labels[0] : labels.length + " selected");
                toggle.title = labels.length ? labels.join(", ") : allText;
                list(wrap.querySelectorAll(".queue-ms-options input")).forEach(function (box) {
                    var match = list(select.options).filter(function (o) { return o.value === box.value; })[0];
                    box.checked = !!(match && match.selected);
                });
            }
            function build(wrap) {
                var select = wrap.querySelector("select");
                var options = wrap.querySelector(".queue-ms-options");
                if (!select || !options) { return; }
                options.innerHTML = "";
                list(select.options).forEach(function (opt) {
                    var label = document.createElement("label");
                    var box = document.createElement("input");
                    box.type = "checkbox";
                    box.value = opt.value;
                    box.checked = opt.selected;
                    box.addEventListener("change", function () {
                        opt.selected = box.checked;
                        refresh(wrap);
                    });
                    label.appendChild(box);
                    label.appendChild(document.createTextNode(opt.text));
                    options.appendChild(label);
                });
                wrap.classList.remove("queue-ms-native");
                wrap.setAttribute("data-applied", selectedKey(select));
                refresh(wrap);
            }
            list(document.querySelectorAll(".queue-ms")).forEach(function (wrap) {
                var toggle = wrap.querySelector(".queue-ms-toggle");
                var panel = wrap.querySelector(".queue-ms-panel");
                build(wrap);
                if (!toggle || !panel) { return; }
                toggle.addEventListener("click", function () {
                    var open = panel.hidden;
                    closeAll(wrap, true);
                    panel.hidden = !open;
                    toggle.setAttribute("aria-expanded", open ? "true" : "false");
                });
                wrap.querySelector(".queue-ms-all").addEventListener("click", function () {
                    list(wrap.querySelector("select").options).forEach(function (o) { o.selected = true; });
                    refresh(wrap);
                    applyIfChanged(wrap);
                });
                wrap.querySelector(".queue-ms-clear").addEventListener("click", function () {
                    list(wrap.querySelector("select").options).forEach(function (o) { o.selected = false; });
                    refresh(wrap);
                    applyIfChanged(wrap);
                });
            });
            document.addEventListener("click", function (e) {
                var node = e.target;
                while (node && node !== document) {
                    if (node.classList && node.classList.contains("queue-ms")) { return; }
                    node = node.parentNode;
                }
                closeAll(null, true);
            });
        })();
    </script>
</asp:Content>
