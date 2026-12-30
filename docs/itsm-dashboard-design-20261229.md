# ITSM dashboard design — 2026-12-29

| | |
| :--- | :--- |
| **When** | 29 December 2026 |
| **Status** | `unapproved-candidate` |
| **Authority** | Chat decisions on 2026-12-29 are planning inputs. They are **not** signed owner decisions. They do **not** authorize a commit, a SQL run, or a deployment. |
| **Permission script** | `Database/Deployments/ITSM_Dashboard_Permission_20261229.sql`. Idempotent file only. **Not executed** when this note was written. |
| **Application files** | This document does not edit C#, ASPX, `csproj`, or `Dristi.Master`. |
| **Related earlier statement** | `docs/06-implementation/itsm-module-consolidated-flow-2026-11-30.md` still records “ITSM reporting UI” as pending and “Dedicated ITSM reporting UI **NOT found under ITSM/UI**”. Those sentences stay as written. |

This file records the 2026-12-29 plan so a later owner review can accept, amend, or reject it. It invents no approval.

---

## 1. Confirmed chat scope

These items were confirmed in chat on 2026-12-29 as planning inputs.

### 1.1 First delivery

The first delivery is a full ops dashboard plus assignee scorecards.

**Ops dashboard tiles / sections (planning):** volume, backlog, SLA / TAT, aging, approvals.

**Agent performance** is an assignee scorecard. The same scorecard can be shown for:

- tickets assigned to the agent (**Self**);
- tickets assigned to the full reportee tree (**Reportee**);
- tickets assigned to agents in the same region (**Region**);
- tickets assigned to agents in the same department (**Dept**).

### 1.2 Access posture (fail-closed)

- Agents see **Self**.
- A manager sees **Reportee** only when they have reportees.
- **Region**, **Dept**, and company ops require `ITSM.Queue.View` or `ITSMAdmin`. Source grants `ITSM.Queue.View` to RoleKey `ITSM_Agent` and RoleKey `ITSMAdmin` (`docs/itsm-r10-configurable-approval-plan.md` §2.1; LIVE remediation grant scripts).
- A refused scope falls back to **Self**.

### 1.3 Reportee rollup

Reportee rollup is the **full reporting tree**, with a cycle cut. Same idea as `UserAdminRepository.GetReportees`: walk `dbo.MST_UserMaster.ReportingManagerCode`, stop a reporting loop by path check, cap depth and row count.

Edit Employee organogram caps, read from `AnmolDristi/EditEmployee.aspx.cs`:

| Constant | Value | Use on Edit Employee |
| --- | --- | --- |
| `OrgMaxDepth` | **6** | `GetReportees(_targetCode, OrgMaxDepth, OrgMaxRows)` |
| `OrgMaxRows` | **600** | Same call. List text notes when the row cap is hit. |

The dashboard Reportee tree uses those same two numbers.

---

## 2. Proposed metric defaults — PENDING owner sign-off

Every row in this section is a **proposed default**. None of it is a signed owner decision.

| Topic | Proposed default |
| --- | --- |
| Period | Default last **30** days. Maximum **366** days. |
| Optional filters | Request type, priority, home `BranchId`. |
| Company ops population | Actor-company tickets whose `CreatedOn`, `ResolvedOn`, or `ClosedOn` falls in the window, **plus** currently open tickets for backlog and aging. Tenant key: `itsm.Tickets.CompanyId`. |
| Agent credit | Current `AssigneeCode`. Unassigned tickets are ops-only. |
| Scorecard membership | Active same-company employees in the scope set who hold RoleKey `ITSM_Agent`, **or** are active support-group members (`itsm.MST_SupportGroupMember.IsActive`), **or** are `AssigneeCode` on a company ticket in the window. |
| TAT | Existing Closure and Resolution business-hour rules (`TicketTatRules` / `SlaBusinessTimeCalculator`; see `docs/itsm-r7-tat-metrics-completion.md`). Missing calendar or invalid clocks = **unavailable**. |
| SLA compliance | Stopped Resolution clocks in the window; **Breached** vs not. Open **Warning** / **Breached** appear on ops tiles. |
| Reopen | Audit `StatusChange` from **Resolved** to **In Progress** in the window. |
| Approvals | Pending `itsm.TicketApprovals` count and age; approved / rejected in the window. |
| CSAT | Average only when `CsatScore` is present; otherwise no responses. |
| Region / Dept of an agent | Current `dbo.MST_UserMaster.RegionId` / `DepartmentId`. Tickets do **not** snapshot region or department. |
| Inactive reportees | Stay in the tree for historical assigned work; labelled inactive. |

---

## 3. Access

### 3.1 Page and session

- Page: `ItsmDashboard.aspx` (path `ITSM/UI/ItsmDashboard.aspx`).
- Session required: `WORKMAN` + `USERID` + `BRANCH`. Missing any of the three redirects to login, matching other ITSM pages.
- Actor identity is taken from the session only (`Session["WORKMAN"]`). Query-string employee codes are not an actor source.

### 3.2 Who may open the page

The page opens when **any** of these is true:

1. `ITSM.Dashboard.View`
2. `ITSM.Queue.View`
3. The actor has at least one same-company reportee

### 3.3 Scopes

| Scope | Who may select it | Population |
| --- | --- | --- |
| **Self** | Anyone who can open the page | Tickets assigned to the actor |
| **Reportee** | Actor has at least one same-company reportee | Tree includes the actor plus descendants. Depth cap `OrgMaxDepth` = **6**. Row cap `OrgMaxRows` = **600**. Cycle cut as in `GetReportees`. |
| **Region** | `ITSM.Queue.View` | Agents whose current `MST_UserMaster.RegionId` matches the actor’s current region, same company |
| **Dept** | `ITSM.Queue.View` | Agents whose current `MST_UserMaster.DepartmentId` matches the actor’s current department, same company |
| **Company ops** | `ITSM.Queue.View` | Company ops population in §2 |

`ITSMAdmin` is treated as holding the same Region / Dept / company-ops right as `ITSM.Queue.View` (chat scope §1.2).

A refused scope falls back to **Self**.

### 3.4 Until the permission script is run

`ITSM.Queue.View` holders and managers with reportees can still open the page, because page-open does not wait on `ITSM.Dashboard.View`.

The companion script registers:

| PermissionKey | PermissionType | PagePath | ControlId |
| --- | --- | --- | --- |
| `UI.ITSM_Dashboard.View` | `UI` | `ITSM/UI/ItsmDashboard.aspx` | `ITSM_Dashboard` |
| `ITSM.Dashboard.View` | `ITSM` | `ITSM/UI/ItsmDashboard.aspx` | `NULL` |

and grants both keys to RoleKey `ITSM_Agent` and RoleKey `ITSMAdmin`, using `PermissionKey` / `RoleKey` lookups, `IF NOT EXISTS`. If a required role is missing, the script raises an error and does not invent grants. Sibling 2026-12 permission scripts store business keys with `PermissionType` `ITSM` (for example `ITSM.NotificationConfig.Manage`).

Sidebar wiring of `ControlId` `ITSM_Dashboard` belongs to the application slice (`Dristi.Master`). This documentation slice does not edit that file.

---

## 4. Permission script

File: `Database/Deployments/ITSM_Dashboard_Permission_20261229.sql`

- Header records When 2026-12-29, What, Why, Idempotent, **NOT executed by the build**, apply on the named environment yourself.
- No `USE` database name, matching `ITSM_NotificationConfig_Permission_20261216.sql` and the other 2026-12 ITSM permission scripts.
- The script was **not** run on any database as part of writing this document.

---

## 5. Out of this slice

- Application C# / ASPX / `csproj` / `Dristi.Master` (another worker).
- Running the permission script.
- Commit, push, tag, publish, or deploy.

## 6. Open items

- Owner sign-off on the metric defaults in §2.
- Whether a signed owner decision is required before any build of the page.
- UAT and LIVE apply of the permission script, after a named owner authorization.

This document does not authorize implementation, SQL execution, a commit, or a deployment.

---

## 7. Additive enrichment note (2026-12-29, later the same day)

The sections above stay as written. This note records a later implementation slice that enriched the already-built dashboard. Chat on 2026-12-29 asked to identify gaps and enrich dashboard data for IT HOD, agents, and management reviews, using only masters already used by the ITSM module. That request is an implementation input. It is **not** a signed owner decision and does **not** authorize a commit, a SQL run, or a deployment.

### 7.1 Gaps identified

**Agents**

- Self / Reportee scorecards had open, resolved, closed, reopen, SLA %, TAT, and CSAT, but no per-agent SLA warning/breach, aging, or category / support-group / branch columns on the drill-down.
- Company ops stayed hidden without `ITSM.Queue.View`, so a Self-only opener had no scoped backlog tiles.

**IT HOD**

- Department scope header joined `MST_Department.Id` to `MST_UserMaster.DepartmentId` and fell back to the numeric key (`Department: 1164` on the localhost observation). Region already resolved.
- No attention queue beyond tiles for unassigned, pending approval, SLA breach, and reopen.
- Agent comparison had no SLA warning/breach or aging.

**Management reviews**

- Company ops stayed company-wide when the scorecard scope changed. That is useful as a company baseline, but Region / Department reviews then had no matching ops population.
- Volume charts were request type and priority only. ITSM tickets also carry parent category, category, support group, home branch, service branch, status, and impact.
- Approval wait was a company total, not split by `TicketApprovals.ApprovalLevel`.
- CSAT remained “No responses” when `CsatScore` was empty. Ticket Detail can display a stored score; this slice found no current writer in ITSM BLL besides reading the column.

### 7.2 Department label investigation

Repository evidence, not a live catalog read:

- `Database/Stored Procedures/HRMS/usp_HSE_InsertNewEmployees.sql` writes `DepartmentId = TRY_CONVERT(INT, dep.Department_ID)` after matching `MST_Department.Department_ID`. `usp_HSE_UpdateChangedEmployees.sql` records the same write contract.
- Application joins such as `AnmolDristi/viewusers.aspx.cs` and `AnmolDristi/DAL/EmployeeLookupRepository.cs` compare `CAST(u.DepartmentId AS VARCHAR)` to `MST_Department.Department_ID`.
- ITSM already documents the same business-key pattern for `MST_UserMaster.BranchId` → `MST_Branch.Branch_ID` and `PlantId` → `MST_Plant.PlantID_ID` (`AnmolDristi/ITSM/DAL/Entities/UserMaster.cs`, `TicketService.cs`).
- The previous dashboard lookup `MST_Department.Id == actor.DepartmentId` used the identity PK.

**Conflict kept, not resolved by inference.** `docs/HRMS_Import_Module/19_Phase3_6_usp_HSE_InsertNewEmployees.md` and `20_Phase3_7_usp_HSE_UpdateChangedEmployees.md` still say `DepartmentId` stores `MST_Department.Id`. Those sentences stay. The stored-procedure bodies and the live application joins are the other side. This dashboard slice follows the procedure write contract and the existing application join: display lookup is `MST_Department.Department_ID = CONVERT(varchar, UserMaster.DepartmentId)`. A missing description still falls back to the stored key. No department name is invented.

A live catalog check of AHO445 `DepartmentId` versus `MST_Department.Id` / `Department_ID` was **not** run. This slice did not authorize SQL against UAT or LIVE, and did not open a local catalog for that check.

### 7.3 Company ops versus scoped ops — implementation choice, pending owner sign-off

Management reviews need both a company baseline and a population that follows the selected scorecard scope.

- **Company operations** stay company-wide and still require `ITSM.Queue.View`. Self-only users are not widened into company ops.
- **Scoped operations** are shown to anyone who can open the page. They count tickets whose current `AssigneeCode` is in the current Self / Reportee / Region / Department set. Unassigned tickets stay on company ops only, because they have no assignee-scope owner. Tickets do not snapshot department or region.
- Changing the scorecard scope therefore changes scoped ops, agent totals, and the Self/Reportee attention rows. Company ops stay company-wide.

### 7.4 What was added

- Department header join on `Department_ID`.
- Filters: parent category (`itsm.MST_Category`) and support group (`itsm.MST_SupportGroup`, same company).
- Company volume by parent category, support group, and home branch, plus tables for category, status, impact, and service branch.
- Company Resolution SLA % and pending approvals by `ApprovalLevel`.
- Scoped ops tiles, scoped aging, and scoped volume by parent category / support group / home branch.
- Attention queue (cap 150): unassigned, pending approval, SLA warning/breach, reopen in the window, open 7+ days. Ticket links still follow `ItsmTicketAccess`.
- Agent scorecard columns: SLA warning, SLA breach, aging buckets. Scope totals add SLA warning/breach and aging 7+.
- Agent drill-down columns: parent category, support group, home branch, open Resolution SLA state, aging.
- CSAT still shows “No responses” when no stored score is present.

### 7.5 ITSM masters used

Used by this dashboard, already mapped on `ItsmDbContext` or already referenced by ticket / routing / SLA / org scope:

| Master | Why ITSM uses it | Dashboard use |
| --- | --- | --- |
| `dbo.MST_UserMaster` | Identity, company, reporting, RegionId, DepartmentId | Scope sets, names, tenant |
| `dbo.MST_Company` | Tenant display; `CompanyId` stores `Company_ID` | Isolation via existing tenant path |
| `dbo.MST_Region` | `Region_ID` varchar join | Region header |
| `dbo.MST_Department` | `Department_ID` business key | Department header |
| `dbo.MST_Branch` | Tickets.BranchId / ServiceBranchId store `MST_Branch.Id` | Home-branch filter and volume |
| `itsm.MST_RequestType` | Ticket create | Filter and volume |
| `itsm.MST_Category` / `MST_SubCategory` / `MST_Item` | Ticket taxonomy | Filter, volume, drill-down |
| `itsm.MST_Priority` / `MST_Impact` / `MST_Urgency` | Ticket create / matrix | Filter and volume |
| `itsm.MST_TicketStatus` | Lifecycle | Open vs terminal, status volume |
| `itsm.MST_SupportGroup` / `MST_SupportGroupMember` | Routing and group queue | Filter, volume, scorecard membership |
| `itsm.Tickets`, `TicketSlaClock`, `TicketAuditLog`, `TicketApprovals` | Transactional ITSM | All aggregates |
| SLA calendars / policies / snapshots | TAT and SLA clocks | Existing batched TAT |

Already used by ITSM, **not** added as dashboard dimensions in this slice: `MST_Plant` (create routing), `MST_CompanyBranch` / routing policy / branch applicability (dispatch config), `MST_ApprovalConfiguration` (IT Head setup), `MST_CompanyItTeamMember`, `MST_RequestTypeTaxonomyAvailability`, notification settings, CR drafts, SKU / Master Data owner tables, `MST_Calendar`, `MST_PlantTimings`.

Rejected unused candidates: HRMS `MST_Designation`, `MST_Grade`, `MST_Division`, `MST_SubDepartment`, dbo employee `MST_Category`; TA/DA `SalesApprovalRequest`; VMS masters. Those tables are not ITSM ticket masters.

No new DAL entity was required. `Department.Department_ID` was added to the existing read-only `MST_Department` map.

### 7.6 Still pending

- Owner sign-off on §2 metric defaults and on the §7.3 company-versus-scoped ops choice.
- HRMS markdown versus stored-procedure `DepartmentId` store target, recorded in §7.2.
- Whether CSAT capture should be restored; empty CSAT stays honest.
- Permission script apply, commit, and deployment.

### 7.7 Tabular values under charts and tiles — additive note (2026-12-29, later the same day)

The §7.4 list above stays as written. A later chat request asked to add a tabular view to the dashboard grids and to show values or counts wherever possible. Charts and tiles remain. Each chart and each tile-only or paragraph-only total now also has a table of the same counts. Named volume tables show **Tickets** and, where the series is a share, **Share %** from `DashboardMetricRules.SharePercent`. An empty named series still shows a **Total** row with count **0** and share **—**. Daily volume tables show Created / Resolved / Closed per day, including zero days, plus a Total row. Company and scoped operation tiles, aging buckets, approval paragraph totals, and scorecard header totals are repeated in tables. Attention-queue reason counts and agent drill-down status counts are tables. Fail-closed company ops and tenant isolation are unchanged. This note does not authorize a commit, a SQL run, or a deployment.

### 7.8 Scorecard SLA warning/breach versus scoped ops — additive note (2026-12-29, later the same day)

The §7.4 and §7.7 lists stay as written. After the tabular-view page was opened signed in as AHO445, Region scoped SLA breached was **22** while the scorecard header and grid sum were **27**. Scoped ops already counted unstopped Resolution clocks only on non-terminal assigned tickets. Scorecard rows and scope totals counted unstopped Resolution clocks on every assigned ticket, including terminal tickets. Scorecard and scope-total SLA warning/breach now use the same non-terminal assigned set as scoped ops. Heading dashes on the dashboard page were changed from a UTF-8 em dash to ASCII `-` after the signed-in page rendered those headings as `â€”`. This note does not authorize a commit, a SQL run, or a deployment.

### 7.9 Open defects, dashboard open-work definition, and presentation — additive note (2026-12-29, later the same day)

The §7.4, §7.7, and §7.8 lists stay as written. A later chat request asked to address the remaining open dashboard defects and to give the page a simpler modern presentation. `MST_TicketStatus.IsTerminal` was not changed. Ticket Queue All Open and Queue Unassigned were not changed. Repository SQL `Database/Deployments/ITSM_LIVE_StatusPriority_20261215.sql` still records Resolved as `IsTerminal = 0`. That flag stays an owner lifecycle decision.

**Dashboard open-work definition.** Dashboard Open, Unassigned, aging, SLA warning/breach on open tickets, scorecard Assigned open, and the attention queue now use `DashboardMetricRules.IsDashboardOpenWork`: the ticket is not terminal, and the status name is not Resolved, Closed, Cancelled, or Rejected. Resolved tickets remain on the Resolved awaiting close tile and on scorecard / period Resolved counts. Ticket Queue All Open still uses `!Status.IsTerminal`, so Queue All Open can be higher than dashboard Open. The earlier observation that those two figures matched at **95** stays as the pre-change reading.

**Attention queue.** Resolved, Closed, Cancelled, and Rejected tickets are not listed. Unassigned, pending approval, SLA, aging 7+, and reopen reasons apply only to dashboard open work.

**Unassigned.** Dashboard Unassigned is company-wide: dashboard open-work tickets with no agent credit (`DashboardMetricRules.HasAgentCredit`). Ticket Queue Unassigned is the actor's mapped unassigned queue plus group unassigned queue, both `OpenOnly` / `!IsTerminal` and blank assignee. Those are different populations. The dashboard label is **Unassigned (company, no assignee)**. No third unassigned definition was added.

**Pending approval.** Three labelled populations remain:
- **Tickets in Pending Approval**: current ticket status Pending Approval in the dashboard open-work set.
- **Volume by status / Pending Approval**: tickets that touch the period by Created, Resolved, or Closed.
- **Pending approval rows**: `TicketApprovals` records still Pending, also split by level.

**Home branch dropdown.** Lookup rows with a blank `Branch_Description` are omitted. **All branches** remains.

**Display placeholder.** Unavailable, closed, and non-open aging cells use ASCII `-`.

**Presentation.** `ItsmDashboard.aspx` gained a filter card, section cards, card tiles, and chart-plus-table pairing. Tables keep counts and Share %. Vertical grid lines are removed; rows use a light horizontal separator. Numeric counts are right-aligned.

Owner sign-off is still pending on whether Resolved should stay non-terminal, whether dashboard Open should again match Queue All Open, and whether company Unassigned should stay company-wide. This note does not authorize a commit, a SQL run, or a deployment.

### 7.10 Calmer operations layout — additive note (2026-12-29, later the same day)

The §7.4, §7.7, §7.8, and §7.9 lists stay as written, including the §7.9 presentation sentence and the metric-definition paragraphs. A later chat request said the dashboard still felt clumsy and asked to restyle it for a calmer operations experience. That request is a presentation input. It is **not** a signed owner decision and does **not** authorize a commit, a SQL run, or a deployment.

Metric definitions, fail-closed company ops, company tenant isolation, Ticket Queue, and `MST_TicketStatus.IsTerminal` were not changed. Filters, scopes, drill-down, ticket links, Share %, and the same counts remain on the page.

**Layout.** `ItsmDashboard.aspx` now uses this section order: Snapshot, Needs attention, Trend, Breakdown, Agent performance. Company snapshot keeps five primary tiles: Open, Unassigned, Pending approval, SLA breached, and Resolved awaiting close. Remaining company counts sit in one compact strip. Scoped snapshot uses the same pattern without Unassigned. The Queue All Open and Queue Unassigned definition paragraphs moved into a one-line note plus a collapsed details control. Aging, approval, and full metric tables stay on the page; several of the repeated tables sit in collapsed details.

**Filters.** Labels stay sentence case. CSS no longer uppercases them. Apply stays a primary button on the compact filter bar.

**Attention queue.** Visible columns are Ticket, Title, Why, Status, Assignee, Aging, and Created. Ticket number remains the link when existing view rights allow it. Priority, parent category, support group, and home branch columns were removed from that grid because they repeat the filter bar. The underlying review DTO is unchanged.

**Trend and breakdown.** The daily chart sits beside the daily count table. Company breakdowns are grouped as Demand, Ownership, Location, and Status. Chart-plus-table pairing remains. Scoped breakdown stays after the company breakdown.

**Agent performance.** The scorecard remains after the breakdown sections. Scope totals stay in a compact strip, with the full table in a collapsed details control. Self, Reportee, Region, and Department still use the Scope filter.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests` printed `All ITSM dashboard tests passed.` After rebuild, `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`, and `home.aspx` redirected to `Login.aspx`. No password was typed. Signed-in first-screen, filter, snapshot, attention, breakdown, scorecard, Department, and Region checks are **NOT RUN**. Screenshots of the login redirects: `docs/itsm-dashboard-uta-20261229/screenshots/UAT-ux-restyle-itsm-login.png` and `UAT-ux-restyle-home-login.png`.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.11 First-screen and scorecard pass — additive note (2026-12-29, later the same day)

The §7.4, §7.7, §7.8, §7.9, and §7.10 lists stay as written, including the §7.10 section-order sentence and the sentence that several repeated tables sit in collapsed details. A later chat request said signed-in screenshots of that restyle still felt clumsy. That request is a presentation input. It is **not** a signed owner decision and does **not** authorize a commit, a SQL run, or a deployment.

Metric definitions, fail-closed company ops, company tenant isolation, Ticket Queue, and `MST_TicketStatus.IsTerminal` were not changed.

**Layout.** `ItsmDashboard.aspx` now uses this section order: Snapshot, Needs attention, Agent performance, then Aging / approvals / company counts, Trend, and Breakdown. Company snapshot keeps the five primary tiles and the secondary strip. On Self, when company ops are visible, the scoped snapshot is omitted because the Self scorecard already covers assigned work. On Reportee, Region, and Department, a compact scoped snapshot follows the company snapshot without repeating company aging tiles. If company ops are hidden, the scoped snapshot remains so Self still has a snapshot.

**Count tables.** Aging, approval, scoped counts, attention reason counts, and scope totals are shown as tables. They are not hidden behind disclosure triangles. One collapsed **How these counts are defined** control remains for the Queue and Unassigned methodology.

**Attention queue.** The full attention count remains. The default list shows the first 15 tickets in the existing Created-descending order. Reason counts stay visible. **Show all N tickets** reveals the rest. Ticket number remains the link when existing view rights allow it.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests` printed `All ITSM dashboard tests passed.` After rebuild, `http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` redirected to `login.aspx?app=itsm`, and `home.aspx` redirected to `Login.aspx`. No password was typed. Signed-in first-screen, attention, and scorecard checks are **NOT RUN**. Screenshots of the login redirects: `docs/itsm-dashboard-uta-20261229/screenshots/UAT-ux-pass2-itsm-login.png` and `UAT-ux-pass2-home-login.png`.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.12 Panel cards and info popovers — additive note (2026-12-29, later the same day)

The earlier sections stay as written, including the §7.11 mention of a collapsed **How these counts are defined** control. A later chat request asked to separate the panels visually and add an info icon explaining each panel. That request is a presentation input and is **not** a signed owner decision.

Each dashboard panel in `ItsmDashboard.aspx` is now its own card on a tinted background. Every card title has an info icon that opens a popover on hover, keyboard focus, or click/tap, and closes on Escape or an outside click. The popovers describe coverage, timing, and metric meaning as implemented in `TicketDashboardService` and `DashboardMetricRules`. The former definitions control was removed and its content moved into the relevant popovers. Only the `.aspx` changed. Metric definitions, fail-closed access, and panel visibility are unchanged. The help text is static, so it must be updated if those rules change.

**Verify on this slice.** On localhost as AHO445, all 20 Self icons and all 23 Department icons opened and closed and stayed on screen. The drill-down icon, Show all (87 rows), and a 600px-wide check also worked. Hover, focus, and tap were mostly exercised with scripted events. The wording for users without company ops was not observed. Screenshots: `docs/itsm-dashboard-uta-20261229/screenshots/UAT-ux-cards-*.png`.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.13 Clickable Company snapshot cards, table headers, and gridlines — additive note (2026-12-29, later the same day)

The earlier sections stay as written, including the §7.9 sentence that vertical grid lines are removed and the §7.11 mention of a secondary strip. A later chat request asked for cards for the remaining Company snapshot values, cards that filter the grid below, highlighted table headers, and vertical gridlines. That request reverses the earlier gridline choice for this implementation. It is **not** a signed owner decision.

**Cards.** The five primary cards sit under Current workload. A compact second row holds More current workload (In progress, On hold, SLA warning) and Period activity (Created, Resolved, Closed in period, Resolution SLA). All twelve are native buttons with pointer, hover, focus, and selected states. Scoped snapshot tiles are unchanged and are not clickable.

**Drill-down.** Selecting a card replaces the Needs attention list with the rows behind that card. `DashboardSnapshotRules.Select` in `DashboardMetricRules.cs` now supplies both the company tile counts in `FillOps` and the drill-down rows, from the same company-filtered tickets and clocks. Metric definitions are unchanged. The server accepts only allowlisted keys and re-checks `ITSM.Queue.View`. Rows load on demand through a postback and reuse the existing batched loads. The list is paged on the server at 15 rows with no overall cap, so `ItsmTicketAccess.CanViewTicket` runs only for the visible page.

| Card | Rows listed | Notable columns |
| --- | --- | --- |
| Open | Dashboard open work | SLA, Aging |
| Unassigned | Open work with no assignee | Parent category instead of Assignee |
| Pending approval, In progress, On hold | Open work in that exact status | Parent category instead of Status |
| SLA warning, SLA breached | Running resolution clocks on open work in that state | SLA, Aging |
| Resolved awaiting close | Tickets in status Resolved | Resolved date |
| Created, Resolved, Closed in period | Tickets whose matching date is in the period | That date |
| Resolution SLA | Resolution clocks stopped in the period | Met/Breached, SLA stopped |

SLA cards have always counted clocks, so their lists have one row per clock. If one ticket has several matching clocks, the heading says "SLA timers". A summary beside the grid splits the full selection by status, priority, or SLA outcome. The heading shows the selection and count, and **Clear** or selecting the same card again restores Needs attention. Postbacks other than Apply keep the last applied filters. Apply keeps the selected card and returns to page 1. The info popovers describe this behavior.

**Tables and charts.** Every dashboard table header, including Scope totals, has a tinted background, stronger text, and a heavier bottom edge. Tables have light vertical separators. Line and bar charts draw subtle vertical gridlines, and bar chart value axes start at zero.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests` printed `All ITSM dashboard tests passed.` (75 checks, including new L1-L18). Before the rebuild, the new styles and card layout were previewed client-side only on the already loaded page. After the rebuild, the page redirected to `login.aspx?app=itsm` and no password was typed. Signed-in checks of card selection, count matching, paging, Clear, and the empty state are **NOT RUN**.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.14 Enrolled branch filter, reset, tabs, and Go to top — additive note (2026-12-29, later the same day)

The earlier sections stay as written, including the single-page section order in §7.11. A later chat request asked for the branch filter to list only branches enrolled and active in `CompanyBranchConfig.aspx`, a reset control, tabs, and a Go to top button. That request is **not** a signed owner decision.

**Home branch filter.** The list now comes from `ServiceBranchLookupService.ListEnrolled`: rows of `itsm.MST_CompanyBranch` for the actor's company with `IsActive = 1`, the same rule `CompanyBranchAdminService` shows as Enrolled. `MST_CompanyBranch.BranchId`, `MST_Branch.Id`, and `Tickets.BranchId` share one key. `MST_UserMaster.BranchId` holds the legacy `MST_Branch.Branch_ID` and is not used here. The server refuses any other branch id, falls back to All branches, and says so. All branches and the breakdown tables still include tickets on non-enrolled branches. Before the rebuild, the localhost breakdown for 2026-11-29 to 2026-12-29 showed 34 of 127 tickets on four non-enrolled branches: Sales East (24), Dankuni Staff Plant (4), Greater Noida Plant (3), and Sales North (3).

**Reset filters.** Beside Apply. It restores the default dates, scope, and filters, and clears the selected card, the agent drill-down, and the expanded attention list.

**Tabs.** One tab shows at a time: Overview (snapshots and the attention or selection grid), Agent performance, Aging & approvals, and Trends & breakdown. Without company access the last two are labelled Aging & counts and Breakdown and hold only scoped content. A tab with no content is hidden, and an unavailable tab falls back to Overview. The active tab survives postbacks. Arrow keys, Home, and End move between tabs, the bar is sticky, and charts are drawn when their tab is first shown. A Go to top button appears after scrolling and sits above the footer.

**Fix.** The attention summary headers are now reset before binding, so Clear no longer leaves the previous card's header.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests` printed `All ITSM dashboard tests passed.` (86 checks, including new M1-M11). The tab styles and script were previewed client-side only before the rebuild. After the rebuild the page redirected to `login.aspx?app=itsm`, so signed-in checks are **NOT RUN**.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.15 Excel export and print — additive note (2026-12-29, later the same day)

The earlier sections stay as written. A later chat request asked for a dashboard export before further UAT. That request is **not** a signed owner decision.

**Format.** Export to Excel produces an `.xlsx` workbook named `ITSM_Dashboard_yyyyMMdd_HHmm.xlsx` with ClosedXML 0.94.2, which `AnmolDristi.csproj` already references. ITSM had no spreadsheet export. The download reuses the `data-itsm-download` cookie handshake from Ticket Detail so the processing overlay clears. Print / PDF opens the browser print dialog for the current tab.

**Contents.** Summary (author, time, period, scope, filters), Company snapshot, Scoped snapshot, Needs attention and its reason counts, the selected card's full list, Agent scorecard with scope totals, the open agent drill-down, Aging, Approvals, Daily trend, and one sheet per breakdown. Optional sheets appear only when the page would show that content. Needs attention keeps the existing 150-row cap.

**Access.** The export reruns `TicketDashboardService.LoadDashboard` with the last applied filters and selections held in ViewState, so the same access, scope, and company checks apply. `DashboardExportRules` also requires `ITSM.Queue.View` before adding company sheets. Ticket rows are the rows the page lists. The workbook has no ticket links, so the per-ticket link check is skipped.

**Cells.** Text is stored as text and formula-like text also gets Excel's quote prefix. Counts, percentages, and dates are typed cells.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests` printed `All ITSM dashboard tests passed.` (101 checks, including new N1-N15). A workbook built in memory from synthetic data reopened in ClosedXML. No browser check or UAT was run, as requested.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.16 Direct PDF export — additive note (2026-12-29, later the same day)

The earlier sections stay as written. A later chat request asked to skip the print preview. That request is **not** a signed owner decision. The Print / PDF button described in 7.15 is now **Export to PDF** and downloads `ITSM_Dashboard_yyyyMMdd_HHmm.pdf` directly.

**Approach.** The PDF is built in the browser with pdfmake 0.1.20, already in `AnmolDristi/Resources/pdfmake/build/`. Ticket Detail's writer produces a single image page, so it was not reused. Only `ItsmDashboard.aspx` changed. The existing print styles remain for the browser's own print command.

**Contents.** The active tab only, with charts, the applied period, scope, and filters from ViewState, the generated time, and a note when a list is partial. Pages are A4, landscape when a table has seven or more columns. Rows stay whole, panels that fit on a page stay together, and long tables repeat their headers.

**Verify on this slice.** Signed-in browser verification: NOT RUN, because the session had expired. PDFs for all four tabs were generated and inspected from an offline copy of the page filled with synthetic data.

This note does not authorize a commit, a SQL run, or a deployment.

### 7.17 Multi-select dashboard filters — additive note (2026-12-30)

The earlier sections stay as written, including the single-value filter
sentences. A later chat request asked for Select All and Clear on each
dashboard dropdown. In chat the requester chose to convert Request type,
Priority, Home branch, Parent category, and Support group to multi-select
lists, each with Select All and Clear, and to keep Scope single-select.
Empty or Clear means All. That request is **not** a signed owner decision.

**Filters.** Each of those five lists posts zero or more ids. An empty
list is All. Select All checks every listed item. A Home branch id that
is not an active enrolled branch is refused; remaining enrolled ids stay
selected, or the filter falls back to All branches when none remain.

**Verify on this slice.** Solution rebuild succeeded. `tests/ITSM.DashboardTests`
printed `All ITSM dashboard tests passed.` A browser open of
`http://localhost:53713/ITSM/UI/ItsmDashboard.aspx` failed with connection
refused because IIS Express was not listening. Signed-in Select All, Clear,
Apply, and multi-value filter checks are **NOT RUN**.

### 7.18 Signed-in multi-select observation — additive note (2026-12-30, later the same day)

The §7.17 sentences stay, including the earlier **NOT RUN** line from
when IIS Express was not listening. Later the same day IIS Express was
listening on port 53713. Signed in as Kaushik Kumar Majhi on
`ItsmDashboard.aspx` with From 2026-11-30, To 2026-12-30, Scope Self:

- Request type Select All showed **4 selected**. Clear restored **All request types**.
- IR and SR then Apply kept **2 selected**. Open changed from 11 to 4. Pending approval changed from 4 to 0. Created in period changed from 38 to 26. Attention tickets shown were IR and SR.
- Reset filters restored Open 11 and the earlier attention list, including MD and CR tickets.
- Priority Select All showed **4 selected**. Clear restored **All priorities**.
- Home branch, Parent category, and Support group each opened with Select All and Clear.
- After a later layout fix, the second filter row lined up with Apply. After a later stacking fix, the open Parent category list showed IT Helpdesk above the dashboard tabs.

This note does not authorize a commit, a SQL run, a deployment, or acceptance.
