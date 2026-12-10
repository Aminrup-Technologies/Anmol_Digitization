# ITSM Module — Working-Tree Inventory and Consolidated Flow

| | |
| :--- | :--- |
| **Date** | 2026-11-30 |
| **HEAD tip referenced** | `9183c9c` (Phase 1 Local UAT closure documentation commit) |
| **Branch** | `cursor/itsm-category-order-filters` (1 commit ahead of origin at inventory time) |
| **Authority** | Documentation. Verified against current source and existing docs. Stabilization edits (2026-11-30) updated nav, WHO-1 seeding, and SLA `UpdatePolicy` wiring only. |
| **Does not** | Invent owner decisions, declare UAT complete, or print `Web.config` / publish secrets |
| **Stabilization note** | Post-`9183c9c` working-tree stabilization closed Support Group sidebar gap, WHO-1 create/config seeding, and SLA policy reactivation lock/ambiguity gate. No auto-close host, reporting, or new modules. |

Companion: `docs/06-implementation/itsm-phase1-r1-r10-final-closure-handover-2026-11-30.md`  
Local UAT status (unchanged): **28 PASS / 0 FAIL / 4 BLOCKED / 6 NOT TESTED**

---

## Part A — Remaining local changes inventory

### A.1 Git summary (inventory time)

| Item | Value |
| :--- | :--- |
| Staged | **None** |
| Modified (unstaged) | 15 paths |
| Untracked | 7 paths |
| Ignored (ITSM-relevant samples) | `UploadedFiles/ITSM/**`, `obj/**` build artifacts |

`git diff --stat` (unstaged): **~2579 insertions / 263 deletions** across 15 modified files — dominated by `SlaPolicyAdminService.cs`, `SlaConfig.aspx(.cs)`, and `tests/ITSM.SlaTests/Program.cs`.

### A.2 Classification table

| Path | Class | Completeness | Notes |
| :--- | :--- | :--- | :--- |
| `AnmolDristi/ITSM/BLL/SlaBusinessTimeCalculator.cs` | ITSM implementation | **Requires review** | Substantial uncommitted R7 calculator changes |
| `AnmolDristi/ITSM/BLL/SlaClockService.cs` | ITSM implementation | **Requires review** | Clock binding / related R7 edits |
| `AnmolDristi/ITSM/BLL/SlaPolicyAdminService.cs` | ITSM implementation | **Requires review** | Large admin CRUD expansion (~1.4k lines delta) |
| `AnmolDristi/ITSM/BLL/SlaPolicyRules.cs` | ITSM implementation | **Requires review** | Policy matching / rules updates |
| `AnmolDristi/ITSM/BLL/SlaCalendarConcurrency.cs` | ITSM implementation | **Requires review** | **Untracked** — C-05 lock helper; csproj already references it |
| `AnmolDristi/ITSM/UI/SlaConfig.aspx` (+ `.cs`, `.designer.cs`) | ITSM implementation | **Requires review** | SLA Config UI expansion; Manage-gated |
| `AnmolDristi/AnmolDristi.csproj` | ITSM implementation | **Incomplete until review** | Adds compile of `SlaCalendarConcurrency.cs` |
| `AnmolDristi/Dristi.Master.cs` | ITSM implementation | **Requires review** | SLA Config menu gated on `ITSM.SlaConfig.Manage` |
| `AnmolDristi/PermissionHelper.cs` | ITSM implementation | **Requires review** | Adds `CurrentUserHasPermission` for Master menu |
| `AnmolDristi/Database/itsm_r7_sla_tat.sql` | ITSM implementation (SQL package) | **Requires review** | Permission seed / companion script edits |
| `AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` | ITSM implementation (SQL package) | **Requires review** | `__MigrationHistory` insert schema `dbo` → `itsm` |
| `AnmolDristi/Database/itsm_r7_validate_business_hours_overlap.sql` | ITSM implementation (SQL package) | **Requires review** | **Untracked** validation script |
| `AnmolDristi/ITSM/DAL/Migrations/202611260458188_AddCatalogDisplayOrder.*` | ITSM implementation (EF migration) | **Requires review** | **Untracked** catalog display-order migration trio |
| `tests/ITSM.SlaTests/Program.cs` | ITSM tests | **Requires review** | Large uncommitted SLA test expansion |
| `docs/itsm-r7-sla-config-deployment-checklist.md` | Documentation | **Incomplete / untracked** | R7 deploy checklist not in `9183c9c` |
| `docs/itsm-r7-sla-config-freebuff-fourth-review.md` | Documentation | **Incomplete / untracked** | FreeBuff fourth review not in `9183c9c` |
| `AnmolDristi/Web.config` | Environment/deployment configuration | **Local only — do not treat as ship artifact** | Connection-string **environment target** switch (catalog commented/uncommented). Values not reproduced here (`AGENTS.md` boundary). |
| `…/ailqaqc…Web Deploy.pubxml.user` | Environment/deployment configuration | **Local only** | Publish profile user file (encrypted credential material). Unrelated to Phase 1 doc closure. |
| `AnmolDristi/UploadedFiles/ITSM/**` (ignored) | Environment (runtime uploads) | N/A | Local UAT attachment bytes; gitignored |
| `AnmolDristi/obj/**` (ignored) | Unrelated / build | N/A | Build outputs |

**No files are staged.** Nothing in this inventory was discarded, reset, cleaned, or committed by this documentation pass.

### A.3 Completeness verdict for remaining tree

| Bundle | Verdict |
| :--- | :--- |
| Uncommitted R7 SLA Config / concurrency / tests / SQL packages | **Incomplete pending technical review** — substantial working-tree delta after doc commit `9183c9c` |
| Local `Web.config` / publish `.user` | **Environment-local**; preserve; do not mix into feature commits without owner process |
| Untracked R7 checklist + FreeBuff fourth review | **Documentation incomplete** relative to committed closure pack |
| Phase 1 Local UAT closure docs | **Committed** in `9183c9c` |

---

## Part B — Consolidated ITSM module flow

### B.1 High-level end-to-end flow

```text
[Legacy masters / RBAC]
  MST_UserMaster, Company, Plant, Branch, Role/Permission
        |
        v
[Auth + session] login.aspx → WORKMAN / permissions
        |
        +-- Switch User (allowlisted) → impersonation banner
        |
        v
[Config masters] CategoryConfig | ApprovalConfig | SlaConfig | SupportGroupConfig
        |
        v
[CreateTicket] taxonomy + impact/urgency → title
        |-- optional create attachments → TicketAttachments (Create)
        |-- DispatchService (individual mapping vs support group)
        |-- TicketApprovals via WHO-1 ResolveSeedingFlags (SR→RM; CR→IT Head)
        |-- SlaClockService snapshots (if policy matches)
        v
[TicketList] My Queue | Unassigned* | All Open | My Tickets | Pending Approvals*
        |
        v
[TicketDetail]
        |-- approve/reject (approver codes)
        |-- claim / reassign / status (TicketUpdateService + TicketWorkflow)
        |-- conversation comments
        |-- resolution attachment (Resolved assignee)
        |-- reopen Resolved→In Progress (requester path observed)
        |-- audit grid (TicketAuditLog)
        v
[Terminal] Closed / Cancelled (terminal)
        |
        X-- TicketClosureService / scheduler auto-close  **NOT implemented as host**
        X-- Dedicated ITSM reporting UI               **NOT found under ITSM/UI**
```

Support Group Config is in the ITSM sidebar, gated on `ITSM.ApprovalConfig.Manage` (same key as the page). Unassigned tab exists when R6 group queue applies.

### B.2 Configuration pages (explicit)

#### 1. Category Config

| Field | Record |
| :--- | :--- |
| **Page** | `~/ITSM/UI/CategoryConfig.aspx` |
| **Purpose** | Maintain parent / category / sub-category taxonomy and active flags (order/display where implemented) |
| **Entities** | `itsm.MST_Category`, `MST_SubCategory`, related catalog tables (plus untracked display-order migration in working tree) |
| **Business rules** | Inactive parents hidden on create (Local UAT). Admin manage only |
| **Dependencies** | Seeded taxonomy; company isolation via ticket create path |
| **Permissions** | `ITSM.CategoryConfig.Manage` (page); menu `UI.ITSM_CategoryConfig.View` (sidebar) |
| **Consumers** | Create Ticket taxonomy / auto-title; dispatch mapping keys; SLA applicability dimensions |

#### 2. Approval Config

| Field | Record |
| :--- | :--- |
| **Page** | `~/ITSM/UI/ApprovalConfig.aspx` |
| **Purpose** | Per request-type **Manager Approval** / **IT Head Approval** flags; single active IT Head employee |
| **Entities** | `itsm.MST_RequestType` flags; `itsm.MST_ApprovalConfiguration` |
| **Business rules** | Confirmed WHO-1 (2026-11-30): **SR → Reporting Manager**; **CR → IT Head/HOD**; role membership alone does not approve. `ApprovalAuthorityRules.ResolveSeedingFlags` / `NormalizeConfigFlags` enforce CR never seeds Reporting Manager; Approval Config coerces CR Manager→IT Head on save |
| **Dependencies** | `MST_UserMaster.ReportingManagerCode`; active IT Head row |
| **Permissions** | `ITSM.ApprovalConfig.Manage`; menu `UI.ITSM_ApprovalConfig.View` |
| **Consumers** | CreateTicket approval rows; TicketDetail approve/reject; Pending Approvals queue |

#### 3. SLA Config

| Field | Record |
| :--- | :--- |
| **Page** | `~/ITSM/UI/SlaConfig.aspx` |
| **Purpose** | Calendars / business hours versions, TAT policies, pauses, applicability |
| **Entities** | `itsm` SLA calendar/policy/snapshot/clock/monitor tables (R7 migrations / scripts) |
| **Business rules** | Manage-only page (no View mode). Ticket create binds clocks via policy match + snapshot |
| **Dependencies** | Company; catalog dims; calendar versions; concurrency helpers (working-tree `SlaCalendarConcurrency`) |
| **Permissions** | `ITSM.SlaConfig.Manage` on load; menu gated to Manage in working-tree `Dristi.Master.cs` |
| **Consumers** | Ticket create SLA binding; TicketDetail TAT panels; `SlaMonitorService` on list/detail load |

#### 4. Support Group Config

| Field | Record |
| :--- | :--- |
| **Page** | `~/ITSM/UI/SupportGroupConfig.aspx` |
| **Purpose** | Support groups, TL/members, taxonomy mappings, activate/deactivate |
| **Entities** | Support group / member / mapping tables (R6) |
| **Business rules** | Group win → unassigned assignee; TL claim/assign (DispatchService / TicketList Unassigned) |
| **Dependencies** | Branch/company; Category taxonomy; employees |
| **Permissions** | Reuses `ITSM.ApprovalConfig.Manage` (closest existing admin key; no dedicated UI.*.View) |
| **Consumers** | CreateTicket dispatch; Unassigned queue; Take ownership on TicketDetail |
| **Navigation** | Sidebar `ITSM_SupportGroupConfig` gated on `ITSM.ApprovalConfig.Manage` after module force-show (same pattern as SLA Manage gate) |

### B.3 Operational pages / handlers

| Page / handler | Path | Role |
| :--- | :--- | :--- |
| Ticket Queue | `~/ITSM/UI/TicketList.aspx` | Queues, filters, Pending Approvals tab (permissioned) |
| Create Ticket | `~/ITSM/UI/CreateTicket.aspx` | Create + optional attachments |
| Ticket Detail | `~/ITSM/UI/TicketDetail.aspx` | Status, assign, approve, resolve file, reopen, audit, chat |
| Download attachment | `~/ITSM/UI/DownloadAttachment.ashx` | Authorized download / preview gate |
| Switch User | `~/SwitchUser.aspx` | Impersonation (platform, not under ITSM/UI) |

### B.4 Configuration → operational dependency map

| Configuration | Feeds |
| :--- | :--- |
| Category Config | Create taxonomy & title; Support Group mappings; SLA applicability dims |
| Approval Config flags + IT Head | Create `TicketApprovals`; Pending Approvals; detail approve/reject |
| SLA Config calendars/policies | Create-time `TicketSlaClock` + snapshots; detail TAT; monitor pass |
| Support Group Config | Dispatch when individual mapping loses; Unassigned + claim |
| Legacy `MST_UserMaster` | Requester/assignee/approver identity; Reporting Manager for SR path |
| RBAC `dbo.Role` / `Permission` | Menu visibility; page `RequirePermission`; queue tabs |

### B.5 Topic coverage (source-verified)

| Topic | Implemented (source) | Partial | Pending / absent |
| :--- | :--- | :--- | :--- |
| Config + master-data deps | EF maps to dbo masters + itsm masters | Display-order migration untracked in WT | — |
| User sync / access | Session WORKMAN + PermissionHelper; Switch User | ITSM Manager role grants open (KEY-1/UI-1/AUTH-1) | Dedicated ITSM user-sync job not in ITSM UI |
| Ticket create + attachments | CreateTicket + Attachment* services; folder deny + ashx | — | — |
| Agent queues + assignment | TicketList + DispatchService + claim; Support Group sidebar Manage-gated | — | — |
| Status transitions + rejection | `TicketWorkflow` map; approve/reject via update service | “Rejection” of approval ≠ Cancelled ticket; Pending Approval → Cancelled only in workflow map | — |
| SR/CR approval routing | WHO-1 seeding + Approval Config coerce in source | — | UAT verify CR route under WHO-1 still pending (no PASS without evidence) |
| SLA/TAT config + snapshots | SlaConfig + SlaClockService + monitor; `UpdatePolicy` under company lock + reactivation ambiguity gate | C-05A/B NOT TESTED | Background SLA poller host not evidenced |
| Resolution / reopen / auto-close | Resolution attachment; reopen Resolved→In Progress; `AutoCloseRules` / `ReopenWindowRules` types | R8 residuals Pending; LATE-1 Pending | **`TicketClosureService` host absent**; auto-close UAT BLOCKED |
| Audit trail | `TicketAuditLog` via `TicketUpdateService` / detail grid | — | — |
| Reporting | — | Schema mentions analytics uses | **No ITSM Report .aspx found** |
| Deployment / UAT deps | SQL packages under `AnmolDristi/Database/`; Local UAT docs committed | WT R7 scripts/migrations uncommitted; local Web.config env | Deployed UAT / business acceptance |

### B.6 Page / module inventory (compact)

| Module | Location | Status |
| :--- | :--- | :--- |
| UI pages | 7 aspx under `ITSM/UI` + ashx download | Implemented |
| BLL | `ITSM/BLL/*` (~35 types) | Implemented (R7 WT in flux) |
| DAL / EF | `ITSM/DAL` + Migrations | Implemented + untracked display-order |
| Notifications | `ItsmNotification` → `dbo.NotificationQueue` | Implemented insert path |
| Auto-close job | Planned `TicketClosureService` | **Not present** |
| ITSM reports | — | **Not present** |

### B.7 Missing, disconnected, or unclear links

1. **SupportGroupConfig** permission still reused from Approval Config Manage — product naming vs least privilege remains an owner naming choice (nav now Manage-gated; no new permission key).
2. **Legacy CR flag rows** in DB may still show Manager until an admin saves (create path already ignores CR Manager via `ResolveSeedingFlags`; save coerces).
3. **Auto-close**: rules helper exists; **no scheduler host** (`Global.asax` session cleanup only) — out of stabilization scope.
4. **Reporting**: no ITSM reporting surface under `ITSM/UI` — out of stabilization scope.
5. **C-05A/B**: concurrency helpers in WT; UAT still **NOT TESTED** without two independent sessions.
6. **Pending Approval** workflow allows Cancelled only from map — “reject approval” is approval-row action, not a TicketWorkflow status named Rejected.

### B.8 Implemented vs partial vs pending (summary)

| State | Items |
| :--- | :--- |
| **Implemented** (in tree / exercised in Local UAT) | Create/list/detail; attachments; categories; approval flags+IT Head; SR pending path; SLA UI+clocks; support groups+claim+sidebar; WHO-1 create/config seeding; status/reopen/resolution file; audit |
| **Partially implemented** | R7 SLA admin/concurrency (uncommitted WT; pure tests PASS); R8/R9 owner residuals; WHO-1 CR **UAT evidence** still pending; notifications queue insert without ITSM-owned SMTP |
| **Pending** | Auto-close host + SCHED-1 decisions; ITSM reporting UI; full R10 role grant decisions; C-05A/B UAT; business acceptance |

---

## Preservation

This file is **additive documentation**. Working-tree modifications listed in Part A were **not** staged, committed, reset, stashed, or cleaned by this pass.
