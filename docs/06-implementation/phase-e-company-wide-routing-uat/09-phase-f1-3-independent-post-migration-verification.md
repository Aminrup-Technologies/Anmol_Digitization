# Phase E / F1.3 — Independent Post-Migration Verification

| | |
| :--- | :--- |
| **Verdict** | **CONDITIONAL** — all mandatory schema, index, routing, ticket-routing, and migration-artefact checks **PASS** on live UAT; approval/audit rewrite absence and IIS stop state are **NOT VERIFIED** (no pre-apply fingerprint / no IIS probe). No deployment GO. |
| **Observed at (UTC)** | `2026-12-04T07:27:33.750Z` |
| **Target site** | `https://appsuat.anmolindustries.com` (IIS site `qaqcuat` / pool `qaqcuat` — not started by this pass) |
| **Read path** | `user-AnmolDristi-UAT-Reader` (SELECT-only MCP) |
| **Writes / apply / rollback / EF / IIS** | **None performed** |
| **Platform backup** | DBA-reported path quoted only; file contents / restore path **not** re-validated by this agent |

Primary checklist: `docs/06-implementation/phase-e-company-wide-routing-uat/03-post-migration-verification.md`.

## 1. Repository and artefact identity (actual)

| Field | Actual value |
| :--- | :--- |
| Branch | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| HEAD | `783846816e7c4b8617c743f97be82e576ab73843` |
| Working tree | Pre-existing Phase D/E ITSM BLL/UI/entity modifications + `AnmolDristi/Web.config` still modified; F1.3 SQL + phase-e docs untracked/present. **Not** staged/committed/reset/stashed/cleaned by this pass. |

### Authoritative artefacts inspected (working-tree versions)

| Artefact | Size (bytes) | LastWriteTime (local) | SHA-256 |
| :--- | ---: | :--- | :--- |
| `AnmolDristi/Database/itsm_company_wide_category_routing.sql` | 78,650 | 04-12-2026 12:16:25 | `6D23FDC32E086155F5217B3219D42F1B3A2BF68B5B5606EEC4955ABD3A535C3E` |
| `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` | 75,113 | 04-12-2026 12:16:24 | `A722896A2488EAAB61A1840E7788D9D7ED0874012E8BE5B9A4BAAFE7BFB6133F` |
| `docs/.../03-post-migration-verification.md` | 2,085 | 04-12-2026 10:45:43 | `0D2719B83F76A6EF6961069D336348DC297EDD21FEAB75B9834BB042FEBC4BCC` |
| `docs/.../06-phase-f1-sql-hardening-report.md` | 15,010 | 04-12-2026 12:16:34 | `6A925497B47ED3009DEE6B3542CBBDF39BF3B02829C815C72F051F6D6218C78F` |
| `docs/.../07-ir-sr-uat-deployment-readiness.md` | 11,533 | 04-12-2026 12:27:24 | `FD953F4F1A668FDF73345764BC423D73EAFDA71F0D1C51A2C43C080506F38772` |

Apply script header: `When: 2026-12-04 (Phase F1.3 corrective)`. Both SQL files remain **untracked**.

## 2. Database identity

| Check | Expected | Observed | Result |
| :--- | :--- | :--- | :---: |
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` | `MUMANMOAPP01\SQLEXPRESS` | **PASS** |
| `DB_NAME()` | `AnmolDristiDev` | `AnmolDristiDev` | **PASS** |
| Environment | UAT / appsuat | UAT reader on this instance/db | **PASS** |
| Engine | SQL Server 2019 Express | 15.0.2000.5 Express | **PASS** |

## 3. Schema

| Check | Observed | Result |
| :--- | :--- | :---: |
| `MST_SupportMapping.CompanyId` exists, `int`, NOT NULL | Yes (`IS_NULLABLE=NO`) | **PASS** |
| `MST_SupportGroup.IsCompanyDefault` exists, `bit`, NOT NULL, default `((0))` | Yes | **PASS** |
| `MST_SupportGroupMapping.ItemId` exists, `int`, nullable | Yes | **PASS** |
| Mapping / Group / GroupMapping `CreatedByCode` / `ModifiedByCode` | Present, nullable nvarchar(50) | **PASS** |
| `BranchId` nullable on Mapping / Group / GroupMapping | All three `IS_NULLABLE=YES` | **PASS** |
| GroupMapping `ItemId` → `itsm.MST_Item.Id` FK | `FK_itsm.MST_SupportGroupMapping_itsm.MST_Item_ItemId` present | **PASS** |
| Mapping Branch / agent / taxonomy FKs retained | Present | **PASS** |
| Unexpected Phase E columns beyond script | None observed on the three routing tables | **PASS** |

Table metadata `MODIFIED_DATE` on Mapping/Group/GroupMapping ≈ `2026-12-04T12:52:41Z` (local apply window), consistent with reported 04-Dec-2026 execution.

## 4. Indexes

| Index | Unique | Filter (live) | Result |
| :--- | :---: | :--- | :---: |
| `UIX_MST_SupportMapping_ActiveParent` | Y | `([IsActive]=(1) AND [SubCategoryId] IS NULL AND [ItemId] IS NULL AND [CategoryId] IS NOT NULL)` | **PASS** |
| `UIX_MST_SupportMapping_ActiveCategory` | Y | `([IsActive]=(1) AND [SubCategoryId] IS NOT NULL AND [ItemId] IS NULL)` | **PASS** |
| `UIX_MST_SupportMapping_ActiveItem` | Y | `([IsActive]=(1) AND [ItemId] IS NOT NULL)` | **PASS** |
| `IX_MST_SupportMapping_Company` | N | none | **PASS** |
| `UIX_MST_SupportGroup_OneActiveCompanyDefault` | Y | `([IsActive]=(1) AND [IsCompanyDefault]=(1))` | **PASS** |
| `IX_MST_SupportGroup_Company` | N | none | **PASS** |
| `UIX_MST_SupportGroupMapping_ActiveParent` | Y | `([IsActive]=(1) AND [SubCategoryId] IS NULL AND [ItemId] IS NULL)` | **PASS** |
| `UIX_MST_SupportGroupMapping_ActiveCategory` | Y | `([IsActive]=(1) AND [SubCategoryId] IS NOT NULL AND [ItemId] IS NULL)` | **PASS** |
| `UIX_MST_SupportGroupMapping_ActiveItem` | Y | `([IsActive]=(1) AND [ItemId] IS NOT NULL)` | **PASS** |
| `IX_MST_SupportGroupMapping_Company` | N | none | **PASS** |
| `IX_ItemId` on GroupMapping | N | none | **PASS** |
| Legacy `IX_MST_SupportGroup_Company_Branch` | — | **absent** | **PASS** |
| Legacy `IX_MST_SupportGroupMapping_Company_Branch` | — | **absent** | **PASS** |

Live filters match apply script DDL at lines 1292–1310 of `itsm_company_wide_category_routing.sql`. Keys match `@IdxExpect` (CompanyId-first Parent/Category/Item shapes). No disabled Phase E indexes. Pre-existing `Tickets.IX_ItemId` is unrelated baseline.

## 5. Routing configuration

| Check | Observed | Result |
| :--- | :--- | :---: |
| Id 1 / B0704 branch-default inactive | `IsBranchDefault=1`, `IsActive=0`, `CompanyId=1094`, `BranchId=4` | **PASS** |
| Id 4 / AHO085 branch-default inactive | `IsBranchDefault=1`, `IsActive=0`, `CompanyId=1094`, `BranchId=6` | **PASS** |
| Active branch defaults remaining | `0` | **PASS** |
| Ids 5–10 active taxonomy mappings | All six `IsActive=1`, `CompanyId=1094`, agents AHO004/AHO523/AHO526/BS636/AHO489/AHS1767 | **PASS** |
| CompanyId matches agent `MST_UserMaster.CompanyId` | Mismatch count `0` | **PASS** |
| NULL `CompanyId` on mappings | `0` | **PASS** |
| B0704 / AHO085 employee accounts still Active | Both Active, CompanyId 1094 | **PASS** |
| Group 1 Local UAT Gap R6 Group | Active, CompanyId 1094, `IsCompanyDefault=0` | **PASS** |
| Group 2 Pan India Infra Team | Inactive, CompanyId 1094, `IsCompanyDefault=0` | **PASS** |
| Server CategoryId 6 → SupportGroupId 1 | Mapping Id 1: Cat 6, Group 1, Active, ItemId NULL | **PASS** |
| Active company-default groups (`IsCompanyDefault=1`) | `0` rows; any flag = `0` | **PASS** |
| Members unchanged | Group1 AHO523 TL; Group2 AHO085 non-TL | **PASS** |

Backup evidence that deactivation was migration-driven: `_bak_SupportMapping_20261204` still has Id 1/4 with `IsActive=1`.

## 6. Ticket preservation

| Metric | Pre-apply fingerprint (F2 / DECLAREs) | Live now | Result |
| :--- | ---: | ---: | :---: |
| Tickets | 91 | 91 | **PASS** |
| Assigned | 58 | 58 | **PASS** |
| Group-unassigned | 1 | 1 | **PASS** |
| Orphan unassigned | 32 | 32 | **PASS** |

**Group 1 tickets (unchanged):**

| Id | TicketNumber | AssigneeCode | SupportGroupId | BranchId | CompanyId |
| ---: | :--- | :--- | ---: | ---: | ---: |
| 65 | IR26110018 | AHO523 | 1 | 6 | 1094 |
| 92 | IR26120009 | NULL | 1 | 6 | 1094 |
| 93 | IR26120010 | AHO523 | 1 | 6 | 1094 |

**Ticket routing snap vs live** (`itsm._migmeta_ticket_routing_20261204`):

| SnapRows | SnapOnly | LiveOnly | Divergent |
| ---: | ---: | ---: | ---: |
| 91 | 0 | 0 | 0 |

→ Historical ticket routing fields were **not** rewritten by the migration. **PASS**.

| Check | Result | Evidence |
| :--- | :---: | :--- |
| Ticket rewrite absence | **PASS** | Exact snap match above |
| Approval rewrite absence | **NOT VERIFIED** | Live `TicketApprovals` count = 53; **no** pre-apply approval fingerprint in migmeta |
| Audit rewrite absence | **NOT VERIFIED** | Live `TicketAuditLog` count = 228; **no** pre-apply audit fingerprint in migmeta |

Script header states approvals/audits are not rewritten; this pass did not write. Absence of rewrite for approvals/audits is therefore **not** fingerprint-proven.

## 7. Migration history (EF)

| Check | Observed | Result |
| :--- | :--- | :---: |
| `itsm.__MigrationHistory` row count | 9 | **PASS** (unchanged set) |
| `%CompanyWide%` rows | `0` | **PASS** |
| `dbo.__MigrationHistory` | Object absent | **PASS** |
| EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` | **Not run** by this pass | **PASS** |
| Fabricated history rows | **None** | **PASS** |

DBA-only path remains correct; do not insert a CompanyWide history row.

## 8. Migration metadata and rollback readiness

| Object | Observed | Result |
| :--- | :--- | :---: |
| `itsm._bak_SupportMapping_20261204` | Present, 8 rows (= live count) | **PASS** |
| `itsm._bak_SupportGroup_20261204` | Present, 2 rows | **PASS** |
| `itsm._bak_SupportGroupMapping_20261204` | Present, 1 row | **PASS** |
| `itsm._bak_SupportGroupMember_20261204` | Present, 2 rows | **PASS** |
| `itsm._migmeta_run_20261204` | 1 row; see below | **PASS** |
| `itsm._migmeta_supportmapping_company_20261204` | Present; 8 rows; 0 divergent vs live | **PASS** |
| `itsm._migmeta_ticket_routing_20261204` | Present; 91 rows; 0 divergent | **PASS** |
| `itsm._migmeta_indexes_20261204` | Present | **PASS** |
| `itsm._migmeta_fks_20261204` | Present | **PASS** |
| `itsm._rb_*` holding tables | **Absent** (rollback not executed) | **PASS** |
| Unexpected bak/migmeta/rb objects | Only the nine expected artefacts listed | **PASS** |

`_migmeta_run_20261204` evidence:

| Field | Value |
| :--- | :--- |
| DbName | `AnmolDristiDev` |
| StartedAtUtc | `2026-12-04T07:22:40.921Z` |
| BackupReused | `false` (fresh `_bak_*`) |
| Mapping/Group/GroupMapping/Ticket counts | 8 / 2 / 1 / 91 |
| Notes | `Phase F1.1 apply begin; server=MUMANMOAPP01\SQLEXPRESS; actor=DBA-CWR-20261204; backups=fresh` |

Aligns with reported `WasAlreadyApplied=0` / `CommittedByThisRun=1` (fresh apply). Rollback script was **not** executed.

DBA-reported full backup `D:\anmoldb\Backups\AnmolDristiDev_04Dec26.bak` with `RESTORE VERIFYONLY WITH CHECKSUM` passed: **quoted operator report only** — file existence/checksum **NOT VERIFIED** by this agent. No test restore was reported.

## 9. Deployment readiness (no deploy)

| Check | Observed | Result |
| :--- | :--- | :---: |
| Release `AnmolDristi\bin\AnmolDristi.dll` SHA-256 | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` | **PASS** |
| Matches `07-ir-sr-uat-deployment-readiness.md` approved hash | Yes | **PASS** |
| IIS site/pool stop confirmed | Not probed (must remain stopped per operator instruction) | **NOT VERIFIED** |
| Application smoke (CategoryConfig / create IR/SR) | Requires deploy + IIS start; out of scope | **NOT VERIFIED** |
| Deploy / start / publish | **Not performed** | Confirmed |

## 10. Discrepancies (script / checklist / live)

| Item | Notes |
| :--- | :--- |
| Checklist vs live | No material discrepancy on schema/data checklist items; all observed PASS. |
| Script vs live indexes | Filters and keys match F1.3 DDL. |
| EF history | Intentionally empty for CompanyWide (DBA path); not a defect. |
| Approval/audit | Checklist §5 asks for rewrite absence; migmeta only covers ticket routing → gap documented as NOT VERIFIED. |
| App smoke section of `03-…` | Deferred until authorised deploy; correctly not marked PASS. |

## 11. Actions explicitly not performed

- No DDL / DML / apply / rollback / repair / cleanup.
- No EF `Update-Database`.
- No Git stage / commit / push / reset / stash / clean.
- No overwrite of existing reports (this file is new: `09-…`).
- No IIS start/stop; no production access.
- Working-tree Phase D/E modifications and `Web.config` preserved.

## 12. Final verdict

### CONDITIONAL

**Database migration outcome is verified successful** for F1.3 company-wide routing on `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev`:

- Phase E schema, indexes, FKs, and routing data match the approved apply script and post-migration checklist.
- Branch defaults deactivated; six taxonomy mappings promoted; Group 1/2 and Server→Group1 preserved; no company-default invented.
- Ticket routing snap proves historical tickets were not rewritten.
- `_bak_*` + `_migmeta_*` artefacts are complete and consistent for rollback readiness (rollback itself not run).

**Held back from PASS** solely because:

1. Approval and audit rewrite absence lack pre-apply fingerprints (**NOT VERIFIED**).
2. IIS `qaqcuat` stop state was not independently probed (**NOT VERIFIED**).
3. Application smoke and deployment remain out of scope until authorised.

**Next authorised steps (operator):** confirm IIS remains stopped → publish matching Release DLL → start pool only when ready → execute IR/SR UAT register. Do not run EF migration. Do not invent `__MigrationHistory` rows.
