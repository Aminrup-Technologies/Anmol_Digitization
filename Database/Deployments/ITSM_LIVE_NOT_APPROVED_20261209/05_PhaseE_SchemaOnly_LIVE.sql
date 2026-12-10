/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   05_PhaseE_SchemaOnly_LIVE.sql

   Purpose: Apply Phase E *schema* changes required by current entities /
            CompanyWideCategoryRouting EF Up — WITHOUT UAT data cutover.

   Explicitly omitted vs itsm_company_wide_category_routing.sql:
   - UAT fingerprint / Group 1–2 / B0704 / AHO085 assertions
   - Deactivate branch-default mapping rows by Id
   - Backup-table cutover / ticket routing snapshot mutations
   - Any silent mapping survivor selection

   LIVE precondition (verified empty): itsm.MST_SupportMapping rowcount = 0.
   If MappingRows > 0 at apply time: REFUSE and require owner duplicate plan.

   Prerequisites: R6 applied (SupportGroup* tables + Tickets.SupportGroupId).
   Do NOT also run EF CompanyWideCategoryRouting Up.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094; -- tenant lock for post-checks only
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PhaseE REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PhaseE REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL
BEGIN RAISERROR(N'PhaseE REFUSE: R6 SupportGroup objects missing', 16, 1); RETURN; END;

DECLARE @MapCnt int = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);
IF @MapCnt > 0
BEGIN
    RAISERROR(N'PhaseE REFUSE: SupportMapping has %d rows. Empty-LIVE schema-only path not valid; owner must authorize mapping reconciliation (no silent delete).', 16, 1, @MapCnt);
    RETURN;
END;

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NOT NULL
BEGIN RAISERROR(N'PhaseE REFUSE: IsCompanyDefault already present — do not re-run', 16, 1); RETURN; END;
GO

BEGIN TRAN;

/* --- columns --- */
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CreatedByCode NVARCHAR(50) NULL;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD ModifiedByCode NVARCHAR(50) NULL;

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
    ALTER TABLE itsm.MST_SupportGroup ADD IsCompanyDefault BIT NOT NULL
        CONSTRAINT DF_MST_SupportGroup_IsCompanyDefault DEFAULT (0);

IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD ItemId INT NULL;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD CreatedByCode NVARCHAR(50) NULL;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD ModifiedByCode NVARCHAR(50) NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_MST_SupportGroupMapping_Item'
      AND parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
AND COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
BEGIN
    ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroupMapping_Item
        FOREIGN KEY (ItemId) REFERENCES itsm.MST_Item(Id);
END;

/* CompanyId backfill — no-op when empty; refuse unresolved if any rows appear */
UPDATE m
SET m.CompanyId = u.CompanyId
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId IS NULL AND u.CompanyId IS NOT NULL;

IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE REFUSE: unresolved SupportMapping.CompanyId after backfill', 16, 1);
    RETURN;
END;

/* Drop BranchId FKs/indexes so BranchId can become NULL (EF DropBranchDependentsSql) */
DECLARE @sql NVARCHAR(MAX);

DECLARE @tables TABLE (T nvarchar(256));
INSERT INTO @tables VALUES
 (N'itsm.MST_SupportMapping'),
 (N'itsm.MST_SupportGroup'),
 (N'itsm.MST_SupportGroupMapping');

DECLARE @t nvarchar(256);
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT T FROM @tables;
OPEN c;
FETCH NEXT FROM c INTO @t;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @sql = N'';
    SELECT @sql = @sql
        + N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id))
        + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
        + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
    FROM sys.foreign_keys AS fk
    INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns AS col
        ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(@t) AND col.name = N'BranchId';

    SELECT @sql = @sql
        + N'DROP INDEX ' + QUOTENAME(ix.name)
        + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
        + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
    FROM sys.indexes AS ix
    WHERE ix.object_id = OBJECT_ID(@t)
      AND ix.is_primary_key = 0 AND ix.is_unique_constraint = 0 AND ix.type > 0
      AND EXISTS (
          SELECT 1 FROM sys.index_columns AS ic
          INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
          WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id AND col.name = N'BranchId');

    IF LEN(@sql) > 0 EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM c INTO @t;
END;
CLOSE c; DEALLOCATE c;

ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN BranchId INT NULL;
ALTER TABLE itsm.MST_SupportGroup ALTER COLUMN BranchId INT NULL;
ALTER TABLE itsm.MST_SupportGroupMapping ALTER COLUMN BranchId INT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportMapping (BranchId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroup (BranchId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroupMapping (BranchId);

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name LIKE N'%BranchId%')
    ALTER TABLE itsm.MST_SupportMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportMapping_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name LIKE N'%BranchId%')
    ALTER TABLE itsm.MST_SupportGroup WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroup_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name LIKE N'%BranchId%')
    ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroupMapping_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
    CREATE INDEX IX_MST_SupportMapping_Company ON itsm.MST_SupportMapping (CompanyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company')
    CREATE INDEX IX_MST_SupportGroup_Company ON itsm.MST_SupportGroup (CompanyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company')
    CREATE INDEX IX_MST_SupportGroupMapping_Company ON itsm.MST_SupportGroupMapping (CompanyId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent ON itsm.MST_SupportMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveCategory ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveItem ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL');

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroup_OneActiveCompanyDefault ON itsm.MST_SupportGroup (CompanyId) WHERE IsActive = 1 AND IsCompanyDefault = 1');

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveParent')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveItem')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveItem ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL');

COMMIT TRAN;

SELECT
    COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') AS IsCompanyDefault,
    COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') AS SupportMappingCompanyId,
    COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') AS GroupMappingItemId,
    (SELECT COUNT(*) FROM itsm.MST_SupportMapping) AS MappingRows;
GO
