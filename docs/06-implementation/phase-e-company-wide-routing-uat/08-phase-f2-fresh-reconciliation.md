# Phase F2 — Fresh Read-Only UAT Reconciliation

| | |
| :--- | :--- |
| **Recommendation** | **GO** for the DBA backup and apply stage (database fingerprint + schema class only) |
| **Observed at (UTC)** | `2026-12-04T07:03:42.863Z` (identity query) |
| **Target site** | `appsuat.anmolindustries.com` |
| **Branch** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| **HEAD** | `783846816e7c4b8617c743f97be82e576ab73843` |
| **Read path** | `user-AnmolDristi-UAT-Reader` (SELECT-only MCP) |
| **Writes / deploy / SQL apply** | **Not performed** |
| **Backup / recovery readiness** | **Not claimed** (DBA-owned) |

This pass reconfirms that live appsuat still matches the approved pre-migration baseline and that F1.3 apply remains safe to hand to the DBA execution gate. It does **not** authorize IIS deployment or assert that a platform backup already exists.

## 1. Repository verification

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Branch | **PASS** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | **PASS** | `783846816e7c4b8617c743f97be82e576ab73843` |
| Working tree preserved | **PASS** | Pre-existing Phase D/E ITSM modifications + `AnmolDristi/Web.config` still modified; F1.3 apply/rollback SQL remain untracked; no stage/commit/reset/stash/clean by this pass |
| Approved apply artefact | **PASS** | `AnmolDristi/Database/itsm_company_wide_category_routing.sql` (F1.3 header present) |
| Approved rollback artefact | **PASS** | `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` (untracked companion) |

## 2. Server and database identity

| Field | Expected | Observed | Result |
| :--- | :--- | :--- | :---: |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` | `MUMANMOAPP01\SQLEXPRESS` | **PASS** |
| `DB_NAME()` | `AnmolDristiDev` | `AnmolDristiDev` | **PASS** |
| Engine | SQL Server 2019 Express | `15.0.2000.5` Express (from connection test) | **PASS** |

Identity validation passed. Further read-only checks proceeded.

Operator parameters required by F1.3 before any apply:

- `@ExpectedServerName = N'MUMANMOAPP01\SQLEXPRESS'`
- `@ExpectedDatabaseName = N'AnmolDristiDev'`
- `@ConfirmMaintenanceWindow = 1` (only inside the approved quiet window; script ships as `0` / `REPLACE_ME`)

## 3. Migration / schema state

| Marker | Observed | Expected pre-cutover | Result |
| :--- | :--- | :--- | :---: |
| `MST_SupportMapping.CompanyId` | absent (`COL_LENGTH` NULL) | absent | **PASS** |
| `MST_SupportGroup.IsCompanyDefault` | absent | absent | **PASS** |
| `MST_SupportGroupMapping.ItemId` | absent | absent | **PASS** |
| Mapping / Group / GroupMapping `BranchId` | NOT NULL on all three | NOT NULL | **PASS** |
| Phase E Mapping Company UIX / company-wide indexes | not present (baseline indexes only) | baseline | **PASS** |
| GroupMapping UIX keys | `(CompanyId, BranchId, CategoryId/SubCategoryId)` with R6 filters | baseline R6 | **PASS** |
| `IX_MST_SupportGroup_Company_Branch` | present | present | **PASS** |
| `IX_MST_SupportGroupMapping_Company_Branch` | present | present | **PASS** |
| Branch FKs `BranchId` → `dbo.MST_Branch.Id` | present on Mapping, Group, GroupMapping | present | **PASS** |
| `itsm.__MigrationHistory` `%CompanyWide%` rows | `0` | `0` | **PASS** |

**Schema class:** pure baseline → F1.3 apply path **A (fresh apply)** is the correct class. Already-applied path must not trigger.

Observed GroupMapping filtered unique indexes:

| Index | Filter |
| :--- | :--- |
| `UIX_MST_SupportGroupMapping_ActiveParent` | `([IsActive]=(1) AND [SubCategoryId] IS NULL)` |
| `UIX_MST_SupportGroupMapping_ActiveCategory` | `([IsActive]=(1) AND [SubCategoryId] IS NOT NULL)` |

## 4. Backup-source table reconciliation

Live row inventories for the four tables the F1.3 script backs up into `itsm._bak_*_20261204`:

### 4.1 Counts vs approved fingerprint DECLAREs

| Metric | Fresh (this pass) | Script DECLARE / prior F2 | Result |
| :--- | ---: | ---: | :---: |
| SupportMapping rows | 8 | 8 | **PASS** |
| Active `IsBranchDefault=1` | 2 | 2 | **PASS** |
| SupportGroup rows | 2 | 2 | **PASS** |
| SupportGroupMapping rows | 1 | 1 | **PASS** |
| SupportGroupMember rows | 2 | 2 | **PASS** |
| Expected CompanyId | 1094 | 1094 | **PASS** |

### 4.2 `MST_SupportMapping`

| Id | Agent | BranchDefault | Active | BranchId | Cat / Sub / Item |
| ---: | :--- | :---: | :---: | ---: | :--- |
| 1 | B0704 | Y | Y | 4 | — |
| 4 | AHO085 | Y | Y | 6 | — |
| 5 | AHO004 | N | Y | 6 | 4 / — / — |
| 6 | AHO523 | N | Y | 6 | 3 / — / — |
| 7 | AHO526 | N | Y | 6 | 5 / — / — |
| 8 | BS636 | N | Y | 6 | 5 / 9 / 11 |
| 9 | AHO489 | N | Y | 6 | 7 / 13 / 17 |
| 10 | AHS1767 | N | Y | 6 | 8 / 14 / 18 |

All 8 agents resolve to exactly one `MST_UserMaster` row; all `EmployeeStatus=Active`; all `CompanyId=1094`. Unresolved / inactive / wrong-company agents: **0**. Duplicate eligible taxonomy nodes: **0**. **PASS**.

### 4.3 `MST_SupportGroup`

| Id | Name | Active | CompanyId | BranchId | Result |
| ---: | :--- | :---: | ---: | ---: | :---: |
| 1 | Local UAT Gap R6 Group | Y | 1094 | 6 | **PASS** |
| 2 | Pan India Infra Team | N | 1094 | 6 | **PASS** (untouched) |

`IsCompanyDefault` column absent; no HOD / company-default group invented. **PASS**.

### 4.4 `MST_SupportGroupMapping`

| Id | GroupId | CompanyId | BranchId | CategoryId | SubCategoryId | Active | Result |
| ---: | ---: | ---: | ---: | ---: | ---: | :---: | :---: |
| 1 | 1 | 1094 | 6 | **6** (Server) | NULL | Y | **PASS** |

Matches fingerprint `@ExpectedServerCategoryId=6` / `@ExpectedServerMappingId=1`.

### 4.5 `MST_SupportGroupMember`

| Id | GroupId | EmployeeCode | TeamLeader | Active | Result |
| ---: | ---: | :--- | :---: | :---: | :---: |
| 1 | 1 | AHO523 | Y | Y | **PASS** |
| 2 | 2 | AHO085 | N | Y | **PASS** |

## 5. Indexes, foreign keys, relevant columns

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Mapping columns (baseline set; no CompanyId) | **PASS** | `describe_table` on `itsm.MST_SupportMapping` |
| Group columns (baseline set; no IsCompanyDefault) | **PASS** | `describe_table` on `itsm.MST_SupportGroup` |
| GroupMapping columns (baseline set; no ItemId) | **PASS** | `describe_table` on `itsm.MST_SupportGroupMapping` |
| Member columns (six-column baseline set) | **PASS** | `describe_table` on `itsm.MST_SupportGroupMember` |
| Mapping Branch FK | **PASS** | `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` |
| Group Branch FK | **PASS** | `FK_itsm.MST_SupportGroup_dbo.MST_Branch_BranchId` |
| GroupMapping Branch FK | **PASS** | `FK_itsm.MST_SupportGroupMapping_dbo.MST_Branch_BranchId` |
| No Phase E Mapping Company indexes | **PASS** | Company-named indexes found only on baseline Group/GroupMapping/SLA/Tickets objects |

## 6. Ticket-routing baseline and orphan-unassigned set

| Metric | Fresh | Approved fingerprint | Result |
| :--- | ---: | ---: | :---: |
| Tickets total | 91 | 91 | **PASS** |
| Assigned (`AssigneeCode` non-empty) | 58 | 58 | **PASS** |
| Group-unassigned | 1 | 1 | **PASS** |
| Orphan unassigned | **32** | **32** | **PASS** |
| Tickets with NULL CompanyId | 0 | 0 | **PASS** |
| Tickets with NULL BranchId | 0 | 0 | **PASS** |
| Distinct ticket CompanyId | 1 (=1094) | 1094 | **PASS** |

**Group 1 tickets (exactly 3):**

| Id | TicketNumber | AssigneeCode | SupportGroupId | BranchId | CompanyId |
| ---: | :--- | :--- | ---: | ---: | ---: |
| 65 | IR26110018 | AHO523 | 1 | 6 | 1094 |
| 92 | IR26120009 | NULL | 1 | 6 | 1094 |
| 93 | IR26120010 | AHO523 | 1 | 6 | 1094 |

**Orphan-unassigned IDs (32):**  
`6–12, 14–18, 23, 51, 52, 72, 74–86, 90, 91, 94`.

F1.3 apply/rollback scripts do **not** rewrite tickets. This pass performed **no writes**. Historical orphan-unassigned records remain intact and are not being rewritten. **PASS**.

## 7. Approved fingerprint reconfirmation

| DECLARE / baseline value | Live value | Result |
| :--- | :--- | :---: |
| `@ExpectedMappingCount = 8` | 8 | **PASS** |
| `@ExpectedActiveBranchDefaultCount = 2` | 2 | **PASS** |
| `@ExpectedGroupCount = 2` | 2 | **PASS** |
| `@ExpectedGroupMappingCount = 1` | 1 | **PASS** |
| `@ExpectedCompanyId = 1094` | 1094 | **PASS** |
| `@ExpectedGroup1Id = 1` / `@ExpectedGroup2Id = 2` | 1 / 2 | **PASS** |
| `@ExpectedServerCategoryId = 6` / `@ExpectedServerMappingId = 1` | 6 / 1 | **PASS** |
| `@ExpectedBranchDefaultId1 = 1` / `B0704` | Id 1 / B0704 | **PASS** |
| `@ExpectedBranchDefaultId2 = 4` / `AHO085` | Id 4 / AHO085 | **PASS** |
| Ticket fingerprint 91 / 58 / 1 / 32 | 91 / 58 / 1 / 32 | **PASS** |

**Conclusion:** database has **not** materially drifted versus the 04-Dec / prior F2 fingerprint. Migration DECLAREs remain valid; no refresh required for this cutover window.

## 8. Partial migration markers / configuration drift

| Object pattern | Observed | Result |
| :--- | :--- | :---: |
| `itsm._bak_*_20261204` (four tables) | **ABSENT** (0 of 4) | **PASS** |
| Any `itsm._bak_%` / `_migmeta_%` / `_rb_%` | **ABSENT** (0 tables) | **PASS** |
| `itsm._migmeta_run_20261204` | absent | **PASS** |
| `itsm._migmeta_supportmapping_company_20261204` | absent | **PASS** |
| `itsm._migmeta_ticket_routing_20261204` | absent | **PASS** |
| `itsm._rb_*_20261204` | absent | **PASS** |
| EF `CompanyWideCategoryRouting` history | 0 rows | **PASS** |
| Unexpected Phase E columns / partial schema | none | **PASS** |

Nine `__MigrationHistory` rows present (through `AddResolutionAttachmentPurpose`). DBA-only path remains correct — do **not** run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on this database and do **not** fabricate history rows.

## 9. F1.3 apply script parameters and maintenance requirements

| Item | Status | Evidence |
| :--- | :---: | :--- |
| Script identity | **PASS** | Header: Phase F1.3 corrective; target `appsuat.anmolindustries.com`; baseline HEAD `7838468…` |
| Server/DB parameters ship as refuse defaults | **PASS** | `@ExpectedServerName` / `@ExpectedDatabaseName` = `REPLACE_ME`; binary compare to `@@SERVERNAME` / `DB_NAME()` |
| Maintenance gate | **PASS** (script requirement recorded) | `@ConfirmMaintenanceWindow` defaults to `0`; must be set to `1` only in approved quiet window |
| Single-batch / no `GO` / one txn | **PASS** (static) | Header + prior F1.3 hardening report |
| Explicit non-goals | **PASS** | No HOD/company-default create; no Group 2 change; no ticket/approval/audit rewrite |
| Appsuat migration mechanism | **PASS** | DBA SQL only; EF excluded |

Required operator settings immediately before apply:

```sql
DECLARE @ExpectedServerName SYSNAME = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabaseName SYSNAME = N'AnmolDristiDev';
DECLARE @ConfirmMaintenanceWindow BIT = 1;  -- only inside approved window
```

This reconciliation does **not** claim that the maintenance window is open, that IIS writers are stopped, or that a DBA platform backup exists.

## 10. Check register summary

| # | Check | Result |
| ---: | :--- | :---: |
| 1 | Repository branch / HEAD / WT preservation | **PASS** |
| 2 | Server + database identity | **PASS** |
| 3 | Schema still pure baseline (Phase E absent) | **PASS** |
| 4 | Four backup-source tables reconcile to fingerprint | **PASS** |
| 5 | Indexes / FKs / relevant columns baseline | **PASS** |
| 6 | Ticket routing + 32 orphans intact (no rewrite) | **PASS** |
| 7 | Approved fingerprint DECLAREs match live DB | **PASS** |
| 8 | No partial migration markers / unexpected drift | **PASS** |
| 9 | F1.3 server/DB/maintenance parameters documented | **PASS** |
| — | DBA platform backup / restore confirmation | **BLOCKED** (operator-owned; not evidenced here) |
| — | Maintenance window / IIS quiet confirmation | **BLOCKED** (operator-owned; not evidenced here) |

## 11. Recommendation

### GO — proceed to DBA backup and apply stage

Database evidence supports handing cutover to the DBA execution gate:

1. Identity matches `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`.
2. Live fingerprint matches approved F1.3 DECLAREs with **zero** deltas.
3. Schema is pure baseline; path A (fresh apply) is correct; no partial Phase E debris.
4. Historical ticket routing and the 32 orphan-unassigned records are intact; scripts do not rewrite them.
5. F1.3 operator parameters and maintenance-window requirement are confirmed against the script.

**Still required before script execution (DBA/operator-owned, not claimed by this pass):**

1. DBA full backup of `AnmolDristiDev` and DBA confirmation of restore path.
2. Approved maintenance / quiet window; stop appsuat IIS writers.
3. Set `@ExpectedServerName`, `@ExpectedDatabaseName`, and `@ConfirmMaintenanceWindow=1`.
4. Run `itsm_company_wide_category_routing.sql` in one session; then post-migration verification (`03-post-migration-verification.md`).

**Not authorized by this document:** IIS application deployment, EF `Update-Database`, production access, or any claim that platform backup/recovery is already ready.
