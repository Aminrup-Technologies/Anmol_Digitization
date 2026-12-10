# ITSM LIVE SQL Package — Independent Review (Package Requested, Package Not Present)

| Field | Value |
|---|---|
| Review date | 2026-12-09 |
| Mode | **READ-ONLY repository review.** No SQL execution. No database connection. No source, script or config change. No commit, push, merge or deploy. |
| Package named by the request | `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` |
| Target named by the request | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` |
| Tenant named by the request | `CompanyId` 1094 (treated as **not approved**) |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545571e9fee990ce987ce51723b2514adfc` |
| Output of this task | This document only (new, untracked) |
| Overall result | **BLOCKED — the package does not exist in this working tree.** Nothing in it can be reviewed, executed or validated. |

**Status vocabulary:** PASS | FAIL | BLOCKED | NOT VERIFIED.

---

## 1. Result first: the package is absent

I searched the whole working tree before reviewing anything. The folder named in the request is not
there, and no file with that name exists.

| Search | Result |
|---|---|
| `list_directory Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209` | `ENOENT: no such file or directory` |
| `glob Database/Deployments/**/*` | 69 files in 14 folders — `ApproverKmEdit`, `AuditorKmFinancial`, `HRMS_*` (4), `KmModificationDefault`, `L2R19_UAT`, `MarkReadyAuditorRow`, `RC014B`, `ReturnClaimToEmployee_UAT`, `SubmitSalesDailyActivities_TotalExpenseEntries`, `TA_DA_LIVE_GoLive_20261117`, `VMS_AfterHoursApprovalAudit`. **No ITSM LIVE package.** |
| `find . -iname "*NOT_APPROVED*"` (whole tree, including gitignored paths) | 0 matches |
| Text search `ITSM_LIVE_NOT_APPROVED` (all files) | 0 matches |
| Text search `@ConfirmApply` (all files) | 0 matches |
| Text search `Model = 0x` (all files) | 0 matches |
| `git status --porcelain` | The known pre-existing set only; no deployment package, tracked or untracked |
| `git log -8` | Latest commit `de8de54 docs(itsm): record Phase 1B pending-case appsuat UAT retest evidence` — no package commit |
| `find . -iname "*live*.sql"` | 6 files; all non-ITSM (`RC014B`, `pvt-evidence/2026-09-23-rc024-live-cab`) |

The `find` run did not prune ignored folders, so a gitignored package would still have appeared. It
did not appear. The package was not delivered to this repository.

**This is not a documentation gap.** The three mechanisms the request asks me to inspect —
`@ConfirmApply`, a `Model = 0x` migration-history placeholder, and a separate preflight / postflight
/ rollback / agent-prerequisite script set — are **absent from the entire repository**, not only from
one folder. A review of them would be invention, so I did not write one.

### 1.1 What does exist, and where the facts about it are recorded

The repository does hold the source scripts that such a package would wrap. Those were reviewed on
the same day and the findings stand:

| Script | Path |
|---|---|
| R6 support groups | `AnmolDristi/Database/itsm_r6_support_groups.sql` |
| R7 SLA/TAT | `AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` (+ `_REVIEW`) |
| R7 permissions / overlap preflight | `itsm_r7_sla_tat.sql`, `itsm_r7_validate_business_hours_overlap.sql` |
| R8 resolution attachment | `AnmolDristi/Database/itsm_r8_resolution_attachment.sql` |
| Phase E routing (+ rollback) | `itsm_company_wide_category_routing.sql`, `..._ROLLBACK.sql` |
| RBAC grants | `ITSM_TicketView_Permission.sql`, `itsm_navigation_permissions.sql`, `itsm_role_permissions.sql`, `itsm_category_admin_permissions.sql`, `itsm_phase1b_permissions.sql`, `itsm_catalog_display_order.sql`, `Database/Scripts/010_ITSM_Sidebar_Permissions.sql` |

Prior record: `docs/06-implementation/ITSM_LIVE_SCHEMA_REMEDIATION_REVIEW.md` (findings F-01…F-25).
Read it as **quoted record**. This document does not change it.

**One correction to that record is needed, and it is made here.** F-10 assumed the R7 history insert
could be replayed. The insert at
`itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` line 248 writes a genuine compressed EF model
blob (`0x1F8B0800…`, gzip), not an empty `0x` value. So the `Model = 0x` defect named in this request
is **not** present in the repository script. Whether the *package* contains it cannot be checked.

---

## 2. The twelve review requirements

Each one is **BLOCKED**: the artifact that would prove or disprove it was not supplied. "Not
supplied" is not "passes".

| # | Requirement | Status | Why | What the repository does show, independently |
|---|---|---|---|---|
| 1 | Every CREATE / ALTER / INSERT / UPDATE / DELETE against the LIVE baseline and the entities | **BLOCKED** | No package files to inspect; no LIVE catalog in the repository | Source scripts match the EF model; LIVE state is known only from the quoted preflight record (17 itsm tables; `MST_SupportGroup*` and `Tickets.SupportGroupId` missing; 0 tickets) |
| 2 | Execution order and migration dependencies | **BLOCKED** | Order is a property of the package | Only `202611262145000_AddSlaTatMonitoring` is recorded in `itsm.__MigrationHistory`; ids `202611261430000`, `202611271610000`, `202612041200000` are not → a later `Update-Database` replays from `AddSupportGroups` and fails |
| 3 | The `Model = 0x` placeholder and future EF6 compatibility | **BLOCKED** | String absent from the repository; package not present | The only history write in the repository carries a full model blob. Compatibility is therefore **not** established either way |
| 4 | R7 one-time execution protection | **BLOCKED** for the package | Package may wrap R7 differently | In the source script: `IF schema_id(...)` then an **unguarded** `CREATE TABLE` from line 70. A second run aborts on error 2714. No one-time guard |
| 5 | Phase E schema-only changes vs entities and indexes | **BLOCKED** for the package; **FAIL** for the source script | — | Source script is schema **plus** data: it backfills `SupportMapping.CompanyId`, sets it `NOT NULL`, deactivates 2 branch defaults, and requires exactly 2 deactivations (lines 1120-1122). Not schema-only |
| 6 | CompanyId 1094 isolation | **BLOCKED**; **FAIL** for the source script | Isolation must be proven on LIVE | `@ExpectedCompanyId = 1094` is hard-coded (line 103). No approval for 1094 is on record, so it must not be treated as approved |
| 7 | Role creation through `usp_CreateRole`, parameters, duplicate protection | **BLOCKED** | No package call to inspect | No `CREATE` for `dbo.Role` and no definition of `dbo.usp_CreateRole` anywhere. The only caller is `RoleList.aspx.cs:46`. Only the test fixture `tests/ITSM.AuthorizationIntegrationTests/AuthDb.cs:218` inserts a role. Column lengths unknown → duplicate protection unprovable |
| 8 | Permission registration and grants preserve existing non-ITSM permissions | **BLOCKED** for the package; **FAIL** for the source scripts | — | `itsm_role_permissions.sql`, `itsm_category_admin_permissions.sql` and `itsm_phase1b_permissions.sql` insert **0 rows with no error** when the role or permission key is missing. Only `itsm_r7_sla_tat.sql` fails closed (`RAISERROR` + `RETURN`). No script updates or deletes existing `dbo.Permission` / `dbo.RolePermission` rows |
| 9 | Agent eligibility; no unapproved `UserRole` assignments | **BLOCKED** for the package | — | No ITSM script writes `dbo.UserRole`. Assignments happen only in `UserRoleManager.aspx.cs:148` and the test fixture. A package that assigned users would be a finding; absent files cannot be checked |
| 10 | `@ConfirmApply` and wrong-database safeguards | **BLOCKED** | `@ConfirmApply` does not exist repo-wide | The only wrong-database guard in the repository is Phase E's `@ExpectedServerName` / `@ExpectedDatabaseName` (both `REPLACE_ME`) and `@ConfirmMaintenanceWindow = 0`. `itsm_phase1b_permissions.sql` line 14 still says `USE AnmolDristiDev;` |
| 11 | Transaction boundaries, partial-failure recovery, rollback | **BLOCKED** for the package | — | Phase E: one transaction, `XACT_ABORT ON`, `UPDLOCK/HOLDLOCK`, four backup tables, post-commit verify; ROLLBACK script needs `@ConfirmMaintenanceWindow = 1`. R6/R7/R8 have **no** transaction, no backup table and no rollback script |
| 12 | Postflight checks prove the real application prerequisites | **BLOCKED** | No postflight script exists | The Gate 1 create path needs R7 (`TicketService.cs:363` → `SlaClockService.BindClocksForNewTicket`) as well as R6; no repository artifact checks that combination |

---

## 3. Minimum seed data before each function (repository evidence only)

This answers the "additional investigation" from the code, not from LIVE. Every row is
**NOT VERIFIED** on LIVE.

| Function | Minimum data needed | Source of evidence | Must come from business approval? |
|---|---|---|---|
| Login + ITSM navigation | `dbo.Permission` rows, `dbo.RolePermission` rows for `ITSM_Agent` / `ITSMAdmin`, `ITSM_Manager` | gate scripts | **Yes** — KEY-1 undecided; `ITSM_Manager` is a proposal only |
| Ticket creation | `itsm.Tickets` + `SupportGroupId` (R6); `MST_SlaPolicy`, `MST_SlaApplicability`, `MST_SlaBusinessHours` / calendar or an explicit no-clock path (R7) | `TicketService.cs:363`, `SlaClockService.cs:76/94/122` | **Yes** — SLA targets, calendar and hours are policy |
| SLA clock creation | Active `MST_SlaPolicy` + `MST_SlaApplicability` + calendar version with business hours; `MST_SlaMetricDefinition` `Response` / `Resolution` seed comes from R7 | R7 DDL; `SlaClockService` | **Yes** — response/resolution targets are contractual |
| Agent assignment | One `Role` row `ITSM_Agent`, `UserRole` for each named agent, `MST_SupportGroupMember` rows, active `MST_UserMaster` in the same company | `ItsmAgentRoleLookup`, `SupportGroupRules`, `DispatchService` | **Yes** — role keys and named agents are owner decisions |
| Category routing | `MST_SupportMapping` rows with non-null `CompanyId`; at least one `SupportGroup.IsCompanyDefault` per company | `DispatchService.cs:216-313` | **Yes** — routing ownership per branch/company |
| Resolution attachment | Nothing to seed; needs the R8 column and a file path policy | `TicketAttachment.cs`, R8 script | **No data**, but **yes** to the storage path decision |
| Approval workflow | `MST_ApprovalConfiguration` (or the equivalent) rows | `202608240451107_AddApprovalConfiguration` | **Yes** — approver chain is a business decision |

Do not invent defaults for any "Yes" row. No seed script in the repository fills these tables for
LIVE; only the two global `MST_SlaMetricDefinition` rows are scripted.

---

## 4. Safe execution sequence

**It cannot start.** Step 0 is missing, and every later step depends on it.

| Step | Action | Gate |
|---|---|---|
| 0 | Supply `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` to this repository, unmodified, with its README and every script | Owner or DBA supplies the files |
| 1 | Re-run this review against the supplied files | Review result recorded |
| 2 | Produce a LIVE inventory: catalog of the 17 itsm tables, `MST_SupportMapping` / `MST_SupportGroup` / `MST_SupportGroupMapping` row counts, `__MigrationHistory` contents, ITSM `RoleKey` list, `Permission` keys already present, duplicate report for the Phase E unique keys | Read-only, DBA-authorized |
| 3 | Replace every UAT-bound Phase E value with LIVE values; remove `USE AnmolDristiDev`; confirm `CompanyId` 1094 is approved or change it | Business owner + DBA sign-off |
| 4 | Decide the migration-history policy: record all four ids, or state "no EF on LIVE" | DBA decision |
| 5 | Create the ITSM roles through `usp_CreateRole` **after** proving the procedure exists | Owner decision on KEY-1, R10-6 |
| 6 | Apply R6 → R8 → R7 → Phase E → RBAC in an approved window, with backup first | CAB authorization |
| 7 | Postflight proves create, assign, clock, resolution and approval on LIVE | Acceptance record |

**Do not** run R6 alone. The current build needs R6 + R8 + R7 + Phase E together
(`ITSM_LIVE_SCHEMA_REMEDIATION_REVIEW.md` §2, F-08).

---

## 5. Outstanding business decisions

| # | Decision | Blocks |
|---|---|---|
| D1 | Is `CompanyId` 1094 approved for LIVE routing? | Phase E parameter, ticket tenant |
| D2 | Which `RoleKey` strings are authorised, and their `IsSystem` value? | Role creation, all grants |
| D3 | Who are the named agents and members per support group? | Agent assignment |
| D4 | SLA calendar, business hours and Response / Resolution targets | SLA clocks |
| D5 | Approval chain configuration | Approval workflow |
| D6 | Attachment storage path and sharing | Resolution attachment |
| D7 | Accept the Phase E deactivation of branch-default mappings, per company | Routing data change |
| D8 | Migration-history policy: EF baseline or "no EF on LIVE" | Every future `Update-Database` |

---

## 6. Limitations of this review

- No package file was read, because none exists. All twelve requirements are **BLOCKED**, not passed.
- No database was queried. Every LIVE statement above is either quoted from
  `ITSM_LIVE_DB_READINESS_PREFLIGHT_RESULTS_20261209.md` or labelled NOT VERIFIED.
- I did not create, draft or "reconstruct" the missing package. Doing so would put an unreviewed
  artifact in the review path.
- Nothing was changed except this document.

*End of review.*
