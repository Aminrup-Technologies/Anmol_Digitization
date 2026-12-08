# Execution Log — Controlled Stages

Test period start: 2026-12-04 13:48:59 +05:30  
Browser: Cursor IDE browser against https://appsuat.anmolindustries.com  
No application code, IIS, Web.config, or database writes performed.

## Stage A — Access baseline
- Active account: none
- Result: PASS — login page loads (title Apps - Anmol Industries)
- Evidence: A-01

## Stage H (partial, account available) — AHO445 login + Switch User
- Active account: AHO445 (operator-supplied login)
- Observed identity: AHO445 : Kaushik Kumar Majhi, Deputy Manager [J2], East / Corporate East
- ITSM admin menus visible: Ticket Queue, Create Ticket, Approval Config, Category Config, SLA Config, Support Group Config
- Switch User available and functional
- Switched to AHO526 (Rituparna Chakraborty); banner showed Original User AHO445 and Impersonating AHO526
- Requester-effective menu: Ticket Queue + Create Ticket only (no admin config / Switch User menu)
- Return to My Account restored AHO445 and admin menus
- Evidence: H-01 … H-05
- Result: PASS for login, identity, Switch User round-trip, and admin vs switched menu difference

## Stage B — Requester IR/SR creation (via Switch User as AHO526)
- Active effective user: AHO526 (acting admin AHO445)
- CreateTicket.aspx → unhandled `System.InvalidOperationException` ItsmDbContext model changed
- TicketList.aspx → same exception
- No UAT tickets created
- Result: FAIL (critical) — blocks IR/SR creation and queue
- Evidence: B-01

## Stage C–F, I–L — Routing / agent queues / workflow / negatives
- Result: BLOCKED — dependent on ticket create/queue pages that are unavailable

## Stage G — IT HOD AHO540
- Result: NOT PERFORMED — account session not supplied; ITSM pages also fail for admin AHO445

## Admin config pages under AHO445
- CategoryConfig.aspx → same ItsmDbContext exception — FAIL
- SupportGroupConfig.aspx → same ItsmDbContext exception — FAIL
- Evidence: G-01, G-02

## Independent read-only DB checks (AnmolDristi-UAT-Reader)
- `itsm.MST_SupportMapping.CompanyId` present NOT NULL
- `itsm.MST_SupportGroup.IsCompanyDefault` present (default 0)
- `itsm.__MigrationHistory` present; latest recorded migration `202611271610000_AddResolutionAttachmentPurpose`
- No Phase E company-wide routing EF migration row observed in `__MigrationHistory`
- Purpose: defect diagnosis only; no writes

## Stop condition hit
ITSM Create Ticket / Ticket Queue / Category Config / Support Group Config unavailable due to EF model exception. No remediation attempted per UAT rules.
