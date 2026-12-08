# Phase F2 — Final AppsUAT Pre-Cutover Verification

| | |
| :--- | :--- |
| **Verdict** | **CONDITIONAL GO** — database fingerprint and F1.1/F1.2 artefacts are ready; **execution remains NO-GO** until operator-owned maintenance, IIS, and DBA backup gates are confirmed |
| **Observed at (UTC)** | `2026-12-04T06:18:29.608Z` (identity query) |
| **Target site** | `appsuat.anmolindustries.com` |
| **Branch** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| **HEAD** | `783846816e7c4b8617c743f97be82e576ab73843` (matches expected baseline) |
| **Read path** | `user-AnmolDristi-UAT-Reader` (SELECT-only MCP) |
| **Writes / deploy / tickets** | **Not performed** |
| **Post-F2 artefact note** | F1.2 corrected rollback ADDED/MODIFIED park (static only; F2 live DB observations unchanged). Operator gates below remain **PENDING**. |

## 1. Repository verification

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Branch | **PASS** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | **PASS** | `783846816e7c4b8617c743f97be82e576ab73843` |
| Phase D/E WT preserved | **PASS** | Pre-existing modified ITSM BLL/UI/entities + `Web.config` still present; not staged/committed |
| F1.1 SQL artefacts present | **PASS** | Untracked apply + rollback scripts under `AnmolDristi/Database/` |
| No stage/commit/reset/stash/clean | **PASS** | Agent performed none |
| F1.1 scripts re-read | **PASS** | Apply/rollback headers + guards + fingerprint DECLAREs reviewed before DB reads |

Approved migration mechanism for this cutover: **DBA SQL script only**. Do not run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on this database.

`00-handoff-and-cutover.md` and `02-artefact-index.md` were corrected in F1.2 to remove the stale DBA-or-EF wording; appsuat remains DBA-SQL-only.

## 2. Fresh database reconciliation

### 2.1 Identity

| Field | Observed value |
| :--- | :--- |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| `DB_NAME()` | `AnmolDristiDev` |
| Engine | SQL Server 2019 Express 15.0.2000.5 |
| Site association | UAT reader used for `appsuat.anmolindustries.com` (same instance/db as prior Phase D/E reads) |

Operator must set apply/rollback parameters to these exact values:

- `@ExpectedServerName = N'MUMANMOAPP01\SQLEXPRESS'`
- `@ExpectedDatabaseName = N'AnmolDristiDev'`
- `@ConfirmMaintenanceWindow = 1` (only inside the approved window)

### 2.2 Schema fingerprint (baseline — Phase E **not** applied)

| Marker | Observed | Expected pre-cutover |
| :--- | :--- | :--- |
| `MST_SupportMapping.CompanyId` | absent (`COL_LENGTH` NULL) | absent |
| `MST_SupportGroup.IsCompanyDefault` | absent | absent |
| `MST_SupportGroupMapping.ItemId` | absent | absent |
| `Mapping/Group/GroupMapping.BranchId` nullability | NOT NULL on all three | NOT NULL |
| Phase E UIX / Company indexes on Mapping | not present (baseline indexes only) | baseline |
| GroupMapping UIX keys | `(CompanyId, BranchId, CategoryId/SubCategoryId)` with R6 filters | baseline R6 |
| `IX_MST_SupportGroup_Company_Branch` | present | present |
| `IX_MST_SupportGroupMapping_Company_Branch` | present | present |
| Branch FKs `BranchId`→`dbo.MST_Branch.Id` | present on all three tables | present |

**Schema class:** pure baseline → F1.1 apply path A (fresh apply) is the correct class; already-applied path must not trigger.

### 2.3 Migration backup / holding / migmeta tables

| Table pattern | Observed |
| :--- | :--- |
| `itsm._bak_*_20261204` (four tables) | **ABSENT** (all four) |
| `itsm._migmeta_*_20261204` | **ABSENT** |
| `itsm._rb_*_20261204` | **ABSENT** |
| `itsm.__MigrationHistory` | present (9 rows; see §2.9) |

**PASS** for F1.1 backup rule: 0 of 4 → fresh backup creation on apply. No stale rollback holding tables.

### 2.4 Counts vs script fingerprint DECLAREs

| Metric | Fresh (F2) | Script DECLARE / 04-Dec quoted | Delta |
| :--- | ---: | ---: | :--- |
| SupportMapping rows | 8 | 8 | none |
| Active `IsBranchDefault=1` | 2 | 2 | none |
| SupportGroup rows | 2 | 2 | none |
| SupportGroupMapping rows | 1 | 1 | none |
| SupportGroupMember rows | 2 | 2 | none |
| Tickets total | 91 | 91 | none |
| Assigned (`AssigneeCode` non-empty) | 58 | 58 | none |
| Group-unassigned | 1 | 1 | none |
| Orphan unassigned | 32 | 32 | none |
| Expected CompanyId | 1094 | 1094 | none |

**Conclusion:** database has **not** materially changed versus the 04-Dec fingerprint. Migration assumptions remain valid. Refresh DECLAREs only if a later pre-apply recheck differs.

### 2.5 Active agent mappings and eligibility

All 8 mappings resolve to exactly one `MST_UserMaster` row; all agents `EmployeeStatus=Active`; all `EmpCompanyId=1094`.

| Id | Agent | BranchDefault | Active | BranchId | Cat/Sub/Item | Emp status / Co |
| ---: | :--- | :---: | :---: | ---: | :--- | :--- |
| 1 | B0704 | Y | Y | 4 | — | Active / 1094 |
| 4 | AHO085 | Y | Y | 6 | — | Active / 1094 |
| 5 | AHO004 | N | Y | 6 | 4 / — / — | Active / 1094 |
| 6 | AHO523 | N | Y | 6 | 3 / — / — | Active / 1094 |
| 7 | AHO526 | N | Y | 6 | 5 / — / — | Active / 1094 |
| 8 | BS636 | N | Y | 6 | 5 / 9 / 11 | Active / 1094 |
| 9 | AHO489 | N | Y | 6 | 7 / 13 / 17 | Active / 1094 |
| 10 | AHS1767 | N | Y | 6 | 8 / 14 / 18 | Active / 1094 |

Duplicate eligible taxonomy nodes (active, non-branch-default, by employee CompanyId + Cat/Sub/Item): **0 rows**. **PASS**.

Unresolved / inactive / multi-hit agents: **0 rows**. **PASS**.

### 2.6 Branch defaults B0704 / AHO085

| Check | Result |
| :--- | :--- |
| Id 1 / B0704 active branch default | **PASS** |
| Id 4 / AHO085 active branch default | **PASS** |
| Exactly two active branch defaults | **PASS** |
| Employee accounts remain Active | **PASS** |

### 2.7 Groups, membership, Server mapping

| Object | Observed | Result |
| :--- | :--- | :---: |
| Group 1 | Id 1, “Local UAT Gap R6 Group”, Active, CompanyId 1094, BranchId 6 | **PASS** |
| Group 1 member | AHO523, TL=1, Active | **PASS** |
| Group 1 mapping | Mapping Id 1, CategoryId **6** (Server), SubCategory NULL, → Group 1, Active, Co 1094 | **PASS** (interim Server route eligible) |
| Group 2 | Id 2, “Pan India Infra Team”, **Inactive**, CompanyId 1094 | **PASS** untouched |
| Group 2 member | AHO085, TL=0, Active | **PASS** |
| Group 2 mappings | 0 | **PASS** |
| Company default group invented | `IsCompanyDefault` column absent; no HOD queue created | **PASS** |

### 2.8 Historical tickets

**Group 1 tickets (exactly 3):**

| Id | TicketNumber | AssigneeCode | SupportGroupId | BranchId | CompanyId |
| ---: | :--- | :--- | ---: | ---: | ---: |
| 65 | IR26110018 | AHO523 | 1 | 6 | 1094 |
| 92 | IR26120009 | NULL | 1 | 6 | 1094 |
| 93 | IR26120010 | AHO523 | 1 | 6 | 1094 |

**Orphan unassigned:** exact count **32**. Sample IDs include 6–12,14–18,23,51,52,72,74–86,90,91,94 (full set verified by count + two queries covering all 32).

**Ticket routing integrity:**

| Check | Result |
| :--- | :---: |
| Tickets with NULL CompanyId | 0 |
| Tickets with NULL BranchId | 0 |
| Distinct ticket CompanyId | 1 (=1094) |
| Historical tickets rewritten by agent | N/A — no writes |

Apply/rollback scripts do not rewrite tickets; F2 confirms current historical routing fields are intact.

### 2.9 EF6 migration history

Nine rows present. **No** `CompanyWideCategoryRouting` / `%CompanyWide%` row (`CompanyWideHistoryRows = 0`).

Latest relevant ITSM history includes `AddCatalogDisplayOrder`, `AddSupportGroups`, `AddSlaTatMonitoring`, `AddResolutionAttachmentPurpose`.

**PASS** for DBA-only path (history empty for this migration). Do not fabricate history rows.

## 3. Application and maintenance verification

### 3.1 Release package SHA-256

| Item | Value | Result |
| :--- | :--- | :---: |
| Approved identity | `AnmolDristi\bin\AnmolDristi.dll` | — |
| Expected SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` | — |
| Observed SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` | **PASS** |
| Size / stamp | 3,614,720 bytes; LastWriteTime `2026-12-04 10:46:18` local | recorded |
| `obj\Release\Package\PackageTmp` DLL | different hash `25EF438C…` (stale package tree) | do **not** deploy from PackageTmp |

Deploy only the matching `bin\AnmolDristi.dll` Release output (or a publish package rebuilt from that same build).

### 3.2 Maintenance / IIS / backup procedures

These are **operator-owned**. This F2 pass documents the required procedure and observed evidence state; it did **not** stop IIS or change the environment.

| Gate | Required procedure | F2 evidence | Result |
| :--- | :--- | :--- | :---: |
| Maintenance window | Approved quiet window; set `@ConfirmMaintenanceWindow=1` only then | Not scheduled / not confirmed to agent | **PENDING** |
| IIS app pool stop/start | Stop app pool for appsuat site before SQL apply; start after post-checks + app deploy | Not executed (forbidden) | **PENDING** (procedure only) |
| Background writers | Ensure no ITSM create/dispatch writers during apply (quiet window) | Not verified live | **PENDING** |
| DBA platform backup | Full DB backup of `AnmolDristiDev` before apply, in addition to script `_bak_*` | Not confirmed to agent | **PENDING** |
| Recovery confirmation | DBA confirms restore path for the pre-apply backup | Not confirmed to agent | **PENDING** |

Suggested operator sequence (documentation only):

1. Schedule maintenance window for `appsuat.anmolindustries.com`.
2. DBA full backup of `AnmolDristiDev` on `MUMANMOAPP01\SQLEXPRESS`; confirm restore test/path.
3. Stop IIS app pool / site writers for the UAT site.
4. Set server/db/maintenance parameters in apply script; run F1.1 apply in one session.
5. Run `03-post-migration-verification.md` checks.
6. Deploy Release build with matching DLL SHA.
7. Start app pool; execute UAT register.

## 4. Cutover readiness checklist

| # | Condition | Result |
| ---: | :--- | :---: |
| 1 | No unexpected routing configuration changes vs 04-Dec fingerprint | **PASS** |
| 2 | No unresolved or duplicate eligible agent mappings | **PASS** |
| 3 | All four backup tables absent **or** complete consistent set | **PASS** (all absent) |
| 4 | No stale rollback holding tables | **PASS** |
| 5 | No active company default invented | **PASS** (column absent; Group 2 inactive; no HOD) |
| 6 | Group 1 eligible as interim Server route | **PASS** |
| 7 | Group 2 untouched | **PASS** |
| 8 | Historical tickets unchanged (routing fields intact; no agent writes) | **PASS** |
| 9 | Apply/rollback schema expectations consistent (baseline ↔ Phase E ↔ baseline) | **PASS** (static F1.1 + live baseline schema) |
| 10 | DBA-only migration path unambiguous for this cutover | **PASS** (F1.1 + artefact-index; do not use EF on same DB) |
| 11 | Release DLL SHA matches approved value | **PASS** |
| 12 | Maintenance / IIS / DBA backup gates confirmed | **PENDING** |

## 5. Final decision

### CONDITIONAL GO

**Ready now (technical):**

- Repository baseline and Phase E/F1.1 artefacts aligned.
- Live UAT DB (`MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`) matches apply-script fingerprint; pure baseline schema; no partial Phase E; no bak/rb debris; EF CompanyWide history absent.
- Release DLL SHA-256 verified.

**Still blocking cutover execution:**

1. Explicit owner/DBA authorisation naming this environment for **write** apply (F2 authorises read-only only).
2. Confirmed maintenance window + `@ConfirmMaintenanceWindow=1`.
3. Confirmed platform DB backup + recovery path.
4. Confirmed IIS app-pool / writer shutdown procedure ownership and timing.
5. Separate approval for application of SQL + IIS deploy (out of F2 scope).

### Explicit non-actions this phase

No SQL writes, no script execution of apply/rollback, no IIS deployment, no live ticket creation, no production access, no Pan India / HOD changes, no workflow changes, no git stage/commit.

### Immediate next authorised step (when owner approves)

1. Re-run the §2 count queries immediately before apply (refuse if drift).
2. Set `@ExpectedServerName`, `@ExpectedDatabaseName`, `@ConfirmMaintenanceWindow`.
3. Execute `itsm_company_wide_category_routing.sql` only.
4. Deploy matching Release DLL; do not EF-migrate this database.
