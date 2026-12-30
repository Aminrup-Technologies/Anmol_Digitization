<%-- ========================================================================
     When: 2026-11-25
     What: R5 status Action Panel auto-trigger: selection prompts for any
           mandatory detail, confirms intent, then posts directly to the
           server transition handler; no Apply/Save button.
     Why: The approved R5 interaction executes from the dropdown and gives
          the user a confirmation after the state change.
     ======================================================================== --%>
<%-- ========================================================================
     File:    TicketDetail.aspx
     Layer:   UI — Presentation
     When:    2026-08-21
     What:    Ticket processing surface. Tenant badge shows MST_Company name
              from Ticket.CompanyId. Session gate is WORKMAN + USERID + BRANCH.
     Why:    Actor CompanyId is not ticket tenant. Shared-service agents
              process authorized tickets across companies.
     When:    2026-12-02
     What:    Focused CSS media queries for phone/tablet detail, actions,
              attachments, and chat drawer. Server-control IDs unchanged.
     Why:     Tester Finding 3 — action panel and meta grid were desktop-first.
     ======================================================================== --%>
<%@ Page Title="ITSM | Ticket Detail" Language="C#" MasterPageFile="~/Dristi.Master"
    AutoEventWireup="true" CodeBehind="TicketDetail.aspx.cs"
    Inherits="AnmolDristi.ITSM.UI.TicketDetail" %>
<%@ Register Src="~/ITSM/UI/ItsmProcessingOverlay.ascx" TagPrefix="itsm" TagName="Processing" %>
<%@ Register Src="~/ITSM/UI/ItsmDialog.ascx" TagPrefix="itsm" TagName="Dialog" %>
<%@ Register Src="~/Controls/EmployeePicker.ascx" TagPrefix="uc" TagName="EmployeePicker" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* --- Primary CSS Grid layout (requirement §24) --- */
        .ticket-detail-grid {
            display: grid;
            grid-template-columns: 1fr;
            gap: 16px;
        }
        .itsm-prewrap { white-space: pre-wrap; }
        /* --- Tenant badge (requirement §23) --- */
        .tenant-badge-bar {
            display: flex;
            align-items: center;
            gap: 10px;
            background: #e8f4fd;
            border: 1px solid #b6d4fe;
            border-left: 4px solid #0d6efd;
            border-radius: 4px;
            padding: 8px 14px;
            font-size: 13px;
            font-weight: 600;
            color: #084298;
        }
        .tenant-badge-bar .tenant-label {
            text-transform: uppercase;
            font-size: 11px;
            letter-spacing: 0.5px;
            color: #6c757d;
            font-weight: 700;
        }
        .tenant-badge-bar .tenant-value {
            font-size: 14px;
            font-weight: 700;
            color: #084298;
        }
        /* --- Header row --- */
        .ticket-detail-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
        }
        .ticket-number {
            font-size: 18px;
            font-weight: 700;
            color: #333;
        }
        /* --- Metadata grid (CSS Grid, requirement §24) --- */
        .ticket-meta {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
            gap: 12px;
        }
        .meta-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 0;
            overflow: hidden;
            border-left: 3px solid #2f6fed;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
        }
        .meta-card-head {
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            padding: 7px 12px;
            font-size: 11px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            color: #64748b;
            font-weight: 700;
        }
        .meta-card-body {
            padding: 10px 12px 12px;
            font-size: 14px;
            font-weight: 600;
            color: #0f172a;
            line-height: 1.35;
        }
        .sla-analysis { white-space: pre-line; display: block; font-weight: 500; }
        .tat-clock {
            position: relative;
            width: 188px;
            height: 188px;
            margin: 8px 0 6px;
        }
        .tat-dial { width: 188px; height: 188px; display: block; }
        .tat-ring { fill: none; stroke: #e6ebf2; stroke-width: 8; }
        .tat-arc { fill: none; stroke-width: 8; stroke-linecap: round; }
        .tat-hand { stroke-width: 2.5; stroke-linecap: round; }
        .tat-tick { stroke: #94a3b8; stroke-width: 2; stroke-linecap: round; }
        .tat-tick-major { stroke: #475569; stroke-width: 3; }
        .tat-scale {
            font-size: 9px;
            font-weight: 700;
            fill: #64748b;
            font-family: "Segoe UI", sans-serif;
        }
        .tat-scale-hot { font-size: 13px; font-weight: 800; }
        .tat-pop-text {
            font-size: 8px;
            font-weight: 800;
            fill: #fff;
            font-family: "Segoe UI", sans-serif;
        }
        .tat-readout {
            position: absolute;
            left: 58px;
            right: 58px;
            top: 78px;
            text-align: center;
            line-height: 1.1;
        }
        .tat-figure { display: block; font-size: 22px; font-weight: 700; color: #1f2937; }
        .tat-figure.tat-word { font-size: 15px; padding-top: 4px; }
        .tat-unit {
            display: block;
            margin-top: 2px;
            font-size: 10px;
            font-weight: 600;
            letter-spacing: 0.02em;
            text-transform: uppercase;
            color: #64748b;
        }
        .tat-detail { font-size: 12px; }
        .tat-facts { margin: 0; }
        .tat-fact {
            display: grid;
            grid-template-columns: 92px minmax(0, 1fr);
            gap: 8px;
            padding: 7px 0;
            border-bottom: 1px solid #eef2f7;
            align-items: baseline;
        }
        .tat-fact:last-child { border-bottom: 0; }
        .tat-fact dt {
            margin: 0;
            font-size: 10px;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-transform: uppercase;
            color: #64748b;
        }
        .tat-fact dd {
            margin: 0;
            font-size: 13px;
            font-weight: 600;
            color: #0f172a;
            line-height: 1.35;
        }
        .tat-fact-alert,
        .tat-fact-warn {
            margin: 0 -8px;
            padding: 7px 8px;
            border-radius: 6px;
            border-bottom-color: transparent;
        }
        .tat-fact-alert { background: #fef2f2; }
        .tat-fact-alert dd { color: #b91c1c; }
        .tat-fact-warn { background: #fffbeb; }
        .tat-fact-warn dd { color: #b45309; }
        .badge-priority,
        .badge-status,
        .badge-fact {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 999px;
            font-size: 12px;
            font-weight: 700;
            letter-spacing: 0.01em;
        }
        .badge-fact { background: #e2e8f0; color: #0f172a; }
        .badge-fact-high { background: #b91c1c; color: #fff; }
        .badge-fact-medium { background: #fbbf24; color: #451a03; }
        .badge-p1 { background: #b91c1c; color: #fff; }
        .badge-p2 { background: #c2410c; color: #fff; }
        .badge-p3 { background: #fde047; color: #422006; }
        .badge-p4 { background: #15803d; color: #fff; }
        /* The shell paints every span in .x_title as #BDBDBD. These three
           values have to win that rule or the words disappear on the pill. */
        .x_title span.badge-priority,
        .x_title span.badge-status,
        .x_title span.badge-fact {
            font-size: 13px;
            line-height: 1.35;
            padding: 5px 12px;
            white-space: nowrap;
        }
        .x_title span.badge-priority { color: #0f172a; background: #e2e8f0; }
        .x_title span.badge-fact { color: #0f172a; background: #e2e8f0; }
        .x_title span.badge-fact-high { color: #fff; background: #b91c1c; }
        .x_title span.badge-fact-medium { color: #451a03; background: #fbbf24; }
        .x_title span.badge-p1 { color: #fff; background: #b91c1c; }
        .x_title span.badge-p2 { color: #fff; background: #c2410c; }
        .x_title span.badge-p3 { color: #422006; background: #fde047; }
        .x_title span.badge-p4 { color: #fff; background: #15803d; }
        .x_title span.badge-queue,
        .x_title span.badge-progress,
        .x_title span.badge-resolved,
        .x_title span.badge-closed,
        .x_title span.badge-hold,
        .x_title span.badge-cancelled { color: #fff; }
        .x_title span.badge-pending { color: #451a03; }
        .ticket-levels {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
            justify-content: flex-end;
        }
        .meta-card-body .fact-value {
            display: block;
            font-size: 16px;
            font-weight: 700;
            line-height: 1.35;
            color: #0f172a;
        }
        .meta-card-body .fact-high { color: #991b1b; }
        .meta-card-body .fact-medium { color: #9a3412; }
        .badge-queue { background: #0e7490; color: #fff; }
        .badge-progress { background: #1d4ed8; color: #fff; }
        .badge-resolved { background: #6d28d9; color: #fff; }
        .badge-closed { background: #475569; color: #fff; }
        .badge-pending { background: #f59e0b; color: #78350f; }
        .badge-hold { background: #be185d; color: #fff; }
        .badge-cancelled { background: #1f2937; color: #fff; }
        .meta-focus-alert { border-color: #fecaca; border-left-color: #dc2626; }
        .meta-focus-alert .meta-card-head { background: #fef2f2; color: #b91c1c; }
        .meta-focus-alert .meta-card-body { color: #991b1b; }
        .meta-focus-mine { border-color: #c7d2fe; border-left-color: #4f46e5; }
        .meta-focus-mine .meta-card-head { background: #eef2ff; color: #3730a3; }
        .tat-on-track .tat-arc, .tat-on-track .tat-hand, .tat-on-track .tat-tick-hot { stroke: #16a34a; }
        .tat-on-track .tat-figure, .tat-on-track .tat-scale-hot { color: #15803d; fill: #15803d; }
        .tat-on-track .tat-pop { fill: #15803d; }
        .tat-at-risk .tat-arc, .tat-at-risk .tat-hand, .tat-at-risk .tat-tick-hot { stroke: #d97706; }
        .tat-at-risk .tat-figure, .tat-at-risk .tat-scale-hot { color: #b45309; fill: #b45309; }
        .tat-at-risk .tat-pop { fill: #b45309; }
        .tat-breached .tat-arc, .tat-breached .tat-hand, .tat-breached .tat-tick-hot { stroke: #dc2626; }
        .tat-breached .tat-figure, .tat-breached .tat-scale-hot { color: #dc2626; fill: #dc2626; }
        .tat-breached .tat-pop { fill: #b91c1c; }
        .tat-paused .tat-figure { color: #475569; }
        .tat-done .tat-arc, .tat-done .tat-hand, .tat-done .tat-tick-hot { stroke: #2f6fed; }
        .tat-done .tat-figure, .tat-done .tat-scale-hot { color: #1d4ed8; fill: #1d4ed8; }
        .tat-done .tat-pop { fill: #1d4ed8; }
        .tat-not-started .tat-figure { color: #94a3b8; }
        .itsm-stage {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            padding: 16px 18px 14px;
            margin-top: 16px;
            box-shadow: 0 12px 32px rgba(15, 23, 42, 0.06);
        }
        .itsm-title {
            margin: 0 0 10px;
            font-size: 22px;
            font-weight: 700;
            letter-spacing: -0.02em;
            color: #0f172a;
            line-height: 1.25;
        }
        .itsm-chips { display: flex; flex-wrap: wrap; gap: 8px; }
        .itsm-chip {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 999px;
            padding: 4px 10px;
            font-size: 12px;
            color: #0f172a;
        }
        .itsm-chip b {
            color: #64748b;
            font-weight: 600;
            margin-right: 4px;
        }
        .itsm-tracks {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 14px;
            margin-top: 16px;
        }
        .itsm-track {
            background: #fff;
            border: 1px solid #e6edf5;
            border-radius: 14px;
            padding: 0;
            overflow: hidden;
        }
        .itsm-track-head {
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            padding: 8px 14px;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-transform: uppercase;
            color: #64748b;
        }
        .itsm-track:has(.tat-breached) { border-color: #fecaca; }
        .itsm-track:has(.tat-breached) .itsm-track-head { background: #fef2f2; color: #b91c1c; }
        .itsm-track:has(.tat-at-risk) { border-color: #fde68a; }
        .itsm-track:has(.tat-at-risk) .itsm-track-head { background: #fffbeb; color: #b45309; }
        .itsm-track-body {
            display: flex;
            gap: 14px;
            align-items: flex-start;
            padding: 12px 14px 4px;
        }
        .itsm-track-copy { flex: 1; min-width: 0; padding-top: 4px; }
        .itsm-miles {
            display: flex;
            list-style: none;
            margin: 0 8px 10px;
            padding: 14px 0 0;
            position: relative;
        }
        .itsm-miles::before {
            content: "";
            position: absolute;
            left: 16px;
            right: 16px;
            top: 20px;
            height: 2px;
            background: #e2e8f0;
        }
        .itsm-mile {
            flex: 1;
            position: relative;
            text-align: center;
            min-width: 0;
        }
        .itsm-dot {
            width: 12px;
            height: 12px;
            border-radius: 50%;
            margin: 0 auto 6px;
            background: #fff;
            border: 2px solid #cbd5e1;
            position: relative;
            z-index: 1;
        }
        .itsm-mile-label {
            display: block;
            font-size: 11px;
            font-weight: 700;
            color: #334155;
        }
        .itsm-mile-when {
            display: block;
            font-size: 10px;
            color: #64748b;
            line-height: 1.3;
        }
        .itsm-mile.reached .itsm-dot { background: #2f6fed; border-color: #2f6fed; }
        .itsm-mile.current .itsm-dot {
            background: #2f6fed;
            border-color: #2f6fed;
            box-shadow: 0 0 0 4px rgba(47, 111, 237, 0.18);
        }
        .itsm-mile.alert .itsm-dot { background: #d97706; border-color: #d97706; }
        .itsm-mile.missed .itsm-dot { background: #dc2626; border-color: #dc2626; }
        .itsm-mile.held .itsm-dot { background: #d97706; border-color: #d97706; }
        .itsm-mile.missed .itsm-mile-label,
        .itsm-mile.missed .itsm-mile-when { color: #b91c1c; font-weight: 700; }
        .itsm-mile.alert .itsm-mile-label,
        .itsm-mile.alert .itsm-mile-when { color: #b45309; font-weight: 700; }
        .itsm-path { margin-top: 6px; }
        .itsm-path-rail {
            display: flex;
            gap: 8px;
            overflow-x: auto;
            padding: 8px 0 4px;
        }
        .itsm-step {
            flex: 0 0 auto;
            min-width: 96px;
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            padding: 8px 10px;
        }
        .itsm-step b { display: block; font-size: 12px; color: #0f172a; }
        .itsm-step span { display: block; font-size: 10px; color: #64748b; }
        .itsm-step.reached { border-color: #bfdbfe; }
        .itsm-step.current { border-color: #2f6fed; box-shadow: 0 0 0 3px rgba(47, 111, 237, 0.12); }
        .itsm-step.held { border-color: #fdba74; }
        .itsm-step.missed { border-color: #fecaca; }
        .meta-card .meta-label {
            font-size: 11px;
            text-transform: uppercase;
            color: #666;
            font-weight: 600;
            margin-bottom: 2px;
        }
        .meta-card .meta-value {
            font-size: 14px;
            font-weight: 600;
            color: #333;
        }
        /* --- Action panel (CSS Flexbox) --- */
        .action-panel {
            background: #f0f4ff;
            border: 1px solid #d0d7e8;
            border-radius: 4px;
            padding: 15px;
        }
        .action-panel h4 {
            margin-top: 0;
            font-size: 15px;
        }
        .action-row {
            display: flex;
            flex-wrap: wrap;
            gap: 10px;
            align-items: flex-end;
        }
        .acting-as {
            margin: 0 0 12px;
            font-size: 13px;
            color: #475569;
        }
        .approval-gate {
            display: block;
            margin: 0 0 12px;
            padding: 10px 12px;
            background: #fff7ed;
            border: 1px solid #fdba74;
            border-radius: 4px;
            color: #9a3412;
            font-size: 13px;
            line-height: 1.45;
        }
        .acting-name { font-weight: 700; color: #0f172a; }
        .acting-code,
        .audit-code {
            display: inline-block;
            margin-left: 6px;
            padding: 1px 7px;
            border-radius: 999px;
            background: #e0e7ff;
            color: #1e3a8a;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.02em;
        }
        .action-stack { display: flex; flex-direction: column; gap: 12px; }
        .action-card {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
            overflow: hidden;
            border-left: 3px solid #6f42c1;
        }
        .action-card-head {
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            padding: 7px 12px;
            font-size: 11px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
            color: #64748b;
            font-weight: 700;
        }
        .action-card-body { padding: 12px; }
        .action-card-focus {
            border-color: #ddd6fe;
            box-shadow: 0 0 0 3px rgba(111, 66, 193, 0.14);
        }
        .action-card-focus .action-card-head { background: #f5f3ff; color: #5b21b6; }
        .action-note {
            margin: 0 0 10px;
            font-size: 12px;
            color: #64748b;
        }
        .action-card .form-group { margin-bottom: 0; }
        .retrigger-card { border-left-color: #d97706; }
        .retrigger-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); gap: 12px; }
        .retrigger-label { font-size: 11px; font-weight: 700; text-transform: uppercase; color: #64748b; margin-bottom: 4px; }
        .retrigger-steps { margin: 0; padding-left: 18px; font-size: 13px; }
        .retrigger-steps .retrigger-email { color: #64748b; font-size: 12px; }
        .retrigger-notes { margin: 10px 0 0; padding: 8px 12px 8px 28px; background: #fffbeb; border: 1px solid #fde68a; border-radius: 6px; font-size: 12px; color: #92400e; }
        .audit-note {
            margin: 0 0 10px;
            font-size: 12px;
            color: #64748b;
        }
        .audit-table th {
            background: #f8fafc;
            color: #64748b;
            font-size: 11px;
            text-transform: uppercase;
            letter-spacing: 0.04em;
        }
        .audit-when { font-weight: 700; color: #0f172a; white-space: nowrap; }
        .audit-gap {
            display: inline-block;
            margin-top: 4px;
            padding: 2px 8px;
            border-radius: 999px;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: 11px;
            font-weight: 700;
            white-space: nowrap;
        }
        .audit-gap-long { background: #fff7ed; color: #c2410c; }
        .audit-table tr.audit-latest td { background: #f8fafc; }
        .audit-table tr.audit-latest td:first-child { box-shadow: inset 3px 0 0 #2f6fed; }
        /* --- Comments, approvals, audit --- */
        .section-title {
            font-size: 14px;
            font-weight: 600;
            color: #495057;
            margin: 15px 0 8px 0;
            border-bottom: 1px solid #dee2e6;
            padding-bottom: 5px;
        }
        .audit-table {
            font-size: 12px;
        }
        .audit-table td {
            vertical-align: middle !important;
        }
        /* Detail keeps a fixed share of the row; long text is clamped to
           three lines and expanded with Read more. */
        .audit-table .audit-col-detail { width: 36%; min-width: 260px; }
        .audit-detail {
            max-height: 4.5em;
            line-height: 1.5;
            overflow: hidden;
            white-space: pre-line;
            overflow-wrap: anywhere;
        }
        .audit-detail.expanded { max-height: none; }
        .audit-more {
            display: inline-block;
            margin-top: 2px;
            padding: 0;
            border: 0;
            background: none;
            color: #2f6fed;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
        }
        .audit-more:hover { text-decoration: underline; }
        .comment-box {
            margin-top: 10px;
        }
        .detail-section {
            background: #fff;
            border: 1px solid #d5deea;
            border-top: 3px solid #2f6fed;
            border-radius: 6px;
            padding: 14px 16px 16px;
            margin-top: 16px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.06);
        }
        .detail-section .section-title { margin-top: 0; }
        .section-files { border-top-color: #0d9488; }
        .section-resolution { border-top-color: #16a34a; }
        /* Description is the main thing a reader needs; give it the strongest card. */
        .section-description {
            border-top-color: #1f57c3;
            border-left: 4px solid #1f57c3;
            background: #f7faff;
        }
        .section-description .section-title { color: #1f3b63; font-size: 15px; }
        .section-description .section-title .fa { color: #1f57c3; margin-right: 4px; }
        .description-body {
            background: #fff;
            border: 1px solid #dbe5f3;
            border-radius: 6px;
            padding: 12px 14px;
            font-size: 15px;
            line-height: 1.65;
            color: #1f2937;
            max-height: 480px;
            overflow-y: auto;
            word-break: break-word;
        }
        /* Follow-up resolution notes (Resolved, before Closed). */
        .resolution-notes { list-style: none; margin: 0 0 15px; padding: 0; }
        .resolution-notes li {
            border: 1px solid #d8eadf;
            border-left: 3px solid #16a34a;
            border-radius: 4px;
            background: #fbfefc;
            padding: 8px 12px;
            margin-bottom: 8px;
        }
        .resolution-note-meta { font-size: 12px; color: #5b6b80; margin-bottom: 4px; }
        .resolution-note-text { font-size: 13px; color: #1f2937; }
        .resolution-add textarea { width: 100%; max-width: 720px; min-height: 120px; resize: vertical; }
        .resolution-add .note-count { font-size: 12px; color: #6c7a8d; margin: 2px 0 8px; }
        /* Assignee profile: the Assignee card opens a panel for the requester. */
        .meta-card.ap-clickable { cursor: pointer; }
        .meta-card.ap-clickable:hover,
        .meta-card.ap-clickable:focus { border-color: #2f6fed; box-shadow: 0 0 0 2px rgba(47, 111, 237, 0.18); outline: none; }
        .ap-hint { display: block; margin-top: 2px; font-size: 11px; font-weight: 600; color: #2f6fed; }
        .ap-backdrop {
            position: fixed; top: 0; right: 0; bottom: 0; left: 0; z-index: 19000;
            display: flex; align-items: center; justify-content: center;
            padding: 16px; background: rgba(15, 23, 42, 0.45);
        }
        .ap-backdrop[hidden] { display: none !important; }
        .ap-panel {
            position: relative; width: 100%; max-width: 440px; max-height: 92vh; overflow-y: auto;
            background: #fff; border-radius: 10px; padding: 22px 24px 20px;
            box-shadow: 0 18px 48px rgba(15, 23, 42, 0.28);
        }
        .ap-close {
            position: absolute; top: 8px; right: 12px; border: 0; background: none;
            font-size: 26px; line-height: 1; color: #64748b; cursor: pointer;
        }
        .ap-close:hover { color: #0f172a; }
        .ap-head { display: flex; align-items: center; gap: 16px; padding-bottom: 14px; border-bottom: 1px solid #e2e8f0; }
        .ap-photo {
            width: 84px; height: 84px; flex: 0 0 84px; border-radius: 50%;
            object-fit: cover; background: #f1f5f9; border: 2px solid #d5deea;
        }
        .ap-eyebrow { font-size: 11px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; color: #64748b; }
        .ap-name { margin: 2px 0 0; font-size: 19px; font-weight: 700; color: #0f172a; word-break: break-word; }
        .ap-list { display: grid; grid-template-columns: 130px 1fr; gap: 10px 12px; margin: 16px 0 0; font-size: 14px; }
        .ap-list dt { font-weight: 600; color: #64748b; }
        .ap-list dd { margin: 0; color: #0f172a; word-break: break-word; }
        .ap-code { color: #64748b; }
        @media (max-width: 480px) { .ap-list { grid-template-columns: 1fr; gap: 2px 0; } .ap-list dd { margin-bottom: 8px; } }
        .taxonomy-hint { display: block; padding: 8px 12px; margin: 0 0 10px; font-size: 13px; }
        .section-actions { border-top-color: #6f42c1; }
        .section-approval { border-top-color: #d97706; }
        .detail-pair {
            margin-top: 16px;
            display: flex;
            flex-direction: column;
            gap: 16px;
        }
        .detail-pair > .detail-section { margin-top: 0; min-width: 0; }
        .detail-pair.is-side {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            align-items: start;
        }
        .detail-pair.is-side > .detail-section:only-child {
            grid-column: 1 / -1;
        }
        .detail-pair.is-side .attach-card {
            width: 100%;
            max-width: 240px;
        }
        .approval-note {
            margin: 0 0 12px;
            font-size: 12px;
            color: #64748b;
            line-height: 1.4;
        }
        .approval-rail {
            list-style: none;
            margin: 0;
            padding: 0;
            display: flex;
            flex-direction: column;
            gap: 10px;
        }
        .approval-card {
            position: relative;
            display: grid;
            grid-template-columns: 18px 1fr;
            gap: 12px;
            padding: 12px 14px;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            background: #fffaf3;
        }
        .approval-card.is-approved { background: #f8fafc; border-color: #e2e8f0; }
        .approval-card.is-rejected { background: #fff5f5; border-color: #fecaca; }
        .approval-card.is-pending { background: #fffbeb; border-color: #fde68a; }
        .approval-card.is-superseded { background: #f8fafc; border-color: #e2e8f0; border-style: dashed; opacity: 0.8; }
        .approval-card.is-superseded .approval-dot { background: #94a3b8; box-shadow: 0 0 0 1px #cbd5e1; }
        .approval-card.is-superseded .approval-person { text-decoration: line-through; }
        .approval-marker {
            position: relative;
            width: 18px;
        }
        .approval-marker::before {
            content: "";
            position: absolute;
            left: 7px;
            top: 18px;
            bottom: -22px;
            width: 2px;
            background: #fcd34d;
        }
        .approval-rail > li:last-child .approval-marker::before { display: none; }
        .approval-dot {
            position: absolute;
            left: 2px;
            top: 4px;
            width: 12px;
            height: 12px;
            border-radius: 50%;
            background: #f59e0b;
            border: 2px solid #fff;
            box-shadow: 0 0 0 1px #fcd34d;
        }
        .approval-card.is-approved .approval-dot {
            background: #16a34a;
            box-shadow: 0 0 0 1px #86efac;
        }
        .approval-card.is-rejected .approval-dot {
            background: #dc2626;
            box-shadow: 0 0 0 1px #fca5a5;
        }
        .approval-card.is-pending .approval-dot {
            background: #d97706;
            box-shadow: 0 0 0 1px #fcd34d;
        }
        .approval-card.is-approved .approval-marker::before { background: #bbf7d0; }
        .approval-head {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px;
            margin-bottom: 4px;
        }
        .approval-level {
            font-size: 13px;
            font-weight: 700;
            color: #92400e;
        }
        .approval-status {
            display: inline-block;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.02em;
            padding: 2px 8px;
            border-radius: 999px;
            background: #fef3c7;
            color: #92400e;
        }
        .approval-status.is-approved { background: #dcfce7; color: #166534; }
        .approval-status.is-rejected { background: #fee2e2; color: #991b1b; }
        .approval-status.is-pending { background: #fef3c7; color: #92400e; }
        .approval-status.is-superseded { background: #e2e8f0; color: #475569; }
        .approval-when {
            margin-left: auto;
            font-size: 11px;
            color: #64748b;
            white-space: nowrap;
        }
        .approval-person {
            font-size: 13px;
            color: #0f172a;
            font-weight: 600;
        }
        .approval-comments {
            margin-top: 8px;
            padding: 8px 10px;
            border-radius: 6px;
            background: #fff;
            border: 1px solid #e2e8f0;
            font-size: 12px;
            color: #334155;
            white-space: pre-wrap;
            word-break: break-word;
        }
        .approval-gap {
            grid-column: 1 / -1;
            justify-self: center;
            margin: 0 0 2px;
            padding: 2px 10px;
            border-radius: 999px;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: 11px;
            font-weight: 700;
            white-space: nowrap;
        }
        .approval-gap-long { background: #fff7ed; color: #c2410c; }
        .section-audit { border-top-color: #64748b; }
        .section-csat { border-top-color: #0891b2; }
        .detail-section .action-panel {
            background: transparent;
            border: 0;
            padding: 0;
        }
        .attach-grid { display: flex; flex-wrap: wrap; gap: 12px; }
        .attach-card {
            width: 220px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            overflow: hidden;
            background: #f8fafc;
        }
        .attach-thumb-btn {
            display: block;
            width: 100%;
            padding: 0;
            border: 0;
            background: #e8eef5;
            cursor: pointer;
        }
        .attach-thumb { display: block; width: 100%; height: 140px; object-fit: cover; }
        .attach-fileicon {
            height: 140px;
            display: flex;
            align-items: center;
            justify-content: center;
            background: #e8eef5;
            color: #334155;
            font-size: 42px;
        }
        .attach-meta { padding: 8px 10px 10px; font-size: 12px; color: #334155; }
        .attach-meta .attach-name { font-weight: 600; margin-bottom: 4px; word-break: break-word; }
        .attach-meta .attach-sub { color: #64748b; margin-bottom: 6px; }
        .attach-viewer {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 10060;
            background: rgba(15, 23, 42, 0.72);
            align-items: center;
            justify-content: center;
            padding: 24px;
        }
        .attach-viewer.open { display: flex; }
        .attach-viewer-panel {
            width: 960px;
            max-width: 100%;
            height: 86vh;
            background: #fff;
            border-radius: 8px;
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .attach-viewer-bar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 10px 14px;
            border-bottom: 1px solid #e2e8f0;
        }
        .attach-viewer-bar strong { font-size: 14px; }
        .attach-viewer-body { flex: 1; min-height: 0; background: #0f172a; }
        .attach-viewer-body img,
        .attach-viewer-body iframe {
            width: 100%;
            height: 100%;
            border: 0;
            object-fit: contain;
            background: #0f172a;
        }
        .refresh-toggle {
            position: fixed;
            right: 0;
            top: 108px;
            z-index: 10050;
            border: 0;
            border-radius: 8px 0 0 8px;
            background: #475569;
            color: #fff;
            padding: 10px 14px;
            font-weight: 600;
            box-shadow: -2px 2px 8px rgba(0, 0, 0, 0.15);
            text-decoration: none !important;
        }
        .refresh-toggle:hover,
        .refresh-toggle:focus {
            color: #fff;
            background: #334155;
            text-decoration: none !important;
        }
        .chat-toggle {
            position: fixed;
            right: 0;
            top: 160px;
            z-index: 10050;
            border: 0;
            border-radius: 8px 0 0 8px;
            background: #128C7E;
            color: #fff;
            padding: 10px 12px;
            font-weight: 600;
            box-shadow: -2px 2px 8px rgba(0, 0, 0, 0.15);
        }
        .chat-count {
            display: inline-block;
            min-width: 18px;
            margin-left: 4px;
            padding: 0 6px;
            border-radius: 10px;
            background: #fff;
            color: #128C7E;
            font-size: 12px;
        }
        .chat-count:empty { display: none; }
        body.chat-open .chat-toggle { visibility: hidden; }
        .chat-backdrop {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 10040;
            background: rgba(15, 23, 42, 0.25);
        }
        body.chat-open .chat-backdrop { display: block; }
        .chat-drawer {
            position: fixed;
            top: 0;
            right: 0;
            z-index: 10050;
            display: flex;
            flex-direction: column;
            width: 400px;
            max-width: 100%;
            height: 100%;
            background: #fff;
            box-shadow: -8px 0 24px rgba(15, 23, 42, 0.18);
            transform: translateX(100%);
            transition: transform 220ms ease;
        }
        body.chat-open .chat-drawer { transform: translateX(0); }
        .chat-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            padding: 14px 16px;
            background: #075E54;
            color: #fff;
        }
        .chat-head h4 { margin: 0; font-size: 16px; color: #fff; }
        .chat-head p { margin: 2px 0 0; font-size: 12px; color: #d1fae5; }
        .chat-close {
            border: 0;
            background: transparent;
            color: #fff;
            font-size: 22px;
            line-height: 1;
        }
        .chat-thread {
            flex: 1;
            overflow-y: auto;
            padding: 12px;
            background: #ece5dd;
        }
        .chat-empty { color: #667781; font-size: 13px; text-align: center; padding: 24px 8px; }
        .chat-row { display: flex; margin-bottom: 8px; }
        .chat-row.mine { justify-content: flex-end; }
        .chat-bubble {
            max-width: 85%;
            padding: 8px 10px;
            border-radius: 8px;
            background: #fff;
            box-shadow: 0 1px 1px rgba(0, 0, 0, 0.06);
        }
        .chat-row.mine .chat-bubble { background: #d9fdd3; }
        .chat-row.internal .chat-bubble { background: #fff4d6; border: 1px solid #f0d48a; }
        .chat-meta { font-size: 11px; color: #667781; margin-bottom: 2px; }
        .chat-role { font-weight: 700; color: #075E54; }
        .chat-text { font-size: 13px; white-space: pre-wrap; word-break: break-word; }
        .chat-compose { border-top: 1px solid #e5e7eb; padding: 10px; background: #f0f2f5; }
        .chat-compose .form-control { margin-bottom: 8px; }
        .mail-toggle {
            position: fixed;
            right: 0;
            top: 212px;
            z-index: 10050;
            border: 0;
            border-radius: 8px 0 0 8px;
            background: #1e3a5f;
            color: #fff;
            padding: 10px 12px;
            font-weight: 600;
            box-shadow: -2px 2px 8px rgba(0, 0, 0, 0.15);
        }
        .mail-count {
            display: inline-block;
            min-width: 18px;
            margin-left: 4px;
            padding: 0 6px;
            border-radius: 10px;
            background: #fff;
            color: #1e3a5f;
            font-size: 12px;
        }
        .mail-count:empty { display: none; }
        body.chat-open .refresh-toggle,
        body.chat-open .mail-toggle,
        body.chat-open .export-toggle,
        body.mail-open .refresh-toggle,
        body.mail-open .chat-toggle,
        body.mail-open .mail-toggle,
        body.mail-open .export-toggle,
        body.export-open .refresh-toggle,
        body.export-open .chat-toggle,
        body.export-open .mail-toggle,
        body.export-open .export-toggle { visibility: hidden; }
        .mail-backdrop {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 10040;
            background: rgba(15, 23, 42, 0.25);
        }
        body.mail-open .mail-backdrop { display: block; }
        .mail-drawer {
            position: fixed;
            top: 0;
            right: 0;
            z-index: 10050;
            display: flex;
            flex-direction: column;
            width: 400px;
            max-width: 100%;
            height: 100%;
            background: #fff;
            box-shadow: -8px 0 24px rgba(15, 23, 42, 0.18);
            transform: translateX(100%);
            transition: transform 220ms ease;
        }
        body.mail-open .mail-drawer { transform: translateX(0); }
        .mail-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            padding: 14px 16px;
            background: #1e3a5f;
            color: #fff;
        }
        .mail-head h4 { margin: 0; font-size: 16px; color: #fff; }
        .mail-head p { margin: 2px 0 0; font-size: 12px; color: #dbe7f5; }
        .mail-close {
            border: 0;
            background: transparent;
            color: #fff;
            font-size: 22px;
            line-height: 1;
        }
        .mail-thread {
            flex: 1;
            overflow-y: auto;
            padding: 12px;
            background: #f8fafc;
        }
        .mail-empty { color: #64748b; font-size: 13px; text-align: center; padding: 24px 8px; }
        .mail-step { margin-bottom: 14px; }
        .mail-step-head {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
            margin: 0 0 8px;
            padding: 0 2px;
        }
        .mail-step-label { font-size: 12px; font-weight: 700; color: #1e3a5f; flex: 1 1 auto; text-transform: none; }
        .mail-step-status {
            display: inline-block;
            font-size: 11px;
            font-weight: 700;
            letter-spacing: 0.02em;
            padding: 2px 8px;
            border-radius: 999px;
            background: #e2e8f0;
            color: #334155;
        }
        .mail-step-status.is-sent { background: #dcfce7; color: #166534; }
        .mail-step-status.is-pending { background: #fef3c7; color: #92400e; }
        .mail-step-status.is-failed { background: #fee2e2; color: #991b1b; }
        .mail-card {
            margin-bottom: 10px;
            padding: 10px;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            background: #fff;
        }
        .mail-card:last-child { margin-bottom: 0; }
        .mail-subject { font-size: 13px; font-weight: 700; color: #0f172a; margin-bottom: 4px; }
        .mail-meta { font-size: 11px; color: #64748b; margin-bottom: 6px; word-break: break-word; }
        .mail-extra:empty { display: none; }
        .mail-tools { display: flex; gap: 8px; align-items: center; margin-top: 6px; }
        .mail-preview {
            border: 1px solid #cbd5e1;
            background: #fff;
            color: #1e3a5f;
            border-radius: 6px;
            width: 32px;
            height: 32px;
            padding: 0;
        }
        .mail-body {
            display: none;
            margin-top: 8px;
            font-size: 13px;
            white-space: pre-wrap;
            word-break: break-word;
            color: #0f172a;
        }
        .mail-body.is-open { display: block; }
        .mail-resend {
            margin-top: 8px;
            padding: 12px;
            border: 1px solid #fdba74;
            border-radius: 8px;
            background: #fff7ed;
        }
        .mail-resend label { display: block; margin: 8px 0 4px; font-size: 12px; font-weight: 700; }
        .mail-resend .form-control { max-width: 100%; }
        .mail-resend-row {
            display: flex;
            gap: 6px;
            align-items: stretch;
        }
        .mail-resend-row .form-control { flex: 1 1 auto; }
        .mail-resend-find {
            flex: 0 0 auto;
            white-space: nowrap;
        }
        .mail-emp-backdrop {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 10100;
            background: rgba(15, 23, 42, 0.4);
        }
        body.mail-emp-open .mail-emp-backdrop { display: block; }
        .mail-emp-popup {
            display: none;
            position: fixed;
            top: 50%;
            left: 50%;
            z-index: 10110;
            width: 420px;
            max-width: calc(100% - 24px);
            max-height: min(72vh, 520px);
            transform: translate(-50%, -50%);
            background: #fff;
            border-radius: 10px;
            box-shadow: 0 16px 40px rgba(15, 23, 42, 0.28);
            flex-direction: column;
            overflow: hidden;
        }
        body.mail-emp-open .mail-emp-popup { display: flex; }
        .mail-emp-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            padding: 12px 14px;
            background: #1e3a5f;
            color: #fff;
        }
        .mail-emp-head h4 { margin: 0; font-size: 15px; color: #fff; }
        .mail-emp-head p { margin: 2px 0 0; font-size: 11px; color: #dbe7f5; }
        .mail-emp-close {
            border: 0;
            background: transparent;
            color: #fff;
            font-size: 22px;
            line-height: 1;
            padding: 0 4px;
            cursor: pointer;
        }
        .mail-emp-body { padding: 12px 14px; display: flex; flex-direction: column; gap: 8px; min-height: 0; }
        .mail-emp-body .form-control { width: 100%; }
        .mail-emp-hint { margin: 0; font-size: 11px; color: #64748b; }
        .mail-emp-status { margin: 0; font-size: 12px; color: #64748b; min-height: 16px; }
        .mail-emp-results {
            list-style: none;
            margin: 0;
            padding: 0;
            overflow-y: auto;
            max-height: 280px;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
        }
        .mail-emp-results:empty { display: none; }
        .mail-emp-results li button {
            display: block;
            width: 100%;
            text-align: left;
            border: 0;
            border-bottom: 1px solid #f1f5f9;
            background: #fff;
            padding: 10px 12px;
            cursor: pointer;
        }
        .mail-emp-results li:last-child button { border-bottom: 0; }
        .mail-emp-results li button:hover,
        .mail-emp-results li button:focus { background: #eff6ff; outline: none; }
        .mail-emp-code { font-weight: 700; color: #1e3a5f; font-size: 12px; }
        .mail-emp-name { display: block; font-size: 13px; color: #0f172a; margin-top: 2px; }
        .mail-emp-email { display: block; font-size: 11px; color: #64748b; margin-top: 2px; word-break: break-all; }
        .export-toggle {
            position: fixed;
            right: 0;
            top: 264px;
            z-index: 10050;
            border: 0;
            border-radius: 8px 0 0 8px;
            background: #9a6b1f;
            color: #fff;
            padding: 10px 12px;
            font-weight: 600;
            box-shadow: -2px 2px 8px rgba(0, 0, 0, 0.15);
        }
        .export-backdrop {
            display: none;
            position: fixed;
            top: 0; right: 0; bottom: 0; left: 0;
            z-index: 10040;
            background: rgba(15, 23, 42, 0.25);
        }
        body.export-open .export-backdrop { display: block; }
        .export-drawer {
            position: fixed;
            top: 0;
            right: 0;
            z-index: 10050;
            display: flex;
            flex-direction: column;
            width: 400px;
            max-width: 100%;
            height: 100%;
            background: #fff;
            box-shadow: -8px 0 24px rgba(15, 23, 42, 0.18);
            transform: translateX(100%);
            transition: transform 220ms ease;
        }
        body.export-open .export-drawer { transform: translateX(0); }
        .export-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
            padding: 14px 16px;
            background: #9a6b1f;
            color: #fff;
        }
        .export-head h4 { margin: 0; font-size: 16px; color: #fff; }
        .export-head p { margin: 2px 0 0; font-size: 12px; color: #f8ecd4; }
        .export-close {
            border: 0;
            background: transparent;
            color: #fff;
            font-size: 22px;
            line-height: 1;
        }
        .export-body { flex: 1; overflow-y: auto; padding: 16px; background: #f8fafc; }
        .export-choice {
            display: block;
            width: 100%;
            margin: 0 0 10px;
            padding: 12px 14px;
            text-align: left;
        }

        /* Phone + phablet (covers 360×800, 390×844, 430×932) */
        @media (max-width: 767px) {
            .ticket-detail-header {
                flex-direction: column;
                align-items: flex-start;
            }
            .ticket-number {
                font-size: 16px;
            }
            .tenant-badge-bar {
                flex-wrap: wrap;
            }
            .ticket-meta {
                grid-template-columns: 1fr;
            }
            .itsm-tracks { grid-template-columns: 1fr; }
            .itsm-track-body { flex-direction: column; }
            .detail-section {
                padding: 12px;
            }
            .detail-pair.is-side {
                grid-template-columns: 1fr;
            }
            .action-row {
                flex-direction: column;
                align-items: stretch;
            }
            .action-row .form-group,
            .action-row .form-control,
            .action-row select,
            .action-row input,
            .action-row textarea {
                width: 100% !important;
                max-width: 100%;
            }
            .attach-card {
                width: 100%;
                max-width: 100%;
            }
            .attach-viewer {
                padding: 8px;
            }
            .attach-viewer-panel {
                height: 92vh;
                border-radius: 4px;
            }
            .chat-drawer,
            .mail-drawer,
            .export-drawer {
                width: 100%;
            }
            .refresh-toggle {
                top: auto;
                bottom: 160px;
            }
            .chat-toggle {
                top: auto;
                bottom: 16px;
            }
            .mail-toggle {
                top: auto;
                bottom: 64px;
            }
            .export-toggle {
                top: auto;
                bottom: 112px;
            }
            .audit-table {
                display: block;
                width: 100%;
                overflow-x: auto;
                -webkit-overflow-scrolling: touch;
            }
        }

        /* Tablet (covers 768×1024) */
        @media (min-width: 768px) and (max-width: 1024px) {
            .ticket-meta {
                grid-template-columns: repeat(2, minmax(0, 1fr));
            }
            .chat-drawer,
            .mail-drawer,
            .export-drawer {
                width: 360px;
            }
            .attach-card {
                width: calc(50% - 6px);
                max-width: 280px;
            }
        }
    </style>
    <script type="text/javascript">
        // R5: Selecting a status action is the trigger; mandatory input and
        // confirmation are collected before the single server-side mutation.
        function itsmStatusActionSelected(select) {
            if (!select || !select.value) return false;

            var actionName = select.options[select.selectedIndex].text;
            var currentStatus = document.getElementById('<%= hfStatusName.ClientID %>').value || '';
            var reasonBox = document.getElementById('<%= txtResolution.ClientID %>');
            var holdBox = document.getElementById('<%= ddlHoldClass.ClientID %>');
            var needsReason = actionName === 'Resolved' || actionName === 'Cancelled'
                || actionName === 'Reopen'
                || (actionName === 'In Progress' && currentStatus === 'Resolved');
            var title = 'Execute "' + actionName + '"';
            var tone = actionName === 'Cancelled' ? 'danger' : 'primary';

            function reset() {
                select.selectedIndex = 0;
            }

            function execute() {
                __doPostBack('<%= ddlTargetStatus.UniqueID %>', '');
            }

            if (needsReason) {
                var reasonLabel = actionName === 'Resolved' ? 'Resolution summary'
                    : actionName === 'Cancelled' ? 'Cancellation reason'
                    : 'Reopen reason';
                return ItsmDialog.input({
                    title: title,
                    tone: tone,
                    okText: 'Execute',
                    field: {
                        label: reasonLabel,
                        value: reasonBox.value || '',
                        required: true,
                        maxLength: 1000,
                        rows: actionName === 'Resolved' ? 10 : 4,
                        requiredMessage: reasonLabel + ' is required.'
                    },
                    onOk: function (value) {
                        reasonBox.value = value;
                        execute();
                    },
                    onCancel: reset
                });
            }

            if (actionName === 'On Hold') {
                return ItsmDialog.input({
                    title: title,
                    tone: 'warning',
                    okText: 'Execute',
                    field: {
                        label: 'Hold reason',
                        placeholder: '-- Select reason --',
                        value: holdBox.value || '',
                        required: true,
                        requiredMessage: 'Select a hold reason.',
                        options: [
                            { value: 'Requester', text: 'Requester' },
                            { value: 'Vendor', text: 'Vendor' },
                            { value: 'Internal', text: 'Internal' }
                        ]
                    },
                    onOk: function (value) {
                        holdBox.value = value;
                        execute();
                    },
                    onCancel: reset
                });
            }

            return ItsmDialog.confirm({
                title: title,
                tone: tone,
                message: 'Execute "' + actionName + '" now?',
                okText: 'Execute',
                onOk: execute,
                onCancel: reset
            });
        }

        function itsmSetDrawer(name, forceOpen) {
            var open = forceOpen === true || (forceOpen !== false && !document.body.classList.contains(name));
            document.body.classList.remove('chat-open', 'mail-open', 'export-open');
            if (open) document.body.classList.add(name);
            return open;
        }

        function itsmNoteCount(box) {
            var counter = document.getElementById('resolutionNoteCount');
            if (counter && box) counter.textContent = box.value.length + ' / 1000';
        }

        function itsmToggleChat(forceOpen) {
            if (itsmSetDrawer('chat-open', forceOpen)) {
                var thread = document.getElementById('itsmChatThread');
                if (thread) thread.scrollTop = thread.scrollHeight;
            }
            return false;
        }

        function itsmToggleMail(forceOpen) {
            itsmSetDrawer('mail-open', forceOpen);
            return false;
        }

        var itsmResendEmpTargetId = null;
        var itsmResendEmpTimer = null;

        function itsmEscHtml(value) {
            return String(value == null ? '' : value)
                .replace(/&/g, '&amp;')
                .replace(/</g, '&lt;')
                .replace(/>/g, '&gt;')
                .replace(/"/g, '&quot;');
        }

        function itsmOpenResendEmpSearch(fieldId, fieldLabel) {
            itsmResendEmpTargetId = fieldId;
            var popup = document.getElementById('itsmResendEmpPopup');
            var input = document.getElementById('itsmResendEmpKeyword');
            var results = document.getElementById('itsmResendEmpResults');
            var status = document.getElementById('itsmResendEmpStatus');
            var title = document.getElementById('itsmResendEmpTitle');
            var sub = document.getElementById('itsmResendEmpSub');
            if (!popup || !input || !results) return false;
            if (title) title.textContent = 'Find ' + (fieldLabel || 'recipient');
            if (sub) sub.textContent = 'Search by employee code or name, then pick a row to add.';
            results.innerHTML = '';
            if (status) status.textContent = 'Type at least 2 characters.';
            input.value = '';
            document.body.classList.add('mail-emp-open');
            setTimeout(function () { input.focus(); }, 40);
            return false;
        }

        function itsmCloseResendEmpSearch() {
            document.body.classList.remove('mail-emp-open');
            itsmResendEmpTargetId = null;
            if (itsmResendEmpTimer) {
                clearTimeout(itsmResendEmpTimer);
                itsmResendEmpTimer = null;
            }
            return false;
        }

        function itsmAppendResendCode(code) {
            if (!itsmResendEmpTargetId || !code) return;
            var field = document.getElementById(itsmResendEmpTargetId);
            if (!field) return;
            var parts = String(field.value || '')
                .split(/[,;\n\r]+/)
                .map(function (p) { return p.trim(); })
                .filter(function (p) { return p.length > 0; });
            var exists = parts.some(function (p) {
                return p.toLowerCase() === String(code).toLowerCase();
            });
            if (!exists) {
                if (parts.length >= 10) {
                    var status = document.getElementById('itsmResendEmpStatus');
                    if (status) status.textContent = 'At most 10 people in this field.';
                    return;
                }
                parts.push(code);
                field.value = parts.join(', ');
            }
            itsmCloseResendEmpSearch();
        }

        function itsmRunResendEmpSearch() {
            var input = document.getElementById('itsmResendEmpKeyword');
            var results = document.getElementById('itsmResendEmpResults');
            var status = document.getElementById('itsmResendEmpStatus');
            var ticketField = document.getElementById('<%= hfTicketId.ClientID %>');
            if (!input || !results || !ticketField) return;
            var term = String(input.value || '').trim();
            results.innerHTML = '';
            if (term.length < 2) {
                if (status) status.textContent = 'Type at least 2 characters.';
                return;
            }
            if (status) status.textContent = 'Searching…';
            var ticketId = parseInt(ticketField.value, 10) || 0;
            if (window.jQuery) {
                jQuery.ajax({
                    url: 'TicketDetail.aspx/SearchResendEmployees',
                    type: 'POST',
                    contentType: 'application/json; charset=utf-8',
                    dataType: 'json',
                    data: JSON.stringify({ ticketId: ticketId, keyword: term }),
                    success: function (data) {
                        var rows = (data && data.d) ? data.d : [];
                        if (!rows.length) {
                            if (status) status.textContent = 'No active employees match "' + term + '".';
                            return;
                        }
                        if (status) status.textContent = rows.length + ' match' + (rows.length === 1 ? '' : 'es') + '. Click to add.';
                        var html = '';
                        for (var i = 0; i < rows.length; i++) {
                            var row = rows[i] || {};
                            var code = row.Code || '';
                            var name = row.Name || '';
                            var email = row.Email || '';
                            html += '<li><button type="button" data-code="' + itsmEscHtml(code) + '">'
                                + '<span class="mail-emp-code">' + itsmEscHtml(code) + '</span>'
                                + '<span class="mail-emp-name">' + itsmEscHtml(name) + '</span>'
                                + (email ? '<span class="mail-emp-email">' + itsmEscHtml(email) + '</span>' : '')
                                + '</button></li>';
                        }
                        results.innerHTML = html;
                        var buttons = results.querySelectorAll('button[data-code]');
                        for (var b = 0; b < buttons.length; b++) {
                            buttons[b].onclick = function () {
                                itsmAppendResendCode(this.getAttribute('data-code'));
                                return false;
                            };
                        }
                    },
                    error: function () {
                        if (status) status.textContent = 'Search failed. Try again.';
                    }
                });
            } else if (status) {
                status.textContent = 'Search is unavailable on this page.';
            }
        }

        function itsmScheduleResendEmpSearch() {
            if (itsmResendEmpTimer) clearTimeout(itsmResendEmpTimer);
            itsmResendEmpTimer = setTimeout(itsmRunResendEmpSearch, 280);
        }

        function itsmToggleMailBody(button) {
            var card = button.closest ? button.closest('.mail-card') : null;
            var body = card ? card.querySelector('.mail-body') : null;
            if (!body) return false;
            var open = !body.classList.contains('is-open');
            if (open) body.classList.add('is-open');
            else body.classList.remove('is-open');
            var icon = button.querySelector('i');
            if (icon) icon.className = open ? 'fa fa-eye-slash' : 'fa fa-eye';
            button.setAttribute('aria-pressed', open ? 'true' : 'false');
            return false;
        }

        function itsmToggleExport(forceOpen) {
            itsmSetDrawer('export-open', forceOpen);
            return false;
        }

        function itsmOpenAttachment(url, name, kind) {
            var viewer = document.getElementById('itsmAttachViewer');
            var frame = document.getElementById('itsmAttachFrame');
            var img = document.getElementById('itsmAttachImage');
            var title = document.getElementById('itsmAttachTitle');
            var download = document.getElementById('itsmAttachDownload');
            if (!viewer || !frame || !img) return false;
            title.textContent = name || 'Attachment';
            if (download) {
                var inline = url.indexOf('inline=1');
                download.href = inline >= 0 ? url.substring(0, inline).replace(/[&?]$/, '') : url;
            }
            if (kind === 'image') {
                frame.style.display = 'none';
                frame.src = 'about:blank';
                img.style.display = 'block';
                img.src = url;
            } else {
                img.style.display = 'none';
                img.removeAttribute('src');
                frame.style.display = 'block';
                frame.src = url;
            }
            viewer.classList.add('open');
            return false;
        }

        function itsmCloseAttachment() {
            var viewer = document.getElementById('itsmAttachViewer');
            var frame = document.getElementById('itsmAttachFrame');
            var img = document.getElementById('itsmAttachImage');
            if (viewer) viewer.classList.remove('open');
            if (frame) frame.src = 'about:blank';
            if (img) img.removeAttribute('src');
            return false;
        }

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape') itsmCloseAttachment();
        });

        function itsmSplitTatFact(line) {
            var heads = ['SLA ', 'Due ', 'Warning ', 'Paused ', 'Stopped ', 'Assigned ', 'In Progress '];
            var i;
            for (i = 0; i < heads.length; i++) {
                if (line.indexOf(heads[i]) === 0) {
                    return [heads[i].replace(/\s+$/, ''), line.substring(heads[i].length).trim() || line];
                }
            }
            if (/business hours left$/i.test(line)) return ['Remaining', line];
            if (/business hours$/i.test(line)) return ['Used', line];
            return ['Status', line];
        }

        function itsmShapeTatFacts() {
            var nodes = document.querySelectorAll('.tat-detail');
            var n, text, lines, dl, r, parts, row, dt, dd;
            for (n = 0; n < nodes.length; n++) {
                if (nodes[n].getAttribute('data-shaped') === '1') continue;
                text = (nodes[n].innerText || '').replace(/\u00a0/g, ' ');
                lines = text.split(/\n/).map(function (s) { return s.trim(); }).filter(function (s) { return s.length > 0; });
                if (!lines.length) continue;
                dl = document.createElement('dl');
                dl.className = 'tat-facts';
                for (r = 0; r < lines.length; r++) {
                    parts = itsmSplitTatFact(lines[r]);
                    row = document.createElement('div');
                    row.className = 'tat-fact';
                    dt = document.createElement('dt');
                    dt.textContent = parts[0];
                    dd = document.createElement('dd');
                    dd.textContent = parts[1];
                    row.appendChild(dt);
                    row.appendChild(dd);
                    dl.appendChild(row);
                }
                nodes[n].textContent = '';
                nodes[n].appendChild(dl);
                nodes[n].setAttribute('data-shaped', '1');
            }
        }

        function itsmMarkFocus() {
            var priority = document.querySelector('.badge-priority');
            var level, cards, acting, actingName, i, head, body, label, value;
            var facts, row, name, val, track, breached, hot, auditRows, gaps;
            if (priority) {
                level = (priority.textContent || '').trim().match(/^P([1-4])\b/);
                if (level) priority.classList.add('badge-p' + level[1]);
            }
            acting = document.querySelector('.acting-name');
            actingName = acting ? acting.textContent.trim() : '';
            cards = document.querySelectorAll('.meta-card');
            for (i = 0; i < cards.length; i++) {
                head = cards[i].querySelector('.meta-card-head');
                body = cards[i].querySelector('.meta-card-body');
                if (!head || !body) continue;
                label = head.textContent.trim();
                value = body.textContent.trim();
                if ((label === 'Impact' || label === 'Urgency') && /high|critical|halted/i.test(value)) {
                    cards[i].classList.add('meta-focus-alert');
                }
                if (label === 'Assignee' && actingName && value.indexOf(actingName) !== -1) {
                    cards[i].classList.add('meta-focus-mine');
                }
            }
            facts = document.querySelectorAll('.tat-fact');
            for (i = 0; i < facts.length; i++) {
                row = facts[i];
                name = (row.querySelector('dt').textContent || '').trim().toLowerCase();
                val = (row.querySelector('dd').textContent || '').trim().toLowerCase();
                track = row.closest ? row.closest('.itsm-track') : null;
                breached = track && track.querySelector('.tat-breached');
                hot = track && (breached || track.querySelector('.tat-at-risk'));
                if (name === 'sla' && /breach|late/.test(val)) row.classList.add('tat-fact-alert');
                else if (name === 'remaining' && /0 business hours/.test(val) && hot) row.classList.add('tat-fact-alert');
                else if (name === 'due' && breached) row.classList.add('tat-fact-alert');
                else if (name === 'warning' && hot) row.classList.add('tat-fact-warn');
                else if ((name === 'status' || name === 'assigned' || name === 'in progress')
                    && /not started|awaiting|not yet/.test(val) && hot) row.classList.add('tat-fact-warn');
            }
            auditRows = document.querySelectorAll('.audit-table tr');
            for (i = 0; i < auditRows.length; i++) {
                if (auditRows[i].querySelector('td')) {
                    auditRows[i].classList.add('audit-latest');
                    break;
                }
            }
            gaps = document.querySelectorAll('.audit-gap');
            for (i = 0; i < gaps.length; i++) {
                if (/hour|\d+\s*h\b/i.test(gaps[i].textContent || '')) gaps[i].classList.add('audit-gap-long');
            }
        }

        // Adds Read more to audit Detail cells whose text is clamped.
        function itsmAuditReadMore() {
            var cells = document.querySelectorAll('.audit-detail'), i, cell, btn;
            for (i = 0; i < cells.length; i++) {
                cell = cells[i];
                if (cell.getAttribute('data-more') === '1') continue;
                if (cell.scrollHeight <= cell.clientHeight + 1) continue;
                cell.setAttribute('data-more', '1');
                btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'audit-more';
                btn.textContent = 'Read more';
                btn.setAttribute('aria-expanded', 'false');
                btn.addEventListener('click', (function (box, button) {
                    return function () {
                        var open = box.classList.toggle('expanded');
                        button.textContent = open ? 'Show less' : 'Read more';
                        button.setAttribute('aria-expanded', open ? 'true' : 'false');
                    };
                })(cell, btn));
                cell.parentNode.appendChild(btn);
            }
        }

        // The Assignee and Requester cards open that person's profile panel.
        function itsmBindProfileCard(cardTitle, modalId, tip) {
            var modal = document.getElementById(modalId);
            var heads = document.querySelectorAll('.meta-card-head'), card = null, i, hint, lastFocus = null;
            if (!modal) return;
            for (i = 0; i < heads.length; i++) {
                if ((heads[i].textContent || '').replace(/\s+/g, ' ').trim() === cardTitle) {
                    card = heads[i].parentNode;
                    break;
                }
            }
            if (!card || card.getAttribute('data-ap') === '1') return;
            var body = card.querySelector('.meta-card-body');
            if (cardTitle === 'Assignee' && body && (body.textContent || '').indexOf('No agent required') !== -1) return;
            card.setAttribute('data-ap', '1');
            card.classList.add('ap-clickable');
            card.setAttribute('role', 'button');
            card.setAttribute('tabindex', '0');
            card.setAttribute('aria-haspopup', 'dialog');
            card.setAttribute('title', tip);
            hint = document.createElement('span');
            hint.className = 'ap-hint';
            hint.textContent = 'View details';
            card.querySelector('.meta-card-body').appendChild(hint);

            function open() {
                lastFocus = document.activeElement;
                modal.hidden = false;
                modal.querySelector('.ap-close').focus();
            }
            function close() {
                modal.hidden = true;
                if (lastFocus && lastFocus.focus) lastFocus.focus();
            }
            card.addEventListener('click', open);
            card.addEventListener('keydown', function (e) {
                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); open(); }
            });
            modal.querySelector('.ap-close').addEventListener('click', close);
            modal.addEventListener('click', function (e) { if (e.target === modal) close(); });
            document.addEventListener('keydown', function (e) {
                if (e.key === 'Escape' && !modal.hidden) close();
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            itsmShapeTatFacts();
            itsmMarkFocus();
            itsmAuditReadMore();
            itsmBindProfileCard('Assignee', 'assigneeProfileModal', 'View agent details');
            itsmBindProfileCard('Requester', 'requesterProfileModal', 'View requester details');
        });
        window.addEventListener('load', itsmAuditReadMore);
    </script>

</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="ContentPlaceHolder1" runat="server">
    <itsm:Processing runat="server" />
    <itsm:Dialog runat="server" />
    <asp:Literal ID="litProfilePanels" runat="server" />
    <div class="right_col" role="main">
        <div class="row">
            <div class="col-md-12 col-sm-12 col-xs-12">
                <div class="ticket-detail-grid">

            <!-- Tenant Badge (requirement §23) — populated from ticket data, read-only -->
            <asp:Panel ID="pnlTenantBadge" runat="server" Visible="false">
                <div class="tenant-badge-bar">
                    <span class="tenant-label">Tenant:</span>
                    <span class="tenant-value">
                        <asp:Label ID="lblTenantBadge" runat="server" />
                    </span>
                </div>
            </asp:Panel>

            <!-- Header Row (CSS Flexbox) -->
            <div class="x_panel" style="margin-bottom: 0;">
                <div class="x_title">
                    <div class="ticket-detail-header">
                        <div>
                            <a href="TicketList.aspx" class="btn btn-default btn-sm">
                                <i class="fa fa-arrow-left"></i> Back to Queue
                            </a>
                            <span class="ticket-number" style="margin-left: 10px;">
                                <asp:Label ID="lblTicketNumber" runat="server" />
                            </span>
                            <asp:Label ID="lblStatusBadge" runat="server" CssClass="badge-status"
                                Style="margin-left: 8px;" />
                        </div>
                        <div class="ticket-levels">
                            <asp:Label ID="lblPriorityBadge" runat="server" CssClass="badge-priority" />
                            <asp:Label ID="lblImpactBadge" runat="server" CssClass="badge-fact" />
                            <asp:Label ID="lblUrgencyBadge" runat="server" CssClass="badge-fact" />
                        </div>
                    </div>
                    <div class="clearfix"></div>
                </div>
                <div class="x_content">
                    <asp:Label ID="lblMessage" runat="server" Font-Bold="true"
                        Style="display: block; margin-bottom: 10px;"></asp:Label>

                    <!-- Not Found -->
                    <asp:Panel ID="pnlNotFound" runat="server" Visible="false">
                        <div class="alert alert-warning">Ticket not found or you do not have access.</div>
                    </asp:Panel>

                    <!-- Ticket Content -->
                    <asp:Panel ID="pnlTicketContent" runat="server" Visible="false">

                        <div class="ticket-meta">
                            <div class="meta-card">
                                <div class="meta-card-head">Title</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblTitle" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Request Type</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblRequestType" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Requester</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblRequester" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Assignee</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblAssignee" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Category</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblCategory" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Branch</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblBranch" runat="server" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Impact</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblImpactUrgency" runat="server" CssClass="fact-value" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Urgency</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblUrgency" runat="server" CssClass="fact-value" />
                                </div>
                            </div>
                            <div class="meta-card">
                                <div class="meta-card-head">Created</div>
                                <div class="meta-card-body">
                                    <asp:Label ID="lblCreatedOn" runat="server" />
                                </div>
                            </div>
                        </div>
                        <div class="itsm-stage">
                            <div class="itsm-tracks">
                                <article class="itsm-track">
                                    <div class="itsm-track-head">Closure TAT</div>
                                    <div class="itsm-track-body">
                                        <asp:Literal ID="litClosureClock" runat="server" Mode="PassThrough" />
                                        <div class="itsm-track-copy">
                                            <asp:Label ID="lblSlaResponse" runat="server" Text="—" CssClass="sla-analysis tat-detail" />
                                        </div>
                                    </div>
                                    <asp:Literal ID="litClosureMiles" runat="server" Mode="PassThrough" />
                                </article>
                                <article class="itsm-track">
                                    <div class="itsm-track-head">Resolution TAT</div>
                                    <div class="itsm-track-body">
                                        <asp:Literal ID="litResolutionClock" runat="server" Mode="PassThrough" />
                                        <div class="itsm-track-copy">
                                            <asp:Label ID="lblSlaResolution" runat="server" Text="—" CssClass="sla-analysis tat-detail" />
                                        </div>
                                    </div>
                                    <asp:Literal ID="litResolutionMiles" runat="server" Mode="PassThrough" />
                                </article>
                            </div>
                            <div class="itsm-path">
                                <div class="meta-label">Path</div>
                                <asp:Literal ID="litJourney" runat="server" Mode="PassThrough" />
                            </div>
                        </div>

                        <!-- Description -->
                        <div class="detail-section section-description">
                            <div class="section-title"><i class="fa fa-align-left" aria-hidden="true"></i> Description</div>
                            <%-- No whitespace around the label: pre-wrap would render it as a blank first line. --%>
                            <div class="itsm-prewrap description-body"><asp:Label ID="lblDescription" runat="server" /></div>
                        </div>

                        <asp:Panel ID="pnlFilesApprovalsPair" runat="server" CssClass="detail-pair is-side">
                        <div class="detail-section section-files">
                            <div class="section-title">Attachments</div>
                            <asp:Label ID="lblNoAttachments" runat="server" Text="No attachments." Visible="false" />
                            <div class="attach-grid">
                            <asp:Repeater ID="rptAttachments" runat="server">
                                <ItemTemplate>
                                    <div class="attach-card">
                                        <%# AttachmentPreviewMarkup(Eval("Id"), Eval("FileName")) %>
                                        <div class="attach-meta">
                                            <div class="attach-name"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("FileName"))) %></div>
                                            <div class="attach-sub">
                                                <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("AttachmentPurpose"))) %>
                                                <%# Eval("UploadedOn", "{0:dd-MMM-yyyy HH:mm}") %>
                                                <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("UploadedByName"))) %>
                                            </div>
                                            <%# AttachmentOpenButton(Eval("Id"), Eval("FileName")) %>
                                            <a class="btn btn-link btn-xs" href="<%# AttachmentFileUrl(Eval("Id"), false) %>">Download</a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            </div>
                        </div>

                        <asp:Repeater ID="rptApprovals" runat="server">
                            <HeaderTemplate>
                                <div class="detail-section section-approval">
                                <div class="section-title">Approval History</div>
                                <p class="approval-note">Shown in approval order. The gap is the time from the previous approver's action to this one.</p>
                                <ul class="approval-rail">
                            </HeaderTemplate>
                            <FooterTemplate>
                                </ul>
                                </div>
                            </FooterTemplate>
                            <ItemTemplate>
                                <li class='approval-card <%# ApprovalCardClass(Eval("ApprovalStatus")) %>'>
                                    <%# ApprovalGapMarkup(Eval("GapText")) %>
                                    <div class="approval-marker"><span class="approval-dot" aria-hidden="true"></span></div>
                                    <div class="approval-body">
                                        <div class="approval-head">
                                            <span class="approval-level"><%# System.Web.HttpUtility.HtmlEncode(ApprovalLevelLabel(Eval("ApprovalLevel"))) %></span>
                                            <span class='approval-status <%# ApprovalStatusClass(Eval("ApprovalStatus")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ApprovalStatus"))) %></span>
                                            <span class="approval-when"><%# System.Web.HttpUtility.HtmlEncode(ApprovalWhenText(Eval("ActionedOn"), Eval("ApprovalStatus"))) %></span>
                                        </div>
                                        <div class="approval-person">
                                            <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ApproverName"))) %>
                                            <%# ApprovalCodeMarkup(Eval("ApproverCode")) %>
                                        </div>
                                        <%# ApprovalCommentsMarkup(Eval("Comments")) %>
                                    </div>
                                </li>
                            </ItemTemplate>
                        </asp:Repeater>
                        </asp:Panel>

                        <asp:Panel ID="pnlResolution" runat="server" Visible="false" CssClass="detail-section section-resolution">
                            <div class="section-title">Resolution</div>
                            <div class="itsm-prewrap" style="background: #f8f9fa; padding: 12px; border-radius: 4px; margin-bottom: 15px;"><asp:Label ID="lblResolution" runat="server" /></div>
                            <asp:Repeater ID="rptResolutionNotes" runat="server">
                                <HeaderTemplate><div class="section-title" style="font-size:13px;">Further resolution notes</div><ul class="resolution-notes"></HeaderTemplate>
                                <ItemTemplate>
                                    <li>
                                        <div class="resolution-note-meta">
                                            <%# Eval("ActionedOn", "{0:dd-MMM-yyyy HH:mm}") %> &middot;
                                            <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ActorName"))) %>
                                        </div>
                                        <div class="resolution-note-text itsm-prewrap"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Detail"))) %></div>
                                    </li>
                                </ItemTemplate>
                                <FooterTemplate></ul></FooterTemplate>
                            </asp:Repeater>
                            <asp:Panel ID="pnlResolutionUpload" runat="server" Visible="false" CssClass="resolution-add">
                                <div class="form-group" style="margin-bottom: 15px;">
                                    <label for="<%= txtResolutionNote.ClientID %>">Add to the resolution</label>
                                    <div style="color:#666;font-size:12px;margin-bottom:6px;">
                                        While the ticket is Resolved, the assignee may paste a further note (up to 1000 characters each, as many notes as needed) and upload one or more files, including a .zip archive (up to 20 MB each). This stops when the ticket is Closed, manually or automatically 72 hours after resolution. Earlier notes and files are kept.
                                    </div>
                                    <asp:TextBox ID="txtResolutionNote" runat="server" CssClass="form-control input-sm"
                                        TextMode="MultiLine" Rows="6" MaxLength="1000"
                                        placeholder="Paste or type a further resolution note (optional)"
                                        oninput="itsmNoteCount(this);" />
                                    <div class="note-count" id="resolutionNoteCount">0 / 1000</div>
                                    <asp:FileUpload ID="fuResolutionAttachment" runat="server" AllowMultiple="true"
                                        accept=".pdf,.doc,.docx,.xls,.xlsx,.txt,.csv,.png,.jpg,.jpeg,.gif,.zip" />
                                    <asp:Button ID="btnUploadResolution" runat="server"
                                        Text="Add note / file(s)"
                                        CssClass="btn btn-primary btn-sm"
                                        style="margin-top: 8px;"
                                        CausesValidation="false"
                                        OnClick="btnUploadResolution_Click" />
                                </div>
                            </asp:Panel>
                        </asp:Panel>

                        <!-- Action Panel — Status Change -->
                        <asp:Panel ID="pnlActions" runat="server" Visible="true" CssClass="detail-section section-actions">
                            <div class="section-title">Actions</div>
                            <div class="acting-as">Acting as <%= ActingAsMarkup() %></div>
                            <asp:Label ID="lblApprovalGate" runat="server" Visible="false" CssClass="approval-gate" />
                            <asp:Panel ID="pnlWorkActions" runat="server" CssClass="action-stack">
                                <asp:Panel ID="pnlStatusAction" runat="server" CssClass="action-card action-card-focus">
                                    <div class="action-card-head">Status</div>
                                    <div class="action-card-body">
                                        <div class="action-row">
                                            <div class="form-group">
                                                <label>Status</label>
                                                <asp:DropDownList ID="ddlTargetStatus" runat="server"
                                                    CssClass="form-control input-sm"
                                                    AppendDataBoundItems="true" Width="180px"
                                                    AutoPostBack="false"
                                                    onchange="return itsmStatusActionSelected(this);"
                                                    OnSelectedIndexChanged="ddlTargetStatus_SelectedIndexChanged">
                                                    <asp:ListItem Text="-- Select Action --" Value="" />
                                                </asp:DropDownList>
                                            </div>
                                            <div class="form-group" id="divHoldClass" runat="server" visible="true" style="display: none;">
                                                <label>Hold reason <span class="text-danger">*</span></label>
                                                <asp:DropDownList ID="ddlHoldClass" runat="server"
                                                    CssClass="form-control input-sm" Width="180px">
                                                    <asp:ListItem Text="-- Select reason --" Value="" />
                                                    <asp:ListItem Text="Requester" Value="Requester" />
                                                    <asp:ListItem Text="Vendor" Value="Vendor" />
                                                    <asp:ListItem Text="Internal" Value="Internal" />
                                                </asp:DropDownList>
                                            </div>
                                            <div class="form-group" id="divResolution" runat="server" visible="true" style="display: none;">
                                                <label><asp:Label ID="lblActionReason" runat="server" Text="Resolution summary" /> <span class="text-danger">*</span></label>
                                                <asp:TextBox ID="txtResolution" runat="server" CssClass="form-control input-sm"
                                                    TextMode="MultiLine" Rows="3" Width="350px" MaxLength="1000"
                                                    placeholder="Required" />
                                            </div>
                                        </div>
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlTakeOwnership" runat="server" Visible="false" CssClass="action-card">
                                    <div class="action-card-head">Ownership</div>
                                    <div class="action-card-body">
                                        <asp:Button ID="btnTakeOwnership" runat="server" Text="Take ownership"
                                            CssClass="btn btn-primary btn-sm"
                                            OnClick="btnTakeOwnership_Click" />
                                    </div>
                                </asp:Panel>

                                <asp:Panel ID="pnlAssigneeTools" runat="server" CssClass="action-stack">
                                    <div class="action-card">
                                        <div class="action-card-head">Reassign</div>
                                        <div class="action-card-body">
                                            <div class="action-row">
                                                <div class="form-group">
                                                    <label>Reassign To</label>
                                                    <asp:DropDownList ID="ddlReassignTo" runat="server"
                                                        CssClass="form-control input-sm"
                                                        AppendDataBoundItems="true" Width="280px">
                                                        <asp:ListItem Text="-- Select Agent --" Value="" />
                                                    </asp:DropDownList>
                                                </div>
                                                <div class="form-group">
                                                    <label>Reassignment reason <span class="text-danger">*</span></label>
                                                    <asp:TextBox ID="txtReassignReason" runat="server"
                                                        CssClass="form-control input-sm" Width="260px" MaxLength="1000"
                                                        placeholder="Required" />
                                                </div>
                                                <div class="form-group">
                                                    <asp:Button ID="btnReassign" runat="server" Text="Reassign"
                                                        CssClass="btn btn-warning btn-sm"
                                                        OnClick="btnReassign_Click" />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="action-card">
                                        <div class="action-card-head">Category</div>
                                        <div class="action-card-body">
                                            <p class="action-note">Change Parent Category, Category, and optional Sub-Category. A reason is required and is written to the Audit Trail. Assignee and support group stay as they are. Only categories available for this ticket's request type are listed.</p>
                                            <asp:Label ID="lblTaxonomyHint" runat="server" Visible="false"
                                                CssClass="alert alert-warning taxonomy-hint" role="note" />
                                            <div class="action-row">
                                                <div class="form-group">
                                                    <label>Parent Category</label>
                                                    <asp:DropDownList ID="ddlTaxonomyParent" runat="server"
                                                        CssClass="form-control input-sm" Width="220px"
                                                        AutoPostBack="true"
                                                        OnSelectedIndexChanged="ddlTaxonomyParent_SelectedIndexChanged" />
                                                </div>
                                                <div class="form-group">
                                                    <label>Category</label>
                                                    <asp:DropDownList ID="ddlTaxonomyCategory" runat="server"
                                                        CssClass="form-control input-sm" Width="220px"
                                                        AutoPostBack="true"
                                                        OnSelectedIndexChanged="ddlTaxonomyCategory_SelectedIndexChanged" />
                                                </div>
                                                <div class="form-group">
                                                    <label>Sub-Category</label>
                                                    <asp:DropDownList ID="ddlTaxonomySubCategory" runat="server"
                                                        CssClass="form-control input-sm" Width="220px" />
                                                </div>
                                                <div class="form-group">
                                                    <label>Reason <span class="text-danger">*</span></label>
                                                    <asp:TextBox ID="txtCategoryReason" runat="server"
                                                        CssClass="form-control input-sm" Width="260px"
                                                        MaxLength="1000"
                                                        placeholder="Required for the audit trail" />
                                                </div>
                                                <div class="form-group">
                                                    <asp:Button ID="btnUpdateCategory" runat="server" Text="Update category"
                                                        CssClass="btn btn-primary btn-sm"
                                                        OnClick="btnUpdateCategory_Click" />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="action-card">
                                        <div class="action-card-head">Impact &amp; Urgency</div>
                                        <div class="action-card-body">
                                            <p class="action-note">Assignee can adjust these while working the ticket. Priority recalculates from the matrix. Changes are written to the Audit Trail.</p>
                                            <div class="action-row">
                                                <div class="form-group">
                                                    <label>Impact</label>
                                                    <asp:DropDownList ID="ddlImpact" runat="server"
                                                        CssClass="form-control input-sm"
                                                        AppendDataBoundItems="true" Width="200px">
                                                        <asp:ListItem Text="-- Select Impact --" Value="" />
                                                    </asp:DropDownList>
                                                </div>
                                                <div class="form-group">
                                                    <label>Urgency</label>
                                                    <asp:DropDownList ID="ddlUrgency" runat="server"
                                                        CssClass="form-control input-sm"
                                                        AppendDataBoundItems="true" Width="200px">
                                                        <asp:ListItem Text="-- Select Urgency --" Value="" />
                                                    </asp:DropDownList>
                                                </div>
                                                <div class="form-group">
                                                    <label>Reason</label>
                                                    <asp:TextBox ID="txtImpactUrgencyReason" runat="server"
                                                        CssClass="form-control input-sm" Width="260px"
                                                        MaxLength="1000"
                                                        placeholder="Optional note for the audit trail" />
                                                </div>
                                                <div class="form-group">
                                                    <asp:Button ID="btnUpdateImpactUrgency" runat="server" Text="Update"
                                                        CssClass="btn btn-primary btn-sm"
                                                        OnClick="btnUpdateImpactUrgency_Click" />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                    <div class="action-card">
                                        <div class="action-card-head">Priority</div>
                                        <div class="action-card-body">
                                            <div class="action-row">
                                                <div class="form-group">
                                                    <label>Override Priority</label>
                                                    <asp:DropDownList ID="ddlOverridePriority" runat="server"
                                                        CssClass="form-control input-sm"
                                                        AppendDataBoundItems="true" Width="180px">
                                                        <asp:ListItem Text="-- Select Priority --" Value="" />
                                                    </asp:DropDownList>
                                                </div>
                                                <div class="form-group">
                                                    <label>Override Reason <span class="text-danger">*</span></label>
                                                    <asp:TextBox ID="txtOverrideReason" runat="server"
                                                        CssClass="form-control input-sm" Width="260px"
                                                        MaxLength="1000"
                                                        placeholder="Mandatory ITGC justification" />
                                                </div>
                                                <div class="form-group">
                                                    <asp:Button ID="btnOverridePriority" runat="server" Text="Override"
                                                        CssClass="btn btn-info btn-sm"
                                                        OnClick="btnOverridePriority_Click" />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </asp:Panel>
                            </asp:Panel>

                            <asp:Panel ID="pnlApprovalActions" runat="server" Visible="false" CssClass="action-card" style="margin-top: 12px;">
                                <div class="action-card-head">Approval</div>
                                <div class="action-card-body">
                                    <div class="action-row">
                                        <div class="form-group">
                                            <asp:Button ID="btnApprove" runat="server" Text="Approve"
                                                CssClass="btn btn-success btn-sm"
                                                OnClick="btnApprove_Click" />
                                        </div>
                                        <div class="form-group">
                                            <label>Rejection Reason <span class="text-danger">*</span></label>
                                            <asp:TextBox ID="txtRejectionReason" runat="server"
                                                CssClass="form-control input-sm" Width="300px" MaxLength="500"
                                                placeholder="Mandatory for rejection" />
                                        </div>
                                        <div class="form-group">
                                            <asp:Button ID="btnReject" runat="server" Text="Reject"
                                                CssClass="btn btn-danger btn-sm"
                                                OnClick="btnReject_Click" />
                                        </div>
                                    </div>
                                </div>
                            </asp:Panel>

                            <asp:Panel ID="pnlWorkflowRetrigger" runat="server" Visible="false" CssClass="action-card retrigger-card" style="margin-top: 12px;">
                                <div class="action-card-head">Re-trigger approval workflow (ITSM Admin)</div>
                                <div class="action-card-body">
                                    <p class="action-note">Use this when the ticket went to the wrong approver, for example because the requester's reporting manager was not mapped or had a wrong email when the ticket was raised. Correct the employee master first. Replaced approval steps stay in the Approval History as Superseded. Assignee, priority, and SLA clocks are not changed.</p>
                                    <div class="retrigger-grid">
                                        <div>
                                            <div class="retrigger-label">Waiting now</div>
                                            <asp:Literal ID="litRetriggerCurrent" runat="server" Mode="PassThrough" />
                                        </div>
                                        <div>
                                            <div class="retrigger-label">A restart would send it to</div>
                                            <asp:Literal ID="litRetriggerPlanned" runat="server" Mode="PassThrough" />
                                        </div>
                                    </div>
                                    <asp:Literal ID="litRetriggerNotes" runat="server" Mode="PassThrough" />
                                    <div class="form-group" style="margin: 10px 0;">
                                        <label for="<%= txtRetriggerReason.ClientID %>">Reason <span class="text-danger">*</span></label>
                                        <asp:TextBox ID="txtRetriggerReason" runat="server" CssClass="form-control input-sm"
                                            MaxLength="400" Width="420px"
                                            placeholder="Required. Written to the Audit Trail and the approval mail." />
                                    </div>
                                    <div class="action-row">
                                        <div class="form-group">
                                            <asp:Button ID="btnRestartWorkflow" runat="server" Text="Restart full flow"
                                                CssClass="btn btn-warning btn-sm"
                                                CausesValidation="false"
                                                OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Restart approval workflow', message: 'Every pending approval step becomes Superseded and the approval flow starts again from step one, using the employee master as it is now. New approval requests are mailed. Continue?', okText: 'Restart', tone: 'warning' });"
                                                OnClick="btnRestartWorkflow_Click" />
                                        </div>
                                    </div>
                                    <asp:Panel ID="pnlRerouteStep" runat="server" CssClass="action-row" style="margin-top: 12px;">
                                        <div class="form-group">
                                            <label>Pending step</label>
                                            <asp:DropDownList ID="ddlRerouteStep" runat="server"
                                                CssClass="form-control input-sm" Width="280px" />
                                        </div>
                                        <div class="form-group" style="min-width: 300px;">
                                            <label>New approver</label>
                                            <uc:EmployeePicker ID="pickRerouteApprover" runat="server"
                                                Multiple="false" ActiveOnly="true" RequireEmail="true" />
                                        </div>
                                        <div class="form-group">
                                            <asp:Button ID="btnRerouteStep" runat="server" Text="Re-route step"
                                                CssClass="btn btn-primary btn-sm"
                                                CausesValidation="false"
                                                OnClientClick="return ItsmDialog.confirmClick(this, { title: 'Re-route approval step', message: 'The selected pending step becomes Superseded and the new approver receives the approval request. Continue?', okText: 'Re-route', tone: 'warning' });"
                                                OnClick="btnRerouteStep_Click" />
                                        </div>
                                    </asp:Panel>
                                </div>
                            </asp:Panel>
                        </asp:Panel>

                        <asp:LinkButton ID="btnRefreshTicket" runat="server"
                            CssClass="refresh-toggle"
                            CausesValidation="false"
                            ToolTip="Refresh ticket"
                            OnClick="btnRefreshTicket_Click">
                            <i class="fa fa-refresh" aria-hidden="true"></i>
                            <span class="sr-only">Refresh</span>
                        </asp:LinkButton>
                        <button type="button" class="chat-toggle" onclick="return itsmToggleChat();">
                            <i class="fa fa-comments"></i> Conversation
                            <asp:Label ID="lblChatCount" runat="server" CssClass="chat-count" />
                        </button>
                        <button type="button" class="mail-toggle" onclick="return itsmToggleMail();">
                            <i class="fa fa-envelope"></i> Mail
                            <asp:Label ID="lblMailCount" runat="server" CssClass="mail-count" />
                        </button>
                        <button type="button" class="export-toggle" onclick="return itsmToggleExport();">
                            <i class="fa fa-download"></i> Export
                        </button>
                        <div class="chat-backdrop" onclick="return itsmToggleChat(false);"></div>
                        <div class="chat-drawer">
                            <div class="chat-head">
                                <div>
                                    <h4>Conversation</h4>
                                    <p>Requester on the left, agents on the right.</p>
                                </div>
                                <button type="button" class="chat-close" onclick="return itsmToggleChat(false);" aria-label="Close conversation">&times;</button>
                            </div>
                            <div class="chat-thread" id="itsmChatThread">
                                <asp:Panel ID="pnlChatEmpty" runat="server" CssClass="chat-empty" Visible="false">
                                    No messages yet. Messages between the requester and the agents will appear here.
                                </asp:Panel>
                                <asp:Repeater ID="rptComments" runat="server">
                                    <ItemTemplate>
                                        <div class='chat-row <%# IsRequesterMessage(Eval("CreatedByCode")) ? "theirs" : "mine" %> <%# Convert.ToBoolean(Eval("IsInternal")) ? "internal" : "" %>'>
                                            <div class="chat-bubble">
                                                <div class="chat-meta">
                                                    <span class="chat-role"><%# CommentRoleLabel(Eval("CreatedByCode"), Eval("IsInternal")) %></span>
                                                    · <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("CreatedByName"))) %>
                                                    · <%# Eval("CreatedOn", "{0:dd-MMM-yyyy HH:mm}") %>
                                                </div>
                                                <div class="chat-text"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("CommentText"))) %></div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                            <asp:Panel ID="pnlChatCompose" runat="server" CssClass="chat-compose">
                                <asp:TextBox ID="txtComment" runat="server" CssClass="form-control"
                                    TextMode="MultiLine" Rows="3"
                                    placeholder="Write a message..." MaxLength="1000" />
                                <asp:CheckBox ID="chkInternal" runat="server" Text="Internal note" />
                                <asp:Button ID="btnAddComment" runat="server" Text="Send"
                                    CssClass="btn btn-primary btn-sm" style="margin-top: 8px;"
                                    OnClick="btnAddComment_Click" />
                            </asp:Panel>
                        </div>

                        <div class="mail-backdrop" onclick="return itsmToggleMail(false);"></div>
                        <div class="mail-drawer">
                            <div class="mail-head">
                                <div>
                                    <h4>Mail</h4>
                                    <p><asp:Label ID="lblMailScope" runat="server" /></p>
                                </div>
                                <button type="button" class="mail-close" onclick="return itsmToggleMail(false);" aria-label="Close mail">&times;</button>
                            </div>
                            <div class="mail-thread" id="itsmMailThread">
                                <asp:Panel ID="pnlMailEmpty" runat="server" CssClass="mail-empty" Visible="false">
                                    <asp:Label ID="lblMailEmpty" runat="server" />
                                </asp:Panel>
                                <asp:Repeater ID="rptMailSteps" runat="server"
                                    OnItemCommand="rptMailSteps_ItemCommand"
                                    OnItemDataBound="rptMailSteps_ItemDataBound">
                                    <ItemTemplate>
                                        <div class="mail-step">
                                            <div class="mail-step-head">
                                                <span class="mail-step-label"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Label"))) %></span>
                                                <span class='mail-step-status <%# MailStepStatusClass(Eval("Status")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Status"))) %></span>
                                                <asp:LinkButton ID="btnPrepareStepResend" runat="server"
                                                    CommandName="PrepareResend"
                                                    CommandArgument='<%# Eval("LatestQueueId") %>'
                                                    CausesValidation="false"
                                                    CssClass="btn btn-primary btn-sm">Resend</asp:LinkButton>
                                            </div>
                                            <asp:Repeater ID="rptMailNotices" runat="server" OnItemCommand="rptMailNotices_ItemCommand">
                                                <ItemTemplate>
                                                    <div class="mail-card">
                                                        <div class="mail-subject"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Subject"))) %></div>
                                                        <div class="mail-meta">
                                                            <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("RecipientName"))) %>
                                                            &#183; Current address <%# System.Web.HttpUtility.HtmlEncode(MailAddress(Eval("CurrentAddress"))) %>
                                                            &#183; Queued address <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("QueuedAddress"))) %>
                                                            &#183; <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Status"))) %>
                                                            &#183; <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("QueuedOnText"))) %>
                                                        </div>
                                                        <div class="mail-extra mail-meta"><%# System.Web.HttpUtility.HtmlEncode(MailTiming(Eval("SentOnText"), Eval("ErrorMessage"))) %></div>
                                                        <div class="mail-tools">
                                                            <button type="button" class="mail-preview" onclick="return itsmToggleMailBody(this);" aria-label="Preview message" title="Preview message">
                                                                <i class="fa fa-eye"></i>
                                                            </button>
                                                            <asp:LinkButton ID="btnPrepareNoticeResend" runat="server"
                                                                CommandName="PrepareResend"
                                                                CommandArgument='<%# Eval("Id") %>'
                                                                CausesValidation="false"
                                                                CssClass="btn btn-primary btn-sm">Resend</asp:LinkButton>
                                                        </div>
                                                        <div class="mail-body"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("BodyText"))) %></div>
                                                    </div>
                                                </ItemTemplate>
                                            </asp:Repeater>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                                <asp:HiddenField ID="hfResendQueueId" runat="server" />
                                <asp:HiddenField ID="hfResendToCodes" runat="server" />
                                <asp:HiddenField ID="hfResendCcCodes" runat="server" />
                                <asp:HiddenField ID="hfResendBccCodes" runat="server" />
                                <asp:Panel ID="pnlMailResend" runat="server" Visible="false" CssClass="mail-resend">
                                    <div class="mail-subject"><asp:Label ID="lblResendSubject" runat="server" /></div>
                                    <p class="mail-meta">Only this subject and body are reused. Choose To, CC, and BCC yourself — the original log addresses are not carried over. Use Find for a keyword search, or type codes/names. Review pulls current emails before anything is queued.</p>
                                    <label for="<%= txtResendTo.ClientID %>">To</label>
                                    <div class="mail-resend-row">
                                        <asp:TextBox ID="txtResendTo" runat="server" CssClass="form-control input-sm" MaxLength="500" placeholder="AHO530, AHO537" />
                                        <button type="button" class="btn btn-default btn-sm mail-resend-find"
                                            onclick="return itsmOpenResendEmpSearch('<%= txtResendTo.ClientID %>', 'To');">Find</button>
                                    </div>
                                    <label for="<%= txtResendCc.ClientID %>">CC</label>
                                    <div class="mail-resend-row">
                                        <asp:TextBox ID="txtResendCc" runat="server" CssClass="form-control input-sm" MaxLength="500" placeholder="AHO001, Payal Gupta" />
                                        <button type="button" class="btn btn-default btn-sm mail-resend-find"
                                            onclick="return itsmOpenResendEmpSearch('<%= txtResendCc.ClientID %>', 'CC');">Find</button>
                                    </div>
                                    <label for="<%= txtResendBcc.ClientID %>">BCC</label>
                                    <div class="mail-resend-row">
                                        <asp:TextBox ID="txtResendBcc" runat="server" CssClass="form-control input-sm" MaxLength="500" placeholder="AHO003" />
                                        <button type="button" class="btn btn-default btn-sm mail-resend-find"
                                            onclick="return itsmOpenResendEmpSearch('<%= txtResendBcc.ClientID %>', 'BCC');">Find</button>
                                    </div>
                                    <div class="mail-tools">
                                        <asp:Button ID="btnReviewResend" runat="server" Text="Review recipients" CssClass="btn btn-primary btn-sm" CausesValidation="false" OnClick="btnReviewResend_Click" />
                                        <asp:Button ID="btnCancelResend" runat="server" Text="Cancel" CssClass="btn btn-default btn-sm" CausesValidation="false" OnClick="btnCancelResend_Click" />
                                    </div>
                                </asp:Panel>
                                <asp:Panel ID="pnlMailResendConfirm" runat="server" Visible="false" CssClass="mail-resend">
                                    <div class="mail-subject">Confirm resend</div>
                                    <div class="mail-meta"><asp:Label ID="lblResendConfirmSubject" runat="server" /></div>
                                    <div class="mail-meta">To <asp:Label ID="lblResendConfirmTo" runat="server" /></div>
                                    <div class="mail-meta">CC <asp:Label ID="lblResendConfirmCc" runat="server" /></div>
                                    <div class="mail-meta">BCC <asp:Label ID="lblResendConfirmBcc" runat="server" /></div>
                                    <p class="mail-meta">Confirm these addresses, then queue the resend.</p>
                                    <div class="mail-tools">
                                        <asp:Button ID="btnSendResend" runat="server" Text="Queue resend" CssClass="btn btn-primary btn-sm" CausesValidation="false" OnClick="btnSendResend_Click" />
                                        <asp:Button ID="btnEditResend" runat="server" Text="Back" CssClass="btn btn-default btn-sm" CausesValidation="false" OnClick="btnEditResend_Click" />
                                        <asp:Button ID="btnCancelResendConfirm" runat="server" Text="Cancel" CssClass="btn btn-default btn-sm" CausesValidation="false" OnClick="btnCancelResend_Click" />
                                    </div>
                                </asp:Panel>
                            </div>
                        </div>

                        <div class="export-backdrop" onclick="return itsmToggleExport(false);"></div>
                        <div class="export-drawer">
                            <div class="export-head">
                                <div>
                                    <h4>Export</h4>
                                    <p>Shareable sheet with the TAT clocks. Internal notes and mail addresses are left out.</p>
                                </div>
                                <button type="button" class="export-close" onclick="return itsmToggleExport(false);" aria-label="Close export">&times;</button>
                            </div>
                            <div class="export-body">
                                <asp:LinkButton ID="btnExportPng" runat="server"
                                    CssClass="btn btn-default export-choice" CausesValidation="false"
                                    data-itsm-download="true"
                                    OnClick="btnExportPng_Click">
                                    <i class="fa fa-file-image-o"></i> Export PNG
                                </asp:LinkButton>
                                <asp:LinkButton ID="btnExportPdf" runat="server"
                                    CssClass="btn btn-default export-choice" CausesValidation="false"
                                    data-itsm-download="true"
                                    OnClick="btnExportPdf_Click">
                                    <i class="fa fa-file-pdf-o"></i> Export PDF
                                </asp:LinkButton>
                            </div>
                        </div>

                        <!-- Audit History (GridView — semantic tabular data, §24) -->
                        <div class="detail-section section-audit">
                        <div class="section-title">Audit Trail</div>
                        <p class="audit-note">Newest first. The gap is the time since the row below.</p>
                        <asp:GridView ID="gvAudit" runat="server"
                            CssClass="table table-bordered table-sm audit-table"
                            AutoGenerateColumns="false"
                            EmptyDataText="No audit records.">
                            <Columns>
                                <asp:TemplateField HeaderText="When">
                                    <ItemTemplate>
                                        <div class="audit-when"><%# Eval("ActionedOn", "{0:dd-MMM-yyyy HH:mm}") %></div>
                                        <%# AuditGapMarkup(Eval("GapText")) %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="ActionType" HeaderText="Action" />
                                <asp:TemplateField HeaderText="Actor">
                                    <ItemTemplate>
                                        <%# AuditActorMarkup(Eval("ActorName"), Eval("ActorCode")) %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="OldValue" HeaderText="From" />
                                <asp:BoundField DataField="NewValue" HeaderText="To" />
                                <asp:TemplateField HeaderText="Detail"
                                    HeaderStyle-CssClass="audit-col-detail" ItemStyle-CssClass="audit-col-detail">
                                    <ItemTemplate>
                                        <div class="audit-detail"><%# HttpUtility.HtmlEncode(Convert.ToString(Eval("Detail"))) %></div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                        </div>

                        <!-- CSAT (only for Closed/Resolved) -->
                        <asp:Panel ID="pnlCsat" runat="server" Visible="false" CssClass="detail-section section-csat">
                            <div class="section-title">Customer Satisfaction</div>
                            <div style="background: #f8f9fa; padding: 12px; border-radius: 4px;">
                                <div style="display: grid; grid-template-columns: 120px 1fr; gap: 12px;">
                                    <div>
                                        <label>Score</label>
                                        <asp:Label ID="lblCsatScore" runat="server" CssClass="label label-info"
                                            Style="font-size: 14px;" />
                                    </div>
                                    <div>
                                        <label>Feedback</label>
                                        <div><asp:Label ID="lblCsatFeedback" runat="server" /></div>
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>

                        <div id="itsmAttachViewer" class="attach-viewer" onclick="if (event.target === this) return itsmCloseAttachment();">
                            <div class="attach-viewer-panel">
                                <div class="attach-viewer-bar">
                                    <strong id="itsmAttachTitle">Attachment</strong>
                                    <div>
                                        <a id="itsmAttachDownload" class="btn btn-default btn-xs" href="#">Download</a>
                                        <button type="button" class="btn btn-default btn-xs" onclick="return itsmCloseAttachment();">Close</button>
                                    </div>
                                </div>
                                <div class="attach-viewer-body">
                                    <img id="itsmAttachImage" alt="" style="display:none;" />
                                    <iframe id="itsmAttachFrame" title="Attachment" style="display:none;"></iframe>
                                </div>
                            </div>
                        </div>

                        <!-- Hidden fields for TicketId and RowVersion (lightweight ViewState, §13) -->
                        <asp:HiddenField ID="hfTicketId" runat="server" />
                        <asp:HiddenField ID="hfStatusName" runat="server" />
                        <asp:HiddenField ID="hfRowVersion" runat="server" />

                    </asp:Panel>
                </div>
            </div>
                </div>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && document.body.classList.contains('mail-emp-open')) {
                itsmCloseResendEmpSearch();
            }
        });
    </script>

    <div class="mail-emp-backdrop" onclick="return itsmCloseResendEmpSearch();"></div>
    <div class="mail-emp-popup" id="itsmResendEmpPopup" role="dialog" aria-modal="true" aria-labelledby="itsmResendEmpTitle">
        <div class="mail-emp-head">
            <div>
                <h4 id="itsmResendEmpTitle">Find recipient</h4>
                <p id="itsmResendEmpSub">Search by employee code or name, then pick a row to add.</p>
            </div>
            <button type="button" class="mail-emp-close" onclick="return itsmCloseResendEmpSearch();" aria-label="Close">&times;</button>
        </div>
        <div class="mail-emp-body">
            <label class="sr-only" for="itsmResendEmpKeyword">Keyword</label>
            <input type="text" id="itsmResendEmpKeyword" class="form-control input-sm" maxlength="80"
                placeholder="Code or name" autocomplete="off"
                oninput="itsmScheduleResendEmpSearch();"
                onkeydown="if (event.key === 'Enter') { event.preventDefault(); itsmRunResendEmpSearch(); }" />
            <p class="mail-emp-hint">Active employees of this ticket's company. Click a row to add the employee code.</p>
            <p class="mail-emp-status" id="itsmResendEmpStatus">Type at least 2 characters.</p>
            <ul class="mail-emp-results" id="itsmResendEmpResults"></ul>
        </div>
    </div>
</asp:Content>
