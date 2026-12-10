# ITSM LIVE Schema Remediation — Independent Review

| Field | Value |
|---|---|
| Review date | 2026-12-09 |
| Mode | **READ-ONLY repository review.** No database connection. No SQL executed. No source, script, migration, project or config change. No commit, push, merge or deploy. |
| Target named by the request | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `de8de545571e9fee990ce987ce51723b2514adfc` |
| Gate 1 runtime commit | `6d764b7c6bfa0bd9f9a9c58c9be295080cc2601f` |
| Output of this task | This document only (new, untracked) |

**Status vocabulary:** **PASS** | **FAIL** | **BLOCKED** | **NOT VERIFIED**.

**Severity:** Critical | High | Medium | Low.

---

## 0. What was reviewed, and what was not

The request refers to "the proposed ITSM LIVE remediation". No single consolidated LIVE remediation
document exists in the repository. The proposal that can be reviewed is therefore the executable
package it consists of:

| Item | Path |
|---|---|
| R6 schema script | `AnmolDristi/Database/itsm_r6_support_groups.sql` |
| R7 schema script | `AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` |
| R7 review variant | `AnmolDristi/Database/itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups_REVIEW.sql` |
| R7 permission script | `AnmolDristi/Database/itsm_r7_sla_tat.sql` |
| R7 overlap pre-flight | `AnmolDristi/Database/itsm_r7_validate_business_hours_overlap.sql` |
| R8 schema script | `AnmolDristi/Database/itsm_r8_resolution_attachment.sql` |
| Phase E schema + data script | `AnmolDristi/Database/itsm_company_wide_category_routing.sql` |
| Phase E rollback | `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` |
| RBAC scripts | `ITSM_TicketView_Permission.sql`, `itsm_navigation_permissions.sql`, `itsm_role_permissions.sql`, `itsm_category_admin_permissions.sql`, `itsm_phase1b_permissions.sql`, `itsm_catalog_display_order.sql` |
| EF6 migrations | `AnmolDristi/ITSM/DAL/Migrations/*` |
| Gate 1 current model | `ITSM/DAL/Entities/*`, `ITSM/BLL/*`, `BasePage.cs`, `Global.asax.cs` |
| LIVE observed state (quoted, not re-run) | `docs/06-implementation/ITSM_LIVE_DB_READINESS_PREFLIGHT_RESULTS_20261209.md` |

**Not reviewed / not available:** LIVE catalog detail for `itsm.MST_SupportMapping`, `dbo.Permission`,
`dbo.RolePermission`, `dbo.MST_Branch`; LIVE row counts for routing tables; LIVE
`itsm.__MigrationHistory` contents. These are gaps, not passes — see §11.

---

## 1. Verdict per review objective

| # | Review objective | Status |
|---|---|---|
| 1 | R6 / R7 / R8 / Phase E definitions against the current application model | **FAIL** — definitions match the model, but R6 alone is not the model; R7 and Phase E have re-run and environment defects (§3–§6) |
| 2 | Migration IDs and migration-history dependencies | **FAIL** — only one of four scripts records history; see §7 |
| 3 | EF vs DBA alternatives and double-application | **FAIL / BLOCKED** — neither direction composes; EF path is not executable on LIVE (§8) |
| 4 | Phase E backfill, nullability, unique index, FK implications | **FAIL** — safe by refusal, but not applicable to LIVE without a LIVE variant and a duplicate/data decision (§6) |
| 5 | RBAC role creation, permission registration, grants, user assignment | **FAIL / BLOCKED** — role creation has no repository artifact; three grant scripts fail silently (§9) |
| 6 | Incorrect database references (`USE AnmolDristiDev`) | **FAIL** — one live occurrence, High severity (§10) |
| 7 | Effect on non-ITSM modules or existing production data | **PASS** — no ITSM script writes non-ITSM data; dbo writes are additive RBAC rows (§11) |
| 8 | Whether the proposed order supports the Gate 1 app without schema incompatibility | **FAIL** — the R6-only stop point is not compatible with the Gate 1 build; R7 is a create-path prerequisite (§12) |

**Overall:** the schema content is sound and the Phase E script is unusually defensive. The
**package cannot be executed against LIVE as it stands.** The blockers are: UAT-bound Phase E
parameters, a missing role-creation step, the `USE AnmolDristiDev` retarget, non-re-runnable R7,
and an undefined migration-history policy. All are process defects, not modelling defects.

---

## 2. What the current application model requires

Every requirement below is read from committed code at `de8de545` (runtime identical to Gate 1
`6d764b7`).

| Model requirement | Where it is used | Schema object it needs |
|---|---|---|
| `Ticket.SupportGroupId` (int?) | `Ticket.cs`; list/detail projections | `itsm.Tickets.SupportGroupId` (R6) |
| `SupportGroup.IsCompanyDefault` (bool) | `SupportGroup.cs`; `DispatchService.cs:313` (`g.IsCompanyDefault`) | `itsm.MST_SupportGroup.IsCompanyDefault` (**Phase E**) |
| `SupportGroup.BranchId` (int?) | `SupportGroup.cs` | BranchId nullable (**Phase E**) |
| `SupportGroupMapping.ItemId` (int?) | `SupportGroupMapping.cs`; `DispatchService.cs:108-121` | `MST_SupportGroupMapping.ItemId` (**Phase E**) |
| `SupportGroupMapping.CompanyId` (int, `[Required]`) | `DispatchService.cs:111` (`m.CompanyId == companyId`) | `MST_SupportGroupMapping.CompanyId` (R6 has it; needed by Phase E keys) |
| `SupportMapping.CompanyId` (int, `[Required]`) | `DispatchService.cs:216,241,270` | `MST_SupportMapping.CompanyId`, backfilled and **NOT NULL** (**Phase E**) |
| `SupportMapping.BranchId` (int?) | `SupportMapping.cs` | BranchId nullable (**Phase E**) |
| `TicketAttachment.AttachmentPurpose` (nvarchar(20), required) | `TicketAttachment.cs`; upload and resolution paths | `itsm.TicketAttachments.AttachmentPurpose` (R8) |
| `TicketSlaClock`, `MST_SlaApplicability`, `MST_SlaPolicy` | `TicketService.cs:363` → `SlaClockService.BindClocksForNewTicket` (`SlaClockService.cs:76, 94, 122`) | 12 R7 tables (**R7**) |
| `MST_UserMaster.Id` + `dbo.UserRole` + `dbo.Role.RoleKey` | `ItsmAgentRoleLookup.cs`; `BasePage.cs:206-207` | RBAC objects (exist on LIVE; **role rows do not**) |

**Consequence:** the application needs **R6 + R8 + R7 + Phase E** together. No subset runs.

---

## 3. R6 — support groups

| Check | Result | Status |
|---|---|---|
| Tables, PKs, identity, column types vs `202611261430000_AddSupportGroups.cs` | `Id IDENTITY`, `Name nvarchar(100)`, `EmployeeCode varchar(50)`, `CreatedOn/ModifiedOn` match | **PASS** |
| `MST_SupportGroupMember` FK to `dbo.MST_UserMaster(EmployeeCode)` | `EmployeeCode` is the clustered PK (`Database/Tables/MST_UserMaster.sql`, `PK_MST_UserMaster`) | **PASS** |
| `Tickets.SupportGroupId` add + FK + index | Guarded by `COL_LENGTH`, `WITH CHECK`, index created in the same block | **PASS** |
| Filtered unique indexes (`OneActiveLeader`, mapping `ActiveParent` / `ActiveCategory`) | Present and identical in intent to the EF script | **PASS** |
| Re-runnability | Every block guarded by `OBJECT_ID` / `COL_LENGTH` | **PASS** |
| `USE` database statement | None | **PASS** |
| Compatibility with the current model | No `IsCompanyDefault`, no `ItemId`, `BranchId NOT NULL` — by design; Phase E completes it | **PASS with dependency** (see F-08) |

R6 is the cleanest item in the package. It is the only script that can be run twice without change.

---

## 4. R7 — SLA / TAT

| Check | Result | Status |
|---|---|---|
| 12 tables, columns, `rowversion`, `time(7)`, `date`, FK names, unique indexes vs `202611262145000_AddSlaTatMonitoring.cs` | Match, including `CK_MST_SlaBusinessHours_OpenBeforeClose` and the two `MST_SlaMetricDefinition` seed rows | **PASS** |
| `SortOrder` catch-up (`DF_R7_*`) | Matches the migration exactly; co-exists with `itsm_catalog_display_order.sql` (`DF_itsm_*`) through `COL_LENGTH` guards | **PASS** |
| Ordering vs the EF migration id | Same object set as `202611262145000` | **PASS** |
| Re-runnability | `IF schema_id(...)` then **unguarded** `CREATE TABLE` at line 70 onward; a second run aborts with error 2714 at the first table | **FAIL** (F-04) |
| Second run also repeats the `__MigrationHistory` INSERT at line 248 | Not reached, because the CREATE TABLE aborts first; still not guarded | **FAIL** (F-10) |
| DDL source clarity | `itsm_r7_sla_tat.sql` header states "Table DDL lives in EF migration"; the repo also carries full DDL plus a `_REVIEW` variant | **FAIL** (F-24) |
| Permission grant fails closed when `ITSMAdmin` is missing | `RAISERROR` + `RETURN` | **PASS** — this is the pattern the other grant scripts should copy |

---

## 5. R8 — resolution attachment

| Check | Result | Status |
|---|---|---|
| Column `AttachmentPurpose nvarchar(20) NOT NULL DEFAULT 'Create'` | Matches `TicketAttachment.cs` (`[StringLength(20)]`, `[Required]`) | **PASS** |
| Check constraint `Create`/`Resolution` | Present, guarded | **PASS** |
| Filtered unique index one Resolution row per ticket | `WHERE AttachmentPurpose = N'Resolution'`; existing rows take the `Create` default, so no unique collision on apply | **PASS** |
| Re-runnability | All three blocks guarded | **PASS** |
| `USE` database statement | None (header states "No USE database name") | **PASS** |
| Order vs the writing build | Script must run before the build that writes the column; it does in the sequence in §13 | **PASS** |

---

## 6. Phase E — company-wide category routing

### 6.1 Object and data logic

| Check | Result | Status |
|---|---|---|
| New columns: `SupportMapping.CompanyId/CreatedByCode/ModifiedByCode`, `SupportGroup.IsCompanyDefault`, `SupportGroupMapping.ItemId/CreatedByCode/ModifiedByCode` | Match `202612041200000_CompanyWideCategoryRouting.cs` and the entities | **PASS** |
| `IsCompanyDefault BIT NOT NULL DEFAULT 0` on an existing table | Safe additive column with a default | **PASS** |
| `ItemId` FK + `IX_ItemId` | Column-validated, guarded | **PASS** |
| Backfill `SupportMapping.CompanyId` from `dbo.MST_UserMaster` by `SupportAgentCode` | Same statement as the EF migration | **PASS** (logic) |
| Backfill refusal when `CompanyId` remains NULL (50030) or disagrees with the agent's company (50031) | Fails closed; correct for LIVE | **PASS** |
| `BranchId` → NULL: drops BranchId **key** indexes and FKs only; refuses (50024) when BranchId is an INCLUDED column or part of a PK/unique constraint | Conservative; correct owner rule | **PASS** |
| Company-scoped lookups (`IX_*_Company`) | Present | **PASS** |
| Duplicate guard before the filtered unique indexes | Explicit grouped-detail checks, then CREATE UNIQUE INDEX | **PASS** (design) |
| `SupportMapping.CompanyId` set **NOT NULL** (line 1240) | Matches the `[Required] int` entity. EF leaves it nullable — a real divergence | **PASS** (script) / see F-11 |
| Re-entrancy: ALREADY APPLIED / FRESH APPLY / REFUSE | Marker count + postcondition re-check, no transaction on the applied path | **PASS** |
| Transaction, locks, backup compare, post-commit verify | One transaction, `XACT_ABORT ON`, `UPDLOCK/HOLDLOCK`, four backup tables, full content compare | **PASS** |
| Non-ITSM effect | None; `itsm.*` only | **PASS** |

### 6.2 Why it cannot be used on LIVE as proposed

| Check | Evidence | Status |
|---|---|---|
| Server / database name guards are unset | `@ExpectedServerName = N'REPLACE_ME'`, `@ExpectedDatabaseName = N'REPLACE_ME'` (lines 92-93) → refuse 50001/50003 | **FAIL** (F-05) |
| Hard-coded UAT row counts | `@ExpectedMappingCount = 8`, `@ExpectedGroupCount = 2`, `@ExpectedGroupMappingCount = 1` (lines 99-102); checked at lines 769-770 | **FAIL** (F-05) |
| Hard-coded tenant 1094 | `@ExpectedCompanyId = 1094` (line 103), used at lines 532, 750-765 | **FAIL** (F-20) |
| Hard-coded UAT ids and employee codes | `@ExpectedGroup1Id = 1`, `@ExpectedGroup2Id = 2`, `@ExpectedServerCategoryId = 6`, `@ExpectedBranchDefaultCode1 = 'B0704'`, `@ExpectedBranchDefaultCode2 = 'AHO085'` | **FAIL** (F-05) |
| "Exactly 2 branch-default deactivations" required | Lines 1120-1122 | **FAIL** (F-05) |
| LIVE routing data unknown | Preflight did not query `itsm.MST_SupportMapping` | **NOT VERIFIED** (F-15) |

The script **refuses** rather than damages, which is good behaviour. But a refuse is not a
remediation. A LIVE variant must be produced and approved, and its expected values must come from a
LIVE inventory — not from the UAT snapshot.

### 6.3 Unique-index consequence that needs a business decision

After the backfill, `CompanyId` is the mapping's tenant. The Phase E unique indexes then allow
**one active mapping per (CompanyId, Category[, SubCategory][, Item])**. Baseline rows are
branch-scoped. Two branches that mapped the same category to two agents become duplicates under the
new key, and the script refuses (duplicate guard) or the CREATE UNIQUE INDEX fails.

The script also **deactivates the retired branch-default rows** (`IsBranchDefault`) as part of the
apply. That is a **data change with routing consequences**, not a schema formality. The business
owner must approve it per company, and the DBA needs the pre-apply duplicate report before the run.

---

## 7. Migration IDs and migration-history dependencies

Committed EF migration ids, in apply order:

| # | Migration id | DBA companion | Script records history? |
|---|---|---|---|
| 1 | `202608120550515_InitialItsmSchema` | none | n/a (already applied) |
| 2 | `202608201200000_AddTicketAuditLog` | none | n/a |
| 3 | `202608210700000_AddTicketCompanyId` | none | n/a |
| 4 | `202608220132564_AddBranchLegacyId` | none | n/a |
| 5 | `202608240451107_AddApprovalConfiguration` | none | n/a |
| 6 | `202611261430000_AddSupportGroups` | `itsm_r6_support_groups.sql` | **No** |
| 7 | `202611262145000_AddSlaTatMonitoring` | `itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` | **Yes** (line 248) |
| 8 | `202611271610000_AddResolutionAttachmentPurpose` | `itsm_r8_resolution_attachment.sql` | **No** |
| 9 | `202612041200000_CompanyWideCategoryRouting` | `itsm_company_wide_category_routing.sql` | **No — deliberately forbidden** ("Do NOT fabricate itsm.__MigrationHistory rows") |
| — | `202611260458188_AddCatalogDisplayOrder` | none | Not in the project; `Up()`/`Down()` are empty. **Do not apply.** |

**Findings:**

- **F-10 (High, FAIL).** History becomes *partially* recorded: id 7 yes, ids 6, 8, 9 no. A later
  `Update-Database` therefore starts at id 6, tries `CREATE TABLE itsm.MST_SupportGroup`, and fails
  because R6 created it. The current state is not a valid EF baseline and is not a stated "no EF
  ever" policy either.
- **F-11 (High, BLOCKED).** The EF alternative is not executable on LIVE. Any id absent from
  `itsm.__MigrationHistory` is re-applied from `InitialItsmSchema` onward, which cannot succeed on a
  populated database. In addition the EF Phase E path leaves `MST_SupportMapping.CompanyId` NULLABLE
  (migration comment §"EF-vs-script deltas") while the entity is `[Required] int`, and it does not
  deactivate branch defaults. The EF path is a Dev/fresh-DB tool only.
- **F-12 (Low, FAIL).** `InitialItsmSchema.Down()` drops foreign keys on `dbo.MST_UserMaster`
  (`PlantId`, `DepartmentId`, `BranchId`) that the migration never created. EF rollback of that
  migration is unsafe regardless of environment.

---

## 8. Double-application matrix

| Order | Result | Safe? |
|---|---|---|
| R6 → EF `Update-Database` | EF re-applies id 6, `CREATE TABLE` collides | **No** |
| R7 script → EF | Id 7 skipped (history row present) | Yes for id 7 only |
| R8 → EF | EF re-applies id 8; its statements are `COL_LENGTH`-guarded, so it would also insert a history row — but EF reaches it only after failing at id 6 | **No** |
| EF (id 6+7) → R6 script | R6 guarded, no-op | Yes |
| EF → R8 script | Guarded, no-op | Yes |
| EF → R7 script | First `CREATE TABLE` collides | **No** |
| EF → Phase E script | Markers present, EF postconditions fail (`CompanyId` still NULL) → refuse 50070 | Refuses (safe, but leaves a blocked state) |
| Phase E script → EF | EF fails at id 6 first | **No** |

**Rule for the DBA:** choose **one** DDL authority per database. For LIVE, the DBA script path is the
only feasible one. State that in the change record, and record the decision to leave ids 6, 8, 9
absent from `itsm.__MigrationHistory`.

---

## 9. RBAC

| Check | Result | Status |
|---|---|---|
| `ITSM_Agent` / `ITSMAdmin` role rows | **No script creates them.** No `dbo.Role` DDL or seed exists in the repository. LIVE has 17 roles and none of the ITSM keys | **BLOCKED** (F-07) |
| Required `dbo.Role` columns for an insert | Live catalog shows `RoleId`, `RoleKey`, `RoleName`, `IsSystem`; other NOT NULL columns are unknown | **NOT VERIFIED** (F-07) |
| Permission registration order | `ITSM.Ticket.View` is registered only by `ITSM_TicketView_Permission.sql`; the other scripts grant it and assume it exists | **FAIL** if reordered (F-21) |
| Grants fail silently when the RoleKey or PermissionKey is absent | `INSERT ... SELECT` from `dbo.Role`/`dbo.Permission` yields 0 rows, no error (`itsm_role_permissions.sql`, `itsm_category_admin_permissions.sql`, `itsm_phase1b_permissions.sql`) | **FAIL** (F-21) |
| `itsm_r7_sla_tat.sql` | Raises and returns when `ITSMAdmin` is absent | **PASS** |
| Agent eligibility path | `ITSM_Agent` through `dbo.UserRole.UserId = MST_UserMaster.Id`, company-scoped; `ITSMAdmin` alone fails closed | **PASS** (code unchanged) |
| Employee assignment to `ITSM_Agent` | No script; UI path only (`UserRoleManager.aspx.cs`, needs `UserRoleId`/`AssignedBy`). Owner-approved employee codes required | **BLOCKED** (F-07) |
| `dbo.Permission` inserts omit `CreatedBy` / `CreatedAtUTC` (which `010_ITSM_Sidebar_Permissions.sql` supplies) | Live nullability/defaults unknown | **NOT VERIFIED** (F-16) |
| Permission keys are additive; no other module key is altered | Grants limited to `ITSM.*` / `UI.ITSM_*` | **PASS** |
| Side effect: `010_ITSM_Sidebar_Permissions.sql` grants three UI keys to `RoleId = 1` (SuperAdmin) | Additive visibility for a non-ITSM role; owner should confirm | **Conditional** (F-17) |

---

## 10. Incorrect database references

**F-06 (High, FAIL).** `AnmolDristi/Database/itsm_phase1b_permissions.sql:14` — `USE AnmolDristiDev;`.

The same instance hosts both `AnmolDristi` (LIVE per the preflight) and `AnmolDristiDev`. An operator
connected to LIVE who runs this file is silently redirected to Dev: the script succeeds, reports no
error, and LIVE receives **no** `ITSM.Queue.View` / `ITSM.Approval.View` permission rows or grants.
The ticket list then hides My Queue / All Open for everyone, and the cause looks like an application
defect.

Corrective: delete the `USE` line, fully qualify `dbo.` names (the rest of the file already does),
and add the same environment guard used by the Phase E script.

Other references, for completeness:

| Script | Reference | Assessment |
|---|---|---|
| `itsm_r6_support_groups.sql` | none | PASS |
| `itsm_r7_*.sql` | none | PASS |
| `itsm_r8_resolution_attachment.sql` | header states "No USE database name" | PASS |
| `itsm_company_wide_category_routing.sql` | `@@SERVERNAME` + `DB_NAME()` guards, unset | PASS (refuses) |
| `ITSM_TicketView_Permission.sql` | header "Execute against AnmolDristiDev" is a **comment** only | Low — misleading, not executable |
| `itsm_navigation_permissions.sql`, `itsm_role_permissions.sql`, `itsm_category_admin_permissions.sql`, `itsm_catalog_display_order.sql` | none | PASS |

---

## 11. Effect on non-ITSM modules and production data

| Check | Result | Status |
|---|---|---|
| R6 / R7 / R8 object scope | `itsm.*` schema only; FK targets are read-only `dbo.MST_UserMaster`, `dbo.MST_Branch` | **PASS** |
| Phase E object scope | `itsm.MST_SupportMapping`, `MST_SupportGroup*`, `itsm.Tickets` (read-only snapshot), plus `itsm._bak_*` / `itsm._migmeta_*` helper tables | **PASS** |
| Phase E data changes | Deactivates retired branch-default mappings; writes `CompanyId`; creates backups | **PASS with owner approval required** (§6.3) |
| `dbo` writes anywhere in the package | `dbo.Permission`, `dbo.RolePermission` inserts, and (if authorised) `dbo.Role` / `dbo.UserRole` rows | Additive only — **PASS** |
| Sales / VMS / HRMS / Quality tables | No statement targets them | **PASS** |
| Existing production ticket data | LIVE `itsm.Tickets` has 0 rows (preflight §4). Phase E does not rewrite tickets; it only snapshots and re-checks routing columns | **PASS** |
| Residual helper tables | `itsm._bak_*`, `_migmeta_*`, `_rb_*` remain after apply and contain employee codes and company ids; no retention or cleanup owner defined | **FAIL** (F-18, Low) |

---

## 12. Order versus the Gate 1 application

| Stop point | Result | Status |
|---|---|---|
| App deployed with R6 only | `DispatchService` filters `g.IsCompanyDefault` and `m.CompanyId`; `SupportGroup.IsCompanyDefault` / `SupportGroupMapping.ItemId` / `SupportMapping.CompanyId` columns absent → SQL error 207 on create and dispatch | **FAIL** (F-08) |
| App deployed with R6 + R8, no R7 | `TicketService.cs:363` calls `BindClocksForNewTicket`; `SlaClockService.cs:76` runs `TicketSlaClocks.Any(...)` whenever the ticket has a `CompanyId`; `SqlException` is not caught by `SlaClockHookGuard` (it handles `InvalidOperationException` only) → **ticket creation fails** | **FAIL** (F-09) |
| App deployed with R6 + R7 + R8, no Phase E | Same as the first row | **FAIL** |
| App deployed after R6 + R7 + R8 + Phase E | Columns and indexes match the entities | **PASS** (schema only) |
| App deployed before any script | `Tickets.SupportGroupId` and the group tables are missing (confirmed on LIVE) → ticket list, create and dispatch fail | **FAIL** |

**Conclusion:** the only safe cut-over point is **after all four scripts**. There is no partial
schema in which the Gate 1 build is fully functional.

---

## 13. Findings register

| ID | Severity | Status | Finding | Corrective action | Owner |
|---|---|---|---|---|---|
| F-01 | — | **PASS** | R6 definitions match the EF migration and the entity types | none | — |
| F-02 | — | **PASS** | R8 definitions match `TicketAttachment` and are idempotent | none | — |
| F-03 | — | **PASS** | R7 object definitions match the EF migration (tables, CK, unique indexes, seeds) | none | — |
| F-04 | High | **FAIL** | R7 script cannot run twice: unguarded `CREATE TABLE` from line 70 | Guard each object, or declare "run once" and record the run in the change log | DBA |
| F-05 | Critical | **FAIL** | Phase E script is bound to UAT: `REPLACE_ME` identity, counts 8/2/1, ids, employee codes, "exactly 2 deactivations" | Produce a LIVE variant whose expected values come from a LIVE inventory; DBA + owner approve it | DBA / Owner |
| F-06 | High | **FAIL** | `itsm_phase1b_permissions.sql:14` `USE AnmolDristiDev;` | Remove the `USE`; add an environment guard | ITSM eng / DBA |
| F-07 | High | **BLOCKED** | No repository artifact creates `dbo.Role` rows `ITSM_Agent` / `ITSMAdmin`; LIVE has neither; NOT NULL column set unknown | DBA supplies the LIVE `dbo.Role` column list; owner approves the role insert and the employee assignment | DBA / Business owner |
| F-08 | High | **FAIL** | The R6-only schema is incompatible with the Gate 1 build | Enforce "all four scripts before app deploy" in the runbook | DBA / Release |
| F-09 | Critical | **FAIL** | R7 tables are a **ticket-create** prerequisite, not an SLA-page prerequisite | Sequence R7 before app deploy; add a create smoke to the post-deploy check | DBA / Release |
| F-10 | High | **FAIL** | Migration history becomes partial: only id 7 is recorded | Record a written decision: DBA path for LIVE, no EF `Update-Database`, ids 6/8/9 deliberately absent | DBA |
| F-11 | High | **BLOCKED** | EF path cannot run on LIVE (full-chain replay) and diverges on `CompanyId` nullability | Do not use EF on LIVE; keep it for Dev/fresh databases | DBA |
| F-12 | Low | **FAIL** | `InitialItsmSchema.Down()` drops `dbo.MST_UserMaster` FKs it never created | Do not use EF rollback on LIVE; use the script rollback path | DBA |
| F-13 | Medium | **FAIL** | No double-application rule is stated for the package | One DDL authority per database, stated in the change record | DBA |
| F-14 | Critical | **FAIL** | Phase E unique keys collide for branch-scoped baseline rows after `CompanyId` backfill; branch defaults are deactivated | Run a LIVE duplicate report first; owner decides per mapping which row survives | Owner / DBA |
| F-15 | — | **NOT VERIFIED** | LIVE `itsm.MST_SupportMapping` columns, rows and agent-company completeness | Add to the read-only LIVE inventory | DBA |
| F-16 | — | **NOT VERIFIED** | LIVE `dbo.Permission` / `dbo.RolePermission` schema; permission inserts omit `CreatedBy`/`CreatedAtUTC` | Include both tables in the read-only inventory | DBA |
| F-17 | Low | **Conditional** | `010_ITSM_Sidebar_Permissions.sql` grants three UI keys to SuperAdmin (`RoleId = 1`) | Owner confirms or the grant is removed | Owner |
| F-18 | Low | **FAIL** | `itsm._bak_*` / `_migmeta_*` / `_rb_*` tables persist with employee and company data | Define retention and a cleanup owner after acceptance | DBA / Owner |
| F-19 | — | **PASS** | All new keys are company-scoped; ticket tenant semantics unchanged | none | — |
| F-20 | High | **FAIL** | `@ExpectedCompanyId = 1094` is hard-coded; 1094 is **not** approved | Owner names the go-live company; the script takes it as a parameter | Owner |
| F-21 | Medium | **FAIL** | Grant scripts insert 0 rows without error when the role or permission is absent | Copy the `RAISERROR` + `RETURN` pattern from `itsm_r7_sla_tat.sql`; verify grant counts after each run | ITSM eng |
| F-22 | — | **PASS** | `itsm_r7_sla_tat.sql` fails closed | none | — |
| F-23 | — | **NOT VERIFIED** | LIVE `dbo.MST_Branch` PK and `dbo.MST_UserMaster` PK were not in the preflight; R6 depends on both | Add to the inventory | DBA |
| F-24 | Low | **FAIL** | Three DDL sources for R7 (`r7_sla_tat.sql` header, DDL script, `_REVIEW` variant) | Name the DDL script as authoritative for LIVE in the runbook | ITSM eng |
| F-25 | — | **NOT VERIFIED** | `itsm.__MigrationHistory` rows on LIVE | Read-only count and `MigrationId` list | DBA |

Tally (25 findings): **5 PASS**, **13 FAIL**, **2 BLOCKED**, **4 NOT VERIFIED**, **1 Conditional**.

---

## 14. Minimal technically safe execution sequence

Every step is a separate, logged, DBA-witnessed action. Stop on the first unexpected result.

### Phase 0 — Decisions and read-only evidence (no change)

| # | Step | Gate / stop condition |
|---|---|---|
| 0.1 | **Owner** confirms the target: is `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` the production LIVE database? The preflight itself raises this doubt (Express, `sa` login) | No confirmation → stop |
| 0.2 | **Owner** names the go-live `CompanyId` (do **not** assume 1094) and the company-default group policy | Not named → stop |
| 0.3 | **DBA** read-only inventory: `itsm.MST_SupportMapping` columns/rows/agent companies; `itsm.__MigrationHistory` ids; `dbo.Role`, `dbo.UserRole`, `dbo.Permission`, `dbo.RolePermission` columns; `dbo.MST_Branch` and `dbo.MST_UserMaster` PKs; `itsm.MST_SupportGroup*` presence | Closes F-15, F-16, F-23, F-25 |
| 0.4 | **DBA** duplicate report: active routing rows grouped by the Phase E keys, per company | Any duplicate → owner decision before Phase 1.4 |
| 0.5 | **DBA + Release** record the authority decision: DBA scripts only on LIVE; no `Update-Database`; ids 6/8/9 stay out of history | Closes F-10, F-11, F-13 |
| 0.6 | **DBA** full database backup + restore verification, and confirm the rollback scope of `itsm_company_wide_category_routing_ROLLBACK.sql` (it depends on `_bak_*` and `_migmeta_*`) | No verified backup → stop |

### Phase 1 — Schema (order is mandatory)

| # | Step | Verify after | Stop condition |
|---|---|---|---|
| 1.1 | Run `itsm_r6_support_groups.sql` | 3 tables, `Tickets.SupportGroupId` + FK + index, filtered unique indexes | Any error |
| 1.2 | Run `itsm_r8_resolution_attachment.sql` | `AttachmentPurpose` column, CK, `UX_itsm_TicketAttachments_OneResolution` | Any error |
| 1.3 | Run `itsm_r7_AddSlaTatMonitoring_from_AddSupportGroups.sql` **once** | 12 tables, CK, unique indexes, 2 metric rows, one history row `202611262145000` | Any error, or a second attempt |
| 1.4 | Run the **LIVE-parameterised** Phase E script inside its approved window | `CompanyId NOT NULL`, 7 filtered unique indexes, `BranchId` nullable, backups and `_migmeta_*` present | Any refuse code (50001-50082) |
| 1.5 | Read-only confirm no EF apply occurred | `__MigrationHistory` unchanged apart from 1.3 | Any other new row |

R6 must precede Phase E (Phase E asserts group tables and `Tickets.SupportGroupId`). R8 and R7 are
independent of R6 but must both finish before the app starts.

### Phase 2 — RBAC (before app deploy, so navigation works at first login)

| # | Step | Verify after |
|---|---|---|
| 2.1 | Create `dbo.Role` rows `ITSM_Agent`, `ITSMAdmin` (needs the LIVE column list and owner approval) | Both keys exist exactly once |
| 2.2 | `ITSM_TicketView_Permission.sql` → `itsm_navigation_permissions.sql` → `itsm_category_admin_permissions.sql` → `itsm_r7_sla_tat.sql` → `itsm_phase1b_permissions.sql` (**with `USE` removed**) | Every `ITSM.*` / `UI.ITSM_*` key exists once |
| 2.3 | `itsm_role_permissions.sql` | Each key/role pair present; agent has no admin key |
| 2.4 | Assign owner-approved employees to `ITSM_Agent` through `UserRoleManager` | Eligibility query from preflight Q6 returns ≥ 1 active agent for the go-live company |

### Phase 3 — Application

Deploy the approved build, then run the preflight's Q6/Q9/Q10 checks again and the create-ticket
smoke. The first ticket create proves R7, R6 and Phase E together.

---

## 15. Authorizations required

| Operation | DBA | Business owner | Change/CAB |
|---|---|---|---|
| Confirm the LIVE target instance and database | required | — | required |
| Name the go-live `CompanyId` (not 1094 by default) | — | **required** | required |
| Run R6, R7, R8 DDL | **required** | — | required |
| Run Phase E (schema + `CompanyId` backfill) | **required** | — | required |
| Deactivate branch-default mappings | execute | **required** (routing change) | required |
| Approve which mapping survives each duplicate pair | advise | **required** | required |
| Create `dbo.Role` rows `ITSM_Agent` / `ITSMAdmin` | **required** (schema knowledge) | **required** (new access tier) | required |
| Insert `dbo.Permission` / `RolePermission` rows | **required** | notify | required |
| Grant `ITSM_Agent` to named employees | execute | **required** (named list) | required |
| SuperAdmin UI-key grant (`010_…`) | execute | **required** (confirm or drop) | required |
| Decide "no EF `Update-Database` on LIVE" | **required** | — | required |
| Cleanup of `_bak_*` / `_migmeta_*` / `_rb_*` tables | **required** | **required** (retention) | — |
| Production backup and rollback rehearsal | **required** | — | required |

---

## 16. Explicit non-claims

- No database was read or changed by this review. Every LIVE statement above is quoted from
  `ITSM_LIVE_DB_READINESS_PREFLIGHT_RESULTS_20261209.md`.
- CompanyId `1094` is **not** treated as approved anywhere in this review.
- No script, migration, project file, config or test was modified. This document is the only
  artefact added.
- A passing execution of the sequence in §14 would prove the schema matches the model. It would not
  prove ticket behaviour, routing correctness, notification delivery, IIS readiness or Go-Live.
- `docs/06-implementation/ITSM_FREEBUFF_STEP4_REVIEW.md`, `ITSM_LIVE_DB_READINESS_PREFLIGHT*.md`,
  `ITSM_LIVE_DEPLOYMENT_READINESS_*.md` and `ITSM_RELEASE_BASELINE_BUILD_REMEDIATION_PLAN.md` remain
  as they were.
