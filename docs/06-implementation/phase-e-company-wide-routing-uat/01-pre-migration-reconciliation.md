# Pre-migration reconciliation (read-only)

| | |
| :--- | :--- |
| **Environment** | AnmolDristi UAT → `appsuat.anmolindustries.com` |
| **Reference snapshot** | 04-Dec-2026 (Phase D/E MCP reads) |
| **Baseline commit** | `783846816e7c4b8617c743f97be82e576ab73843` |
| **Nature** | Observed snapshot — **not** a substitute for a fresh pre-cutover check |
| **Phase F1.1** | Apply/rollback scripts corrected; still **not executed** |

## Fresh pre-cutover checklist (operator — run immediately before apply)

Do **not** treat the 04-Dec snapshot as live truth. Re-run these read-only checks on the authorised UAT database and compare to the declared fingerprint parameters in `itsm_company_wide_category_routing.sql`.

1. **Target identity** — record `SELECT @@SERVERNAME, DB_NAME();` and set **both** `@ExpectedServerName` and `@ExpectedDatabaseName` (never leave `REPLACE_ME`).
2. **Maintenance window** — set `@ConfirmMaintenanceWindow = 1` only inside the approved quiet window.
3. **Mapping counts** — `SELECT COUNT(*) FROM itsm.MST_SupportMapping;` (snapshot expected **8**).
4. **CompanyId / agent eligibility** — every mapping joins to exactly one `MST_UserMaster`; agent Active; `CompanyId` not null.
5. **Duplicate agent nodes** — zero duplicate active `(employee.CompanyId, CategoryId, SubCategoryId, ItemId)` for non-branch-default rows.
6. **Branch defaults** — exactly two active: Id **1 / B0704**, Id **4 / AHO085**.
7. **Groups** — count **2**; Group **1** active CompanyId **1094**; Group **2** inactive CompanyId **1094**.
8. **Membership** — Group 1: AHO523 active TL; Group 2: AHO085 active non-TL (unchanged). Script now backs up `MST_SupportGroupMember`.
9. **Group mappings** — count **1**; Id **1** Server parent CategoryId **6** → Group **1**, active, CompanyId **1094**.
10. **Group 1 tickets** — IR26110018 / IR26120009 / IR26120010 (or current equivalents) still reference SupportGroupId **1**; record AssigneeCode/BranchId/CompanyId.
11. **Ticket totals** — snapshot had Total **91**, Assigned **58**, Group-unassigned **1**, Orphan **32**; re-measure and note deltas.
12. **Existing backup tables** — all four `itsm._bak_*_20261204` must be absent **or** all four present and content-equal to live; partial sets are refused.
13. **EF migration history** — `SELECT * FROM itsm.__MigrationHistory WHERE MigrationId LIKE N'%CompanyWide%';` must be empty for the DBA path. Do not insert rows.

If any fingerprint count differs from script parameters, **update the DECLARE constants** in the apply script after owner acknowledgement, or stop.

## Snapshot reference (04-Dec-2026 — quoted record)

### MST_SupportMapping (8 active rows)

| Id | Disposition |
| ---: | :--- |
| 1 B0704 BranchDefault | **R-2 deactivate** |
| 4 AHO085 BranchDefault | **R-2 deactivate** |
| 5–10 taxonomy | **R-3 promote** CompanyId from employee (1094) |
| 10 Storage/NAS/New Shared Storage → AHS1767 | IR UAT target |

### Groups / mappings / tickets

| Object | Snapshot |
| :--- | :--- |
| Group 1 Local UAT Gap R6 | Active, CompanyId 1094, 3 tickets — **retain** |
| Group 2 Pan India Infra Team | Inactive — **untouched** |
| Group mapping 1 | Server (6) → Group 1 — **interim retain** |
| Company default | None — **do not create** |
| Orphan tickets | 32 — **do not mass-fix** |

## Approved cutover path (Phase F1.1)

1. Fresh checklist above + full DB backup.
2. Set `@ExpectedServerName`, `@ExpectedDatabaseName`, and `@ConfirmMaintenanceWindow = 1`.
3. Run **only** `AnmolDristi/Database/itsm_company_wide_category_routing.sql` (single batch, transactional).
4. Deploy Phase E application build.
5. Do **not** run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on this database.
6. Do **not** fabricate `__MigrationHistory` rows.
7. Keep `_bak_*`, `_migmeta_*`, and (after any rollback) `_rb_*` until UAT acceptance.
