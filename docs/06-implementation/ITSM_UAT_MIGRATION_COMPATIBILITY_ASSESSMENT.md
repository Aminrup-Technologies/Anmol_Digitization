# ITSM — UAT Migration History and Runtime Compatibility Assessment

| Field | Value |
|---|---|
| Assessment date | 2026-12-10 |
| Mode | Read-only. No SQL writes, no schema changes, no EF6 migration execution, no source edits except this document, no commit or push. |
| Database | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` |
| Reference database | `AnmolDristi_ITSM_FinalVal_20261210` on the same instance |
| Prior report | `docs/06-implementation/ITSM_POST_SCHEMA_COMPARE_VERIFICATION.md` |
| Repository / HEAD | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` / `cursor/itsm-phase1b-controlled-uat-consolidated` / `fe20e9c72979f21e00d651a767b607b89dbaffc3` |
| LIVE catalog | Not queried. `AnmolDristi` user tables were not read. |
| Verdict | **PASS WITH CONDITIONS** |

The two conditions from the schema-compare verification are explained below. They were not “fixed” in either database. No `__MigrationHistory` row was inserted, updated, or deleted, and neither foreign key was renamed.

---

## 1. Findings

1. On `AnmolDristiDev`, Phase E columns and constraints are present and `202612041200000_CompanyWideCategoryRouting` is absent from `itsm.__MigrationHistory`. That absence is what the approved DBA script requires. The latest history model is still the pre–Phase E snapshot of `202611271610000_AddResolutionAttachmentPurpose`.
2. The current application source does not read `__MigrationHistory` and does not run migrations at startup. ITSM reads and writes use entity columns, which are already on the database. Safety does not rest only on the null initializer: there is also no `MigrateDatabaseToLatestVersion`, `AutomaticMigrationsEnabled` is false, `Web.config` has no database initializer, and no ITSM class queries the history table.
3. That is not a license to turn the default initializer back on or to run `Update-Database`. The default EF6 initializer compares the current Code First model with the **last** history blob, not with the physical tables. On this database that blob does not contain `IsCompanyDefault`. That is the DEF-001 failure, and it is still true of the stored blob.
4. `AnmolDristi_ITSM_FinalVal_20261210` was restored from a backup whose `msdb` source database name is `AnmolDristi` (backup start `2026-12-09T23:32:12.000Z`, restore `2026-12-10T07:53:58.787Z`). Its history then received a real Phase E model blob (14,364 gzip bytes) that **does** contain `IsCompanyDefault`. That blob is not the committed migration resource, and it is not the empty `0x` marker in the unapproved LIVE history script.
5. The two `MST_SupportMapping.BranchId` foreign keys are the same relationship. Only the name and the create timestamp differ.

---

## 2. Migration-history comparison

Context key on every row in both databases: `AnmolDristi.ITSM.DAL.Migrations.Configuration`. Product version: `6.4.4`.

Eight migration ids are in both databases and their `Model` blobs are byte-identical (same `DATALENGTH` and same SHA-256). The two ids under investigation are not shared.

| MigrationId | `AnmolDristiDev` | FinalVal | Model evidence |
|---|---|---|---|
| `202608120550515_InitialItsmSchema` through `202608240451107_AddApprovalConfiguration` | Present | Present, same hash as Dev | Real gzip snapshots, 8,665–9,369 bytes |
| `202611260458188_AddCatalogDisplayOrder` | Present. 9,367 bytes. SHA-256 `580E6F1673AFF041F69357711B59901F9F935E57A2CCBD159E2B051A7F59B3C8` | **Absent** | Dev blob matches the untracked `.resx` Target exactly. Decompressed EDMX has `SortOrder` and does **not** have `IsCompanyDefault`, `AttachmentPurpose`, or `MST_SupportGroup` |
| `202611261430000_AddSupportGroups` | Present, 10,627 bytes | Same hash | Shared |
| `202611262145000_AddSlaTatMonitoring` | Present, 14,132 bytes | Same hash | Shared |
| `202611271610000_AddResolutionAttachmentPurpose` | Present. 14,169 bytes. SHA-256 `AEADC7131AFF38C6EB1317821C1E7281F4C07105CDAA49070260C8E3E4AA7817` | Same hash | This is Dev’s **latest** row |
| `202612041200000_CompanyWideCategoryRouting` | **Absent** | Present. 14,364 bytes. SHA-256 `C895F8691DE8CC585AF62F99EB258F42249C527575C0E1A4965498824FA1030C` | FinalVal’s latest row. Decompressed EDMX **contains** `IsCompanyDefault`, `CreatedByCode`, `AttachmentPurpose`, `SortOrder`, and `MST_SupportGroup`. It does **not** match the committed `.resx` |

### 2.1 Why Phase E is on UAT without a history row

`AnmolDristi/Database/itsm_company_wide_category_routing.sql` is the approved path for that change. Its header says:

- Run this script only.
- Do not run EF `Update-Database` for `202612041200000_CompanyWideCategoryRouting` on the same database.
- Do not fabricate `itsm.__MigrationHistory` rows.

The post-commit section prints that guidance. It does not insert a row. The Dev foreign key `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` was created `2026-12-04T12:52:41.093Z`, which is the canonical constraint name from that script (line 1212). The missing history row is the expected result of that method, not a failed insert.

The EF migration class exists and is compiled (`AnmolDristi.csproj` includes the `.cs`, `.Designer.cs`, and `.resx`). Its `Up()` adds the Phase E columns with `AddColumn`, which is not idempotent. The designer states that the `.resx` Target is still the model from `AddResolutionAttachmentPurpose`, and that the migration has not been applied. That comment was re-checked: the Phase E Target and the resolution Target are the same string. Decoded gzip is 14,169 bytes, SHA-256 `AEADC7131AFF38C6EB1317821C1E7281F4C07105CDAA49070260C8E3E4AA7817`, and the EDMX does not contain `IsCompanyDefault`. That is the same blob stored on Dev as the resolution history row.

So the repository migration resource is a placeholder. It is not a Phase E model, and it was not written to Dev under the Phase E id.

### 2.2 Why FinalVal’s history is different

`msdb.dbo.restorehistory` joined to `msdb.dbo.backupset` records:

| Destination | Restore time returned by the reader | Backup source database name | Backup start |
|---|---|---|---|
| `AnmolDristi_ITSM_FinalVal_20261210` | `2026-12-10T07:53:58.787Z` | `AnmolDristi` | `2026-12-09T23:32:12.000Z` |
| `AnmolDristi_ITSM_Validation` | `2026-12-09T23:43:11.463Z` | `AnmolDristi` | same backup start |
| `AnmolDristiDev` (latest) | `2026-03-26T15:48:18.580Z` | `AnmolDristi` | `2026-03-25T15:32:31.000Z` |

FinalVal therefore did not start from today’s `AnmolDristiDev`. It started from a backup whose recorded source name is `AnmolDristi`. This assessment did not read that catalog. The eight shared history blobs match Dev, which means those snapshots were already in that backup. The catalog-display-order row was not. A later step added the Phase E history row.

That added row is a real EF gzip snapshot of 14,364 bytes, not `0x`. `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/06_MigrationHistory_LIVE.sql` would insert `0x` and only into database `AnmolDristi` after `@ConfirmApply = 1`. It did not produce this row. The FinalVal model is also not the committed placeholder (14,169 bytes, no `IsCompanyDefault`). Whatever wrote it stored a model that already includes Phase E properties. The short-named foreign key on FinalVal was created `2026-12-10T08:00:31.077Z`, after the restore, so that constraint was applied on the disposable database rather than inherited under that name.

### 2.3 `AddCatalogDisplayOrder`

| Item | Evidence |
|---|---|
| Class | `Up()` and `Down()` are empty |
| Project | Not referenced by `AnmolDristi.csproj`. The three files are untracked in the working tree and are not in HEAD |
| Dev history blob | Matches the untracked `.resx` exactly (9,367 bytes, SHA-256 `580E6F16…`) |
| Model content | `SortOrder` is in the EDMX. Support groups, attachment purpose, and `IsCompanyDefault` are not |
| Physical `SortOrder` | Present on both databases for `MST_Category`, `MST_Impact`, `MST_Item`, `MST_SubCategory`, and `MST_Urgency`. Defaults observed on Dev: `DF_itsm_MST_Category_SortOrder`, `DF_itsm_MST_Item_SortOrder`, and `DF_itsm_MST_SubCategory_SortOrder` = `((0))`. `MST_Impact` and `MST_Urgency` have the column and no default constraint. Prior column and default-name comparison found no `itsm` default-name difference versus FinalVal |

`202611262145000_AddSlaTatMonitoring.cs` says the EF model already maps `SortOrder`, that Dev may already have the columns from the catalog migration, and that its own SQL adds `SortOrder` only when `COL_LENGTH` is null, under the name `DF_R7_*`. The live defaults use the `DF_itsm_*` names, so the columns were not created by that R7 catch-up. The empty `Up()` did not create them either. The history row records that an EF snapshot was stored. It does not record a schema change.

FinalVal has the same columns without this history id. The id difference is metadata. The columns the application maps are on both databases.

### 2.4 Classification

| Difference | Classification |
|---|---|
| Phase E schema present on Dev, history id absent | **Expected** for the approved DBA script |
| Dev’s latest model blob is pre–Phase E | **Not harmless** for any EF compatibility check or `Update-Database`. **Not used** by the current startup path |
| FinalVal has a real Phase E model blob and lacks the catalog id | **Expected for a different baseline and a different history write.** Not a template to copy onto Dev |
| Catalog history id present only on Dev, `Up()` empty, files not in the project | **Harmless for current reads and writes.** A source-control and future-migrator hazard |
| Committed Phase E `.resx` Target equals the resolution snapshot | **A release hazard** if anyone treats that resource as the Phase E model |

---

## 3. Runtime implications

### 3.1 What startup actually does

| Check | Result |
|---|---|
| `AutomaticMigrationsEnabled` | `false` in `Migrations/Configuration.cs` |
| `MigrateDatabaseToLatestVersion` | Not registered. `tests/ITSM.EfInitializerTests` fails the build if `Global.asax.cs` or `ItsmDbContext.cs` registers it. That test was not re-run in this assessment |
| Initializer in code | `ItsmDbContext` static constructor calls `DisableDatabaseInitializer()`, which is `Database.SetInitializer<ItsmDbContext>(null)`. `Global.asax.cs` `Application_Start` calls the same method before the session-cleanup timer |
| `Web.config` | A search found an `entityFramework` element and found no `databaseInitializer`, no `<contexts>`, and no `MigrateDatabase`. The file was not opened and no values were printed |
| Application queries of `__MigrationHistory` | None. The only `.cs` mentions under `AnmolDristi` are comments in `Global.asax.cs` and `ItsmDbContext.cs` |
| `Configuration.Seed` | Runs only when the migrator applies migrations. A null initializer does not call `Seed` on page requests |
| Cascade | `OnModelCreating` removes `OneToManyCascadeDeleteConvention`, matching the `NO_ACTION` foreign keys measured below |

EF6’s default `CreateDatabaseIfNotExists` calls model compatibility against the **latest** `__MigrationHistory.Model` before business SQL. `docs/06-implementation/phase-e-company-wide-routing-uat/evidence-e2e-uat-20261204-134859/DEF-001-ef6-model-mismatch-diagnostic.md` recorded that exception on a DLL that contained Phase E entities and did not contain `SetInitializer`. The physical columns were already present. The check never looks at those columns.

The current source closes that path by registering a null initializer in the type initializer, so the first `ItsmDbContext` use does not run it, and `Application_Start` registers it again before request work. This assessment did not attach to IIS and did not hash the DLL loaded by the site. A deployed binary that predates `DisableDatabaseInitializer` would still throw on `AnmolDristiDev`, because the latest stored model still has no `IsCompanyDefault`.

### 3.2 Do reads and writes depend on the history rows?

No. Ticket, support-group, SLA, and attachment code maps columns and navigations. Those columns are on `AnmolDristiDev`. Nothing in the ITSM C# reads `MigrationId` or `Model`.

Inserting the missing Phase E row, or copying FinalVal’s blob onto Dev, is not required for those reads and writes. It was not done. Copying FinalVal’s blob would also be the wrong repair for the committed resource: the committed Target is still the pre–Phase E snapshot, so a later `Add-Migration` or `Update-Database` from this tree would not be using FinalVal’s model.

### 3.3 What still fails if someone runs the migrator

`Update-Database` against `AnmolDristiDev` from this project would see `CompanyWideCategoryRouting` as not applied. `Up()` starts with `AddColumn` for columns that already exist, so the batch fails. The committed Target, even if that `Up()` were changed to be idempotent, would store the pre–Phase E snapshot again. `06_MigrationHistory_LIVE.sql` would store `0x`, which is also not a current model, and that script is marked not approved and targets database `AnmolDristi`.

`90_POSTFLIGHT.sql` in the same unapproved package counts schema failures from missing columns. The history ids, including Phase E, are selected for display. They are not part of that fail counter. The canonical UAT script does not require the history id.

`AddCatalogDisplayOrder` is not in the compiled project. This assessment did not execute the migrator, so it does not claim how EF6 reports a history id that the assembly does not contain. Current pages do not load that class.

---

## 4. Foreign-key equivalence

Both constraints were read from the catalog. Neither was altered.

| Property | `AnmolDristiDev` | `AnmolDristi_ITSM_FinalVal_20261210` |
|---|---|---|
| Name | `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` | `FK_MST_SupportMapping_Branch` |
| Parent | `itsm.MST_SupportMapping (BranchId)` | `itsm.MST_SupportMapping (BranchId)` |
| Referenced | `dbo.MST_Branch (Id)` | `dbo.MST_Branch (Id)` |
| Referenced index | `key_index_id` 1 | `key_index_id` 1 |
| `is_disabled` | false | false |
| `is_not_trusted` | false | false |
| `is_not_for_replication` | false | false |
| Delete action | `0` / `NO_ACTION` | `0` / `NO_ACTION` |
| Update action | `0` / `NO_ACTION` | `0` / `NO_ACTION` |
| `is_system_named` | false | false |
| `create_date` returned by the reader | `2026-12-04T12:52:41.093Z` | `2026-12-10T08:00:31.077Z` |

The canonical script adds the long name with `WITH CHECK` and no `ON DELETE` or `ON UPDATE` clause. `05_PhaseE_SchemaOnly_LIVE.sql` adds the short name the same way, and only when no existing foreign key on that table has `BranchId` in its name. `OnModelCreating` removes cascade delete, so an EF-created foreign key is also `NO_ACTION`.

The relationships are the same. The names record which script created them. Renaming either constraint is not required for the application, and it was not done.

---

## 5. Release and deployment risks

| Risk | Why it matters | What not to do |
|---|---|---|
| Deploy a DLL that does not call `DisableDatabaseInitializer` | Dev’s latest history model has no `IsCompanyDefault`. The default initializer throws before queries, even though the columns exist | Do not treat “schema matches” as sufficient for an old binary |
| Run `Update-Database` for `CompanyWideCategoryRouting` on Dev | `AddColumn` collides with the DBA schema. The committed Target is still the resolution snapshot | The Phase E script already forbids this |
| Insert FinalVal’s history row, or the `0x` marker, into Dev to “close” the gap | Current reads do not need the row. A wrong blob does not make `CompatibleWithModel` pass. The unapproved LIVE script’s `0x` is explicitly a marker, not a snapshot | Leave Dev’s history as it is unless a later, separate decision supplies a real current-model snapshot and an idempotent migrator story |
| Treat FinalVal as the UAT history source of truth | It was restored from a backup recorded as `AnmolDristi`, then given a Phase E blob this repository’s approved script refuses to write | Do not copy history or the short foreign-key name back onto Dev |
| Compile the empty `AddCatalogDisplayOrder` into a future migrator run | `Up()` changes nothing. The columns already exist under `DF_itsm_*` names. The class is not in the csproj today | Do not assume the history id means the empty class created `SortOrder` |

---

## 6. Verdict

**PASS WITH CONDITIONS**

For the current source tree, `AnmolDristiDev` can serve ITSM reads and writes without the Phase E history row and without adopting FinalVal’s history. The missing row is the approved DBA outcome. The two foreign keys are equivalent. `SortOrder` is physically present on both databases; only the catalog history id differs, and that migration’s `Up()` is empty.

Conditions:

1. The deployed binary must be one that registers the null initializer. This assessment did not inspect the IIS worker or the site DLL.
2. Do not run `Update-Database`, and do not insert a history row, on `AnmolDristiDev`. The committed Phase E Target is the pre–Phase E snapshot. FinalVal’s 14,364-byte blob is a different model and was not produced by the approved script.
3. Do not rename or drop either `MST_SupportMapping.BranchId` foreign key. They already enforce the same `NO_ACTION` relationship.
4. This verdict is about `AnmolDristiDev` and the disposable FinalVal catalog. It is not a LIVE attestation.

### Limitations

- `Update-Database` and the EF initializer test program were not executed.
- The current Code First EDMX was not regenerated, so FinalVal’s Phase E blob was shown to contain Phase E properties and not shown to be byte-equal to today’s CLR model.
- `Web.config` was not opened. The initializer conclusion uses a content search that found no initializer registration.
- No `AnmolDristi` user table was read. The backup source name comes from `msdb` backup-set metadata.
