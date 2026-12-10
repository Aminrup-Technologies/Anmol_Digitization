# ITSM LIVE Schema Reconciliation and Deployment Readiness Audit

| Field | Value |
|---|---|
| Audit date (IST) | 2026-12-09 ~17:23–17:30 |
| Mode | **READ-ONLY.** No LIVE DDL/DML. No package/source edits. No commit/push/deploy. |
| Worktree | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization_itsm_project_remediation` |
| Branch / HEAD | `release/itsm-project-remediation` / `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Report path | this file only (new, untracked in remediation worktree) |
| Overall readiness | **NOT READY** — partial manual schema apply; critical gaps remain |

**Status vocabulary:** PASS | FAIL | PARTIAL | BLOCKED | NOT VERIFIED.

---

## 1. Executive status

Manual schema work on LIVE (object create/modify timestamps clustered at **2026-12-09 ~16:54 IST**) added most R6/R7 support-group and SLA **tables**, Phase E columns/indexes on **SupportGroup***, and catalog **SortOrder**. It did **not** complete Phase E on `MST_SupportMapping`, did **not** apply R8 `AttachmentPurpose`, did **not** seed `MST_SlaMetricDefinition`, did **not** record EF history for R6/R7/R8/Phase E, and did **not** create ITSM RBAC roles/permissions.

The V2 package remains **directionally correct** but several stages are now **PARTIALLY REQUIRED** rather than full DDL. Blind re-run of unguarded V1 R7 would fail; V2 guards are safer. Application source at this HEAD is **not schema-compatible** with LIVE for Gate 1 create/dispatch/resolution paths.

---

## 2. Verified LIVE connection identity

Fresh MCP read-only query (`user-AnmolDristi-LIVE-Reader`):

| Field | Observed |
|---|---|
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristi` |
| Login | `sa` |
| ProductVersion | `15.0.2000.5` |
| Edition | Express Edition (64-bit) |
| ProductLevel | RTM |
| compatibility_level | 140 |
| UTC / Approx IST | `2026-12-09 11:53:52` / `2026-12-09 17:23:52` |

**Identity gate:** PASS (matches expected target). Approved tenant for this audit: **CompanyId 1094**.

---

## 3. Repository and package baseline

| Item | Evidence |
|---|---|
| Branch | `release/itsm-project-remediation` |
| HEAD | `ff504f935a665450b3f32eb5a833f8bc968ed1d0` |
| Working tree | Dirty only with untracked packages/docs: V1, V2, two release validation docs |
| V1 package | `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/` (24 files) — **unchanged by this audit** |
| V2 package | `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209/` (31 files) — **unchanged by this audit** |
| Newer deployment packages | None under `Database/Deployments` beyond V1/V2 ITSM LIVE folders |
| V2 content since prior review | Still present; hashes sampled (`05`, `02`, `06`) match authored V2 package — no newer V2 revision found |

Primary checkout was **not** modified. This report exists only in the remediation worktree.

---

## 4. Complete ITSM schema inventory (LIVE actual)

### 4.1 Table set

`itsm` base tables (excluding `__MigrationHistory` and `_` helpers): **31**.

Operational / master:

`MST_ApprovalConfiguration`, `MST_Category`, `MST_Impact`, `MST_Item`, `MST_Priority`, `MST_PriorityMatrix`, `MST_RequestType`, `MST_SubCategory`, `MST_TicketStatus`, `MST_Urgency`, `MST_SupportGroup`, `MST_SupportGroupMember`, `MST_SupportGroupMapping`, `MST_SupportMapping`, `Tickets`, `TicketApprovals`, `TicketAttachments`, `TicketAuditLog`, `TicketComments`, plus full SLA set (12): `MST_SlaCalendar`, `MST_SlaCalendarVersion`, `MST_SlaBusinessHours`, `MST_SlaCalendarHoliday`, `MST_SlaMetricDefinition`, `MST_SlaPolicy`, `MST_SlaPolicyTarget`, `MST_SlaPolicyPauseStatus`, `MST_SlaApplicability`, `MST_SlaPolicySnapshot`, `TicketSlaClock`, `TicketSlaMonitorEvent`.

Helper / residual (empty): `_bak_SupportGroup_20261204`, `_bak_SupportGroupMapping_20261204`, `_bak_SupportGroupMember_20261204`, `_bak_SupportMapping_20261204`, `_migmeta_fks_20261204`, `_migmeta_indexes_20261204`, `_migmeta_run_20261204`, `_migmeta_supportmapping_company_20261204`, `_migmeta_ticket_routing_20261204`.

Triggers on `itsm` tables: **0**.

### 4.2 Newly present vs prior quoted before-state

Prior V1 `BEFORE_STATE.md` (quoted): no SupportGroup*, no SLA tables, no SortOrder, no AttachmentPurpose, no Phase E columns; history stopped at `AddApprovalConfiguration`.

**Now present (manual / package-like apply ~2026-12-09 16:54):**

- `MST_SupportGroup` / `Member` / `GroupMapping` (EF-style PK/FK names such as `PK_itsm.MST_SupportGroup`)
- `Tickets.SupportGroupId` column
- Phase E on groups: `IsCompanyDefault` (+ `DF_MST_SupportGroup_IsCompanyDefault`), nullable `BranchId`, `ItemId` + FK + `IX_ItemId` on GroupMapping, company-scoped filtered unique indexes on GroupMapping, `UIX_MST_SupportGroup_OneActiveCompanyDefault`
- All 12 R7 SLA tables + `CK_MST_SlaBusinessHours_OpenBeforeClose`
- `SortOrder` on Category / SubCategory / Item (defaults named `DF_itsm_MST_*_SortOrder`, **not** `DF_R7_*`)
- Empty Phase E `_bak_*` / `_migmeta_*` shells

**Still absent / incomplete:**

| Object / property | LIVE result |
|---|---|
| `Tickets` FK on `SupportGroupId` | **MISSING** |
| `IX_Tickets_SupportGroupId` | **MISSING** |
| `TicketAttachments.AttachmentPurpose` | **MISSING** |
| R8 CK + `UX_itsm_TicketAttachments_OneResolution` | **MISSING** |
| `MST_SupportMapping.CompanyId` | **MISSING** |
| `MST_SupportMapping.BranchId` nullable | **NO** (still NOT NULL) |
| `MST_SupportMapping.CreatedByCode` / `ModifiedByCode` | **MISSING** |
| Phase E `UIX_MST_SupportMapping_*` + `IX_MST_SupportMapping_Company` | **MISSING** |
| `MST_SlaMetricDefinition` Response/Resolution seeds | **0 rows** |
| History ids R6/R7/R8/Phase E | **MISSING** |

### 4.3 Structural snapshots (key tables)

**`MST_SupportGroup`** — aligns with Phase E entity: `CompanyId` NOT NULL, `BranchId` NULL, `IsCompanyDefault` NOT NULL default 0; FK to `dbo.MST_Branch`; indexes `IX_BranchId`, `IX_MST_SupportGroup_Company`, filtered unique company default. Row count 0. Created 2026-12-09.

**`MST_SupportGroupMember`** — matches R6: unique `(SupportGroupId, EmployeeCode)`, filtered one active leader, FKs to group + `MST_UserMaster.EmployeeCode`.

**`MST_SupportGroupMapping`** — Phase E shape: nullable `BranchId`, `ItemId` + FK/`IX_ItemId`, company-scoped filtered uniques (Parent/Category/Item). **Not** the old R6 branch-keyed unique pair.

**`MST_SupportMapping`** — **pre-Phase E shape**: columns Id, BranchId(**NOT NULL**), CategoryId, SubCategoryId, ItemId, SupportAgentCode, IsBranchDefault, IsActive, CreatedOn, ModifiedOn. **No CompanyId.** Modified timestamp still 2026-11-26. Incompatible with current `SupportMapping` entity (`[Required] int CompanyId`, `int? BranchId`, audit codes).

**`Tickets`** — has `CompanyId` (nullable) and `SupportGroupId` (nullable) but **no FK/index** on `SupportGroupId`. Entity maps `[ForeignKey("SupportGroupId")]`.

**`TicketAttachments`** — no `AttachmentPurpose`. Entity requires `AttachmentPurpose` nvarchar(20).

**Catalog** — `SortOrder` present on Category/SubCategory/Item. Empty.

**SLA** — 12 tables present with expected FKs among SLA objects; all empty; metric catalog empty.

**RBAC (dbo)** — Role 17, Permission 40, RolePermission 92, UserRole 958. ITSM RoleKeys / ITSM PermissionKeys: **0**. `dbo.usp_CreateRole` **PRESENT** (signature verified).

---

## 5. Application-versus-LIVE schema comparison

Source baseline: entities + EF migrations under `AnmolDristi/ITSM/DAL` at HEAD `ff504f93`.

| Application requirement | Source | LIVE | Result |
|---|---|---|---|
| `Ticket.SupportGroupId` + FK | `Ticket.cs`; R6 | Column yes; FK/IX no | **FAIL** |
| `SupportGroup.IsCompanyDefault`, nullable BranchId | `SupportGroup.cs`; Phase E | Present | **PASS** |
| `SupportGroupMapping.ItemId` + company uniques | Phase E | Present | **PASS** |
| `SupportMapping.CompanyId` required; BranchId nullable; audit codes; company uniques | `SupportMapping.cs`; Phase E | Absent / BranchId NOT NULL | **FAIL** |
| `TicketAttachment.AttachmentPurpose` + CK + one-Resolution UX | `TicketAttachment.cs`; R8 | Absent | **FAIL** |
| SLA tables + Response/Resolution metric seeds | R7 + `SlaClockService` | Tables yes; seeds 0 | **PARTIAL** |
| Catalog SortOrder | Category/SubCategory/Item entities; R7 | Present | **PASS** |
| `ITSM_Agent` / `ITSMAdmin` + grants | Gate 1 RBAC path | Missing | **FAIL** |
| Status/catalog/SLA policy/group seed data | Ticket create / dispatch | All 0 | **FAIL** (data) |

**Confirmed incompatibilities (schema):** SupportMapping Phase E gap; AttachmentPurpose missing; Tickets.SupportGroupId without FK (integrity / EF expectation); metric seed rows missing.

**Risks not fully proven by read-only SQL:** exact EF runtime exception text; whether DispatchService fails only when mappings queried (table exists but wrong shape → SqlException 207 on `CompanyId`).

---

## 6. Migration history reconciliation

`itsm.__MigrationHistory` (ContextKey `AnmolDristi.ITSM.DAL.Migrations.Configuration`, ProductVersion `6.4.4`):

| MigrationId | In LIVE history | ModelBytes | Expected schema effects | Actual LIVE schema effects | Result |
|---|---|---|---|---|---|
| `202608120550515_InitialItsmSchema` | Yes | 8665 | Core ITSM | Present | PASS |
| `202608201200000_AddTicketAuditLog` | Yes | 9076 | TicketAuditLog | Present | PASS |
| `202608210700000_AddTicketCompanyId` | Yes | 9192 | Tickets.CompanyId | Present | PASS |
| `202608220132564_AddBranchLegacyId` | Yes | 9109 | Branch legacy | Present (not re-audited in depth) | PASS (presence) |
| `202608240451107_AddApprovalConfiguration` | Yes | 9369 | Approval config | Present | PASS |
| `202611261430000_AddSupportGroups` | **No** | — | SupportGroup* + Tickets.SupportGroupId FK/IX | Tables/column mostly yes; **FK/IX incomplete** | **FAIL** — schema without history; incomplete vs migration |
| `202611262145000_AddSlaTatMonitoring` | **No** | — | SortOrder + 12 SLA tables + metric seeds + history row | Tables + SortOrder yes; **seeds 0**; no history | **PARTIAL** |
| `202611271610000_AddResolutionAttachmentPurpose` | **No** | — | AttachmentPurpose + CK + UX | **Absent** | **FAIL** |
| `202612041200000_CompanyWideCategoryRouting` | **No** | — | SupportMapping CompanyId/null BranchId/uniques; group Phase E | Groups yes; **SupportMapping no** | **PARTIAL** |

Notes:

- Non-empty Model on the five existing rows is **not** treated as proof of later migrations.
- Manual schema exists **without** corresponding history rows → future `Update-Database` would attempt R6+ and collide.
- SortOrder default names (`DF_itsm_*`) differ from R7 script names (`DF_R7_*`) → applied via a different script path than V2 R7 DF naming.
- Empty `_migmeta_*` / `_bak_*` suggest a Phase E helper scaffold or aborted/empty cutover, not a completed SupportMapping migration.

**Do not insert/update history in this audit.** V2 stage `06_*` remains the formal reconciliation vehicle after schema gaps close.

---

## 7. Data readiness summary (CompanyId 1094)

Aggregates only (no employee names/codes listed):

| Area | Count / state |
|---|---|
| Active users CompanyId 1094 | 4305 (total 4358) |
| `ITSM_Agent` role / active agent UserRoles | 0 / 0 |
| `ITSMAdmin` role / active admin UserRoles | 0 / 0 |
| ITSM-like Permission keys | 0 |
| Ticket statuses / categories / items / priorities / impacts / urgencies / request types | all **0** |
| Support groups / members / group mappings / agent mappings | all **0** |
| SLA calendars / policies / applicability / metric defs | all **0** |
| Tickets / attachments | 0 |
| Duplicate active mappings | none (empty) |
| Orphan mapping agents | none (empty) |
| Active company-default groups for 1094 | 0 |
| Inactive employees mapped as agents | N/A (no members) |

**Classification:** schema scaffolding partial; **operational readiness BLOCKED** pending owner seeds + RBAC + agents.

---

## 8. Newly added tables and compatibility

| Addition | Compatible with current app? | Notes |
|---|---|---|
| SupportGroup / Member / GroupMapping (+ Phase E group shape) | **Mostly yes** | Missing Tickets FK/IX for SupportGroupId |
| SLA table set | **Structurally yes** | Unusable without metric seeds + policy/calendar data |
| SortOrder columns | **Yes** | DF naming differs from V2 R7 |
| Phase E helper `_bak_` / `_migmeta_` | N/A (ops residue) | Empty; retention owner still open |
| SupportMapping (unchanged old shape) | **No** | Missing required CompanyId |
| TicketAttachments (unchanged) | **No** for R8 build | Missing AttachmentPurpose |

---

## 9. V2 stage-by-stage disposition

Package reviewed: `Database/Deployments/ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209/` (not executed; not modified).

| Stage | File | Disposition | Why |
|---|---|---|---|
| 0 | `01_PREFLIGHT.sql` | **STILL REQUIRED** | Must re-inventory after manual changes |
| 1 | `02_R6_SupportGroups_LIVE.sql` | **PARTIALLY REQUIRED** | Tables exist; still needs Tickets SupportGroup **FK + IX**. Guarded creates should no-op. Caution: may recreate `IX_MST_SupportGroup*_Company_Branch` that Phase E retired (extra index, usually non-breaking) |
| 2 | `03_R8_ResolutionAttachment_LIVE.sql` | **STILL REQUIRED** | AttachmentPurpose entirely absent |
| 3 | `04_R7_SlaAndCatalog_LIVE.sql` | **PARTIALLY REQUIRED** | Tables/SortOrder/CK present; **metric seed inserts still needed**. Unguarded V1 R7 would be **UNSAFE**; V2 IF-guards are appropriate |
| 4 | `05_PhaseE_SchemaOnly_LIVE.sql` | **PARTIALLY REQUIRED** | Completes **SupportMapping** (CompanyId, null BranchId, uniques, audit codes). Combined already-applied gate will **not** short-circuit because CompanyId missing — correct for residual apply. MappingRows=0 so empty-LIVE path still valid |
| 5 | `06_MigrationHistory_LIVE.sql` | **STILL REQUIRED** | Four MigrationIds absent; needed after residual schema PASS |
| 6 | `07_RBAC_CreateRoles_LIVE.sql` | **STILL REQUIRED** | No ITSM roles; proc available |
| 7 | `08_RBAC_RegisterPermissions_LIVE.sql` | **STILL REQUIRED** | No ITSM permission keys |
| 8 | `09_RBAC_GrantRolePermissions_LIVE.sql` | **STILL REQUIRED** | Depends on 07/08 |
| 9 | `10_AgentAssignment_Prerequisites_LIVE.sql` | **BLOCKED BY BUSINESS DATA** | Inventory OK; grants need owner codes |
| 10 | Seeds `21`–`27` | **BLOCKED BY BUSINESS DATA** | Templates only; all operational counts 0 |
| 11 | `90_POSTFLIGHT.sql` | **STILL REQUIRED** | Will FAIL today on AttachmentPurpose, SupportMapping.CompanyId, history, RBAC, seeds |

**Would V2 fail / duplicate against current LIVE?**

- Full table CREATE paths: guarded → no-op (safe).
- R8: applies cleanly (column absent).
- Phase E residual: should apply SupportMapping deltas; re-touch of already-nullable SupportGroup BranchId should be no-op/alter-safe.
- R6 residual: FK/IX add should succeed; composite Company_Branch index recreation is the main mild over-apply risk.
- History `06`: still correct strategy; still must not use `Model = 0x` (V2 already uses `.resx` blobs).
- Postflight: still reflects required end-state; correctly fails until residual schema + seeds + RBAC done.

**V1 package:** do not execute (unguarded R7; `Model = 0x`; weaker Phase E gate).

---

## 10. Confirmed application compatibility issues

1. **EF/SQL 207 risk:** any query selecting `MST_SupportMapping.CompanyId` / audit codes (Dispatch company-wide routing).  
2. **EF/SQL 207 risk:** insert/update `TicketAttachments.AttachmentPurpose` (R8 resolution path).  
3. **Ticket create SLA path:** `MST_SlaMetricDefinition` empty → clock bind cannot resolve Response/Resolution catalog rows (even after tables exist).  
4. **Navigation/auth:** no ITSM roles/permissions → Gate 1 agent eligibility and sidebar keys absent.  
5. **Operational create path:** zero statuses/categories/priorities/groups/SLA policies.  
6. **Referential gap:** `Tickets.SupportGroupId` without FK (orphan risk if data introduced before fix).

Schema-compatible overall? **No.**

---

## 11. Remaining business / owner decisions

| # | Decision | Blocks |
|---|---|---|
| D1 | Authorize residual V2 stages (R8, Phase E SupportMapping, metric seeds, history, RBAC) | Execution |
| D2 | Accept empty-LIVE Phase E path (mapping count still 0) | Stage 05 |
| D3 | Owner seed values (statuses, catalog, SLA, groups, routing, approval) | Postflight / go-live |
| D4 | Named `ITSM_Agent` assignees for 1094 | Agent eligibility |
| D5 | Retention/cleanup of empty `_bak_*` / `_migmeta_*` | Ops hygiene |
| D6 | Confirm DDL authority remains DBA V2 (no EF Update-Database on LIVE) | History policy |

---

## 12. Recommended deployment order (still not approved)

1. Fresh `01_PREFLIGHT` against LIVE (capture this audit’s gaps).  
2. Backup database.  
3. Residual `02_R6` **or** a DBA one-liner for Tickets SupportGroup FK/IX only (avoid unnecessary Company_Branch index if preferred).  
4. `03_R8`.  
5. Residual `04_R7` (metric seeds; guarded).  
6. Residual `05_PhaseE` (SupportMapping completion).  
7. `06_MigrationHistory` after schema post-checks.  
8. `07` → `08` → `09` RBAC.  
9. Owner seeds `21`–`27` under separate approval.  
10. `10` agent grants when codes authorized.  
11. `90_POSTFLIGHT` must PASS before app cut-over.

Preferred recovery remains **restore from pre-change backup**.

---

## 13. Final readiness classification

| Dimension | Classification |
|---|---|
| LIVE identity | **PASS** |
| Core R6/R7 table presence | **PARTIAL** (present; residual gaps) |
| Phase E completeness | **PARTIAL** (groups yes; SupportMapping no) |
| R8 | **FAIL** (absent) |
| Migration history vs applied schema | **FAIL** (drift) |
| RBAC | **FAIL** |
| Operational data / seeds | **FAIL** / **BLOCKED** |
| V2 package accuracy | **STILL VALID** with stage dispositions above (not obsolete) |
| App schema compatibility | **FAIL** |
| **Deployment readiness** | **NOT READY** |

---

## Limitations

- MCP `execute_query` enforces TOP 20 and blocks some keywords; deep inventory used `describe_table` + targeted SELECTs. Full index dump of every table was sampled, not exhaustively printed for all 31 tables.  
- No disposable restored-DB validation of V2 residual apply was performed.  
- No passwords, connection strings, or employee personal data included.

*End of reconciliation audit.*
