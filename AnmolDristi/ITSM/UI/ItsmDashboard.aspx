<%-- ========================================================================
     File:    ItsmDashboard.aspx
     Layer:   UI - Presentation
     When:    2026-12-29
     What:    Company-scoped ITSM operations dashboard with agent scorecards
              at Self, Reportee, Region, and Department. Session gate is
              WORKMAN + USERID + BRANCH. Actor identity is Session WORKMAN.
     Why:     ITSM had queue and ticket detail, not a reporting page. Company
              ops tiles require ITSM.Queue.View. Scorecard ticket links follow
              existing ItsmTicketAccess and do not widen view rights.
              Dashboard open-work excludes Resolved. Tables have highlighted
              headers and light vertical separators. Company snapshot cards
              filter the grid below them. Sections are grouped into tabs.
              Request type, Priority, Home branch, Parent category, and
              Support group are multi-select lists with Select All and Clear.
     ======================================================================== --%>
<%@ Page Title="ITSM | Dashboard" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="ItsmDashboard.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.ItsmDashboard"
    ResponseEncoding="utf-8" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .dash-page { color: #1f2937; }
        .dash-page .x_panel {
            border: 1px solid #e6ebf2;
            border-radius: 12px;
            box-shadow: none;
            background: #fff;
        }
        .dash-page .x_title {
            border-bottom: 0;
            padding-bottom: 4px;
            margin-bottom: 8px;
        }
        .dash-page .x_title h2 {
            margin: 0;
            font-size: 22px;
            font-weight: 650;
            color: #0f172a;
        }
        .dash-subtitle {
            display: block;
            margin-top: 4px;
            font-size: 13px;
            color: #64748b;
            font-weight: 400;
        }
        .dash-jump {
            display: flex;
            flex-wrap: wrap;
            gap: 8px 16px;
            margin: 4px 0 14px;
            font-size: 13px;
        }
        .dash-jump a { color: #1d4ed8; font-weight: 600; }
        .dash-filter-card {
            background: #f8fafc;
            border: 1px solid #e6ebf2;
            border-radius: 10px;
            padding: 12px 14px 10px;
            margin-bottom: 18px;
        }
        .dash-filters {
            display: grid;
            grid-template-columns: repeat(5, minmax(0, 1fr));
            gap: 10px 12px;
            align-items: end;
        }
        .dash-filters .form-group { margin-bottom: 0; min-width: 0; }
        .dash-filters label {
            display: block;
            font-size: 12px;
            font-weight: 600;
            letter-spacing: 0;
            text-transform: none;
            color: #475569;
            margin-bottom: 4px;
        }
        .dash-filters .form-control {
            border-radius: 8px;
            border-color: #d7dee8;
            min-height: 34px;
            box-shadow: none;
            width: 100%;
        }
        .dash-ms { position: relative; }
        .dash-ms-toggle {
            position: relative;
            text-align: left;
            background: #fff;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            padding-right: 22px;
            margin: 0;
        }
        .dash-ms-toggle:after {
            content: "";
            position: absolute;
            right: 10px;
            top: 14px;
            border-left: 4px solid transparent;
            border-right: 4px solid transparent;
            border-top: 5px solid #64748b;
        }
        .dash-ms-panel {
            position: absolute;
            z-index: 30;
            left: 0;
            right: 0;
            top: calc(100% + 4px);
            background: #fff;
            border: 1px solid #d7dee8;
            border-radius: 8px;
            box-shadow: 0 8px 20px rgba(15, 23, 42, 0.12);
            padding: 8px;
        }
        .dash-ms-actions {
            display: flex;
            gap: 8px;
            margin-bottom: 6px;
        }
        .dash-ms-actions button {
            border: 0;
            background: transparent;
            color: #1d4ed8;
            font-size: 12px;
            font-weight: 650;
            padding: 0;
        }
        .dash-ms-options {
            max-height: 180px;
            overflow: auto;
        }
        .dash-ms-options label {
            display: flex;
            align-items: flex-start;
            gap: 6px;
            font-weight: 400;
            font-size: 13px;
            color: #1f2937;
            margin: 0 0 4px;
        }
        .dash-ms-list {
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
        .dash-ms-native .dash-ms-list {
            position: static;
            left: auto;
            width: 100%;
            height: auto;
            min-height: 88px;
            padding: 6px 12px;
            border: 1px solid #d7dee8;
        }
        .dash-ms-native .dash-ms-toggle,
        .dash-ms-native .dash-ms-panel { display: none; }
        .dash-apply-wrap { padding-bottom: 0; }
        .dash-apply {
            min-width: 96px;
            min-height: 34px;
            border-radius: 8px;
            font-weight: 650;
        }
        .dash-section {
            background: transparent;
            border: 0;
            padding: 0 0 8px;
            margin-bottom: 22px;
        }
        .dash-section h4 {
            margin: 0 0 6px;
            font-size: 17px;
            font-weight: 650;
            color: #0f172a;
        }
        .dash-section h5 {
            margin: 12px 0 8px;
            font-size: 13px;
            font-weight: 650;
            color: #334155;
        }
        .dash-intro {
            font-size: 13px;
            color: #64748b;
            margin: 0 0 12px;
            line-height: 1.4;
        }
        .dash-note {
            font-size: 12px;
            color: #64748b;
            margin: 0 0 10px;
            line-height: 1.45;
        }
        .dash-details {
            margin: 0 0 12px;
            border: 0;
            background: transparent;
        }
        .dash-details summary {
            cursor: pointer;
            color: #334155;
            font-size: 12px;
            font-weight: 600;
        }
        .dash-details .dash-note { margin-top: 8px; }
        .dash-primary-tiles {
            display: grid;
            grid-template-columns: repeat(5, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 10px;
        }
        .dash-primary-tiles.dash-primary-four {
            grid-template-columns: repeat(4, minmax(0, 1fr));
        }
        .dash-tile {
            background: #fff;
            border: 1px solid #e6ebf2;
            border-radius: 10px;
            padding: 14px 16px 12px;
        }
        .dash-tile .dash-tile-value {
            font-size: 28px;
            font-weight: 700;
            color: #0f3d6e;
            line-height: 1.05;
            font-variant-numeric: tabular-nums;
        }
        .dash-tile .dash-tile-label {
            font-size: 13px;
            color: #475569;
            margin-top: 6px;
            line-height: 1.3;
        }
        .dash-tile-open { border-top: 3px solid #1d4ed8; }
        .dash-tile-unassigned { border-top: 3px solid #d97706; }
        .dash-tile-pending { border-top: 3px solid #7c3aed; }
        .dash-tile-sla { border-top: 3px solid #dc2626; }
        .dash-tile-resolved { border-top: 3px solid #0f766e; }
        .dash-strip {
            display: flex;
            flex-wrap: wrap;
            gap: 8px 18px;
            margin: 0 0 12px;
            padding: 8px 0 2px;
            font-size: 13px;
            color: #334155;
        }
        .dash-strip strong {
            font-variant-numeric: tabular-nums;
            color: #0f172a;
            margin-right: 4px;
        }
        .dash-aging {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 10px;
            margin-bottom: 10px;
        }
        .dash-aging .dash-tile { padding: 10px 12px; }
        .dash-aging .dash-tile-value { font-size: 20px; }
        .dash-chart-card {
            background: #fff;
            border: 0;
            padding: 0;
            margin-bottom: 12px;
            height: 100%;
        }
        .dash-chart-wrap { position: relative; height: 200px; margin-bottom: 8px; }
        .dash-chart-wrap-short { height: 170px; }
        .dash-trend-layout {
            display: grid;
            grid-template-columns: minmax(0, 1.4fr) minmax(280px, 0.8fr);
            gap: 16px;
            align-items: start;
        }
        .dash-table-wrap { width: 100%; overflow-x: auto; margin-bottom: 8px; }
        .dash-chart-table { max-height: 240px; overflow: auto; margin-bottom: 8px; }
        .dash-chart-table-fit { max-height: none; overflow: visible; }
        .dash-group {
            margin: 0 0 16px;
            padding: 0;
        }
        .dash-group h5.dash-group-title {
            margin: 0 0 10px;
            font-size: 14px;
            color: #0f172a;
        }
        .dash-count { font-variant-numeric: tabular-nums; white-space: nowrap; text-align: right; }
        .gvDash th.dash-count, .gvDash td.dash-count { min-width: 5.25em; width: 1%; }
        .gvDash {
            width: 100%;
            border: 0 !important;
            background: transparent;
            margin-bottom: 0;
        }
        .gvDash > thead > tr > th,
        .gvDash > tbody > tr > th,
        .gvDash > tfoot > tr > th,
        .gvDash > thead > tr > td,
        .gvDash > tbody > tr > td,
        .gvDash > tfoot > tr > td {
            border-left: 0 !important;
            border-right: 0 !important;
            border-top: 0 !important;
            border-bottom: 1px solid #eef2f6;
            padding: 7px 10px;
            vertical-align: middle;
        }
        .gvDash > thead > tr > th,
        .gvDash > tbody > tr > th {
            background: #dfe8f5 !important;
            color: #0f2a4d !important;
            font-size: 12px;
            font-weight: 700;
            white-space: nowrap;
            padding-top: 8px;
            padding-bottom: 8px;
            border-bottom: 2px solid #7d96b8 !important;
        }
        .gvDash > thead > tr > th + th,
        .gvDash > tbody > tr > th + th { border-left: 1px solid #bccbe0 !important; }
        .gvDash > tbody > tr > td + td { border-left: 1px solid #e3e9f1 !important; }
        .dash-chart-table .gvDash > tbody > tr > th { position: sticky; top: 0; z-index: 1; box-shadow: inset 0 -2px 0 #7d96b8; }
        .gvDash.table-striped > tbody > tr:nth-of-type(odd) { background: #fcfdff; }
        .gvDash > tbody > tr:hover { background: #f4f8fc; }
        .gvDash th.dash-count, .gvDash td.dash-count { text-align: right; }
        .ticket-link, .dash-agent-link { color: #1d4ed8; font-weight: 600; }
        .dash-inactive { color: #b45309; font-size: 11px; }
        .dash-attention-count { font-size: 13px; color: #334155; margin: 0 0 8px; }
        .dash-attention-actions { margin: 0 0 10px; }
        .dash-attention-actions .btn-link {
            padding: 0;
            font-size: 13px;
            font-weight: 650;
        }
        .dash-count-pair {
            display: grid;
            grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
            gap: 16px;
            align-items: start;
            margin-bottom: 8px;
        }
        .dash-compact-table { max-width: 420px; }
        .dash-strip-dup { display: none; }
        .dash-attention-layout { display: grid; grid-template-columns: minmax(0, 1fr); gap: 0 20px; align-items: start; }
        .dash-attention-layout > div { min-width: 0; }
        .dash-queue td:nth-child(1), .dash-queue td:nth-child(4), .dash-queue td:nth-child(6), .dash-queue td:nth-child(7) { white-space: nowrap; }
        #dash-snapshot .dash-section { padding-bottom: 0; margin-bottom: 16px; }
        #dash-snapshot .dash-details { margin-bottom: 0; }
        #dash-snapshot, #dash-attention, #dash-agents, #dash-trend, #dash-breakdown { scroll-margin-top: 12px; }
        .dash-legend { display: flex; flex-wrap: wrap; gap: 4px 16px; margin: 0 0 8px; font-size: 12px; color: #334155; }
        #legendVolumeByType + .dash-chart-wrap { height: 175px; }
        .dash-legend i { display: inline-block; width: 10px; height: 10px; border-radius: 2px; margin-right: 6px; }
        .dash-flow-table, .dash-flow-table > tbody { display: block; width: 100%; }
        .dash-flow-table > tbody {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
            column-gap: 0;
            border: 1px solid #e3e9f1;
        }
        .dash-flow-table > tbody > tr { display: grid; grid-template-columns: minmax(0, 1fr) 120px; }
        .dash-flow-table > tbody > tr + tr > td:last-child { border-right: 1px solid #e3e9f1 !important; }
        .dash-flow-table > tbody > tr:first-child { grid-column: 1 / -1; grid-template-columns: minmax(0, 1fr); }
        .dash-flow-table > tbody > tr:first-child > th + th { display: none; }
        .dash-flow-table th.dash-count, .dash-flow-table td.dash-count { width: auto; min-width: 0; }
        .dash-flow-table.table-striped > tbody > tr:nth-of-type(odd) { background: transparent; }
        @media (min-width: 1400px) {
            .dash-attention-layout { grid-template-columns: 340px minmax(0, 1fr); }
        }
        @media (max-width: 1199px) {
            .dash-count-pair { grid-template-columns: 1fr; }
        }
        @media (max-width: 1199px) {
            .dash-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .dash-primary-tiles, .dash-primary-tiles.dash-primary-four { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .dash-trend-layout { grid-template-columns: minmax(0, 1fr); }
        }
        @media (max-width: 767px) {
            .dash-filters, .dash-aging { grid-template-columns: 1fr; }
            .dash-primary-tiles, .dash-primary-tiles.dash-primary-four { grid-template-columns: 1fr; }
        }
        /* Separated panel cards */
        .right_col.dash-page { background: #e8edf4 !important; }
        .dash-page .x_panel { background: transparent; border: 0; padding: 4px 6px 16px; }
        .dash-page .x_title { margin-bottom: 12px; }
        .dash-page .dash-section { padding: 0; margin-bottom: 20px; }
        .dash-page .dash-card,
        .dash-page #dash-snapshot .dash-card {
            background: #fff;
            border: 1px solid #d9e1ec;
            border-radius: 10px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.08);
            padding: 14px 18px 16px;
            margin: 0 0 20px;
            min-width: 0;
            overflow: visible;
        }
        .dash-page .dash-card > h4 {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 8px;
            margin: -14px -18px 14px;
            padding: 11px 18px;
            border-bottom: 1px solid #e5eaf1;
            border-radius: 10px 10px 0 0;
            background: #f8fafc;
            font-size: 15px;
            font-weight: 650;
            line-height: 1.35;
            color: #0f172a;
        }
        .dash-page .dash-card > .dash-strip:last-child,
        .dash-page .dash-card > .dash-table-wrap:last-child,
        .dash-page .dash-attention-actions:last-child { margin-bottom: 0; }
        .dash-page .dash-section h4.dash-area-title { margin: 28px 0 12px; font-size: 18px; }
        .dash-page .dash-group { margin-bottom: 20px; }
        .dash-page .dash-group h5.dash-group-title { margin: 0 0 10px; font-size: 14px; color: #475569; }
        .dash-page .dash-count-pair { gap: 20px; margin-bottom: 0; }
        .dash-card-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 20px; align-items: stretch; }
        .dash-card-grid-3 { grid-template-columns: repeat(3, minmax(0, 1fr)); align-items: start; }
        .dash-page .dash-count-pair > .dash-card,
        .dash-page .dash-card-grid > .dash-card,
        .dash-page .dash-stack > .dash-card { margin: 0; }
        .dash-stack { display: grid; gap: 20px; min-width: 0; }
        .dash-page .dash-tile { background: #f8fafc; border-color: #edf1f6; }
        .dash-page .dash-tile-open { border-top-color: #1d4ed8; }
        .dash-page .dash-tile-unassigned { border-top-color: #d97706; }
        .dash-page .dash-tile-pending { border-top-color: #7c3aed; }
        .dash-page .dash-tile-sla { border-top-color: #dc2626; }
        .dash-page .dash-tile-resolved { border-top-color: #0f766e; }
        .dash-page .dash-chart-card { height: auto; margin: 0; }
        .dash-page .dash-trend-layout h5 { margin-top: 0; }
        .dash-page .dash-jump { margin: 0 4px 16px; }
        .dash-page .dash-subtitle { color: #475569 !important; margin-left: 10px; }
        @media (max-width: 1199px) {
            .dash-card-grid, .dash-card-grid-3 { grid-template-columns: minmax(0, 1fr); }
        }
        /* Clickable company snapshot cards */
        .dash-snap-head { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 2px 12px; margin: 0 0 8px; }
        .dash-section .dash-snap-head h5 { margin: 0; font-size: 13px; color: #334155; }
        .dash-snap-head span { font-size: 12px; color: #64748b; }
        .dash-snap-secondary { display: grid; grid-template-columns: minmax(0, 3fr) minmax(0, 4fr); gap: 14px 24px; margin-top: 14px; align-items: start; }
        .dash-secondary-tiles { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px; }
        .dash-secondary-three { grid-template-columns: repeat(3, minmax(0, 1fr)); }
        .dash-page .dash-tile-btn {
            position: relative;
            display: block;
            width: 100%;
            margin: 0;
            text-align: left;
            font-family: inherit;
            cursor: pointer;
            border-left-color: #dde5ef;
            border-right-color: #dde5ef;
            border-bottom-color: #dde5ef;
            transition: background-color .12s, box-shadow .12s;
        }
        .dash-tile-btn .dash-tile-value, .dash-tile-btn .dash-tile-label { display: block; }
        .dash-page .dash-tile-compact { padding: 9px 12px; border-top-color: #dde5ef; }
        .dash-tile-compact .dash-tile-value { font-size: 20px; }
        .dash-tile-compact .dash-tile-label { font-size: 12px; margin-top: 4px; }
        .dash-page .dash-tile-btn:hover { background: #eef4ff; box-shadow: 0 2px 8px rgba(29, 78, 216, .18), inset 0 0 0 1px #93b4f5; }
        .dash-page .dash-tile-btn:focus { outline: 2px solid #2563eb; outline-offset: 2px; }
        .dash-page .dash-tile-btn[aria-pressed="true"] { background: #dbe8ff; box-shadow: inset 0 0 0 2px #1d4ed8; }
        .dash-tile-btn[aria-pressed="true"] .dash-tile-label { color: #1e3a8a; font-weight: 700; }
        .dash-tile-btn[aria-pressed="true"]:after { content: "\2713"; position: absolute; top: 6px; right: 10px; color: #1d4ed8; font-weight: 700; font-size: 14px; }
        #dash-attention:focus { outline: none; }
        .dash-page a.dash-clear, .dash-page a.dash-page-btn {
            display: inline-block;
            padding: 3px 12px;
            border: 1px solid #b6c6dd;
            border-radius: 6px;
            background: #fff;
            color: #1d4ed8;
            font-size: 12px;
            font-weight: 650;
            text-decoration: none;
        }
        .dash-page a.dash-clear { margin-left: auto; }
        .dash-page a.dash-clear:hover, .dash-page a.dash-page-btn:hover { background: #e0eaff; }
        .dash-pager { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; font-size: 13px; color: #334155; }
        .dash-pager span:first-child { margin-right: 6px; }
        .dash-drill td.dash-nowrap { white-space: nowrap; }
        .dash-drill td.dash-sla-met { color: #047857; font-weight: 650; }
        .dash-drill td.dash-sla-bad { color: #b91c1c; font-weight: 650; }
        .dash-drill td.dash-sla-warn { color: #b45309; font-weight: 650; }
        .dash-attention-layout.dash-attention-single { grid-template-columns: minmax(0, 1fr); }
        @media (max-width: 1199px) {
            .dash-snap-secondary { grid-template-columns: minmax(0, 1fr); }
        }
        @media (max-width: 767px) {
            .dash-secondary-tiles, .dash-secondary-three { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }
        /* Reset, tabs, go to top */
        .dash-apply-wrap { display: flex; flex-wrap: wrap; gap: 8px; grid-column: span 2; }
        .dash-page a.dash-export { color: #166534; border-color: #9cc9ad; }
        .dash-page a.dash-export:hover { background: #e7f6ec; }
        .dash-page .dash-export-pdf { color: #b91c1c; border-color: #e7b4b4; }
        .dash-page .dash-export-pdf:hover { background: #fdeeee; }
        .dash-pdf-error { margin-top: 10px; padding: 8px 12px; border: 1px solid #f1b5b5; border-radius: 8px; background: #fef2f2; color: #991b1b; font-size: 13px; font-weight: 600; }
        .dash-pdf-error[hidden] { display: none; }
        @media (max-width: 767px) { .dash-apply-wrap { grid-column: auto; } }
        .dash-page .dash-apply-wrap .btn { margin: 0; }
        .dash-page .dash-reset {
            min-height: 34px;
            border: 1px solid #b6c6dd;
            border-radius: 8px;
            background: #fff;
            color: #1e3a8a;
            font-weight: 650;
        }
        .dash-page .dash-reset:hover { background: #e0eaff; }
        .dash-tabs {
            position: sticky;
            top: 0;
            z-index: 20;
            display: flex;
            flex-wrap: wrap;
            gap: 4px;
            margin: -8px 0 16px;
            padding: 8px 4px 0;
            background: #e8edf4;
            border-bottom: 2px solid #c5d2e3;
        }
        .dash-tabs:empty { display: none; }
        .dash-tab {
            margin: 0 0 -2px;
            padding: 9px 18px;
            border: 0;
            border-bottom: 3px solid transparent;
            border-radius: 8px 8px 0 0;
            background: transparent;
            color: #334155;
            font-size: 14px;
            font-weight: 650;
            cursor: pointer;
        }
        .dash-tab:hover { background: #f4f7fb; color: #1d4ed8; }
        .dash-tab[aria-selected="true"] { background: #fff; color: #1d4ed8; border-bottom-color: #1d4ed8; }
        .dash-tab:focus { outline: 2px solid #2563eb; outline-offset: -2px; }
        .dash-tabpanel[hidden] { display: none !important; }
        .dash-tabpanel:focus { outline: none; }
        .dash-page .dash-section h4.dash-area-first { margin-top: 4px; }
        .dash-top {
            position: fixed;
            right: 24px;
            bottom: 56px;
            z-index: 900;
            width: 42px;
            height: 42px;
            padding: 0;
            border: 0;
            border-radius: 50%;
            background: #1d4ed8;
            color: #fff;
            font-size: 16px;
            box-shadow: 0 3px 10px rgba(15, 23, 42, .3);
            cursor: pointer;
        }
        .dash-top[hidden] { display: none; }
        .dash-top:hover { background: #1e40af; }
        .dash-top:focus { outline: 2px solid #93c5fd; outline-offset: 2px; }
        /* Info popover */
        .dash-info {
            flex: 0 0 auto;
            width: 24px;
            height: 24px;
            padding: 0;
            border: 0;
            border-radius: 50%;
            background: transparent;
            color: #2563eb;
            font-size: 16px;
            line-height: 24px;
            cursor: pointer;
        }
        .dash-info:hover, .dash-info[aria-expanded="true"] { color: #1e40af; background: #e0eaff; }
        .dash-info:focus { outline: 2px solid #2563eb; outline-offset: 1px; }
        .dash-pop {
            position: fixed;
            z-index: 15000;
            width: 400px;
            max-width: calc(100vw - 24px);
            max-height: calc(100vh - 24px);
            overflow-y: auto;
            box-sizing: border-box;
            padding: 12px 14px;
            background: #fff;
            color: #1f2937;
            border: 1px solid #c7d2e0;
            border-radius: 8px;
            box-shadow: 0 8px 24px rgba(15, 23, 42, 0.18);
            font-size: 13px;
            line-height: 1.45;
        }
        .dash-pop[hidden] { display: none; }
        .dash-pop-title { font-weight: 700; color: #0f172a; margin-bottom: 6px; }
        .dash-pop p { margin: 0 0 8px; }
        .dash-pop dl { margin: 0; }
        .dash-pop dt { font-weight: 650; color: #334155; margin-top: 6px; }
        .dash-pop dd { margin: 0; }
        @media print {
            html, body, body.nav-sm, body.nav-md { background: #fff !important; margin: 0 !important; padding: 0 !important; }
            .container.body, .main_container { margin: 0 !important; padding: 0 !important; width: auto !important; background: #fff !important; }
            .left_col, .top_nav, footer, .dash-top, .dash-pdf-error, .dash-pop, .dash-info, .dash-apply-wrap,
            .dash-clear, .dash-page-btn, .dash-attention-actions, .dash-snap-head span,
            .dash-tab:not([aria-selected="true"]) { display: none !important; }
            html body .right_col.dash-page, html body .container.body .right_col.dash-page { margin: 0 !important; width: auto !important; padding: 0 !important; background: #fff !important; min-height: 0 !important; }
            .container.body ~ br, form:after { display: none !important; }
            .dash-page .dash-subtitle { margin-left: 0; }
            .dash-page > .row { display: block; margin: 0; }
            .dash-page > .row > div, .dash-page .x_panel, .dash-page .x_content { display: block; float: none; width: auto; margin: 0; padding: 0; break-inside: auto; transition: none; }
            .dash-page .x_title { padding: 0; margin-bottom: 8px; }
            .dash-page .x_title h2 { float: none; }
            .dash-tabs { position: static; background: #fff; margin: 0 0 12px; padding: 0; }
            .dash-tab { padding: 4px 12px; font-size: 16px; }
            .dash-page .dash-section, .dash-page .dash-group { margin-bottom: 0; }
            .dash-page .dash-card, .dash-page #dash-snapshot .dash-card { box-shadow: none; padding: 10px 12px; margin: 0 0 12px; }
            .dash-page .dash-card > h4 { display: block; margin: -10px -12px 10px; padding: 7px 12px; font-size: 16px; }
            .dash-page #dash-attention, .dash-page #dash-agents > .dash-card:last-child { margin-bottom: 0; }
            .dash-page #dash-attention .dash-attention-layout > div:last-child > .dash-table-wrap { margin-bottom: 0; }
            .dash-page .dash-section h4.dash-area-title { margin: 14px 0 8px; }
            .dash-page .dash-section h4.dash-area-first { margin-top: 0; }
            .dash-page .dash-group h5.dash-group-title { margin: 4px 0 6px; font-size: 15px; }
            .dash-page .dash-section h5 { font-size: 14px; }
            .dash-table-wrap, .dash-chart-table { max-height: none; overflow: visible; }
            .dash-attention-layout, .dash-attention-layout.dash-attention-single { display: block; }
            .dash-page .dash-count-pair { grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; margin-bottom: 12px; break-inside: avoid; }
            .dash-card-grid, .dash-card-grid-3 { display: flex; flex-wrap: wrap; gap: 12px; align-items: flex-start; margin-bottom: 12px; }
            .dash-page .dash-card-grid > .dash-card { width: calc(50% - 6px); }
            .dash-stack { gap: 12px; }
            .dash-trend-layout { grid-template-columns: minmax(0, 1.65fr) minmax(0, 1fr); }
            .dash-snap-secondary { grid-template-columns: minmax(0, 3fr) minmax(0, 4fr); gap: 12px; margin-top: 10px; }
            .dash-primary-tiles { grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 8px; margin-bottom: 0; }
            .dash-primary-tiles.dash-primary-four { grid-template-columns: repeat(4, minmax(0, 1fr)); }
            .dash-secondary-tiles { grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 8px; }
            .dash-secondary-three { grid-template-columns: repeat(3, minmax(0, 1fr)); }
            .dash-page .dash-tile { padding: 8px 10px; }
            .dash-tile .dash-tile-value { font-size: 24px; }
            .dash-tile-compact .dash-tile-value { font-size: 20px; }
            .dash-page .dash-tile-btn[aria-pressed="true"] { outline: 2px solid #1d4ed8; outline-offset: -2px; }
            .dash-filters { grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 6px 12px; }
            .dash-filters label { margin-bottom: 0; }
            .dash-filters .form-control { -webkit-appearance: none; appearance: none; border: 0; padding: 0; height: auto; min-height: 0; background: transparent; font-weight: 600; color: #0f172a; }
            .dash-ms-toggle:after, .dash-ms-panel, .dash-ms-list { display: none !important; }
            .dash-filters input::-webkit-calendar-picker-indicator { display: none; }
            .dash-page .dash-chart-wrap, #legendVolumeByType + .dash-chart-wrap { height: auto; }
            .dash-chart-wrap canvas { width: 100% !important; height: auto !important; max-height: 300px; object-fit: contain; }
            .dash-tile, .dash-chart-wrap, .dash-chart-card, .dash-filter-card, #dash-snapshot .dash-card,
            .dash-count-pair .dash-card, .dash-card-grid > .dash-card, .gvDash tr { break-inside: avoid; }
            .dash-page h4, .dash-page h5, .dash-legend, .dash-attention-count { break-after: avoid; }
            .dash-pager { padding-top: 8px; break-before: avoid; }
            .dash-page .gvDash > * > tr > th, .dash-page .gvDash > * > tr > td { white-space: normal; padding: 4px 6px; font-size: 13px; line-height: 1.3; overflow-wrap: break-word; }
            .dash-page .gvDash th.dash-count, .dash-page .gvDash td.dash-count { min-width: 0; }
            .dash-page .gvDash > * > tr > th.dash-count, .dash-page .gvDash > * > tr > td:last-child { white-space: nowrap; }
            .dash-page .gvDash td span { line-height: inherit; }
            .dash-page [id$="_gvVolumeByDay"] > * > tr > td { padding-top: 2px; padding-bottom: 2px; }
            .dash-page .gvDash > * > tr > td.dash-count, .dash-page .gvDash a.ticket-link { white-space: nowrap; }
            .dash-page .gvDash a { text-decoration: none; }
            .dash-page .gvDash > thead { display: table-header-group; }
            .dash-page .gvDash.dash-queue > * > tr > td:first-child, .dash-page .gvDash.dash-drill > * > tr > td:first-child,
            .dash-page [id$="_gvAgentTickets"] > * > tr > td:first-child { white-space: nowrap; }
            .dash-page [id$="_gvScorecards"] > * > tr > th, .dash-page [id$="_gvScorecards"] > * > tr > td,
            .dash-page .gvDash.dash-drill > * > tr > th, .dash-page .gvDash.dash-drill > * > tr > td,
            .dash-page [id$="_gvAgentTickets"] > * > tr > th, .dash-page [id$="_gvAgentTickets"] > * > tr > td { padding: 3px 4px; font-size: 12px; }
            .dash-page [id$="_gvScorecards"] > * > tr > th.dash-count, .dash-page [id$="_gvScorecards"] > * > tr > td.dash-count,
            .dash-page .gvDash.dash-drill > * > tr > td:last-child, .dash-page [id$="_gvAgentTickets"] > * > tr > td:last-child { white-space: normal; }
            .dash-page * { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <div class="right_col dash-page" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="x_panel">
                    <div class="x_title">
                        <h2><i class="fa fa-dashboard"></i> ITSM Dashboard</h2>
                        <span class="dash-subtitle">Company snapshot, tickets that need attention, and agent scorecards.</span>
                        <div class="clearfix"></div>
                    </div>
                    <div class="x_content">
                        <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                            Style="display: block; margin-bottom: 10px;"></asp:Label>
                        <asp:HiddenField ID="hfSelectedAgent" runat="server" />
                        <asp:HiddenField ID="hfShowAllAttention" runat="server" />
                        <asp:HiddenField ID="hfSnapshotRequest" runat="server" />
                        <asp:HiddenField ID="hfSnapshotSelected" runat="server" />
                        <asp:LinkButton ID="lnkSelectSnapshot" runat="server" OnClick="lnkSelectSnapshot_Click"
                            Style="display: none;" aria-hidden="true" TabIndex="-1" />
                        <asp:HiddenField ID="hfVolumeByDay" runat="server" />
                        <asp:HiddenField ID="hfVolumeByType" runat="server" />
                        <asp:HiddenField ID="hfVolumeByPriority" runat="server" />
                        <asp:HiddenField ID="hfVolumeByCategory" runat="server" />
                        <asp:HiddenField ID="hfVolumeByGroup" runat="server" />
                        <asp:HiddenField ID="hfVolumeByBranch" runat="server" />
                        <asp:HiddenField ID="hfScopedVolumeByCategory" runat="server" />

                        <div class="dash-filter-card dash-card">
                            <h4 data-info="filters">Filters</h4>
                            <div class="dash-filters">
                                <div class="form-group">
                                    <label for="<%= txtPeriodFrom.ClientID %>">From</label>
                                    <asp:TextBox ID="txtPeriodFrom" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="<%= txtPeriodTo.ClientID %>">To</label>
                                    <asp:TextBox ID="txtPeriodTo" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlScope.ClientID %>">Scope</label>
                                    <asp:DropDownList ID="ddlScope" runat="server" CssClass="form-control"></asp:DropDownList>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlRequestType.ClientID %>">Request type</label>
                                    <div class="dash-ms dash-ms-native" data-all="All request types">
                                        <button type="button" class="dash-ms-toggle form-control" aria-haspopup="listbox" aria-expanded="false">All request types</button>
                                        <div class="dash-ms-panel" hidden>
                                            <div class="dash-ms-actions">
                                                <button type="button" class="dash-ms-all">Select All</button>
                                                <button type="button" class="dash-ms-clear">Clear</button>
                                            </div>
                                            <div class="dash-ms-options"></div>
                                        </div>
                                        <asp:ListBox ID="ddlRequestType" runat="server" SelectionMode="Multiple" CssClass="form-control dash-ms-list"></asp:ListBox>
                                    </div>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlPriority.ClientID %>">Priority</label>
                                    <div class="dash-ms dash-ms-native" data-all="All priorities">
                                        <button type="button" class="dash-ms-toggle form-control" aria-haspopup="listbox" aria-expanded="false">All priorities</button>
                                        <div class="dash-ms-panel" hidden>
                                            <div class="dash-ms-actions">
                                                <button type="button" class="dash-ms-all">Select All</button>
                                                <button type="button" class="dash-ms-clear">Clear</button>
                                            </div>
                                            <div class="dash-ms-options"></div>
                                        </div>
                                        <asp:ListBox ID="ddlPriority" runat="server" SelectionMode="Multiple" CssClass="form-control dash-ms-list"></asp:ListBox>
                                    </div>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlBranch.ClientID %>">Home branch</label>
                                    <div class="dash-ms dash-ms-native" data-all="All branches">
                                        <button type="button" class="dash-ms-toggle form-control" aria-haspopup="listbox" aria-expanded="false">All branches</button>
                                        <div class="dash-ms-panel" hidden>
                                            <div class="dash-ms-actions">
                                                <button type="button" class="dash-ms-all">Select All</button>
                                                <button type="button" class="dash-ms-clear">Clear</button>
                                            </div>
                                            <div class="dash-ms-options"></div>
                                        </div>
                                        <asp:ListBox ID="ddlBranch" runat="server" SelectionMode="Multiple" CssClass="form-control dash-ms-list"></asp:ListBox>
                                    </div>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlCategory.ClientID %>">Parent category</label>
                                    <div class="dash-ms dash-ms-native" data-all="All parent categories">
                                        <button type="button" class="dash-ms-toggle form-control" aria-haspopup="listbox" aria-expanded="false">All parent categories</button>
                                        <div class="dash-ms-panel" hidden>
                                            <div class="dash-ms-actions">
                                                <button type="button" class="dash-ms-all">Select All</button>
                                                <button type="button" class="dash-ms-clear">Clear</button>
                                            </div>
                                            <div class="dash-ms-options"></div>
                                        </div>
                                        <asp:ListBox ID="ddlCategory" runat="server" SelectionMode="Multiple" CssClass="form-control dash-ms-list"></asp:ListBox>
                                    </div>
                                </div>
                                <div class="form-group">
                                    <label for="<%= ddlSupportGroup.ClientID %>">Support group</label>
                                    <div class="dash-ms dash-ms-native" data-all="All support groups">
                                        <button type="button" class="dash-ms-toggle form-control" aria-haspopup="listbox" aria-expanded="false">All support groups</button>
                                        <div class="dash-ms-panel" hidden>
                                            <div class="dash-ms-actions">
                                                <button type="button" class="dash-ms-all">Select All</button>
                                                <button type="button" class="dash-ms-clear">Clear</button>
                                            </div>
                                            <div class="dash-ms-options"></div>
                                        </div>
                                        <asp:ListBox ID="ddlSupportGroup" runat="server" SelectionMode="Multiple" CssClass="form-control dash-ms-list"></asp:ListBox>
                                    </div>
                                </div>
                                <div class="form-group dash-apply-wrap">
                                    <asp:Button ID="btnApply" runat="server" Text="Apply" CssClass="btn btn-primary dash-apply"
                                        OnClick="btnApply_Click" />
                                    <asp:Button ID="btnReset" runat="server" Text="Reset filters" CssClass="btn dash-reset"
                                        OnClick="btnReset_Click" />
                                    <asp:LinkButton ID="lnkExport" runat="server" CssClass="btn dash-reset dash-export" Visible="false"
                                        CausesValidation="false" data-itsm-download="true" OnClick="lnkExport_Click"
                                        ToolTip="Download all tabs for the applied filters as an Excel workbook"><i class="fa fa-file-excel-o" aria-hidden="true"></i> Export to Excel</asp:LinkButton>
                                    <asp:PlaceHolder ID="phPrint" runat="server" Visible="false">
                                        <button type="button" id="dashPrint" class="btn dash-reset dash-export-pdf" title="Download the current tab as a PDF"><i class="fa fa-file-pdf-o" aria-hidden="true"></i> <span>Export to PDF</span></button>
                                    </asp:PlaceHolder>
                                </div>
                            </div>
                            <div id="dashPdfError" class="dash-pdf-error" role="alert" hidden></div>
                        </div>

                        <asp:HiddenField ID="hfActiveTab" runat="server" />
                        <div class="dash-tabs" id="dashTabs" role="tablist" aria-label="Dashboard sections"><asp:Literal ID="litTabs" runat="server" /></div>

                        <div class="dash-tabpanel" id="dash-panel-overview" data-panel="overview">
                        <div id="dash-snapshot">
                        <asp:Panel ID="pnlOps" runat="server" Visible="false" CssClass="dash-section dash-card">
                            <h4 data-info="company">Company snapshot</h4>
                            <div class="dash-snap-head"><h5>Current workload</h5><span>Select a card to list its tickets below.</span></div>
                            <div class="dash-primary-tiles">
                                <button type="button" class="dash-tile dash-tile-btn dash-tile-open" data-metric="open"><span class="dash-tile-value"><asp:Literal ID="litOpen" runat="server" /></span><span class="dash-tile-label">Open</span></button>
                                <button type="button" class="dash-tile dash-tile-btn dash-tile-unassigned" data-metric="unassigned"><span class="dash-tile-value"><asp:Literal ID="litUnassigned" runat="server" /></span><span class="dash-tile-label">Unassigned</span></button>
                                <button type="button" class="dash-tile dash-tile-btn dash-tile-pending" data-metric="pending"><span class="dash-tile-value"><asp:Literal ID="litPendingApproval" runat="server" /></span><span class="dash-tile-label">Pending approval</span></button>
                                <button type="button" class="dash-tile dash-tile-btn dash-tile-sla" data-metric="slabreached"><span class="dash-tile-value"><asp:Literal ID="litSlaBreached" runat="server" /></span><span class="dash-tile-label">SLA breached</span></button>
                                <button type="button" class="dash-tile dash-tile-btn dash-tile-resolved" data-metric="awaitingclose"><span class="dash-tile-value"><asp:Literal ID="litResolved" runat="server" /></span><span class="dash-tile-label">Resolved awaiting close</span></button>
                            </div>
                            <div class="dash-snap-secondary">
                                <div>
                                    <div class="dash-snap-head"><h5>More current workload</h5></div>
                                    <div class="dash-secondary-tiles dash-secondary-three">
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="inprogress"><span class="dash-tile-value"><asp:Literal ID="litInProgress" runat="server" /></span><span class="dash-tile-label">In progress</span></button>
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="onhold"><span class="dash-tile-value"><asp:Literal ID="litOnHold" runat="server" /></span><span class="dash-tile-label">On hold</span></button>
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="slawarning"><span class="dash-tile-value"><asp:Literal ID="litSlaWarning" runat="server" /></span><span class="dash-tile-label">SLA warning</span></button>
                                    </div>
                                </div>
                                <div>
                                    <div class="dash-snap-head"><h5>Period activity</h5></div>
                                    <div class="dash-secondary-tiles">
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="created"><span class="dash-tile-value"><asp:Literal ID="litCreated" runat="server" /></span><span class="dash-tile-label">Created in period</span></button>
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="resolved"><span class="dash-tile-value"><asp:Literal ID="litResolvedPeriod" runat="server" /></span><span class="dash-tile-label">Resolved in period</span></button>
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="closed"><span class="dash-tile-value"><asp:Literal ID="litClosedPeriod" runat="server" /></span><span class="dash-tile-label">Closed in period</span></button>
                                        <button type="button" class="dash-tile dash-tile-btn dash-tile-compact" data-metric="sla"><span class="dash-tile-value"><asp:Literal ID="litOpsSla" runat="server" /></span><span class="dash-tile-label">Resolution SLA</span></button>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlScopedOps" runat="server" Visible="false" CssClass="dash-section dash-card">
                            <h4 data-info="scoped">Scoped snapshot - <asp:Literal ID="litScopedHeader" runat="server" /></h4>
                            <div class="dash-primary-tiles dash-primary-four">
                                <div class="dash-tile dash-tile-open"><div class="dash-tile-value"><asp:Literal ID="litScopedOpen" runat="server" /></div><div class="dash-tile-label">Open</div></div>
                                <div class="dash-tile dash-tile-pending"><div class="dash-tile-value"><asp:Literal ID="litScopedPending" runat="server" /></div><div class="dash-tile-label">Pending approval</div></div>
                                <div class="dash-tile dash-tile-sla"><div class="dash-tile-value"><asp:Literal ID="litScopedSlaBreached" runat="server" /></div><div class="dash-tile-label">SLA breached</div></div>
                                <div class="dash-tile dash-tile-resolved"><div class="dash-tile-value"><asp:Literal ID="litScopedResolved" runat="server" /></div><div class="dash-tile-label">Resolved awaiting close</div></div>
                            </div>
                            <div class="dash-strip">
                                <span><strong><asp:Literal ID="litScopedInProgress" runat="server" /></strong> In progress</span>
                                <span><strong><asp:Literal ID="litScopedOnHold" runat="server" /></strong> On hold</span>
                                <span><strong><asp:Literal ID="litScopedSlaWarning" runat="server" /></strong> SLA warning</span>
                                <span><strong><asp:Literal ID="litScopedSla" runat="server" /></strong> Resolution SLA</span>
                                <span><strong><asp:Literal ID="litScopedCreated" runat="server" /></strong> Created in period</span>
                                <span><strong><asp:Literal ID="litScopedResolvedPeriod" runat="server" /></strong> Resolved in period</span>
                                <span><strong><asp:Literal ID="litScopedClosedPeriod" runat="server" /></strong> Closed in period</span>
                            </div>
                        </asp:Panel>
                        </div>

                        <div id="dash-attention" class="dash-section dash-card" tabindex="-1">
                            <h4 data-info="attention"><asp:Literal ID="litAttentionHeading" runat="server" Text="Needs attention" /><asp:LinkButton ID="lnkClearSnapshot" runat="server" CssClass="dash-clear" data-keep="1" OnClick="lnkClearSnapshot_Click" Visible="false" Text="Clear" ToolTip="Return to Needs attention" /></h4>
                            <p class="dash-attention-count" id="dashAttentionDefault">Attention tickets: <strong><asp:Literal ID="litReviewCount" runat="server" /></strong>. Showing <strong><asp:Literal ID="litAttentionShown" runat="server" /></strong>.</p>
                            <div class="dash-attention-layout">
                                <div class="dash-table-wrap dash-compact-table">
                                    <asp:GridView ID="gvReviewReasons" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No attention-reason counts.">
                                        <Columns>
                                            <asp:BoundField DataField="Name" HeaderText="Reason" />
                                            <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            <div>
                            <asp:PlaceHolder ID="phSnapshotDrill" runat="server" Visible="false">
                            <div class="dash-table-wrap">
                                <asp:GridView ID="gvSnapshotDrill" runat="server" AutoGenerateColumns="false"
                                    CssClass="table table-striped gvDash dash-drill" GridLines="None"
                                    EmptyDataText="No tickets match this card for the current filters.">
                                    <Columns>
                                        <asp:TemplateField HeaderText="Ticket" ItemStyle-CssClass="dash-nowrap">
                                            <ItemTemplate>
                                                <asp:HyperLink ID="lnkSnapshotTicket" runat="server"
                                                    CssClass="ticket-link"
                                                    Visible='<%# (bool)Eval("CanOpenDetail") %>'
                                                    NavigateUrl='<%# "TicketDetail.aspx?id=" + Eval("TicketId") %>'
                                                    Text='<%# Eval("TicketNumber") %>' />
                                                <asp:Label ID="lblSnapshotTicketPlain" runat="server"
                                                    Visible='<%# !(bool)Eval("CanOpenDetail") %>'
                                                    Text='<%# Eval("TicketNumber") %>' />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="Title" HeaderText="Title" />
                                        <asp:BoundField DataField="SlaState" HeaderText="SLA" ItemStyle-CssClass="dash-nowrap dash-sla-cell" />
                                        <asp:BoundField DataField="StatusName" HeaderText="Status" ItemStyle-CssClass="dash-nowrap" />
                                        <asp:BoundField DataField="PriorityName" HeaderText="Priority" />
                                        <asp:BoundField DataField="AssigneeName" HeaderText="Assignee" />
                                        <asp:BoundField DataField="CategoryName" HeaderText="Parent category" />
                                        <asp:BoundField DataField="SupportGroupName" HeaderText="Support group" />
                                        <asp:BoundField DataField="AgingBucket" HeaderText="Aging" ItemStyle-CssClass="dash-nowrap" />
                                        <asp:BoundField DataField="CreatedOn" HeaderText="Created" DataFormatString="{0:dd-MMM-yyyy HH:mm}" ItemStyle-CssClass="dash-nowrap" />
                                        <asp:BoundField DataField="ResolvedOn" HeaderText="Resolved" DataFormatString="{0:dd-MMM-yyyy HH:mm}" NullDisplayText="-" ItemStyle-CssClass="dash-nowrap" />
                                        <asp:BoundField DataField="ClosedOn" HeaderText="Closed" DataFormatString="{0:dd-MMM-yyyy HH:mm}" NullDisplayText="-" ItemStyle-CssClass="dash-nowrap" />
                                        <asp:BoundField DataField="SlaStoppedAt" HeaderText="SLA stopped" DataFormatString="{0:dd-MMM-yyyy HH:mm}" NullDisplayText="-" ItemStyle-CssClass="dash-nowrap" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                            <div class="dash-pager">
                                <span><asp:Literal ID="litSnapshotRange" runat="server" /></span>
                                <asp:LinkButton ID="lnkSnapshotPrev" runat="server" CssClass="dash-page-btn" CommandArgument="prev" OnCommand="lnkSnapshotPage_Command" Text="Previous" />
                                <asp:LinkButton ID="lnkSnapshotNext" runat="server" CssClass="dash-page-btn" CommandArgument="next" OnCommand="lnkSnapshotPage_Command" Text="Next" />
                            </div>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder ID="phAttentionDefault" runat="server">
                            <div class="dash-table-wrap">
                                <asp:GridView ID="gvReviewQueue" runat="server" AutoGenerateColumns="false"
                                    CssClass="table table-striped gvDash dash-queue" GridLines="None"
                                    EmptyDataText="No tickets currently need review in this window.">
                                    <Columns>
                                        <asp:TemplateField HeaderText="Ticket">
                                            <ItemTemplate>
                                                <asp:HyperLink ID="lnkReviewTicket" runat="server"
                                                    CssClass="ticket-link"
                                                    Visible='<%# (bool)Eval("CanOpenDetail") %>'
                                                    NavigateUrl='<%# "TicketDetail.aspx?id=" + Eval("TicketId") %>'
                                                    Text='<%# Eval("TicketNumber") %>' />
                                                <asp:Label ID="lblReviewTicketPlain" runat="server"
                                                    Visible='<%# !(bool)Eval("CanOpenDetail") %>'
                                                    Text='<%# Eval("TicketNumber") %>' />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="Title" HeaderText="Title" />
                                        <asp:BoundField DataField="Reasons" HeaderText="Why" />
                                        <asp:BoundField DataField="StatusName" HeaderText="Status" />
                                        <asp:BoundField DataField="AssigneeName" HeaderText="Assignee" />
                                        <asp:BoundField DataField="AgingBucket" HeaderText="Aging" />
                                        <asp:BoundField DataField="CreatedOn" HeaderText="Created" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                            <div class="dash-attention-actions">
                                <asp:LinkButton ID="lnkToggleAttention" runat="server" CssClass="btn btn-link"
                                    OnClick="lnkToggleAttention_Click" Visible="false" />
                            </div>
                            </asp:PlaceHolder>
                            </div>
                            </div>
                        </div>

                        </div>

                        <div class="dash-tabpanel" id="dash-panel-agents" data-panel="agents">
                        <div id="dash-agents" class="dash-section">
                            <div class="dash-card">
                            <h4 data-info="agents">Agent performance - <asp:Literal ID="litScopeHeader" runat="server" /></h4>
                            <div class="dash-strip dash-strip-dup">
                                <span><strong><asp:Literal ID="litScopeOpen" runat="server" /></strong> Assigned open</span>
                                <span><strong><asp:Literal ID="litScopeResolved" runat="server" /></strong> Resolved</span>
                                <span><strong><asp:Literal ID="litScopeClosed" runat="server" /></strong> Closed</span>
                                <span><strong><asp:Literal ID="litScopeReopen" runat="server" /></strong> Reopens</span>
                                <span><strong><asp:Literal ID="litScopeSla" runat="server" /></strong> Resolution SLA</span>
                                <span><strong><asp:Literal ID="litScopeResTat" runat="server" /></strong> Avg resolution TAT (h)</span>
                                <span><strong><asp:Literal ID="litScopeClsTat" runat="server" /></strong> Avg closure TAT (h)</span>
                                <span><strong><asp:Literal ID="litScopeCsat" runat="server" /></strong> CSAT</span>
                                <span><strong><asp:Literal ID="litScopeSlaWarning" runat="server" /></strong> SLA warning</span>
                                <span><strong><asp:Literal ID="litScopeSlaBreached" runat="server" /></strong> SLA breached</span>
                                <span><strong><asp:Literal ID="litScopeAging7" runat="server" /></strong> Aging 7+ days</span>
                            </div>
                            <div class="dash-table-wrap">
                                <asp:GridView ID="gvScopeTotals" runat="server" AutoGenerateColumns="false"
                                    CssClass="table table-striped gvDash dash-flow-table" GridLines="None"
                                    EmptyDataText="No scope totals.">
                                    <Columns>
                                        <asp:BoundField DataField="Name" HeaderText="Scope totals" />
                                        <asp:BoundField DataField="Value" HeaderText="Value" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                    </Columns>
                                </asp:GridView>
                            </div>
                            <div class="dash-table-wrap">
                                <asp:GridView ID="gvScorecards" runat="server" AutoGenerateColumns="false"
                                    CssClass="table table-striped gvDash" GridLines="None"
                                    EmptyDataText="No agents in the current scope."
                                    OnRowCommand="gvScorecards_RowCommand">
                                    <Columns>
                                        <asp:TemplateField HeaderText="Agent">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lnkAgent" runat="server" CssClass="dash-agent-link" CommandName="SelectAgent"
                                                    CommandArgument='<%# Eval("EmployeeCode") %>'
                                                    Text='<%# Eval("EmployeeName") %>' />
                                                <asp:Label ID="lblInactive" runat="server" CssClass="dash-inactive"
                                                    Visible='<%# !(bool)Eval("IsActive") %>' Text=" (inactive)" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="EmployeeCode" HeaderText="Code" />
                                        <asp:BoundField DataField="AssignedOpen" HeaderText="Open" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Resolved" HeaderText="Resolved" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Closed" HeaderText="Closed" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="ReopenCount" HeaderText="Reopens" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="ResolutionSlaCompliancePercent" HeaderText="SLA %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="AverageResolutionTatHours" HeaderText="Res TAT h" DataFormatString="{0:0.00}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="AverageClosureTatHours" HeaderText="Cls TAT h" DataFormatString="{0:0.00}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="AverageCsat" HeaderText="CSAT" DataFormatString="{0:0.00}" NullDisplayText="No responses" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="SlaWarningCount" HeaderText="SLA warn" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="SlaBreachedCount" HeaderText="SLA breach" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Aging0To1" HeaderText="Age 0-1" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Aging1To3" HeaderText="Age 1-3" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Aging3To7" HeaderText="Age 3-7" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Aging7Plus" HeaderText="Age 7+" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                    </Columns>
                                </asp:GridView>
                            </div>

                            </div>
                            <asp:Panel ID="pnlAgentTickets" runat="server" Visible="false" CssClass="dash-card">
                                <h4 data-info="drill">Tickets assigned to <asp:Literal ID="litSelectedAgent" runat="server" /></h4>
                                <p class="dash-attention-count">Assigned tickets: <strong><asp:Literal ID="litAgentTicketCount" runat="server" /></strong></p>
                                <div class="dash-table-wrap">
                                    <asp:GridView ID="gvAgentTicketStatus" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No assigned-ticket status counts.">
                                        <Columns>
                                            <asp:BoundField DataField="Name" HeaderText="Status" />
                                            <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                                <div class="dash-table-wrap">
                                    <asp:GridView ID="gvAgentTickets" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No assigned tickets in this window.">
                                        <Columns>
                                            <asp:TemplateField HeaderText="Ticket">
                                                <ItemTemplate>
                                                    <asp:HyperLink ID="lnkTicket" runat="server"
                                                        CssClass="ticket-link"
                                                        Visible='<%# (bool)Eval("CanOpenDetail") %>'
                                                        NavigateUrl='<%# "TicketDetail.aspx?id=" + Eval("TicketId") %>'
                                                        Text='<%# Eval("TicketNumber") %>' />
                                                    <asp:Label ID="lblTicketPlain" runat="server"
                                                        Visible='<%# !(bool)Eval("CanOpenDetail") %>'
                                                        Text='<%# Eval("TicketNumber") %>' />
                                                </ItemTemplate>
                                            </asp:TemplateField>
                                            <asp:BoundField DataField="Title" HeaderText="Title" />
                                            <asp:BoundField DataField="StatusName" HeaderText="Status" />
                                            <asp:BoundField DataField="PriorityName" HeaderText="Priority" />
                                            <asp:BoundField DataField="CategoryName" HeaderText="Parent category" />
                                            <asp:BoundField DataField="SupportGroupName" HeaderText="Support group" />
                                            <asp:BoundField DataField="BranchName" HeaderText="Home branch" />
                                            <asp:BoundField DataField="SlaState" HeaderText="SLA" NullDisplayText="-" />
                                            <asp:BoundField DataField="AgingBucket" HeaderText="Aging" />
                                            <asp:BoundField DataField="CreatedOn" HeaderText="Created" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            </asp:Panel>
                        </div>

                        </div>

                        <div class="dash-tabpanel" id="dash-panel-workload" data-panel="workload">
                        <asp:Panel ID="pnlOpsMore" runat="server" Visible="false" CssClass="dash-section">
                            <h4 class="dash-area-title">Aging, approvals, and company counts</h4>
                            <div class="dash-count-pair">
                                <div class="dash-card">
                                    <h4 data-info="companyCounts">Company counts</h4>
                                    <div class="dash-table-wrap">
                                        <asp:GridView ID="gvOpsTiles" runat="server" AutoGenerateColumns="false"
                                            CssClass="table table-striped gvDash" GridLines="None"
                                            EmptyDataText="No company operation counts.">
                                            <Columns>
                                                <asp:BoundField DataField="Name" HeaderText="Company metric" />
                                                <asp:BoundField DataField="Value" HeaderText="Value" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                                <div class="dash-stack">
                                <div class="dash-card">
                                    <h4 data-info="aging">Aging of open tickets</h4>
                                    <div class="dash-strip dash-strip-dup">
                                        <span><strong><asp:Literal ID="litAge01" runat="server" /></strong> 0-1 day</span>
                                        <span><strong><asp:Literal ID="litAge13" runat="server" /></strong> 1-3 days</span>
                                        <span><strong><asp:Literal ID="litAge37" runat="server" /></strong> 3-7 days</span>
                                        <span><strong><asp:Literal ID="litAge7" runat="server" /></strong> 7+ days</span>
                                    </div>
                                    <div class="dash-table-wrap">
                                        <asp:GridView ID="gvAging" runat="server" AutoGenerateColumns="false"
                                            CssClass="table table-striped gvDash" GridLines="None"
                                            EmptyDataText="No open-ticket aging counts.">
                                            <Columns>
                                                <asp:BoundField DataField="Name" HeaderText="Aging bucket" />
                                                <asp:BoundField DataField="Value" HeaderText="Open tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                            <div class="dash-card">
                            <h4 data-info="approvals">Approvals</h4>
                            <div class="dash-strip dash-strip-dup">
                                <span><strong><asp:Literal ID="litApprovalPending" runat="server" /></strong> Pending approval rows</span>
                                <span><strong><asp:Literal ID="litApprovalAge" runat="server" /></strong> Avg pending age (h)</span>
                                <span><strong><asp:Literal ID="litApprovalApproved" runat="server" /></strong> Approved in period</span>
                                <span><strong><asp:Literal ID="litApprovalRejected" runat="server" /></strong> Rejected in period</span>
                            </div>
                            <div>
                                <div class="dash-table-wrap">
                                    <asp:GridView ID="gvApprovalsSummary" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No approval counts.">
                                        <Columns>
                                            <asp:BoundField DataField="Name" HeaderText="Approval metric" />
                                            <asp:BoundField DataField="Value" HeaderText="Value" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                                <div class="dash-table-wrap">
                                    <asp:GridView ID="gvApprovalsByLevel" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No pending approvals.">
                                        <Columns>
                                            <asp:BoundField DataField="ApprovalLevel" HeaderText="Level" />
                                            <asp:BoundField DataField="PendingCount" HeaderText="Pending rows" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            <asp:BoundField DataField="AveragePendingAgeHours" HeaderText="Avg age (h)" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            </div>
                            </div>
                                </div>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlScopedMore" runat="server" Visible="false" CssClass="dash-section">
                            <h4 class="dash-area-title">Scoped counts</h4>
                            <div class="dash-count-pair">
                                <div class="dash-card">
                                <h4 data-info="scopedCounts">Scoped snapshot counts</h4>
                                <div class="dash-table-wrap">
                                    <asp:GridView ID="gvScopedOpsTiles" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No scoped operation counts.">
                                        <Columns>
                                            <asp:BoundField DataField="Name" HeaderText="Scoped metric" />
                                            <asp:BoundField DataField="Value" HeaderText="Value" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                                </div>
                                <div class="dash-card">
                                    <h4 data-info="scopedAging">Scoped aging of open assigned tickets</h4>
                                    <div class="dash-strip dash-strip-dup">
                                        <span><strong><asp:Literal ID="litScopedAge01" runat="server" /></strong> 0-1 day</span>
                                        <span><strong><asp:Literal ID="litScopedAge13" runat="server" /></strong> 1-3 days</span>
                                        <span><strong><asp:Literal ID="litScopedAge37" runat="server" /></strong> 3-7 days</span>
                                        <span><strong><asp:Literal ID="litScopedAge7" runat="server" /></strong> 7+ days</span>
                                    </div>
                                    <div class="dash-table-wrap">
                                        <asp:GridView ID="gvScopedAging" runat="server" AutoGenerateColumns="false"
                                            CssClass="table table-striped gvDash" GridLines="None"
                                            EmptyDataText="No scoped aging counts.">
                                            <Columns>
                                                <asp:BoundField DataField="Name" HeaderText="Aging bucket" />
                                                <asp:BoundField DataField="Value" HeaderText="Open tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>

                        </div>

                        <div class="dash-tabpanel" id="dash-panel-insights" data-panel="insights">
                        <div id="dash-trend">
                        <asp:Panel ID="pnlOpsTrend" runat="server" Visible="false" CssClass="dash-section dash-card">
                            <h4 data-info="trend">Trend</h4>
                            <div class="dash-trend-layout">
                                <div class="dash-chart-card">
                                    <h5>Created vs resolved vs closed</h5>
                                    <div class="dash-legend"><span><i style="background:#2563eb"></i>Created</span><span><i style="background:#7c3aed"></i>Resolved</span><span><i style="background:#64748b"></i>Closed</span></div>
                                    <div class="dash-chart-wrap"><canvas id="chartVolumeByDay"></canvas></div>
                                </div>
                                <div>
                                    <h5>Daily counts</h5>
                                    <div class="dash-table-wrap dash-chart-table">
                                        <asp:GridView ID="gvVolumeByDay" runat="server" AutoGenerateColumns="false"
                                            CssClass="table table-striped gvDash" GridLines="None"
                                            EmptyDataText="No daily volume in this window.">
                                            <Columns>
                                                <asp:BoundField DataField="Day" HeaderText="Day" />
                                                <asp:BoundField DataField="Created" HeaderText="Created" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                <asp:BoundField DataField="Resolved" HeaderText="Resolved" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                <asp:BoundField DataField="Closed" HeaderText="Closed" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                            </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        </div>

                        <div id="dash-breakdown">
                        <asp:Panel ID="pnlOpsBreakdown" runat="server" Visible="false" CssClass="dash-section">
                            <h4 class="dash-area-title">Breakdown</h4>
                            <div class="dash-group">
                                <h5 class="dash-group-title">Demand</h5>
                                <div class="dash-card-grid">
                                    <div class="dash-card">
                                        <h4 data-info="bType">Volume by request type</h4>
                                        <div class="dash-legend" id="legendVolumeByType"></div>
                                        <div class="dash-chart-wrap"><canvas id="chartVolumeByType"></canvas></div>
                                            <div class="dash-table-wrap dash-chart-table dash-chart-table-fit">
                                                <asp:GridView ID="gvVolumeByType" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No request-type volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Request type" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                    <div class="dash-card">
                                        <h4 data-info="bPriority">Volume by priority</h4>
                                        <div class="dash-chart-wrap"><canvas id="chartVolumeByPriority"></canvas></div>
                                            <div class="dash-table-wrap dash-chart-table dash-chart-table-fit">
                                                <asp:GridView ID="gvVolumeByPriority" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No priority volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Priority" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                    <div class="dash-card">
                                        <h4 data-info="bImpact">Volume by impact</h4>
                                            <div class="dash-table-wrap">
                                                <asp:GridView ID="gvVolumeByImpact" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No impact volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Impact" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                </div>
                            </div>
                            <div class="dash-group">
                                <h5 class="dash-group-title">Ownership</h5>
                                <div class="dash-card-grid">
                                    <div class="dash-card">
                                        <h4 data-info="bCategory">Volume by parent category</h4>
                                        <div class="dash-chart-wrap dash-chart-wrap-short"><canvas id="chartVolumeByCategory"></canvas></div>
                                            <div class="dash-table-wrap dash-chart-table">
                                                <asp:GridView ID="gvVolumeByCategory" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No parent-category volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Parent category" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                    <div class="dash-card">
                                        <h4 data-info="bGroup">Volume by support group</h4>
                                        <div class="dash-chart-wrap dash-chart-wrap-short"><canvas id="chartVolumeByGroup"></canvas></div>
                                            <div class="dash-table-wrap dash-chart-table">
                                                <asp:GridView ID="gvVolumeByGroup" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No support-group volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Support group" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                    <div class="dash-card">
                                        <h4 data-info="bSub">Volume by category</h4>
                                            <div class="dash-table-wrap">
                                                <asp:GridView ID="gvVolumeBySubCategory" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No category volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Category" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                </div>
                            </div>
                            <div class="dash-group">
                                <h5 class="dash-group-title">Location</h5>
                                <div class="dash-card-grid">
                                    <div class="dash-card">
                                        <h4 data-info="bBranch">Volume by home branch</h4>
                                        <div class="dash-chart-wrap dash-chart-wrap-short"><canvas id="chartVolumeByBranch"></canvas></div>
                                            <div class="dash-table-wrap dash-chart-table">
                                                <asp:GridView ID="gvVolumeByBranch" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No home-branch volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Home branch" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                    <div class="dash-card">
                                        <h4 data-info="bService">Volume by service branch</h4>
                                            <div class="dash-table-wrap">
                                                <asp:GridView ID="gvVolumeByServiceBranch" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No service-branch volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Service branch" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                </div>
                            </div>
                            <div class="dash-group">
                                <h5 class="dash-group-title">Status</h5>
                                <div class="dash-card-grid">
                                    <div class="dash-card">
                                        <h4 data-info="bStatus">Volume by status</h4>
                                            <div class="dash-table-wrap">
                                                <asp:GridView ID="gvVolumeByStatus" runat="server" AutoGenerateColumns="false"
                                                    CssClass="table table-striped gvDash" GridLines="None"
                                                    EmptyDataText="No status volume in this window.">
                                                    <Columns>
                                                        <asp:BoundField DataField="Name" HeaderText="Status" />
                                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                                    </Columns>
                                                </asp:GridView>
                                            </div>
                                        </div>
                                </div>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlScopedBreakdown" runat="server" Visible="false" CssClass="dash-section">
                            <h4 class="dash-area-title">Scoped breakdown</h4>
                            <div class="dash-card-grid dash-card-grid-3">
                                <div class="dash-card">
                                    <h4 data-info="sCategory">Scoped volume by parent category</h4>
                                    <div class="dash-chart-wrap dash-chart-wrap-short"><canvas id="chartScopedVolumeByCategory"></canvas></div>
                                    <div class="dash-table-wrap dash-chart-table">
                                        <asp:GridView ID="gvScopedVolumeByCategory" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No parent-category volume in this scope.">
                                        <Columns>
                                        <asp:BoundField DataField="Name" HeaderText="Parent category" />
                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                                <div class="dash-card">
                                    <h4 data-info="sGroup">Scoped volume by support group</h4>
                                    <div class="dash-table-wrap">
                                        <asp:GridView ID="gvScopedVolumeByGroup" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No support-group volume in this scope.">
                                        <Columns>
                                        <asp:BoundField DataField="Name" HeaderText="Support group" />
                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                                <div class="dash-card">
                                    <h4 data-info="sBranch">Scoped volume by home branch</h4>
                                    <div class="dash-table-wrap">
                                        <asp:GridView ID="gvScopedVolumeByBranch" runat="server" AutoGenerateColumns="false"
                                        CssClass="table table-striped gvDash" GridLines="None"
                                        EmptyDataText="No branch volume in this scope.">
                                        <Columns>
                                        <asp:BoundField DataField="Name" HeaderText="Home branch" />
                                        <asp:BoundField DataField="Count" HeaderText="Tickets" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        <asp:BoundField DataField="Percent" HeaderText="Share %" DataFormatString="{0:0.0}" NullDisplayText="-" HeaderStyle-CssClass="dash-count" ItemStyle-CssClass="dash-count" />
                                        </Columns>
                                        </asp:GridView>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
        <button type="button" id="dashTop" class="dash-top" aria-label="Go to top" title="Go to top" hidden><i class="fa fa-arrow-up" aria-hidden="true"></i></button>
    </div>
    <script type="text/javascript">
        // Tabs and Go to top. The active tab travels in a hidden field across postbacks.
        (function () {
            var bar = document.getElementById("dashTabs");
            var field = document.getElementById("<%= hfActiveTab.ClientID %>");
            var tabs = Array.prototype.slice.call(bar.querySelectorAll("[role=tab]"));
            var panels = Array.prototype.slice.call(document.querySelectorAll(".dash-tabpanel"));
            var page = document.querySelector(".dash-page");

            function scroller() {
                for (var el = page; el && el !== document.body && el !== document.documentElement; el = el.parentElement) {
                    var oy = getComputedStyle(el).overflowY;
                    if ((oy === "auto" || oy === "scroll") && el.scrollHeight > el.clientHeight) { return el; }
                }
                return window;
            }
            function scrollPos() { var s = scroller(); return s === window ? (window.pageYOffset || document.documentElement.scrollTop) : s.scrollTop; }
            window.dashScrollBy = function (dy) { var s = scroller(); if (s === window) { window.scrollBy(0, dy); } else { s.scrollTop += dy; } };
            window.dashTabsHeight = function () { return bar.offsetHeight; };

            function select(key, focus) {
                var current = null;
                tabs.forEach(function (t) { if (t.getAttribute("data-tab") === key) { current = t; } });
                current = current || tabs[0];
                key = current ? current.getAttribute("data-tab") : "overview";
                if (current) { field.value = key; }
                tabs.forEach(function (t) {
                    var on = t === current;
                    t.setAttribute("aria-selected", on ? "true" : "false");
                    t.tabIndex = on ? 0 : -1;
                });
                panels.forEach(function (p) {
                    var id = p.getAttribute("data-panel");
                    p.hidden = id !== key;
                    if (tabs.length) {
                        p.setAttribute("role", "tabpanel");
                        p.setAttribute("aria-labelledby", "dash-tab-" + id);
                    }
                });
                if (focus && current) { current.focus(); }
                if (window.dashDrawCharts) { window.dashDrawCharts(); }
            }
            panels.forEach(function (p) {
                var first = p.querySelector(".dash-card, h4.dash-area-title");
                if (first && first.classList.contains("dash-area-title")) { first.classList.add("dash-area-first"); }
            });
            function switchTo(i, focus) {
                var anchor = document.querySelector(".dash-filter-card");
                var stuck = anchor.getBoundingClientRect().bottom < 0;
                select(tabs[i].getAttribute("data-tab"), focus);
                if (stuck) { window.dashScrollBy(anchor.getBoundingClientRect().bottom - 12); }
            }
            tabs.forEach(function (t, i) {
                t.addEventListener("click", function () { switchTo(i, false); });
                t.addEventListener("keydown", function (e) {
                    var n = tabs.length, next = -1;
                    if (e.key === "ArrowRight" || e.key === "Right") { next = (i + 1) % n; }
                    else if (e.key === "ArrowLeft" || e.key === "Left") { next = (i - 1 + n) % n; }
                    else if (e.key === "Home") { next = 0; }
                    else if (e.key === "End") { next = n - 1; }
                    if (next < 0) { return; }
                    e.preventDefault();
                    switchTo(next, true);
                });
            });
            select(field.value, false);

            // Grid headers sit in tbody. Move them to thead only while printing so they repeat on each page.
            window.addEventListener("beforeprint", function () {
                Array.prototype.forEach.call(document.querySelectorAll("table.gvDash:not(.dash-flow-table)"), function (g) {
                    var row = g.rows[0];
                    if (!g.tHead && row && row.cells[0] && row.cells[0].tagName === "TH") { g.createTHead().appendChild(row); }
                });
            });
            window.addEventListener("afterprint", function () {
                Array.prototype.forEach.call(document.querySelectorAll("table.gvDash > thead"), function (h) {
                    var body = h.parentNode.tBodies[0];
                    if (body) { body.insertBefore(h.rows[0], body.firstChild); h.parentNode.removeChild(h); }
                });
            });

            var up = document.getElementById("dashTop");
            document.body.appendChild(up);
            function update() {
                up.hidden = scrollPos() < 300;
                if (up.hidden) { return; }
                var footer = document.querySelector("footer"), lift = 0;
                if (footer) {
                    var r = footer.getBoundingClientRect();
                    if (r.height && r.top < window.innerHeight) { lift = window.innerHeight - r.top; }
                }
                up.style.bottom = (Math.max(lift, 0) + 20) + "px";
            }
            up.addEventListener("click", function () {
                var s = scroller();
                var smooth = !(window.matchMedia && window.matchMedia("(prefers-reduced-motion: reduce)").matches);
                s.scrollTo({ top: 0, behavior: smooth ? "smooth" : "auto" });
            });
            document.addEventListener("scroll", update, { passive: true, capture: true });
            window.addEventListener("resize", update);
            update();
        })();
    </script>
    <script type="text/javascript">
        (function () {
            function parseHidden(id) {
                var el = document.getElementById(id);
                if (!el || !el.value) { return null; }
                try { return JSON.parse(el.value); } catch (e) { return null; }
            }
            var drawn = false;
            var configs = {};
            function makeChart(ctx, config) {
                configs[ctx.canvas.id] = JSON.stringify(config);
                return new Chart(ctx, config);
            }
            // Draws a separate copy for the PDF so the on-screen chart is untouched.
            // Bar charts are drawn sideways in the PDF so long labels are not clipped.
            window.dashChartBars = function (id) {
                var config = configs[id] ? JSON.parse(configs[id]) : null;
                return config && config.type === "bar" ? config.data.labels.length : 0;
            };
            window.dashChartImage = function (id, width, height) {
                if (!configs[id]) { return null; }
                var config = JSON.parse(configs[id]);
                config.options.responsive = false;
                config.options.animation = false;
                config.options.legend = { display: false };
                config.options.tooltips = { enabled: false };
                if (config.type === "bar") {
                    var scales = config.options.scales;
                    config.type = "horizontalBar";
                    scales.yAxes[0].ticks.maxTicksLimit = 6;
                    config.options.scales = { xAxes: scales.yAxes, yAxes: [{ gridLines: { display: false }, ticks: { autoSkip: false } }] };
                    config.data.labels = config.data.labels.map(function (l) {
                        l = String(l);
                        return l.length > 28 ? l.substring(0, 26) + "..." : l;
                    });
                }
                if (config.type === "line") {
                    config.data.datasets.forEach(function (d) { d.pointRadius = 2; d.borderWidth = 2; });
                }
                var host = document.createElement("div");
                host.style.cssText = "position:fixed;left:-10000px;top:0;width:" + width + "px;height:" + height + "px;";
                var canvas = document.createElement("canvas");
                canvas.width = width;
                canvas.height = height;
                host.appendChild(canvas);
                document.body.appendChild(host);
                var chart = null, original = Chart.helpers.retinaScale;
                try {
                    Chart.helpers.retinaScale = function (c) {
                        canvas.width = width * 2;
                        canvas.height = height * 2;
                        c.ctx.scale(2, 2);
                    };
                    chart = new Chart(canvas.getContext("2d"), config);
                    var out = document.createElement("canvas");
                    out.width = canvas.width;
                    out.height = canvas.height;
                    var octx = out.getContext("2d");
                    octx.fillStyle = "#ffffff";
                    octx.fillRect(0, 0, out.width, out.height);
                    octx.drawImage(canvas, 0, 0);
                    // JPEG: the bundled pdfmake 0.1.20 can fail while compressing PNG data.
                    return out.toDataURL("image/jpeg", 0.92);
                } finally {
                    Chart.helpers.retinaScale = original;
                    if (chart) { chart.destroy(); }
                    document.body.removeChild(host);
                }
            };
            // Charts are built once their tab is visible so they get a real size.
            function draw() {
                if (drawn || typeof Chart === "undefined") { return; }
                var host = document.getElementById("dash-panel-insights");
                if (host && host.hidden) { return; }
                drawn = true;
                var days = parseHidden("<%= hfVolumeByDay.ClientID %>");
                var types = parseHidden("<%= hfVolumeByType.ClientID %>");
                var prios = parseHidden("<%= hfVolumeByPriority.ClientID %>");
                var cats = parseHidden("<%= hfVolumeByCategory.ClientID %>");
                var groups = parseHidden("<%= hfVolumeByGroup.ClientID %>");
                var branches = parseHidden("<%= hfVolumeByBranch.ClientID %>");
                var scopedCats = parseHidden("<%= hfScopedVolumeByCategory.ClientID %>");
                var dayCanvas = document.getElementById("chartVolumeByDay");
                if (days && dayCanvas) {
                    makeChart(dayCanvas.getContext("2d"), {
                        type: "line",
                        data: {
                            labels: days.labels,
                            datasets: [
                                { label: "Created", data: days.created, borderColor: "#2563eb", fill: false, lineTension: 0 },
                                { label: "Resolved", data: days.resolved, borderColor: "#7c3aed", fill: false, lineTension: 0 },
                                { label: "Closed", data: days.closed, borderColor: "#64748b", fill: false, lineTension: 0 }
                            ]
                        },
                        options: { responsive: true, maintainAspectRatio: false, scales: gridScales() }
                    });
                }
                var typeCanvas = document.getElementById("chartVolumeByType");
                if (types && typeCanvas) {
                    var typeColors = ["#2563eb", "#0891b2", "#d97706", "#dc2626", "#7c3aed"];
                    var typeLegend = document.getElementById("legendVolumeByType");
                    for (var i = 0; typeLegend && i < types.labels.length; i++) {
                        var item = document.createElement("span");
                        var swatch = document.createElement("i");
                        swatch.style.background = typeColors[i % typeColors.length];
                        item.appendChild(swatch);
                        item.appendChild(document.createTextNode(types.labels[i]));
                        typeLegend.appendChild(item);
                    }
                    makeChart(typeCanvas.getContext("2d"), {
                        type: "doughnut",
                        data: { labels: types.labels, datasets: [{ data: types.counts, backgroundColor: ["#2563eb", "#0891b2", "#d97706", "#dc2626", "#7c3aed"] }] },
                        options: { responsive: true, maintainAspectRatio: false }
                    });
                }
                var prioCanvas = document.getElementById("chartVolumeByPriority");
                if (prios && prioCanvas) {
                    makeChart(prioCanvas.getContext("2d"), {
                        type: "bar",
                        data: { labels: prios.labels, datasets: [{ label: "Tickets", data: prios.counts, backgroundColor: "#2563eb" }] },
                        options: { responsive: true, maintainAspectRatio: false, legend: { display: false }, scales: gridScales() }
                    });
                }
                drawBar("chartVolumeByCategory", cats);
                drawBar("chartVolumeByGroup", groups);
                drawBar("chartVolumeByBranch", branches);
                drawBar("chartScopedVolumeByCategory", scopedCats);
            }
            function drawBar(canvasId, payload) {
                var canvas = document.getElementById(canvasId);
                if (!payload || !canvas) { return; }
                makeChart(canvas.getContext("2d"), {
                    type: "bar",
                    data: { labels: payload.labels, datasets: [{ label: "Tickets", data: payload.counts, backgroundColor: "#0f766e" }] },
                    options: { responsive: true, maintainAspectRatio: false, legend: { display: false }, scales: gridScales() }
                });
            }
            // Chart.js v2 scale options. On bar charts the vertical lines fall between categories.
            function gridScales() {
                return {
                    xAxes: [{ gridLines: { display: true, drawOnChartArea: true, color: "rgba(100, 116, 139, 0.16)", zeroLineColor: "rgba(100, 116, 139, 0.3)" } }],
                    yAxes: [{ ticks: { beginAtZero: true }, gridLines: { display: true, drawOnChartArea: true, color: "rgba(100, 116, 139, 0.16)", zeroLineColor: "rgba(100, 116, 139, 0.3)" } }]
                };
            }
            window.addEventListener("load", function () { window.dashDrawCharts = draw; draw(); });
            // Redraw charts at the widths used by the print layout, then restore them.
            function sizeCharts(forPrint) {
                if (!drawn || !Chart.instances) { return; }
                Object.keys(Chart.instances).forEach(function (key) {
                    var chart = Chart.instances[key], canvas = chart.canvas || (chart.chart && chart.chart.canvas);
                    var wrap = canvas && canvas.parentNode;
                    if (!wrap || !wrap.classList.contains("dash-chart-wrap")) { return; }
                    var trend = canvas.id === "chartVolumeByDay";
                    wrap.style.width = forPrint ? (trend ? "590px" : "464px") : "";
                    wrap.style.height = forPrint ? (trend ? "280px" : "200px") : "";
                    chart.resize();
                    chart.update(0);
                });
            }
            window.addEventListener("beforeprint", function () { sizeCharts(true); });
            window.addEventListener("afterprint", function () { sizeCharts(false); });
        })();
    </script>
    <script type="text/javascript">
        // Company snapshot cards. The server re-checks the metric and access.
        (function () {
            var request = document.getElementById("<%= hfSnapshotRequest.ClientID %>");
            var selected = document.getElementById("<%= hfSnapshotSelected.ClientID %>").value;
            var grid = document.getElementById("dash-attention");
            var cards = document.querySelectorAll(".dash-tile-btn[data-metric]");
            for (var i = 0; i < cards.length; i++) {
                cards[i].setAttribute("aria-pressed", cards[i].getAttribute("data-metric") === selected ? "true" : "false");
                cards[i].setAttribute("aria-controls", "dash-attention");
                cards[i].addEventListener("click", function () {
                    request.value = this.getAttribute("data-metric");
                    __doPostBack("<%= lnkSelectSnapshot.UniqueID %>", "");
                });
            }
            if (selected) {
                document.getElementById("dashAttentionDefault").style.display = "none";
                grid.querySelector("h4").setAttribute("data-info", "snapshotDrill");
                var layout = grid.querySelector(".dash-attention-layout");
                if (!layout.firstElementChild.querySelector("table")) {
                    layout.firstElementChild.style.display = "none";
                    layout.classList.add("dash-attention-single");
                }
                var cells = grid.querySelectorAll("td.dash-sla-cell");
                for (var c = 0; c < cells.length; c++) {
                    var state = cells[c].textContent.trim().toLowerCase();
                    if (state === "met") { cells[c].classList.add("dash-sla-met"); }
                    else if (state === "breached") { cells[c].classList.add("dash-sla-bad"); }
                    else if (state === "warning") { cells[c].classList.add("dash-sla-warn"); }
                }
            }
            window.addEventListener("load", function () {
                if (!window.dashFocusGrid) { return; }
                grid.focus({ preventScroll: true });
                var top = grid.getBoundingClientRect().top;
                var room = Math.min(420, window.innerHeight * 0.6);
                var offset = window.dashTabsHeight();
                if (top < offset) { window.dashScrollBy(top - offset - 12); }
                else if (top > window.innerHeight - room) { window.dashScrollBy(top - (window.innerHeight - room)); }
            });
        })();
    </script>
    <script type="text/javascript">
        // Panel help. Wording follows TicketDashboardService and DashboardMetricRules.
        (function () {
            var companyView = !!document.getElementById("<%= pnlOps.ClientID %>");
            var company = "Company-wide. Changing Scope does not change it.";
            var scoped = "Follows the selected Scope. Counts tickets currently assigned to people in that scope. Unassigned tickets are left out.";
            var openDef = "Tickets still being worked on. Resolved, Closed, Cancelled, and Rejected tickets are excluded.";
            var mixed = "Mixed. The current counts below ignore the selected dates. The period counts use only the selected dates.";
            var now = "Current snapshot. The selected dates do not limit it.";
            var period = "Limited to the selected period.";
            var slaOpen = "Resolution SLA timers on open tickets that are still running and are marked Warning or Breached.";
            var slaPct = "Of the resolution SLA timers that stopped in the selected period, the percentage that did not breach. A dash means none stopped.";
            var periodCounts = "Tickets whose created, resolved, or closed date falls in the selected period.";
            var agingDef = "Calendar days from the date the ticket was created until today. 0-1 day: created today. 1-3 days: 1 or 2 days ago. 3-7 days: 3 to 6 days ago. 7+ days: 7 or more days ago.";
            var companyRows = [
                ["Coverage", company],
                ["Timing", mixed],
                ["Current counts", "Open, Unassigned, Pending approval, In progress, On hold, SLA warning, SLA breached, and Resolved awaiting close."],
                ["Period counts", "Created, Resolved, and Closed in period, plus Resolution SLA."],
                ["Open", openDef + " Ticket Queue All Open can be higher because it can still include Resolved tickets."],
                ["Unassigned", "Every open ticket in the company with no assignee, except Master Data requests. Those are completed by the approval route and show No agent required. Ticket Queue Unassigned covers only your own mapped and group queues, so the two can differ."],
                ["Pending approval", "Open tickets whose current status is Pending Approval. The Approvals panel counts individual approval requests instead."],
                ["Resolved awaiting close", "Tickets whose current status is Resolved."],
                ["Created, Resolved, Closed", periodCounts],
                ["SLA warning and breached", slaOpen],
                ["Resolution SLA", slaPct]
            ];
            var scopedRows = [
                ["Coverage", scoped],
                ["Timing", mixed],
                ["Current counts", "Open, Pending approval, In progress, On hold, SLA warning, SLA breached, and Resolved awaiting close."],
                ["Period counts", "Created, Resolved, and Closed in period, plus Resolution SLA."],
                ["Open", openDef],
                ["Pending approval", "Open tickets whose current status is Pending Approval."],
                ["Resolved awaiting close", "Tickets whose current status is Resolved."],
                ["Created, Resolved, Closed", periodCounts],
                ["SLA warning and breached", slaOpen],
                ["Resolution SLA", slaPct]
            ];
            function volume(what, isScoped, extra) {
                var rows = [
                    ["Coverage", isScoped ? scoped : company],
                    ["Timing", period],
                    ["Tickets counted", "Each ticket created, resolved, or closed in the selected period, counted once."],
                    ["Why the total can exceed Created in period", "Older tickets created before the period are included when they were resolved or closed during it."],
                    ["Share %", "The row's tickets as a percentage of this table's total."]
                ];
                if (extra) { rows.push(extra); }
                return { what: what, rows: rows };
            }
            var help = {
                filters: { what: "Choose the dates, scope, and tickets used on every tab, then select Apply.", rows: [
                    ["From and To", "Both dates are included. The default starts 30 days ago and the longest range is 366 days. These dates limit period figures only. Current figures such as Open and aging ignore them."],
                    ["Scope", "Self is you. Reportee is you and your reporting tree. Region and Department are people in your company who currently share your region or department. You see only the scopes available to you."],
                    ["Coverage", "Scope changes the scoped panels and Agent performance. Company panels stay company-wide."],
                    ["Other filters", "Request type, Priority, Home branch, Parent category, and Support group narrow the tickets in every panel. Each of those lists can take more than one value. Select All checks every item. Clear leaves the list empty, which means All. Apply after changing a list."],
                    ["Home branch", "Lists only branches that are enrolled and active for your company in Company Branches. All branches still includes tickets from every branch."],
                    ["Apply and Reset filters", "Both keep you on the current tab. Reset filters restores the default dates and scope, clears every filter, and closes any open selection."],
                    ["Export to Excel", "Downloads one workbook with a sheet for each section on every tab, using the filters you last applied. It includes the full Needs attention list and every row of any open selection. Changes you have not applied are ignored."],
                    ["Export to PDF", "Downloads the current tab as a PDF, with its charts, the filters you last applied, and the time it was generated. It includes only the rows shown on screen and says when a list is partial. Use Show all on Needs attention first to include more, or Export to Excel for every row. Changes you have not applied are ignored."]
                ] },
                company: { what: "A summary of workload across your company. Select any card to list the tickets behind it in the grid below.", rows: [
                    ["Using the cards", "Click a card, or Tab to it and press Enter or Space. Select the same card again or use Clear to return to Needs attention. The list uses the filters you last applied."]
                ].concat(companyRows) },
                snapshotDrill: { what: "The tickets behind the selected Company snapshot card, newest first. Clear returns to Needs attention.", rows: [
                    ["Coverage", company + " Your applied filters are kept."],
                    ["Timing", "Current workload cards ignore the selected dates. Period activity cards use only the selected dates."],
                    ["Tickets counted", "Exactly what the card counts. This can include tickets that are not on the Needs attention list."],
                    ["Resolution SLA", "Every resolution SLA timer in the calculation. Met means it did not breach. Breached means it did."],
                    ["SLA cards", "Each SLA timer is one row. If a ticket has more than one matching timer, the heading counts timers."],
                    ["Summary", "Counts for the whole selection, split by status, priority, or SLA outcome."],
                    ["List size", "15 rows per page. Use Previous and Next to see every row."],
                    ["Ticket links", "A ticket number is a link only when you already have permission to view that ticket."]
                ] },
                companyCounts: { what: "The same figures as Company snapshot, listed in one table.", rows: companyRows },
                scoped: { what: "A summary of work assigned to people in the selected scope.", rows: scopedRows },
                scopedCounts: { what: "The same figures as Scoped snapshot, listed in one table.", rows: scopedRows },
                attention: { what: "Open tickets that may need action, newest first." + (companyView ? " Select a Company snapshot card to replace this list with that card's tickets." : ""), rows: [
                    ["Coverage", companyView ? company : "Follows the selected Scope. Counts tickets currently assigned to people in that scope."],
                    ["Timing", "Current snapshot. Only the Reopened reason depends on the selected period."],
                    ["Tickets counted", openDef + " A ticket appears when at least one reason applies."],
                    ["Reasons", (companyView ? "Unassigned: no assignee. Pending approval: current status is Pending Approval. " : "") + "SLA warning or SLA breached: the running resolution SLA timer is in that state. Reopened: moved from Resolved back to In Progress during the period. Aging 7+ days: created 7 or more calendar days ago."],
                    ["Share %", "Tickets with that reason as a percentage of all tickets in this list. One ticket can have several reasons, so shares can add up to more than 100%."],
                    ["List size", "The 15 newest tickets show first. Use Show all for the rest. The list holds at most the 150 newest tickets."],
                    ["Ticket links", "A ticket number is a link only when you already have permission to view that ticket."]
                ] },
                agents: { what: "A scorecard for each agent in the selected scope, with totals for the scope. Select an agent name to see their tickets.", rows: [
                    ["Coverage", scoped],
                    ["Who is listed", "Active ITSM agents and active support group members in the scope, plus anyone in the scope assigned a ticket created, resolved, or closed in the period."],
                    ["Current counts", "Open, SLA warning, SLA breached, and aging. These ignore the selected dates."],
                    ["Period counts", "Resolved, Closed, Reopens, SLA %, TAT, and CSAT use the selected period."],
                    ["Open", openDef],
                    ["Reopens", "Tickets moved from Resolved back to In Progress during the period. Each ticket counts once."],
                    ["SLA %", slaPct],
                    ["SLA warning and breached", slaOpen],
                    ["Res TAT h", "Average business hours from In Progress to Resolved, for tickets resolved in the period."],
                    ["Cls TAT h", "Average business hours from first assignment to Closed, for tickets closed in the period."],
                    ["TAT rules", "Both use the SLA working calendar and leave out time in configured pause statuses. Tickets that cannot be measured are left out. A dash means there is no value."],
                    ["CSAT", "Average satisfaction score on tickets closed in the period. No responses means no score was recorded."],
                    ["Aging", agingDef]
                ] },
                drill: { what: "Tickets currently assigned to the selected agent, newest first.", rows: [
                    ["Coverage", "Only this agent, within the selected scope."],
                    ["Timing", "Mixed. Tickets created, resolved, or closed in the selected period, plus any ticket not yet finished, whatever its date. This can include older Resolved tickets."],
                    ["Share %", "Tickets in that status as a percentage of this list."],
                    ["SLA", "State of the resolution SLA timer that is still running. A dash means there is none."],
                    ["Aging", "Calendar days since the ticket was created. A dash means the ticket is no longer open."]
                ] },
                aging: { what: "How long open tickets have been waiting.", rows: [
                    ["Coverage", company], ["Timing", now], ["Tickets counted", openDef + " The total matches Open."], ["Buckets", agingDef]
                ] },
                scopedAging: { what: "How long open tickets in the selected scope have been waiting.", rows: [
                    ["Coverage", scoped], ["Timing", now], ["Tickets counted", openDef + " The total matches scoped Open."], ["Buckets", agingDef]
                ] },
                approvals: { what: "Approval requests waiting for a decision and decisions made in the period.", rows: [
                    ["Coverage", company],
                    ["What is counted", "Individual approval requests. One ticket can have more than one, so Pending approval rows can differ from the Pending approval tile, which counts tickets. Superseded requests are excluded."],
                    ["Pending approval rows", "Current snapshot of requests still Pending."],
                    ["Average pending age", "Average clock hours, including nights and weekends, since each pending request was created."],
                    ["Approved and Rejected in period", "Requests approved or rejected during the selected period."],
                    ["By level", "The pending requests split by approval level."]
                ] },
                trend: { what: "Daily number of tickets created, resolved, and closed.", rows: [
                    ["Coverage", company],
                    ["Timing", period + " Days with no activity show zero."],
                    ["Tickets counted", "Each count uses that ticket's created, resolved, or closed date. One ticket can appear in more than one series."],
                    ["Total", "The last row of the daily table matches Created, Resolved, and Closed in period."]
                ] },
                bType: volume("Tickets split by request type."),
                bPriority: volume("Tickets split by priority."),
                bImpact: volume("Tickets split by impact."),
                bCategory: volume("Tickets split by parent category."),
                bGroup: volume("Tickets split by support group.", false, ["No support group", "Tickets without a support group."]),
                bSub: volume("Tickets split by the category under the parent category."),
                bBranch: volume("Tickets split by the home branch recorded on the ticket.", false, ["Branches shown", "Includes branches that are not enrolled for your company, so this table can list branches missing from the Home branch filter."]),
                bService: volume("Tickets split by the service branch recorded on the ticket.", false, ["No service branch", "Tickets without a known service branch."]),
                bStatus: volume("Tickets split by their current status.", false, ["Compared with the snapshot", "This table covers only tickets active in the period, so its Pending Approval row can differ from the Pending approval tile."]),
                sCategory: volume("Tickets in the selected scope split by parent category.", true),
                sGroup: volume("Tickets in the selected scope split by support group.", true, ["No support group", "Tickets without a support group."]),
                sBranch: volume("Tickets in the selected scope split by the home branch recorded on the ticket.", true, ["Branches shown", "Includes branches that are not enrolled for your company, so this table can list branches missing from the Home branch filter."])
            };

            var pop = document.createElement("div");
            pop.id = "dashInfoPop";
            pop.className = "dash-pop";
            pop.setAttribute("role", "tooltip");
            pop.hidden = true;
            document.body.appendChild(pop);
            var active = null, pinned = false, timer = null, pointerDown = false;

            function add(parent, tag, text, cls) {
                var el = document.createElement(tag);
                el.textContent = text;
                if (cls) { el.className = cls; }
                parent.appendChild(el);
                return el;
            }
            function place() {
                if (!active) { return; }
                var gap = 8, edge = 12;
                var vw = document.documentElement.clientWidth, vh = window.innerHeight;
                var r = active.getBoundingClientRect();
                if (r.bottom < 0 || r.top > vh) { close(); return; }
                pop.style.maxHeight = "";
                var w = pop.offsetWidth, h = pop.offsetHeight;
                var below = vh - r.bottom - gap - edge, above = r.top - gap - edge;
                var left = r.left - 12, top;
                if (h <= below) { top = r.bottom + gap; }
                else if (h <= above) { top = r.top - gap - h; }
                else if (vw - r.right - gap - edge >= w) { left = r.right + gap; top = r.top; }
                else if (r.left - gap - edge >= w) { left = r.left - gap - w; top = r.top; }
                else {
                    h = Math.max(120, Math.max(below, above));
                    pop.style.maxHeight = h + "px";
                    h = pop.offsetHeight;
                    top = below >= above ? r.bottom + gap : r.top - gap - h;
                }
                pop.style.left = Math.max(edge, Math.min(left, vw - w - edge)) + "px";
                pop.style.top = Math.max(edge, Math.min(top, vh - h - edge)) + "px";
            }
            function open(btn) {
                clearTimeout(timer);
                if (active === btn) { return; }
                close();
                var info = help[btn.getAttribute("data-help")];
                pop.innerHTML = "";
                add(pop, "div", btn.getAttribute("data-title"), "dash-pop-title");
                add(pop, "p", info.what);
                var dl = add(pop, "dl", "");
                for (var i = 0; i < info.rows.length; i++) {
                    add(dl, "dt", info.rows[i][0]);
                    add(dl, "dd", info.rows[i][1]);
                }
                active = btn;
                btn.setAttribute("aria-expanded", "true");
                btn.setAttribute("aria-describedby", pop.id);
                pop.hidden = false;
                pop.scrollTop = 0;
                place();
            }
            function close() {
                clearTimeout(timer);
                if (active) {
                    active.setAttribute("aria-expanded", "false");
                    active.removeAttribute("aria-describedby");
                }
                active = null;
                pinned = false;
                pop.hidden = true;
            }
            function later(btn) {
                clearTimeout(timer);
                timer = setTimeout(function () { if (active === btn && !pinned) { close(); } }, 200);
            }
            function bind(heading) {
                var key = heading.getAttribute("data-info");
                if (!help[key]) { return; }
                var keep = heading.querySelector("[data-keep]");
                if (keep) { heading.removeChild(keep); }
                var label = document.createElement("span");
                while (heading.firstChild) { label.appendChild(heading.firstChild); }
                heading.appendChild(label);
                var title = (label.textContent || "").replace(/\s+/g, " ").trim();
                var btn = document.createElement("button");
                btn.type = "button";
                btn.className = "dash-info";
                btn.setAttribute("data-help", key);
                btn.setAttribute("data-title", title);
                btn.setAttribute("aria-label", "About " + title);
                btn.setAttribute("aria-expanded", "false");
                btn.innerHTML = '<i class="fa fa-info-circle" aria-hidden="true"></i>';
                heading.appendChild(btn);
                if (keep) { heading.appendChild(keep); }
                btn.addEventListener("pointerenter", function (e) {
                    if (e.pointerType === "mouse" && !pinned) { open(btn); }
                });
                btn.addEventListener("pointerleave", function (e) {
                    if (e.pointerType === "mouse") { later(btn); }
                });
                btn.addEventListener("pointerdown", function () { pointerDown = true; });
                btn.addEventListener("pointerup", function () { setTimeout(function () { pointerDown = false; }, 0); });
                btn.addEventListener("pointercancel", function () { pointerDown = false; });
                btn.addEventListener("focus", function () { if (!pointerDown) { open(btn); } });
                btn.addEventListener("blur", function () { if (active === btn && !pinned) { close(); } });
                btn.addEventListener("click", function (e) {
                    e.preventDefault();
                    e.stopPropagation();
                    if (active === btn && pinned) { close(); return; }
                    open(btn);
                    pinned = true;
                });
            }
            var headings = document.querySelectorAll(".dash-page [data-info]");
            for (var i = 0; i < headings.length; i++) { bind(headings[i]); }
            pop.addEventListener("pointerenter", function () { clearTimeout(timer); });
            pop.addEventListener("pointerleave", function (e) {
                if (e.pointerType === "mouse" && active) { later(active); }
            });
            document.addEventListener("click", function (e) {
                if (active && !pop.contains(e.target) && !active.contains(e.target)) { close(); }
            });
            document.addEventListener("keydown", function (e) {
                if (active && (e.key === "Escape" || e.key === "Esc")) { close(); }
            });
            window.addEventListener("scroll", place, { passive: true });
            window.addEventListener("resize", place);
        })();
    </script>
    <script type="text/javascript">
        // Export to PDF. Builds the active tab with the bundled pdfmake library.
        // Reads the page only; nothing on screen is moved or restyled.
        (function () {
            var button = document.getElementById("dashPrint");
            if (!button) { return; }
            var errorBox = document.getElementById("dashPdfError");
            var label = button.querySelector("span");
            var libBase = "<%= ResolveUrl("~/Resources/pdfmake/build/") %>";
            // Values the server applied for the figures on screen, in FilterLists order after the two dates.
            var applied = <%= new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(ViewState["AppliedFilters"] as string[]) %>;
            var controls = ["<%= txtPeriodFrom.ClientID %>", "<%= txtPeriodTo.ClientID %>", "<%= ddlScope.ClientID %>",
                "<%= ddlRequestType.ClientID %>", "<%= ddlPriority.ClientID %>", "<%= ddlBranch.ClientID %>",
                "<%= ddlCategory.ClientID %>", "<%= ddlSupportGroup.ClientID %>"];
            var names = ["From", "To", "Scope", "Request type", "Priority", "Home branch", "Parent category", "Support group"];
            var months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
            var MARGIN = 28, GAP = 14, LINE = 0.5;
            var INK = "#1f2937", MUTED = "#475569", HEAD = "#dfe8f5", HEADINK = "#0f2a4d", RULE = "#d5dde8";
            var busy = false;
            var meter = document.createElement("canvas").getContext("2d");

            function list(nodes) { return Array.prototype.slice.call(nodes); }
            function has(el, cls) { return el.classList && el.classList.contains(cls); }
            function text(el) {
                if (!el) { return ""; }
                var copy = el.cloneNode(true);
                list(copy.querySelectorAll(".dash-info, .dash-clear, .dash-page-btn")).forEach(function (n) { n.parentNode.removeChild(n); });
                return (copy.textContent || "").replace(/\s+/g, " ").trim();
            }
            function pad(n) { return (n < 10 ? "0" : "") + n; }
            function niceDate(v) {
                var m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(v || "");
                return m ? m[3] + "-" + months[+m[2] - 1] + "-" + m[1] : (v || "-");
            }
            function hex(color) {
                var m = /rgba?\((\d+),\s*(\d+),\s*(\d+)/.exec(color || "");
                return m ? "#" + [m[1], m[2], m[3]].map(function (x) { return ("0" + (+x).toString(16)).slice(-2); }).join("") : "#64748b";
            }
            function measure(s, size, bold) {
                meter.font = (bold ? "bold " : "") + "100px Arial, Helvetica, sans-serif";
                return meter.measureText(s).width * size / 100 * 1.04;
            }
            function lineCount(s, width, size, bold) {
                var words = String(s).split(" "), lines = 1, cur = "";
                words.forEach(function (w) {
                    var next = cur ? cur + " " + w : w;
                    if (cur && measure(next, size, bold) > width) { lines++; cur = w; } else { cur = next; }
                    var over = measure(cur, size, bold) / Math.max(width, 1);
                    if (over > 1) { lines += Math.floor(over); }
                });
                return lines;
            }
            function lineH(size) { return size * 1.2; }
            // Break very long unbroken strings so they cannot push a table off the page.
            function soften(s) { return s.replace(/\S{28,}/g, function (w) { return w.replace(/(\S{20})/g, "$1 "); }); }

            function layout(px, py, color) {
                return {
                    hLineWidth: function () { return LINE; }, vLineWidth: function () { return LINE; },
                    hLineColor: function () { return color || RULE; }, vLineColor: function () { return color || RULE; },
                    paddingLeft: function () { return px; }, paddingRight: function () { return px; },
                    paddingTop: function () { return py; }, paddingBottom: function () { return py; }
                };
            }
            function bare() {
                var zero = function () { return 0; };
                return { hLineWidth: zero, vLineWidth: zero, paddingLeft: zero, paddingRight: zero, paddingTop: zero, paddingBottom: zero };
            }
            function inner(width, cols, px) { return width - cols * px * 2 - (cols + 1) * LINE - 0.5; }
            // This pdfmake version has no unbreakable flag, so a one-row table keeps a block together.
            function keep(nodes, width) {
                return { table: { widths: [width], dontBreakRows: true, body: [[{ stack: nodes }]] }, layout: bare() };
            }
            function para(s, width, o) {
                o = o || {};
                var size = o.size || 9, after = o.after === undefined ? 5 : o.after;
                return {
                    node: { text: s, fontSize: size, bold: !!o.bold, color: o.color || INK, margin: [0, 0, 0, after] },
                    h: lineCount(s, width, size, o.bold) * lineH(size) + after
                };
            }
            function title(s, width) {
                return {
                    node: { table: { widths: [inner(width, 1, 6)], body: [[{ text: s, bold: true, fontSize: 10.5, color: "#0f172a", fillColor: "#eef2f8" }]] }, layout: layout(6, 4), margin: [0, 0, 0, 6] },
                    h: lineCount(s, inner(width, 1, 6), 10.5, true) * lineH(10.5) + 15, heading: s
                };
            }
            function sum(parts) { return parts.reduce(function (a, p) { return a + p.h; }, 0); }
            function nodesOf(parts) { return parts.map(function (p) { return p.node; }); }

            function readGrid(g) {
                var rows = list(g.rows);
                if (!rows.length || rows[0].cells[0].tagName !== "TH") { return { empty: text(g) }; }
                return {
                    head: list(rows[0].cells).map(function (c) { return { t: text(c), num: has(c, "dash-count") }; }),
                    rows: rows.slice(1).map(function (r) {
                        return list(r.cells).map(function (c) {
                            var color = has(c, "dash-sla-met") ? "#047857" : has(c, "dash-sla-bad") ? "#b91c1c" : has(c, "dash-sla-warn") ? "#b45309" : null;
                            return { t: soften(text(c)), color: color };
                        });
                    })
                };
            }
            function colWidths(grid, avail, size) {
                var wide = grid.head.length > 6;
                var mins = [], maxs = [], dates = [];
                grid.head.forEach(function (h, i) {
                    var longest = 0, full = measure(h.t, size, true);
                    (wide || i === 0 ? h.t.split(" ") : [h.t]).forEach(function (w) { longest = Math.max(longest, measure(w, size, true)); });
                    if (!wide && i > 0) { longest = full; }
                    var dated = false;
                    grid.rows.forEach(function (r) {
                        var t = r[i].t;
                        full = Math.max(full, measure(t, size, !!r[i].color));
                        if (/^\d{2}-[A-Za-z]{3}-\d{4}( \d{2}:\d{2})?$/.test(t)) { dated = true; }
                        var pieces = (h.num && !/\s/.test(t)) || h.t === "Ticket" || h.t === "Code" || h.t === "Day" ? [t] : t.split(" ");
                        pieces.forEach(function (w) { longest = Math.max(longest, measure(w, size, !!r[i].color)); });
                    });
                    dates.push(dated);
                    mins.push(Math.min(longest + 2, avail * 0.4));
                    maxs.push(Math.max(full + 2, mins[i]));
                });
                var total = function (a) { return a.reduce(function (x, y) { return x + y; }, 0); };
                // Keep dates, then other short values, on one line while there is room.
                [true, false].forEach(function (pass) {
                    if (!wide) { return; }
                    var want = mins.map(function (m, i) { return (pass ? dates[i] : maxs[i] <= 110) ? maxs[i] : m; });
                    if (total(want) <= avail * (pass ? 1 : 0.85)) { mins = want; }
                });
                var minT = total(mins);
                var maxT = total(maxs);
                if (minT >= avail) { return mins.map(function (m) { return m * avail / minT; }); }
                if (maxT <= avail) {
                    var extra = avail - maxT, flex = wide ? maxT : maxs[0];
                    return maxs.map(function (m, i) { return m + (wide || i === 0 ? extra * m / flex : 0); });
                }
                var share = (avail - minT) / (maxT - minT);
                return mins.map(function (m, i) { return m + (maxs[i] - m) * share; });
            }
            // Returns a part whose build(lead) can fold leading content into the repeated header.
            function gridPart(grid, width, opts) {
                opts = opts || {};
                if (grid.empty !== undefined) { return para(grid.empty, width, { color: MUTED, after: 8 }); }
                var cols = grid.head.length, size = cols > 12 ? 7.5 : cols > 8 ? 8 : 8.5, px = cols > 8 ? 3 : 4, py = opts.tight ? 1.5 : 2.5;
                var widths = colWidths(grid, inner(width, cols, px), size);
                function rowH(cells, bold) {
                    var n = 1;
                    cells.forEach(function (c, i) { n = Math.max(n, lineCount(c.t, widths[i], size, bold)); });
                    return n * lineH(size) + py * 2 + LINE;
                }
                var h = rowH(grid.head, true) + 9;
                grid.rows.forEach(function (r) { h += rowH(r, false); });
                function build(lead, flow) {
                    var body = [], heads = 1;
                    if (lead && lead.length) {
                        var first = [{ stack: nodesOf(lead), colSpan: cols, margin: [-px, -py, -px, -py] }];
                        for (var k = 1; k < cols; k++) { first.push({}); }
                        body.push(first);
                        heads = 2;
                    }
                    body.push(grid.head.map(function (c) {
                        return { text: c.t, bold: true, color: HEADINK, fillColor: HEAD, alignment: c.num ? "right" : "left" };
                    }));
                    grid.rows.forEach(function (r, ri) {
                        var total = r[0].t === "Total" && ri === grid.rows.length - 1;
                        body.push(r.map(function (c, i) {
                            var cell = { text: c.t, alignment: grid.head[i].num ? "right" : "left" };
                            if (total) { cell.bold = true; cell.fillColor = "#f4f7fb"; }
                            if (c.color) { cell.color = c.color; cell.bold = true; }
                            return cell;
                        }));
                    });
                    var lay = layout(px, py);
                    if (heads === 2) {
                        lay.hLineWidth = function (i) { return i === 0 ? 0 : LINE; };
                        lay.vLineWidth = function () { return 0; };
                    }
                    var table = { widths: widths.slice(), body: body, dontBreakRows: true };
                    if (flow) { table.headerRows = heads; table.keepWithHeaderRows = Math.min(3, grid.rows.length); }
                    return { table: table, layout: lay, fontSize: size, margin: [0, 0, 0, 8] };
                }
                return { node: build(null, false), h: h, build: build, long: cols > 6 && grid.rows.length > 10 };
            }
            function flowGrid(grid, width, per) {
                var cols = per * 2, avail = inner(width, cols, 4), valW = 62, nameW = avail / per - valW;
                var widths = [], head = [{ text: grid.head[0].t, bold: true, color: HEADINK, fillColor: HEAD, colSpan: cols }];
                for (var i = 0; i < cols; i++) { widths.push(i % 2 ? valW : nameW); if (i) { head.push({}); } }
                var body = [head];
                for (var r = 0; r < grid.rows.length; r += per) {
                    var row = [];
                    for (var c = 0; c < per; c++) {
                        var item = grid.rows[r + c];
                        row.push({ text: item ? item[0].t : "", color: MUTED }, { text: item ? item[1].t : "", bold: true, alignment: "right" });
                    }
                    body.push(row);
                }
                return { node: { table: { widths: widths, body: body }, layout: layout(4, 2.5), fontSize: 8.5, margin: [0, 0, 0, 8] }, h: body.length * 16 + 9 };
            }
            function tiles(items, width, small) {
                var each = inner(width, items.length, 6), big = small ? 13 : 16, lines = 1;
                var cells = items.map(function (t) {
                    lines = Math.max(lines, lineCount(t.label, each, 8, t.on));
                    return { fillColor: t.on ? "#dbe8ff" : "#f6f8fb", stack: [
                        { text: t.value, bold: true, fontSize: big, color: t.color || "#0f3d6e" },
                        { text: t.label, fontSize: 8, bold: !!t.on, color: t.on ? "#1e3a8a" : MUTED, margin: [0, 2, 0, 0] }
                    ] };
                });
                return { node: { table: { widths: items.map(function () { return each / items.length; }), body: [cells] }, layout: layout(6, 5), margin: [0, 0, 0, 8] },
                    h: lineH(big) + lines * lineH(8) + 21 };
            }
            function readTiles(el) {
                var colors = { "dash-tile-open": "#1d4ed8", "dash-tile-unassigned": "#b45309", "dash-tile-pending": "#7c3aed", "dash-tile-sla": "#dc2626", "dash-tile-resolved": "#0f766e" };
                return list(el.querySelectorAll(".dash-tile")).map(function (t) {
                    var on = t.getAttribute("aria-pressed") === "true", color = null;
                    Object.keys(colors).forEach(function (k) { if (has(t, k)) { color = colors[k]; } });
                    return { value: text(t.querySelector(".dash-tile-value")), label: text(t.querySelector(".dash-tile-label")) + (on ? " (selected)" : ""), on: on, color: color };
                });
            }
            function legend(el, width) {
                var rows = [[]], used = 0;
                list(el.children).forEach(function (s) {
                    var t = text(s), w = Math.min(measure(t, 8, false) + 12, width - 11);
                    if (used + w + 11 > width && rows[rows.length - 1].length) { rows.push([]); used = 0; }
                    rows[rows.length - 1].push(
                        { width: 11, canvas: [{ type: "rect", x: 0, y: 1.5, w: 7, h: 7, color: hex(s.querySelector("i").style.backgroundColor) }] },
                        { width: w, text: t, fontSize: 8 });
                    used += w + 11;
                });
                if (!rows[0].length) { return []; }
                return [{ node: { stack: rows.map(function (r) { return { columns: r, columnGap: 0, margin: [0, 0, 0, 3] }; }), margin: [0, 0, 0, 2] }, h: rows.length * 13 + 2 }];
            }
            function chart(el, width, height) {
                var canvas = el.querySelector("canvas");
                var bars = canvas && window.dashChartBars ? window.dashChartBars(canvas.id) : 0;
                if (bars) { height = Math.max(70, Math.min(320, 26 + bars * 14)); }
                var img = canvas && window.dashChartImage ? window.dashChartImage(canvas.id, Math.round(width * 1.5), Math.round(height * 1.5)) : null;
                return img ? [{ node: { image: img, width: width, height: height, margin: [0, 0, 0, 6] }, h: height + 6 }] : [];
            }
            function partial(s, width) { return para(s + " Export to Excel includes every row.", width, { bold: true, color: "#9a3412", size: 8.5 }); }
            function sideBySide(cols, widths) {
                return { node: { columns: cols.map(function (c, i) { return { width: widths[i], stack: nodesOf(c) }; }), columnGap: GAP },
                    h: Math.max.apply(null, cols.map(sum)) };
            }

            // Converts the children of a panel into PDF parts.
            function parts(el, width, ctx) {
                var out = [];
                list(el.children).forEach(function (c) {
                    if (c.style.display === "none" || has(c, "dash-strip-dup") || has(c, "dash-attention-actions") || has(c, "dash-pager")) { return; }
                    if (c.tagName === "H4") { out.push(title(text(c), width)); }
                    else if (c.tagName === "H5") { out.push(para(text(c), width, { bold: true, color: MUTED, size: 9 })); }
                    else if (has(c, "dash-snap-head")) { out.push(para(text(c.querySelector("h5")), width, { bold: true, color: MUTED, size: 9, after: 4 })); }
                    else if (has(c, "dash-primary-tiles")) { out.push(tiles(readTiles(c), width, false)); }
                    else if (has(c, "dash-secondary-tiles")) { out.push(tiles(readTiles(c), width, true)); }
                    else if (has(c, "dash-snap-secondary")) {
                        var kids = list(c.children), a = (width - GAP) * 3 / 7, b = (width - GAP) * 4 / 7;
                        out.push(sideBySide([parts(kids[0], a, ctx), parts(kids[1], b, ctx)], [a, b]));
                    }
                    else if (has(c, "dash-strip")) {
                        out.push(tiles(list(c.children).map(function (s) {
                            var v = text(s.querySelector("strong"));
                            return { value: v, label: text(s).substring(v.length).trim() };
                        }), width, true));
                    }
                    else if (has(c, "dash-attention-count")) {
                        var nums = list(c.querySelectorAll("strong")).map(function (s) { return parseInt(text(s), 10) || 0; });
                        if (c.id === "dashAttentionDefault") {
                            ctx.queueNote = nums[1] < nums[0]
                                ? partial("Showing " + nums[1] + " of " + nums[0] + " tickets.", width)
                                : para(nums[0] + (nums[0] === 1 ? " ticket." : " tickets."), width, { size: 8.5, color: MUTED });
                        } else { out.push(para(text(c), width, { size: 8.5, color: MUTED })); }
                    }
                    else if (has(c, "dash-legend")) { out = out.concat(legend(c, width)); }
                    else if (has(c, "dash-chart-wrap")) { out = out.concat(chart(c, width, 135)); }
                    else if (has(c, "dash-trend-layout")) { out = out.concat(trend(c, width, ctx)); }
                    else if (c.tagName === "TABLE") {
                        var grid = readGrid(c);
                        if (has(c, "dash-flow-table") && grid.rows) { out.push(flowGrid(grid, width, ctx.landscape ? 3 : 2)); return; }
                        if (has(c, "dash-queue") && ctx.queueNote) { out.push(ctx.queueNote); ctx.queueNote = null; }
                        if (has(c, "dash-drill")) {
                            var range = text(document.querySelector(".dash-pager span"));
                            var m = /Showing (\d+)-(\d+) of (\d+)\. Page (\d+) of (\d+)/.exec(range);
                            if (m && +m[5] > 1) { out.push(partial("Showing " + m[1] + "-" + m[2] + " of " + m[3] + " (page " + m[4] + " of " + m[5] + ").", width)); }
                            else if (m) { out.push(para("Showing " + m[1] + "-" + m[2] + " of " + m[3] + ".", width, { size: 8.5, color: MUTED })); }
                        }
                        var narrow = grid.head && grid.head.length <= 4 && width > 400 && /gvReviewReasons|gvAgentTicketStatus/.test(c.id);
                        out.push(gridPart(grid, narrow ? 300 : width));
                    }
                    else { out = out.concat(parts(c, width, ctx)); }
                });
                return out;
            }
            function trend(el, width, ctx) {
                var left = el.children[0], right = el.children[1];
                var out = [para(text(left.querySelector("h5")), width, { bold: true, color: MUTED })];
                out = out.concat(legend(left.querySelector(".dash-legend"), width), chart(left.querySelector(".dash-chart-wrap"), width, 170));
                out.push(para(text(right.querySelector("h5")), width, { bold: true, color: MUTED }));
                var g = right.querySelector("table");
                if (!g) { return out; }
                var grid = readGrid(g);
                if (grid.rows && grid.rows.length > 12 && grid.rows.length <= 64) {
                    var half = Math.ceil(grid.rows.length / 2), w = (width - GAP) / 2;
                    out.push(sideBySide([
                        [gridPart({ head: grid.head, rows: grid.rows.slice(0, half) }, w, { tight: true })],
                        [gridPart({ head: grid.head, rows: grid.rows.slice(half) }, w, { tight: true })]
                    ], [w, w]));
                } else { out.push(gridPart(grid, width, { tight: true })); }
                return out;
            }

            function appliedFilters() {
                if (!applied || applied.length !== controls.length) { throw new Error("No applied filters"); }
                return controls.map(function (id, i) {
                    var v = applied[i] || "";
                    if (i < 2) { return niceDate(v); }
                    var el = document.getElementById(id);
                    if (i === 2) {
                        var opt = list(el.options).filter(function (o) { return o.value === v; })[0];
                        return opt ? text(opt) : (v || "-");
                    }
                    if (!v) {
                        var wrap = el.closest ? el.closest(".dash-ms") : null;
                        return wrap && wrap.getAttribute("data-all") ? wrap.getAttribute("data-all") : "All";
                    }
                    var wanted = v.split(",");
                    var labels = list(el.options).filter(function (o) { return wanted.indexOf(o.value) >= 0; }).map(function (o) { return text(o); });
                    return labels.length ? labels.join(", ") : v;
                });
            }

            function buildDoc(now) {
                var panel = list(document.querySelectorAll(".dash-tabpanel")).filter(function (p) { return !p.hidden; })[0];
                if (!panel) { throw new Error("No active tab"); }
                var tab = document.getElementById("dash-tab-" + panel.getAttribute("data-panel"));
                var tabName = text(tab) || "Overview";
                var f = appliedFilters();
                var agentHead = text(document.querySelector('[data-info="agents"]'));
                var scope = agentHead.indexOf(" - ") > 0 ? agentHead.substring(agentHead.indexOf(" - ") + 3) : f[2];
                var landscape = list(panel.querySelectorAll("table.gvDash")).some(function (g) { return g.rows[0] && g.rows[0].cells.length >= 7; });
                var W = (landscape ? 841.89 : 595.28) - MARGIN * 2, H = (landscape ? 595.28 : 841.89) - MARGIN - 34;
                var ctx = { landscape: landscape };
                var stamp = pad(now.getDate()) + "-" + months[now.getMonth()] + "-" + now.getFullYear() + " " + pad(now.getHours()) + ":" + pad(now.getMinutes());
                var docTitle = "ITSM Dashboard - " + tabName;
                function field(k, v) { return { text: [{ text: k + ": ", color: MUTED }, { text: v, bold: true }], fontSize: 8.5 }; }
                var filterRows = [];
                for (var i = 3; i < 8; i += 3) {
                    var row = [];
                    for (var j = i; j < i + 3; j++) { row.push(j < 8 ? field(names[j], f[j]) : { text: "" }); }
                    filterRows.push(row);
                }
                var content = [
                    { columns: [{ text: docTitle, bold: true, fontSize: 15, color: "#0f172a" }, { width: 150, text: "Generated " + stamp, alignment: "right", fontSize: 8.5, color: MUTED, margin: [0, 6, 0, 0] }], margin: [0, 0, 0, 6] },
                    { table: { widths: [W - 20], body: [[{ fillColor: "#f8fafc", stack: [
                        { columns: [{ width: 190, stack: [field("Period", f[0] + " to " + f[1])] }, field("Scope", scope)], margin: [0, 0, 0, 3] },
                        { table: { widths: ["*", "*", "*"], body: filterRows }, layout: { hLineWidth: function () { return 0; }, vLineWidth: function () { return 0; }, paddingLeft: function () { return 0; }, paddingRight: function () { return 6; }, paddingTop: function () { return 1; }, paddingBottom: function () { return 1; } } }
                    ] }]] }, layout: layout(9, 6), margin: [0, 0, 0, 12] }
                ];
                var message = text(document.getElementById("<%= lblMessage.ClientID %>"));
                if (message) { content.push(para(message, W, { bold: true, color: "#9a3412", after: 8 }).node); }

                var limit = H * 0.88, lead = [];
                function emit(block) {
                    var all = lead.concat(block);
                    if (sum(all) <= limit && !block.some(function (p) { return p.long; })) {
                        var kept = keep(nodesOf(all), W);
                        kept.margin = [0, 0, 0, 6];
                        content.push(kept);
                        lead = [];
                        return;
                    }
                    var heading = block[0] && block[0].heading;
                    block.forEach(function (p, idx) {
                        if (p.build) {
                            // Repeat the panel heading above a list that was separated from it.
                            if (heading && idx > 0 && !lead.some(function (l) { return l.heading; })) { lead.unshift(title(heading, W)); }
                            // Leading headings ride in the repeated header so they never sit alone at a page end.
                            if (lead.length && sum(lead) > 120) { content.push(keep(nodesOf(lead), W)); lead = []; }
                            content.push(p.build(lead, true));
                            lead = [];
                        } else if (idx === block.length - 1) {
                            content.push(keep(nodesOf(lead.concat([p])), W));
                            lead = [];
                        } else {
                            lead.push(p);
                            if (sum(lead) > 120) { content.push(keep(nodesOf(lead), W)); lead = []; }
                        }
                    });
                }
                function pair(a, b) {
                    var w = (W - GAP) / 2, left = a(w), right = b ? b(w) : [];
                    if (Math.max(sum(left), sum(right)) + sum(lead) > limit) { return false; }
                    emit([sideBySide([left, right], [w, w])]);
                    return true;
                }
                function card(c) { return function (w) { return parts(c, w, ctx); }; }
                function walk(el) {
                    list(el.children).forEach(function (c) {
                        if (has(c, "dash-area-title")) { lead.push(para(text(c), W, { bold: true, size: 12.5, color: "#0f172a", after: 6 })); }
                        else if (has(c, "dash-group-title")) { lead.push(para(text(c), W, { bold: true, size: 10, color: MUTED })); }
                        else if (has(c, "dash-card")) { emit(parts(c, W, ctx)); }
                        else if (has(c, "dash-count-pair")) { if (!pair(card(c.children[0]), card(c.children[1]))) { walk(c); } }
                        else if (has(c, "dash-card-grid")) {
                            var cards = list(c.children);
                            // With an odd number of cards, stack the last one under the shorter of the first two.
                            if (cards.length % 2 === 1 && cards.length > 1) {
                                var hw = (W - GAP) / 2, cols3 = [parts(cards[0], hw, ctx), parts(cards[1], hw, ctx)];
                                var shorter = sum(cols3[0]) <= sum(cols3[1]) ? 0 : 1;
                                cols3[shorter] = cols3[shorter].concat(parts(cards[2], hw, ctx));
                                if (Math.max(sum(cols3[0]), sum(cols3[1])) + sum(lead) <= limit) {
                                    emit([sideBySide(cols3, [hw, hw])]);
                                    cards = cards.slice(3);
                                }
                            }
                            for (var k = 0; k < cards.length; k += 2) {
                                if (!pair(card(cards[k]), cards[k + 1] ? card(cards[k + 1]) : null)) {
                                    emit(parts(cards[k], W, ctx));
                                    if (cards[k + 1]) { emit(parts(cards[k + 1], W, ctx)); }
                                }
                            }
                        }
                        else { walk(c); }
                    });
                }
                walk(panel);
                if (lead.length) { content = content.concat(nodesOf(lead)); }
                return {
                    pageSize: "A4", pageOrientation: landscape ? "landscape" : "portrait",
                    pageMargins: [MARGIN, MARGIN, MARGIN, 34],
                    info: { title: docTitle },
                    defaultStyle: { font: "Roboto", fontSize: 9, color: INK },
                    footer: function (page, count) {
                        return { margin: [MARGIN, 12, MARGIN, 0], fontSize: 7.5, color: "#64748b", columns: [
                            { text: docTitle + " | " + f[0] + " to " + f[1] + " | Generated " + stamp },
                            { width: 80, text: "Page " + page + " of " + count, alignment: "right" }] };
                    },
                    content: content
                };
            }

            function loadScript(src) {
                return new Promise(function (resolve, reject) {
                    var s = document.createElement("script");
                    s.src = src;
                    s.onload = resolve;
                    s.onerror = function () { s.parentNode.removeChild(s); reject(new Error("Could not load " + src)); };
                    document.head.appendChild(s);
                });
            }
            var loading = null;
            function loadLib() {
                if (window.pdfMake && window.pdfMake.createPdf && window.pdfMake.vfs) { return Promise.resolve(); }
                if (!loading) {
                    loading = (window.pdfMake && window.pdfMake.createPdf ? Promise.resolve() : loadScript(libBase + "pdfmake.min.js"))
                        .then(function () { return loadScript(libBase + "vfs_fonts.js"); })
                        .then(function () { loading = null; }, function (e) { loading = null; throw e; });
                }
                return loading;
            }
            function setBusy(on) {
                busy = on;
                button.disabled = on;
                label.textContent = on ? "Preparing PDF..." : "Export to PDF";
                var overlay = document.getElementById("itsmProcessing");
                var note = overlay && overlay.querySelector("span");
                if (note) { note.textContent = on ? "Preparing PDF..." : "Processing..."; }
                var toggle = on ? window.itsmShowProcessing : window.itsmHideProcessing;
                if (toggle) { toggle(); }
            }
            function save(bytes, name) {
                var blob = new Blob([new Uint8Array(bytes)], { type: "application/pdf" });
                if (window.navigator.msSaveOrOpenBlob) { window.navigator.msSaveOrOpenBlob(blob, name); return; }
                var url = URL.createObjectURL(blob), a = document.createElement("a");
                a.href = url;
                a.download = name;
                a.style.display = "none";
                document.body.appendChild(a);
                a.click();
                document.body.removeChild(a);
                setTimeout(function () { URL.revokeObjectURL(url); }, 30000);
            }
            button.addEventListener("click", function () {
                var overlay = document.getElementById("itsmProcessing");
                if (busy || (overlay && !overlay.hidden)) { return; }
                errorBox.hidden = true;
                errorBox.textContent = "";
                if (!applied || applied.length !== controls.length) {
                    errorBox.textContent = "Apply the filters before exporting.";
                    errorBox.hidden = false;
                    return;
                }
                setBusy(true);
                var done = false;
                // pdfmake can throw later, outside the call stack, so catch that instead of waiting for the timeout.
                function onAsyncError(e) {
                    if (e && /pdfmake/i.test(e.filename || "")) { finish(e.error || new Error(e.message)); }
                }
                function finish(err) {
                    if (done) { return; }
                    done = true;
                    clearTimeout(timer);
                    window.removeEventListener("error", onAsyncError);
                    setBusy(false);
                    if (err) {
                        if (window.console) { console.error(err); }
                        errorBox.textContent = "The PDF could not be created. Please try again.";
                        errorBox.hidden = false;
                    }
                }
                var timer = setTimeout(function () { finish(new Error("PDF export timed out")); }, 45000);
                loadLib().then(function () {
                    return new Promise(function (r) { setTimeout(r, 60); });
                }).then(function () {
                    if (done) { return; }
                    var now = new Date();
                    var name = "ITSM_Dashboard_" + now.getFullYear() + pad(now.getMonth() + 1) + pad(now.getDate()) + "_" + pad(now.getHours()) + pad(now.getMinutes()) + ".pdf";
                    var doc = buildDoc(now);
                    window.addEventListener("error", onAsyncError);
                    window.pdfMake.createPdf(doc).getBuffer(function (bytes) {
                        if (done) { return; }
                        try {
                            if (!bytes || !bytes.length) { throw new Error("Empty PDF"); }
                            save(bytes, name);
                            finish(null);
                        } catch (e) { finish(e); }
                    });
                }).catch(function (e) { finish(e || new Error("PDF export failed")); });
            });
        })();
    </script>
    <script type="text/javascript">
        (function () {
            function list(nodes) { return Array.prototype.slice.call(nodes); }
            function closeAll(except) {
                list(document.querySelectorAll(".dash-ms")).forEach(function (wrap) {
                    if (wrap === except) { return; }
                    var panel = wrap.querySelector(".dash-ms-panel");
                    var toggle = wrap.querySelector(".dash-ms-toggle");
                    if (panel) { panel.hidden = true; }
                    if (toggle) { toggle.setAttribute("aria-expanded", "false"); }
                });
            }
            function selectedLabels(select) {
                return list(select.options).filter(function (o) { return o.selected; }).map(function (o) { return o.text; });
            }
            function refresh(wrap) {
                var select = wrap.querySelector("select");
                var toggle = wrap.querySelector(".dash-ms-toggle");
                var allText = wrap.getAttribute("data-all") || "All";
                var labels = selectedLabels(select);
                toggle.textContent = labels.length === 0 ? allText : (labels.length === 1 ? labels[0] : labels.length + " selected");
                toggle.title = labels.length ? labels.join(", ") : allText;
                list(wrap.querySelectorAll(".dash-ms-options input")).forEach(function (box) {
                    var match = list(select.options).filter(function (o) { return o.value === box.value; })[0];
                    box.checked = !!(match && match.selected);
                });
            }
            function build(wrap) {
                var select = wrap.querySelector("select");
                var options = wrap.querySelector(".dash-ms-options");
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
                wrap.classList.remove("dash-ms-native");
                refresh(wrap);
            }
            list(document.querySelectorAll(".dash-ms")).forEach(function (wrap) {
                var toggle = wrap.querySelector(".dash-ms-toggle");
                var panel = wrap.querySelector(".dash-ms-panel");
                build(wrap);
                if (!toggle || !panel) { return; }
                toggle.addEventListener("click", function () {
                    var open = panel.hidden;
                    closeAll(wrap);
                    panel.hidden = !open;
                    toggle.setAttribute("aria-expanded", open ? "true" : "false");
                });
                wrap.querySelector(".dash-ms-all").addEventListener("click", function () {
                    list(wrap.querySelector("select").options).forEach(function (o) { o.selected = true; });
                    refresh(wrap);
                });
                wrap.querySelector(".dash-ms-clear").addEventListener("click", function () {
                    list(wrap.querySelector("select").options).forEach(function (o) { o.selected = false; });
                    refresh(wrap);
                });
            });
            document.addEventListener("click", function (e) {
                var node = e.target;
                while (node && node !== document) {
                    if (node.classList && node.classList.contains("dash-ms")) { return; }
                    node = node.parentNode;
                }
                closeAll();
            });
        })();
    </script>
</asp:Content>
