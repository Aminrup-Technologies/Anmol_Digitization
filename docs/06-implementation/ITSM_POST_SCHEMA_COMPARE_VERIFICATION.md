# ITSM — Post Schema Compare Verification

| Field | Value |
|---|---|
| Inspection date | 2026-12-10 |
| Mode | Read-only. `SELECT` and catalog metadata only. No `CREATE`, `ALTER`, `DROP`, `INSERT`, `UPDATE`, or `DELETE`. No stored-procedure execution. No EF6 migration. No Schema Compare execution. No source edit except this report. No commit or push. |
| Reader | MCP namespace `user-AnmolDristi-UAT-Reader` |
| Repository | `D:\PersonalRnD\AminrupWorks\Anmol_Digitization` |
| Branch / HEAD | `cursor/itsm-phase1b-controlled-uat-consolidated` / `fe20e9c72979f21e00d651a767b607b89dbaffc3` |
| Connected database | `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` |
| Verdict | **PASS WITH CONDITIONS** |

The verdict is about `AnmolDristiDev` on this instance. It is not an attestation of `AnmolDristi`, and it is not an attestation of the AppSuat application database. Those catalogs were not inspected for schema content.

Schema Compare’s own result window was not stored in this repository. The “remaining deletion” below is the object-level difference that a name-sensitive compare of the ITSM schema still has. It was identified from catalog metadata, not by re-running Schema Compare.

---

## 1. Database identity and environment

Identity was established before the schema inventory.

| Item | Observed value |
|---|---|
| `@@SERVERNAME` | `MUMANMOAPP01\SQLEXPRESS` |
| Machine / instance | `MUMANMOAPP01` / `SQLEXPRESS` |
| Connected database | `AnmolDristiDev` |
| Edition | SQL Server 2019 Express, 15.0.2000.5 (RTM), engine edition 4 |
| Compatibility level | 140 |
| Collation | `SQL_Latin1_General_CP1_CI_AS` |
| State / recovery | `ONLINE` / `SIMPLE` |
| SQL login | `sa` (`ORIGINAL_LOGIN` = `sa`) |
| Database user | `dbo` |
| Server role | `sysadmin` = 1 |
| Database roles observed | `db_owner`, `db_datareader`, `db_datawriter` = 1 |

No password, connection-string secret, or credential value is recorded here. `AnmolDristi/Web.config` was not read.

**This connection is not the `AnmolDristi` catalog.** `sys.databases` on the same instance lists `AnmolDristi` (database_id 5) separately from `AnmolDristiDev` (database_id 7). Prior repository records identify `AnmolDristi` on this instance as the LIVE-reader target and identify `AnmolDristiDev` as Dev, not as the AppSuat database behind `appsuat.anmolindustries.com`. Those records were not re-proven by querying `AnmolDristi` tables. This inspection did not query `AnmolDristi` user tables.

Two additional databases exist on the instance and were used only as read-only comparison catalogs:

| Database | `database_id` | Created (value returned by the reader) |
|---|---|---|
| `AnmolDristi_ITSM_Validation` | 15 | 2026-12-09T23:43:11.480Z |
| `AnmolDristi_ITSM_FinalVal_20261210` | 16 | 2026-12-10T07:53:58.803Z |

`msdb.dbo.restorehistory` shows one restore into each of those two names, at the same timestamps, and one restore into `AnmolDristi` dated 2024-05-13. The latest restore into `AnmolDristiDev` is dated 2026-03-26. This session did not restore, copy, or write any database.

---

## 2. Actual database schema inventory

`itsm` on `AnmolDristiDev` contains the application tables used by `ItsmDbContext`, plus `__MigrationHistory` and nine Phase E backup / metadata tables (`_bak_*_20261204`, `_migmeta_*_20261204`).

R7 tables present: `MST_SlaCalendar`, `MST_SlaCalendarVersion`, `MST_SlaBusinessHours`, `MST_SlaCalendarHoliday`, `MST_SlaMetricDefinition`, `MST_SlaPolicy`, `MST_SlaPolicyTarget`, `MST_SlaPolicyPauseStatus`, `MST_SlaApplicability`, `MST_SlaPolicySnapshot`, `TicketSlaClock`, `TicketSlaMonitorEvent`.

Column names, types, lengths, precision, scale, and nullability of every `itsm` column are identical between `AnmolDristiDev` and `AnmolDristi_ITSM_FinalVal_20261210` (difference count = 0). `itsm` table names match (difference count = 0). `itsm` default-constraint names match (difference count = 0). `itsm` check-constraint names match (difference count = 0).

---

## 3. R6 / R7 / R8 / Phase E verification matrix

Character length for `nvarchar` is `max_length / 2`. `varchar` length is `max_length`.

| Area | Requirement | Observed on `AnmolDristiDev` | Result |
|---|---|---|---|
| R6 groups | `itsm.MST_SupportGroup` | `Id` int identity; `CompanyId` int NOT NULL; `BranchId` int NULL; `Name` nvarchar(50 characters) NOT NULL; `IsActive` bit NOT NULL; `CreatedOn` datetime NOT NULL; `ModifiedOn` datetime NULL; `CreatedByCode` / `ModifiedByCode` nvarchar(50) NULL; `IsCompanyDefault` bit NOT NULL, default `DF_MST_SupportGroup_IsCompanyDefault` = `((0))` | Present. `BranchId` nullability and `IsCompanyDefault` are the Phase E end state, not the R6 `BranchId NOT NULL` start state. |
| R6 members | `itsm.MST_SupportGroupMember` | `SupportGroupId` int NOT NULL; `EmployeeCode` varchar(50) NOT NULL; `IsTeamLeader` bit NOT NULL; `IsActive` bit NOT NULL; `CreatedOn` datetime NOT NULL; `ModifiedOn` datetime NULL | Present. Matches `SupportGroupMember` (`StringLength(50)`, non-unicode). |
| R6 member integrity | FKs and unique indexes | `FK_itsm.MST_SupportGroupMember_itsm.MST_SupportGroup_SupportGroupId`; `FK_itsm.MST_SupportGroupMember_dbo.MST_UserMaster_EmployeeCode`; `IX_SupportGroupId`; `IX_EmployeeCode`; unique `UX_MST_SupportGroupMember_Group_Employee` (not filtered); unique filtered `UIX_MST_SupportGroupMember_OneActiveLeader` on `SupportGroupId` WHERE `IsActive = 1 AND IsTeamLeader = 1` | Present. |
| R6 mappings | `itsm.MST_SupportGroupMapping` | `CompanyId` int NOT NULL; `BranchId` int NULL; `CategoryId` int NOT NULL; `SubCategoryId` int NULL; `SupportGroupId` int NOT NULL; `IsActive` bit NOT NULL; `ItemId` int NULL; `CreatedByCode` / `ModifiedByCode` nvarchar(50) NULL | Present. `ItemId` and the audit codes are Phase E. |
| R6 mapping FKs | Category, subcategory, group, item, branch | `FK_itsm.MST_SupportGroupMapping_itsm.MST_Category_CategoryId`; `..._MST_SubCategory_SubCategoryId`; `..._MST_SupportGroup_SupportGroupId`; `..._MST_Item_ItemId`; `FK_itsm.MST_SupportGroupMapping_dbo.MST_Branch_BranchId` | Present. |
| R6 tickets | `itsm.Tickets.SupportGroupId` | int NULL; index `IX_SupportGroupId`; enabled trusted FK `FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId` → `itsm.MST_SupportGroup.Id` | Present. Matches `Ticket` (`int?`). |
| R6 row counts | Data left in place | Groups 3, members 7, group mappings 2 | Read only. |
| R7 metrics | Global Response and Resolution | `MST_SlaMetricDefinition` rows where `CompanyId` is NULL: `Response` / `Response` / `IsActive` true, and `Resolution` / `Resolution` / `IsActive` true | Present. Matches `202611262145000_AddSlaTatMonitoring`. |
| R7 tenant columns | `CompanyId` | NOT NULL on `MST_SlaCalendar`, `MST_SlaPolicy`, `MST_SlaApplicability`, `MST_SlaPolicySnapshot`, `TicketSlaClock`, `TicketSlaMonitorEvent`. NULL allowed only on `MST_SlaMetricDefinition` (global seeds). | Matches the migration. Calendar version, business hours, holiday, policy target, and pause-status tables are tenant-scoped through their parent rows; they have no `CompanyId` column in the migration. |
| R7 check | Business hours | `CK_MST_SlaBusinessHours_OpenBeforeClose`: `([OpenTime]<[CloseTime])` | Present. |
| R8 column | `TicketAttachments.AttachmentPurpose` | nvarchar(20) NOT NULL | Matches `[Required]`, `[StringLength(20)]`. |
| R8 default | `DF_itsm_TicketAttachments_AttachmentPurpose` | `(N'Create')` | Present. |
| R8 check | `CK_itsm_TicketAttachments_AttachmentPurpose` | `AttachmentPurpose` in (`Resolution`, `Create`) | Present. |
| R8 index | `UX_itsm_TicketAttachments_OneResolution` | Unique, key `TicketId`, filter `([AttachmentPurpose]=N'Resolution')` | Present. Other attachment indexes: `PK_itsm.TicketAttachments` on `Id`, `IX_TicketId`, `IX_UploadedByCode`. |
| R8 other columns | Attachment shape | `FileName` nvarchar(255) NOT NULL; `FilePath` nvarchar(500) NOT NULL; `UploadedByCode` varchar(50) NOT NULL; `UploadedOn` datetime NOT NULL | Matches `TicketAttachment`. 58 attachment rows. Not modified. |
| Phase E mapping | `MST_SupportMapping` | `CompanyId` int NOT NULL; `BranchId` int NULL; `CreatedByCode` / `ModifiedByCode` nvarchar(50) NULL; `ItemId` int NULL; `SupportAgentCode` varchar(50) NOT NULL | `CompanyId` NOT NULL matches the entity `[Required] int` and `itsm_company_wide_category_routing.sql`. The EF `Up()` method adds `CompanyId` as nullable and leaves the NOT NULL finish to the DBA script. The physical column is the finished form. |
| Phase E indexes | Company and filtered unique | `IX_MST_SupportMapping_Company` (`CompanyId`); `IX_MST_SupportGroup_Company`; `IX_MST_SupportGroupMapping_Company`; plain `IX_BranchId` on the three routing tables. Filtered unique keys do not include `BranchId`: mapping parent `(CompanyId, CategoryId)` with `CategoryId IS NOT NULL`; mapping category `(CompanyId, CategoryId, SubCategoryId)`; mapping item adds `ItemId`; group-mapping parent / category / item use the same company keys; `UIX_MST_SupportGroup_OneActiveCompanyDefault` on `CompanyId` WHERE active company default. | Matches `202612041200000_CompanyWideCategoryRouting` and the DBA script. The older R6 keys that included `BranchId`, and `IX_MST_SupportGroup_Company_Branch`, are not present. That is the Phase E end state. |
| Phase E FKs | Branch relationship kept | `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` is enabled and trusted (`is_disabled` = 0, `is_not_trusted` = 0), `BranchId` → `dbo.MST_Branch.Id`. Group and group-mapping have the matching long EF/script names. | Present on this database. See §7 for the name on FinalVal. |
| Phase E rows | Left in place | Support mappings 9. Backup tables still hold 2 / 1 / 2 / 8 rows. Metadata tables hold 10 / 17 / 1 / 8 / 91 rows. | Not modified. |

`ItsmDbContext` disables the EF6 initializer (`Database.SetInitializer<ItsmDbContext>(null)`), and `AutomaticMigrationsEnabled` is not turned on. A missing `__MigrationHistory` row therefore does not, by itself, make this build throw “model has changed”.

---

## 4. RBAC verification

| RoleKey | RoleId | Permission grants | User-role rows |
|---|---|---|---|
| `ITSM_Agent` | 19 | `ITSM.Queue.View`, `ITSM.Ticket.View`, `UI.ITSM_CreateTicket.View`, `UI.ITSM_Module.View`, `UI.ITSM_TicketList.View` | 11 |
| `ITSMAdmin` | 18 | 14 keys, including `ITSM.Approval.View`, `ITSM.ApprovalConfig.Manage`, `UI.ITSM_ApprovalConfig.View`, `ITSM.CategoryConfig.Manage`, `ITSM.SlaConfig.Manage`, `ITSM.Queue.View`, `ITSM.Ticket.View`, and the ITSM UI view keys, plus `UI.Home1.View` and `UI.HomePage.View` | 3 |
| `ITSM_Manager` | 21 | none | 3 |

Approval-related grants on these three roles are only on `ITSMAdmin`: `ITSM.Approval.View`, `ITSM.ApprovalConfig.Manage`, `UI.ITSM_ApprovalConfig.View`.

`ITSM_Agent` does not have approval, SLA-manage, or category-manage keys. That matches `itsm_role_permissions.sql` and `itsm_phase1b_permissions.sql`.

**`ITSM_Manager` has no permission rows.** It does not have a blanket approval grant. Three user-role assignments point at the role, so the role is in use as an assignment target, but those assignments currently confer no ITSM permission. The deployment script `07_RBAC_CreateRoles_LIVE.sql` leaves `ITSM_Manager` uncreated unless a flag is set. The role row exists here anyway. No grant was added to it.

No role, permission, or assignment row was written by this inspection.

---

## 5. Migration-history verification

Context key on every `AnmolDristiDev` row: `AnmolDristi.ITSM.DAL.Migrations.Configuration`. Product version: `6.4.4`. Nine rows.

| MigrationId | On `AnmolDristiDev` | On `AnmolDristi_ITSM_FinalVal_20261210` | Physical `itsm` objects |
|---|---|---|---|
| `202608120550515_InitialItsmSchema` through `202608240451107_AddApprovalConfiguration` | Yes | Yes | Present (shared history; model blobs of shared ids were not byte-compared to the `.resx` resources) |
| `202611260458188_AddCatalogDisplayOrder` | Yes | **No** | Sort-order columns are part of the identical `itsm` column set, so they exist on both databases. The three migration source files are **untracked** in this working tree and are not in HEAD. |
| `202611261430000_AddSupportGroups` | Yes | Yes | Tables, ticket column, FKs, and indexes present |
| `202611262145000_AddSlaTatMonitoring` | Yes | Yes | Twelve tables, check, and global metric seeds present |
| `202611271610000_AddResolutionAttachmentPurpose` | Yes | Yes | Column, default, check, and filtered unique index present |
| `202612041200000_CompanyWideCategoryRouting` | **No** | Yes | Phase E columns, nullability, company indexes, filtered unique indexes, and branch FKs are present on `AnmolDristiDev` |

Both catalogs have nine history rows. They are not the same nine. `AnmolDristiDev` has catalog display order and not Phase E. FinalVal has Phase E and not catalog display order.

A history row is not evidence that the schema matches, and the absence of the Phase E row is not evidence that Phase E is missing. On `AnmolDristiDev` the Phase E schema is present and the history row is absent. That is a bookkeeping gap. It is not a missing-column defect.

---

## 6. Repository-to-database comparison

Compared, without modifying them:

- `AnmolDristi/ITSM/DAL/ItsmDbContext.cs`
- Entities `SupportGroup`, `SupportGroupMember`, `SupportGroupMapping`, `SupportMapping`, `Ticket`, `TicketAttachment`
- Migrations `202611261430000_AddSupportGroups`, `202611262145000_AddSlaTatMonitoring`, `202611271610000_AddResolutionAttachmentPurpose`, `202612041200000_CompanyWideCategoryRouting`
- `AnmolDristi/Database/itsm_company_wide_category_routing.sql`
- `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/05_PhaseE_SchemaOnly_LIVE.sql` (name conflict only)
- RBAC scripts under `AnmolDristi/Database/itsm_*.sql`

| Comparison | Result |
|---|---|
| Entity nullability and string lengths vs `AnmolDristiDev` | Match, including `SupportMapping.CompanyId` NOT NULL, `BranchId` nullable, `AttachmentPurpose` nvarchar(20) NOT NULL, `EmployeeCode` varchar(50) |
| Phase E filtered indexes vs the EF migration and the canonical SQL script | Match, including key columns and filters |
| Canonical branch FK name vs this database | Match: `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` in the EF migration path and in `itsm_company_wide_category_routing.sql` line 1212 |
| Deployment-package short name | `05_PhaseE_SchemaOnly_LIVE.sql` creates `FK_MST_SupportMapping_Branch`. That name is on FinalVal, not on `AnmolDristiDev`. |
| C# references to `_bak_*` or `_migmeta_*` | None under `AnmolDristi` |
| SQL module text referencing either branch FK name | 0 modules in `AnmolDristiDev` |
| Objects in `itsm` that the EF model does not map | The nine `_bak_*` and `_migmeta_*` tables. They are created by the Phase E DBA script, not by the EF model. |

No missing ITSM application table, column, check, default, or filtered unique index was found for R6, R7, R8, or Phase E. No type, length, or nullability conflict with the entities was found.

The differences that remain are the history-row gap in §5, the foreign-key **name** in §7, the system-generated primary-key names on two metadata tables, and objects outside `itsm` that exist only on FinalVal or only on Dev. None of those remove a column the application reads.

---

## 7. Remaining deletion — identity and impact

### 7.1 What a Schema Compare of `itsm` still has to change

Inside `itsm`, object **names** differ between `AnmolDristiDev` and `AnmolDristi_ITSM_FinalVal_20261210` in exactly three pairs. Definitions of the shared columns, checks, defaults, and shared index names do not differ. The two index-name mismatches are the two primary-key names below (a primary key is also an index).

| Object | On `AnmolDristiDev` | On FinalVal | Same definition? |
|---|---|---|---|
| Foreign key `MST_SupportMapping.BranchId` → `dbo.MST_Branch.Id` | `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` | `FK_MST_SupportMapping_Branch` | Yes. Same parent column, same referenced column. Dev’s constraint is enabled and trusted. |
| Primary key of `itsm._migmeta_run_20261204` | `PK___migmeta__A259D4DD365738DB` | `PK___migmeta__A259D4DD37D6C490` | Same table. Names differ because each database generated its own constraint name. |
| Primary key of `itsm._migmeta_ticket_routing_20261204` | `PK___migmeta__712CC607A55A2A1D` | `PK___migmeta__712CC607A7058697` | Same situation. That table has 91 rows on Dev. |

A name-sensitive Schema Compare reports each pair as a drop of one name and an add of the other. That drop is the deletion. There is no second ITSM application object to delete.

Which name the tool offers to delete depends on direction:

- Source = repository canonical script or the EF migration, target = FinalVal: the tool deletes `FK_MST_SupportMapping_Branch`.
- Source = `05_PhaseE_SchemaOnly_LIVE.sql` or FinalVal, target = `AnmolDristiDev`: the tool deletes `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId`.

`AnmolDristiDev` already has the name required by the canonical script and by the EF migration. Deleting that constraint is not required to align this database with the repository.

### 7.2 Answers required for the deletion

1. **Type and name.** Foreign key. The application-schema pair is `FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` (this database) and `FK_MST_SupportMapping_Branch` (FinalVal). The other two pairs are primary keys on Phase E metadata tables.
2. **Module.** ITSM. `itsm.MST_SupportMapping` is the company-wide category routing table. The `_migmeta_*` tables are Phase E script metadata, not EF entities.
3. **References.** No C# entity, migration consumer, view, or stored procedure in `AnmolDristiDev` references either foreign-key name. `SupportMapping.BranchId` is mapped with `[ForeignKey("BranchId")]`. EF does not require a particular constraint name. The canonical SQL script and the EF migration do require that some foreign key on `(BranchId) → dbo.MST_Branch(Id)` exist; both recreate it if it is missing.
4. **Data.** A foreign key contains no rows. `MST_SupportMapping` has 9 rows. Dropping the constraint would not delete those rows. Dropping a `_migmeta` primary key would not delete its rows either; `_migmeta_ticket_routing_20261204` has 91 rows and `_migmeta_run_20261204` has 1 row. The `_bak_*` tables, which a compare against the EF model alone would also offer to drop, hold 2, 1, 2, and 8 rows.
5. **Required by the approved ITSM schema?** No. The approved relationship must remain. A rename is not a functional change only when the new constraint is created and the old one is removed together. Removing the only constraint, or removing the Dev constraint to match FinalVal’s short name without adding that short name, is not what the canonical script specifies. The metadata primary-key rename is not part of the application schema.
6. **Effect on existing functionality.** Dropping the foreign key disables database enforcement of `BranchId`. Invalid branch ids could then be stored. Ticket, attachment, employee, and routing rows would remain. Dropping `_bak_*` or `_migmeta_*` would destroy the Phase E rollback / audit copies. That is outside the EF application model and was not authorized here. `BranchId` on tickets stays NOT NULL and is a different column from the routing-table `BranchId`.

**Do not apply the deletion** on the strength of Schema Compare. If an owner later wants one canonical name, the change is a paired rename of this one foreign key, reviewed on its own, and it must leave exactly one trusted foreign key in place. This inspection did not do that.

### 7.3 Differences that are not “one deletion”

A whole-database compare of `AnmolDristiDev` to FinalVal is not a single deletion.

FinalVal has **33** user tables and **20** views that Dev does not have. All 33 tables are `dbo`, and the names are outside ITSM: device and export tables (`DeviceMaster`, `DeviceHealthStatus`, `RawDeviceLog`, `ProcessingBatch`, `LocationMaster`, `ErrorLog`, `ExportDetail`, `ExportRecord`, `BatchAuditLog`), backup copies (`Backup_CMS_RawConsumptionLogs_20260820`, corrugated and laminate backups, `KKM_SO_TADA_Export_14Nov25$_5`, `'Super Employee Master$'`), and RC017A / RC018 TA/DA and visit-attendance backup tables. Adding or dropping those is not an ITSM schema action.

Dev has these objects that FinalVal does not:

| Name | Type | Module |
|---|---|---|
| `dbo.usp_ProcessEmployeeBatch_V2` | procedure | HRMS batch, not ITSM |
| `dbo.usp_ProcessEmployeeBatch_V3` | procedure | HRMS batch, not ITSM |
| `dbo.usp_ReturnApprovalRequestToL1` | procedure | TA/DA approval return, not ITSM |
| `dbo.UQ__MST_HRMS__F6B86D77248113A9` | unique constraint | HRMS |
| Five `dbo` foreign keys with system-generated names (`RolePermission`, staging batch, `UiControl`) plus the ITSM branch FK already described | foreign key | Mixed |

Deleting `usp_ReturnApprovalRequestToL1` or the HRMS batch procedures would affect non-ITSM behaviour. That was not authorized and was not done.

---

## 8. Tenant and business-data safeguards

| Check | Evidence |
|---|---|
| CompanyId 1094 | Repository deployment scripts name 1094 as the approved LIVE ITSM tenant. This database has one `dbo.MST_Company` row with `Company_ID` 1094. All 138 `itsm.Tickets` rows have `CompanyId` 1094. The `AnmolDristi` catalog was not read, so this does not re-prove the LIVE tenant row. |
| No copy from this session onto LIVE | This session executed only reads. `msdb` shows no restore into `AnmolDristi` after 2024-05-13. Restores dated 2026-12-09 and 2026-12-10 landed on `AnmolDristi_ITSM_Validation` and `AnmolDristi_ITSM_FinalVal_20261210`, which are separate database names. |
| No employee, ticket, or attachment synchronization by this inspection | Counts were read. No rows were inserted, updated, or deleted. Ticket count 138, attachment count 58, support-group counts in §3. |
| Existing records | Left in place, including the Phase E backup and metadata tables. |
| `ITSM_Manager` approval | No permission grants. No approval key on that role. |

This does not prove that some process outside SQL Agent restore history is copying data. No such process was executed here.

---

## 9. Differences and risks

| Id | Difference | Runtime effect on the current ITSM build | Risk if Schema Compare is applied blindly |
|---|---|---|---|
| D1 | `AnmolDristiDev` has no `__MigrationHistory` row for `202612041200000_CompanyWideCategoryRouting`, while the Phase E schema is present | None while the EF initializer stays null | Inserting a hand-built history row was not done and is not required for these reads |
| D2 | FinalVal has that Phase E history row and lacks `202611260458188_AddCatalogDisplayOrder`. Dev is the reverse. Column definitions still match. | None observed from columns | Treating either history table as the schema source of truth would be wrong |
| D3 | Branch FK **name** differs between Dev (canonical / EF name) and FinalVal (short name in `05_PhaseE_SchemaOnly_LIVE.sql`) | None. The relationship exists on both. | Dropping Dev’s constraint without replacing it removes referential integrity |
| D4 | Two `_migmeta` primary-key names differ | None for the application | Rebuilding those keys is unnecessary. The tables hold migration audit rows |
| D5 | Nine `_bak_*` / `_migmeta_*` tables are outside the EF model | None. No C# reference. | An EF-only compare can offer to drop them. They contain routing and ticket-routing copies. Out of approved scope |
| D6 | FinalVal has 33 `dbo` tables and 20 views that Dev does not; Dev has three non-ITSM procedures FinalVal does not | Not an ITSM defect on Dev | Deleting the procedures, or copying the RC018 backup tables, is outside ITSM and was not authorized |
| D7 | Connected catalog is `AnmolDristiDev`, not `AnmolDristi` and not a proven AppSuat catalog | The ITSM schema findings apply to this database only | Do not file this report as LIVE or AppSuat evidence |
| D8 | `ITSM_Manager` exists with 3 assignments and 0 permissions | No approval authority is granted | Do not add grants to close the empty role without a separate authorization |
| D9 | The inspection login is `sa` | Not a schema defect | Recorded because the task asked for the login. No secret is included |

---

## 10. Verdict

**PASS WITH CONDITIONS**

On `AnmolDristiDev`, the ITSM application schema for R6 support groups, R7 SLA / TAT, R8 resolution attachments, and Phase E company-wide routing is present and matches the EF6 entities, the four migration definitions’ resulting shape, and `itsm_company_wide_category_routing.sql`. Checks, defaults, filtered unique indexes, foreign keys, and `CompanyId` nullability match. `ITSM_Manager` has no permission grants and no approval grant. This session did not change rows.

Conditions, all bounded:

1. The verdict covers `MUMANMOAPP01\SQLEXPRESS` / `AnmolDristiDev` only.
2. Phase E is in the schema and not in `__MigrationHistory` on this database. FinalVal has the opposite history gap for catalog display order. Do not treat history as proof either way.
3. The remaining Schema Compare deletion inside `itsm` is a foreign-key rename (`FK_itsm.MST_SupportMapping_dbo.MST_Branch_BranchId` versus `FK_MST_SupportMapping_Branch`) plus two metadata primary-key names. Do not drop the relationship. Dev already uses the canonical name.
4. Backup tables, metadata tables, the 33 non-ITSM tables on FinalVal, and `usp_ProcessEmployeeBatch_V2`, `usp_ProcessEmployeeBatch_V3`, and `usp_ReturnApprovalRequestToL1` are outside the approved ITSM schema change. Do not delete them under this compare.

### Limitations

- Schema Compare was not re-executed, and no `.scmp` result file was in the repository. §7 is the catalog difference a name-sensitive compare still has.
- `__MigrationHistory.Model` was not byte-compared to the embedded migration resources.
- `AnmolDristi` user tables were not read.
- The reader returns at most 20 rows per query. Counts were taken with aggregates. The 33 FinalVal-only table names were read across three pages and total 33.
- No application build and no browser pass were run. This was a database and source inspection.

### Working tree

HEAD remains `fe20e9c72979f21e00d651a767b607b89dbaffc3`. Pre-existing modifications and untracked files were already present before this report, including `AnmolDristi/Web.config` (not read), the untracked `AddCatalogDisplayOrder` migration files, and `Database/Deployments/ITSM_LIVE_NOT_APPROVED_20261209/`. This task added only this document.
