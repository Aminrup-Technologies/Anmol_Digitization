# ITSM Phase E — Company-Wide Routing UAT Package

| | |
| :--- | :--- |
| **Status** | Implementation + F1.2 SQL artefacts ready; **UAT cutover not executed by agent** |
| **Branch** | `cursor/itsm-phase1b-controlled-uat-consolidated` |
| **HEAD (pre/post implementation; no commit)** | `783846816e7c4b8617c743f97be82e576ab73843` |
| **Target site** | `appsuat.anmolindustries.com` |
| **Design** | `docs/itsm_company_wide_category_routing_design.md` (R-1…R-6 owner-confirmed) |
| **Release DLL** | `AnmolDristi\bin\AnmolDristi.dll` |
| **SHA-256** | `14BF69C3C1A72D4765904C084E2ABEE1A793BE030F98366ACEFC9E611D987D5D` |
| **DLL size / stamped** | Final Release rebuild after admin coexistence fix (04-Dec-2026) |
| **Build** | Release, MSBuild VS 18 BuildTools + `VSToolsPath` v14.0 WebApplication targets |
| **F2 verdict** | CONDITIONAL GO — see `07-phase-f2-pre-cutover-verification.md` (operator gates still pending) |

## Authorisation boundary (this package)

| Action | Authorised? |
| :--- | :---: |
| Application / SQL artefact preparation | Yes |
| Database writes / migration execution | **No** |
| IIS / site deployment | **No** |
| Live UAT ticket creation by agent | **No** |
| Production access | **No** |
| Pan India Group ID 2 changes | **No** |
| IT HOD queue create/activate | **No** (roster outstanding) |

## Operator cutover sequence (controlled UAT)

1. Confirm UAT backup / maintenance window and named-environment authorisation.
2. Take fresh DB backup of AnmolDristi UAT (in addition to script `_bak_*` tables).
3. Apply **only** `AnmolDristi/Database/itsm_company_wide_category_routing.sql` (set `@ExpectedServerName`, `@ExpectedDatabaseName`, `@ConfirmMaintenanceWindow=1`).  
   **Do not** run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on this database. **Do not** fabricate `__MigrationHistory` rows.
4. Run post-apply checks in `03-post-migration-verification.md`.
5. Deploy the Release build whose DLL SHA-256 matches this pack to `appsuat.anmolindustries.com` (operator-owned IIS publish; do not retarget `Web.config` connection strings in-repo).
6. Execute IR/SR/ROUTE cases in `04-uat-test-register.md` and record results in `05-evidence-register.csv`.
7. Keep `_bak_*_20261204` / `_migmeta_*` until UAT acceptance. Rollback: `itsm_company_wide_category_routing_ROLLBACK.sql` (F1.2 parks ADDED/MODIFIED config into `_rb_*` before restore; baseline-compatible schema by default) + redeploy prior build.

## Final routing behaviour

`Eligible Category Agent → Eligible Support Group → Company IT HOD Queue (IsCompanyDefault=1) → Fail Create`

- No requester `BranchId` in routing.
- Agent precedence is global across the hierarchy.
- Cross-branch same-company allowed; cross-company denied.
- No orphan ticket insert when unroutable.

## Explicit blockers

1. IT HOD identity / Team Leader / membership roster — company default queue not configured.
2. Company-default fallback acceptance cannot be claimed until (1) is done.
3. Live peer-reassignment UAT **BLOCKED** — Group 1 has only AHO523; do not add members without approved roster change (automated rule tests cover reassign).
4. Pan India Infra Team activation / Network+Server Infrastructure group mapping — separate approval.
5. CR functional UAT out of scope for this cycle (shared resolver covered by automated tests).
6. F2 operator gates still pending: maintenance window, IIS app-pool procedure, DBA platform backup/recovery confirmation.
