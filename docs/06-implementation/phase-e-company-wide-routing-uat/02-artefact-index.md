# Artefact index

| Artefact | Path |
| :--- | :--- |
| Design (R-1…R-6) | `docs/itsm_company_wide_category_routing_design.md` |
| DBA schema+data script (F1.3) | `AnmolDristi/Database/itsm_company_wide_category_routing.sql` |
| DBA rollback (F1.3) | `AnmolDristi/Database/itsm_company_wide_category_routing_ROLLBACK.sql` |
| EF6 migration (not for appsuat) | `AnmolDristi/ITSM/DAL/Migrations/202612041200000_CompanyWideCategoryRouting.cs` (+ Designer/resx) |
| Release build log | `docs/06-implementation/phase-e-company-wide-routing-build.log` |
| Release DLL | `AnmolDristi/bin/AnmolDristi.dll` |
| Pre-cutover verification (F2) | `docs/06-implementation/phase-e-company-wide-routing-uat/07-phase-f2-pre-cutover-verification.md` |
| This UAT pack | `docs/06-implementation/phase-e-company-wide-routing-uat/` |
| Formal IR/SR tester checklist | `…/evidence-phase-e-formal-ir-sr-uat-prep-20261204-191813/TESTER-CHECKLIST-IR-SR.md` |
| Owner D2/D3/D5 blocker closure | `…/evidence-phase-e-uat-blocker-closure-20261205-042724/` |

## Rollback approach (F1.2)

1. Stop / roll back the application to the prior published build (baseline behaviour at `7838468`).
2. Run `itsm_company_wide_category_routing_ROLLBACK.sql` inside the approved maintenance window (`@ExpectedServerName`, `@ExpectedDatabaseName`, `@ConfirmMaintenanceWindow=1`).
3. Script requires `_migmeta_supportmapping_company_20261204` and parks ADDED/MODIFIED SupportMapping (incl. CompanyId-only drift), SupportGroup, SupportGroupMapping, and SupportGroupMember rows into `_rb_*` **before** restoring from `_bak_*_20261204`. CompanyId is not rewritten on baseline-compatible rollback. Newly created SupportGroups still refuse until manually reviewed.
4. Tickets / approvals / audits are never rewritten; UAT ticket routing diffs stay in `_rb_PhaseE_UatTickets_20261204`.
5. Confirm branch-scoped R6 dispatch is live again before opening UAT create.

### Default schema outcome

Default (`@DropPhaseEColumns = 0`) is a **baseline-compatible** rollback:

- Restores BranchId NOT NULL, baseline indexes, and Branch foreign keys.
- Restores baseline routing data from `_bak_*`.
- Keeps Phase E-only columns unless `@DropPhaseEColumns = 1` is separately approved.

It is **not** claimed to be an exact baseline schema reconstruction when Phase E columns remain.

## Approved appsuat path (DBA SQL only)

Apply **only** `itsm_company_wide_category_routing.sql` after setting `@ExpectedServerName`, `@ExpectedDatabaseName`, and `@ConfirmMaintenanceWindow=1`.

Do **not** run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on the same database. Do **not** fabricate `itsm.__MigrationHistory` rows. App startup does not auto-migrate (`AutomaticMigrationsEnabled = false`; no `MigrateDatabaseToLatestVersion`).

The EF migration remains a mutually exclusive artefact for a future greenfield/EF-managed environment after Target refresh — **excluded** from this UAT cutover.
