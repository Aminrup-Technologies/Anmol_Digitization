# ITSM Go-Live — UAT to LIVE Database Parity Assessment

| Field | Value |
|---|---|
| Assessment date | 2026-12-10 |
| Mode | Read-only. `SELECT` and catalog metadata only. No `CREATE` / `ALTER` / `DROP` / `INSERT` / `UPDATE` / `DELETE`. No EF6 migration. No Schema Compare execution. No business-record sync. No application source change except this report. No commit or push. |
| UAT reader | MCP namespace `user-AnmolDristi-UAT-Reader` |
| LIVE reader | MCP namespace `user-AnmolDristi-LIVE-Reader` |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `fe20e9c72979f21e00d651a767b607b89dbaffc3` |
| Prior reports | `docs/06-implementation/ITSM_POST_SCHEMA_COMPARE_VERIFICATION.md`; `docs/06-implementation/ITSM_UAT_MIGRATION_COMPATIBILITY_ASSESSMENT.md` |
| Disposable snapshot | `AnmolDristi_ITSM_FinalVal_20261210` (database_id 16) — **not** current LIVE evidence |
| Go-Live readiness verdict | **BLOCKED** |

---

## 1. Independently verified database identities

Each identity was confirmed on its own reader before any ITSM content query. Credentials are not recorded beyond login name.

### 1.1 UAT — confirmed

| Item | Observed value |
|---|---|
| Reader namespace | `user-AnmolDristi-UAT-Reader` |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristiDev` |
| `DB_ID()` | 7 |
| Product version / edition | `15.0.2000.5` / Express Edition (64-bit) RTM, EngineEdition 4 |
| Compatibility level | 140 |
| Collation | `SQL_Latin1_General_CP1_CI_AS` |
| Recovery / state | `SIMPLE` / `ONLINE` |
| `ORIGINAL_LOGIN` / `SUSER_SNAME` | `sa` / `sa` |
| Database user | `dbo` |
| Roles observed | `sysadmin` = 1; `db_owner` = 1; `db_datareader` = 1 |

### 1.2 LIVE — confirmed

| Item | Observed value |
|---|---|
| Reader namespace | `user-AnmolDristi-LIVE-Reader` |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristi` |
| `DB_ID()` | 5 |
| Product version / edition | `15.0.2000.5` / Express Edition (64-bit) RTM, EngineEdition 4 |
| Compatibility level | 140 |
| Collation | `SQL_Latin1_General_CP1_CI_AS` |
| Recovery / state | `SIMPLE` / `ONLINE` |
| `ORIGINAL_LOGIN` / `SUSER_SNAME` | `sa` / `sa` |
| Database user | `dbo` |
| Roles observed | `sysadmin` = 1; `db_owner` = 1; `db_datareader` = 1 |

**Identity gate:** both catalogs match the approved UAT/LIVE pair on the same instance. Assessment continued.

Same-instance catalogs visible from the LIVE reader include `AnmolDristiDev` (7), `AnmolDristi_ITSM_Validation` (15), and `AnmolDristi_ITSM_FinalVal_20261210` (16). Those were not used as LIVE evidence.

Compared with the quoted before-state inventory in `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/BEFORE_STATE.md` (2026-12-09 ~15:48 IST): LIVE then lacked R6/R7/R8/Phase E objects. Object `modify_date` values on LIVE now show R6/R7 objects touched `2026-12-09T16:54:3xZ` and Phase E–related objects touched `2026-12-10T07:31:08.95xZ`. This assessment records the **current** LIVE state only; it does not reconstruct who applied those changes.

---

## 2. ITSM schema parity matrix

Method: independent metadata reads on both databases. Application-table column signatures (`CHECKSUM_AGG` of name/type/length/precision/scale/nullability/default definition), non-backup index signatures (name/unique/filter), and foreign-key signatures (parent/name/column/referenced) are **byte-equal** between UAT and LIVE.

| Aggregate (application `itsm` tables; excludes `_bak_*` / `_migmeta_*` for index sig) | UAT | LIVE | Match |
|---|---:|---:|---|
| `itsm` user tables (including bak/migmeta) | 41 | 41 | Yes |
| Foreign keys | 51 | 51 | Yes (`FkSig` identical) |
| Indexes (all named, including bak/migmeta) | 119 | 119 | Yes |
| App-table indexes (excl. bak/migmeta) | 116 | 116 | Yes (`IndexSig` identical) |
| Check constraints | 2 | 2 | Yes |
| Default constraints | 8 | 8 | Yes |

### 2.1 Core ticketing

| Object | UAT | LIVE | Result |
|---|---|---|---|
| `itsm.Tickets` | 28 columns; `SupportGroupId` int NULL; FK `FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId` | Same column signature and FK | Parity |
| `itsm.TicketAuditLog` | Present; FK to Tickets | Same | Parity |
| `itsm.TicketApprovals` | Present; FKs to Tickets / UserMaster | Same | Parity |
| Ticket row count | 138 (all `CompanyId` 1094) | **0** | Data difference only; schema parity |

### 2.2 R6 — Support Groups

| Object | UAT | LIVE | Result |
|---|---|---|---|
| `MST_SupportGroup` | Phase E end state: `BranchId` NULL; `IsCompanyDefault` NOT NULL default `((0))`; `IX_MST_SupportGroup_Company`; `UIX_MST_SupportGroup_OneActiveCompanyDefault` | Same | Parity |
| `MST_SupportGroupMember` | Unique `UX_MST_SupportGroupMember_Group_Employee`; filtered `UIX_MST_SupportGroupMember_OneActiveLeader`; FKs to group and `MST_UserMaster` | Same | Parity |
| `MST_SupportGroupMapping` | Company keys; filtered active parent/category/item uniques; FKs including Branch | Same | Parity |
| `Tickets.SupportGroupId` | Nullable + trusted FK | Same | Parity |
| Config rows | Groups 3 / members 7 / group-mappings 2 | **0 / 0 / 0** | Configuration gap (not schema) |

### 2.3 R7 — SLA/TAT (twelve tables)

All twelve present on both: `MST_SlaCalendar`, `MST_SlaCalendarVersion`, `MST_SlaBusinessHours`, `MST_SlaCalendarHoliday`, `MST_SlaMetricDefinition`, `MST_SlaPolicy`, `MST_SlaPolicyTarget`, `MST_SlaPolicyPauseStatus`, `MST_SlaApplicability`, `MST_SlaPolicySnapshot`, `TicketSlaClock`, `TicketSlaMonitorEvent`.

| Check | UAT | LIVE | Result |
|---|---|---|---|
| Column signatures | Match prior UAT verification | Identical to UAT | Parity |
| `CK_MST_SlaBusinessHours_OpenBeforeClose` | `([OpenTime]<[CloseTime])` | Same | Parity |
| Global metric seeds | `Response`, `Resolution` (`CompanyId` NULL, active) | **0 rows** | Configuration gap |
| Policy / calendar / applicability | Policy “Generic TAT” / calendar “Generic Business Hours” / applicability 1 for CompanyId 1094 | **0 rows** | Configuration gap |

### 2.4 R8 — Resolution Attachments

| Check | UAT | LIVE | Result |
|---|---|---|---|
| `AttachmentPurpose` | nvarchar(20) NOT NULL | Same | Parity |
| Default | `DF_itsm_TicketAttachments_AttachmentPurpose` = `(N'Create')` | Same | Parity |
| Check | `CK_itsm_TicketAttachments_AttachmentPurpose` Create/Resolution | Same | Parity |
| Filtered unique | `UX_itsm_TicketAttachments_OneResolution` on `TicketId` WHERE Resolution | Same | Parity |
| Attachment rows | 58 | **0** | Data difference only |

### 2.5 Phase E — Company-wide Category Routing

| Check | UAT | LIVE | Result |
|---|---|---|---|
| `MST_SupportMapping.CompanyId` | int NOT NULL | int NOT NULL | Parity |
| `BranchId` | NULL allowed | NULL allowed | Parity |
| Audit codes | `CreatedByCode` / `ModifiedByCode` nvarchar(50) NULL | Same | Parity |
| Company / filtered indexes | `IX_MST_SupportMapping_Company`; `UIX_*_ActiveParent/Category/Item` with CompanyId keys | Same names, keys, filters | Parity |
| Branch FK | `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` enabled/trusted | **Same long/canonical name** | Parity |
| Mapping rows | 9 | **0** | No LIVE normalization candidates |

Do **not** rename the LIVE (or UAT) BranchId foreign key. Do **not** run `AnmolDristi/Database/itsm_company_wide_category_routing.sql` against LIVE (UAT fingerprint / data assertions). Schema-only LIVE package step was `05_PhaseE_SchemaOnly_LIVE.sql`; physical LIVE FK name matches the canonical long form already used on UAT.

### 2.6 Schema objects outside the EF model

Both databases have Phase E `_bak_*_20261204` and `_migmeta_*_20261204` tables. LIVE copies are empty. System-generated primary-key **names** on `_migmeta_run_20261204` and `_migmeta_ticket_routing_20261204` differ between UAT and LIVE. That is environment-specific naming only; not an application schema defect. Do not drop or rename them for parity.

### 2.7 Schema verdict

**ITSM application schema for R6 / R7 / R8 / Phase E / core ticketing is already present on LIVE and matches UAT.** There is **no remaining REQUIRED_SCHEMA_CHANGE** for those objects. Do not re-run `02_*`, `03_*`, `04_*`, or `05_*` against LIVE: `04` refuses when `MST_SlaCalendar` exists; `05` refuses when `IsCompanyDefault` is present.

---

## 3. RBAC parity

### 3.1 UAT (reference)

| RoleKey | RoleId | Permission grants | Approval-related grants | UserRole assignments |
|---|---:|---:|---:|---:|
| `ITSM_Agent` | 19 | 5 (`ITSM.Queue.View`, `ITSM.Ticket.View`, `UI.ITSM_CreateTicket.View`, `UI.ITSM_Module.View`, `UI.ITSM_TicketList.View`) | 0 | 11 |
| `ITSMAdmin` | 18 | 14 (includes approval/SLA/category manage + UI keys + `UI.Home1.View` / `UI.HomePage.View`) | 3 | 3 |
| `ITSM_Manager` | 21 | **0** | **0** | 3 |

UAT ITSM permission keys registered (12):  
`ITSM.Approval.View`, `ITSM.ApprovalConfig.Manage`, `ITSM.CategoryConfig.Manage`, `ITSM.Queue.View`, `ITSM.SlaConfig.Manage`, `ITSM.Ticket.View`, `UI.ITSM_ApprovalConfig.View`, `UI.ITSM_CategoryConfig.View`, `UI.ITSM_CreateTicket.View`, `UI.ITSM_Module.View`, `UI.ITSM_SlaConfig.View`, `UI.ITSM_TicketList.View`.

### 3.2 LIVE (current)

| Metric | Value |
|---|---:|
| Roles with `RoleKey LIKE 'ITSM%'` | **0** |
| Permissions with ITSM / `UI.ITSM%` keys | **0** |
| Total `dbo.Role` / `Permission` / `RolePermission` | 17 / 40 / 92 (unchanged non-ITSM baseline) |

### 3.3 WHO-1 — ITSM_Manager must not receive blanket ticket approval authority

| Environment | Evidence |
|---|---|
| UAT | `ITSM_Manager` has **zero** permission rows and **zero** approval keys. Confirmed. |
| LIVE | Role absent. Package `07_RBAC_CreateRoles_LIVE.sql` leaves `@CreateManager = 0` by default. Package `09_RBAC_GrantRolePermissions_LIVE.sql` grants approval keys only to `ITSMAdmin`, never to Agent/Manager. |

**WHO-1 status:** satisfied on UAT; design of the LIVE RBAC scripts preserves WHO-1 if executed as written. Do not add approval grants to `ITSM_Manager` if the role is later created.

---

## 4. LIVE configuration differences

LIVE ITSM operational configuration is empty. UAT values are **reference only** — do not copy UAT employee memberships, tickets, attachments, or agent UserRole rows into LIVE.

| Area | UAT (reference) | LIVE | Required? |
|---|---|---|---|
| Support groups | 3 rows (CompanyId 1094; includes company-default “IT-HOD Group”) | 0 | Yes — LIVE-specific names/memberships |
| Support group members | 7 | 0 | Yes — owner-named LIVE employees only |
| Category→group mappings | 2 | 0 | Yes — after LIVE catalog exists |
| Agent `MST_SupportMapping` | 9 | 0 | Yes — LIVE agents only; no UAT sync |
| SLA metric definitions | Global Response + Resolution | 0 | Yes — required runtime seeds |
| SLA policy / calendar / targets / applicability | Present for 1094 | 0 | Yes — LIVE-authorized policy design |
| Categories / subcategories / items | 8 / 14 / 19 | 0 / 0 / 0 | Yes — create-ticket blocked without catalog |
| Ticket statuses / priority matrix / request types | 8 / 9 / 3 | 0 | Yes |
| Approval configuration | 1 | 0 | Owner decision for LIVE approver |
| ITSM roles / permissions / grants | Present | Absent | Yes — RBAC package |
| Agent UserRole assignments | 11 agents | 0 | Yes — `10_AgentAssignment_Prerequisites_LIVE.sql` owner-filled; do not copy UAT |

UAT support-group names observed for reference only: “Local UAT Gap R6 Group”, “Pan India Infra Team” (inactive), “IT-HOD Group” (company default). Treat UAT group 1 as non-production naming.

---

## 5. Migration-history interpretation

Context key on all rows: `AnmolDristi.ITSM.DAL.Migrations.Configuration`. Product version `6.4.4`.

| MigrationId | UAT | LIVE | Physical schema on LIVE | Classification |
|---|---|---|---|---|
| `202608120550515_InitialItsmSchema` … `202608240451107_AddApprovalConfiguration` | Yes (5 shared) | Yes (same 5; matching `DATALENGTH`) | Present | Shared baseline |
| `202611260458188_AddCatalogDisplayOrder` | Yes | No | `SortOrder` columns present on both | History-only / UAT bookkeeping; empty `Up()`; files untracked |
| `202611261430000_AddSupportGroups` | Yes | No | R6 objects present | SQL-script-applied schema; history lag |
| `202611262145000_AddSlaTatMonitoring` | Yes | No | Twelve R7 tables present | SQL-script-applied schema; history lag |
| `202611271610000_AddResolutionAttachmentPurpose` | Yes (UAT latest) | No | R8 column/constraints present | SQL-script-applied schema; history lag |
| `202612041200000_CompanyWideCategoryRouting` | **No** (intentional) | No | Phase E schema present | SQL-script-applied; **intentional history omission** on UAT; same pattern acceptable on LIVE |

**Do not** classify the Phase E history omission as missing schema.  
**Do not** insert fabricated `__MigrationHistory` rows (including `0x` markers from `06_MigrationHistory_LIVE.sql`) unless a separate owner decision supplies a real model policy.  
**Do not** run `Update-Database` against UAT or LIVE.

Application requirement remains: deployed binary must register the null initializer for `ItsmDbContext` (`DisableDatabaseInitializer`). That is an application deploy condition, not a database schema row.

---

## 6. Tenant and business-data preservation

| Check | Evidence | Status |
|---|---|---|
| Approved LIVE tenant CompanyId **1094** | `dbo.MST_Company` has 1 row with `Company_ID` 1094 on both UAT and LIVE | Confirmed |
| LIVE tickets / attachments preserved | LIVE counts remain 0 / 0; this session performed no writes | Preserved (empty set) |
| LIVE employees / user master preserved | LIVE `MST_UserMaster` 4654 rows (4358 with CompanyId 1094; 278 NULL; 18 CompanyId 0; 0 other companies). Not modified | Preserved |
| No UAT business sync | No INSERT/UPDATE/DELETE; UAT tickets 138 and attachments 58 left on Dev only | Confirmed for this session |
| LIVE SupportMapping normalization | **0** mapping rows — nothing to normalize; no ambiguous/cross-company mapping blockers | No blocker |
| `MST_Branch` | 40 rows; no `CompanyId` column (quoted from prior LIVE package notes; tenant isolation via UserMaster / Tickets / SupportGroup.CompanyId) | Unchanged pattern |

Disposable FinalVal remains present on the instance and was not treated as LIVE.

---

## 7. Exact minimum LIVE deployment delta

Reference package (status **NOT APPROVED FOR EXECUTION**):  
`Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/`  
Canonical UAT Phase E script (do **not** run on LIVE):  
`AnmolDristi/Database/itsm_company_wide_category_routing.sql`

| Object | UAT state | LIVE state | Required action | Dependency | Risk |
|---|---|---|---|---|---|
| R6 tables / `Tickets.SupportGroupId` / FKs / indexes | Present (Phase E end state) | Present, matching | **NO_ACTION_REQUIRED** — do not re-run `02_R6_SupportGroups_LIVE.sql` | — | Re-run may conflict with existing objects |
| R7 twelve tables + business-hours check + SortOrder columns | Present + seeded metrics/policy | Tables present; metrics/policy **empty**; SortOrder present (`DF_itsm_*`) | **NO_ACTION_REQUIRED** for schema. **REQUIRED_LIVE_CONFIGURATION** for metric/policy seeds via **new owner-approved seed-only script** (extract from `04_R7_SlaAndCatalog_LIVE.sql` lines seeding `MST_SlaMetricDefinition`; full `04_*` **refuses** because `MST_SlaCalendar` exists) | Package approval; seed authorization | Blind re-run of `04_*` fails closed; inventing seeds without approval is out of scope |
| R8 AttachmentPurpose default/check/index | Present | Present, matching | **NO_ACTION_REQUIRED** — do not re-run `03_R8_ResolutionAttachment_LIVE.sql` | — | Low if idempotent; unnecessary |
| Phase E SupportMapping CompanyId / Branch nullability / indexes / Branch FK | Present; history row absent by design | Present; canonical long FK name; history absent | **NO_ACTION_REQUIRED** for schema. **MIGRATION_HISTORY_ONLY** intentional gap. Do not run UAT `itsm_company_wide_category_routing.sql`. Do not re-run `05_PhaseE_SchemaOnly_LIVE.sql` | — | Re-run refused when `IsCompanyDefault` exists; UAT script would assert Dev data |
| `_bak_*` / `_migmeta_*` PK names | System names (UAT-specific) | Different system names; empty rows | **ENVIRONMENT_SPECIFIC** / **NO_ACTION_REQUIRED** | — | Renaming destroys no value; dropping loses audit tables |
| `ITSM_Agent`, `ITSMAdmin` roles | Present | Absent | **REQUIRED_RBAC_CONFIGURATION** — `07_RBAC_CreateRoles_LIVE.sql` | Package approval; `@ConfirmApply = 1` | Wrong database refuse guards exist |
| `ITSM_Manager` role | Present, 0 permissions | Absent | **ENVIRONMENT_SPECIFIC** — optional (`@CreateManager`); Gate 1 does not require it. If created, keep **zero** approval grants (WHO-1) | Owner decision | Granting approval would violate WHO-1 |
| ITSM permission keys (12) | Present | Absent | **REQUIRED_RBAC_CONFIGURATION** — `08_RBAC_RegisterPermissions_LIVE.sql` | After/with 07 | Duplicate-safe IF NOT EXISTS |
| RolePermission grants Agent/Admin | Present | Absent | **REQUIRED_RBAC_CONFIGURATION** — `09_RBAC_GrantRolePermissions_LIVE.sql` | 07 + 08 | Must not grant approval to Agent/Manager |
| UAT-only `UI.Home1.View` / `UI.HomePage.View` on ITSMAdmin | Granted on UAT | Not in LIVE `09_*` | **ENVIRONMENT_SPECIFIC** — owner decision; not required by Gate 1 agent path | — | Copying UAT extras expands surface |
| Agent UserRole / eligibility | 11 assignments | None | **REQUIRED_LIVE_CONFIGURATION** — owner-filled section of `10_AgentAssignment_Prerequisites_LIVE.sql` using **LIVE** employee codes with CompanyId 1094 | 07–09; LIVE users | Copying UAT assignments is forbidden |
| Support groups / members / group mappings | Configured | Empty | **REQUIRED_LIVE_CONFIGURATION** — LIVE-authored inserts (no UAT member copy). No approved LIVE seed script in package | Catalog + RBAC as needed | Wrong CompanyId breaks tenant isolation |
| Category / status / priority / matrix catalog | Populated | Empty | **REQUIRED_LIVE_CONFIGURATION** — owner-authorized LIVE catalog seed (reference helpers such as `AnmolDristi/Database/itsm_ensure_ticket_statuses.sql` only after review). Package explicitly excluded catalog seed | Package/catalog approval | Create-ticket remains unsupported until seeded |
| SLA calendar/policy/targets/applicability for 1094 | Present | Empty | **REQUIRED_LIVE_CONFIGURATION** — LIVE-authorized SLA design; do not clone UAT policy blindly without review | Global metric seeds first | Incorrect TAT commitments |
| `MST_SupportMapping` CompanyId normalization | 9 UAT rows | 0 rows | **NO_ACTION_REQUIRED** for normalization; **REQUIRED_LIVE_CONFIGURATION** when LIVE agent routing is authorized | LIVE catalog + agents | Ambiguous mappings N/A while empty |
| `__MigrationHistory` R6/R7/R8/Phase E rows | R6–R8 present; Phase E absent intentionally | Only baseline 5 rows | **MIGRATION_HISTORY_ONLY** — do not fabricate; do not execute `06_MigrationHistory_LIVE.sql` under current decisions | Null initializer on app | `0x` markers are not real models |
| EF `Update-Database` | Forbidden on UAT | Forbidden on LIVE | **NO_ACTION_REQUIRED** / refuse | — | Collides with script-applied schema |
| Non-ITSM `dbo` objects | Out of scope | Out of scope | **NO_ACTION_REQUIRED** | — | — |

---

## 8. Dependencies and execution order

Recommended order **after** package approval and owner seed authorization. Skip steps already satisfied:

1. **Confirm identity** — `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristi` only (`01_PREFLIGHT.sql` pattern).
2. **Skip schema steps 02–05** — already applied (verify with `90_POSTFLIGHT.sql` read-only checks before any write).
3. **RBAC:** `07_RBAC_CreateRoles_LIVE.sql` → `08_RBAC_RegisterPermissions_LIVE.sql` → `09_RBAC_GrantRolePermissions_LIVE.sql`.
4. **SLA metric seed-only** (owner-approved extract; not full `04_*`).
5. **LIVE catalog + statuses + SLA policy** (owner-approved; not UAT data dump).
6. **LIVE support groups / mappings / agent mappings** (CompanyId 1094 only).
7. **`10_AgentAssignment_Prerequisites_LIVE.sql`** — inventory then owner-named UserRole grants.
8. **Skip `06_MigrationHistory_LIVE.sql`** under current “no fabricated history” rule unless a later decision supersedes it.
9. **`90_POSTFLIGHT.sql`** validation.
10. **Application deploy** with null `ItsmDbContext` initializer (binary requirement).

Do **not** run `itsm_company_wide_category_routing.sql` on LIVE.  
Do **not** sync UAT tickets, attachments, employees, or UserRole rows.

---

## 9. Remaining owner decisions

1. **Approve or reject** `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` (or a successor package) for LIVE execution.
2. **Authorize LIVE catalog and ticket-status seeds** (empty LIVE cannot create tickets).
3. **Authorize SLA metric + policy configuration** for CompanyId 1094 (seed-only path because `04_*` cannot re-run).
4. **Name LIVE support groups, members, and category mappings** — do not import UAT membership lists.
5. **Name LIVE ITSM_Agent / ITSMAdmin employee codes** for UserRole grants (`10_*`).
6. **Whether to create `ITSM_Manager`** (`@CreateManager`); if yes, keep zero approval permissions (WHO-1).
7. **Whether ITSMAdmin needs UAT’s extra `UI.Home*.View` grants** on LIVE.
8. **Migration-history policy** — leave lag in place (recommended under current rules) vs a future real-model history strategy. Do not insert `0x`.
9. **Confirm which process applied LIVE schema on 2026-12-09/10** for change-control records (observed in metadata; not executed by this assessment).

---

## 10. Go-Live readiness verdict

### **BLOCKED**

| Gate | Result |
|---|---|
| Database identity UAT/LIVE | Pass |
| ITSM schema parity R6/R7/R8/Phase E/core | Pass — no further schema deploy required |
| WHO-1 Manager approval | Pass on UAT; LIVE scripts preserve if followed |
| Tenant 1094 / no UAT data sync this session | Pass |
| Migration history | Informational only; intentional Phase E omission not a schema defect |
| RBAC on LIVE | **Fail** — zero ITSM roles and permissions |
| LIVE operational configuration | **Fail** — empty catalog, SLA seeds/policies, groups, mappings, agents |
| Deployment package approval | **Fail** — package marked NOT APPROVED |
| Application null-initializer binary | Not verified in this database assessment |

Schema is ready. Go-Live is **blocked** on package approval, RBAC apply (`07`→`08`→`09`), and LIVE-specific configuration (catalog, SLA seeds/policy, groups/mappings, agent assignments) without copying UAT business data.

### Limitations

- Reader returns at most 20 rows per query; aggregates and checksums were used for full-set comparisons.
- This session did not execute `90_POSTFLIGHT.sql`, did not attach to IIS, and did not hash the deployed ITSM DLL.
- `AnmolDristi/Web.config` was not read.
- FinalVal was listed only to exclude it as LIVE evidence.
- Who applied the 2026-12-09/10 LIVE schema changes is not attested here.

### Working tree

HEAD remains `fe20e9c72979f21e00d651a767b607b89dbaffc3`. Pre-existing modifications and untracked files were left untouched. This task adds only this document.
