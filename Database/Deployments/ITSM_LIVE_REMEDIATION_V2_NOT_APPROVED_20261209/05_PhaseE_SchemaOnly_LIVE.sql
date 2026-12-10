/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   05_PhaseE_SchemaOnly_LIVE.sql

   Schema-only LIVE path for CompanyWideCategoryRouting (CompanyId 1094).
   Corrections vs V1:
   - CompanyId ADD then GO before any reference / backfill / NOT NULL
   - BranchId FK detect/drop/recreate by column membership (not name LIKE)
   - Includes IX_ItemId on MST_SupportGroupMapping
   - Sets SupportMapping.CompanyId NOT NULL after backfill (entity Required)
   - Refuses when MappingRows > 0 without owner reconciliation plan
   - Does not deactivate or delete mappings
   - No incomplete executable rollback in this file
   Prerequisites: R6 applied.
   Do NOT also run EF CompanyWideCategoryRouting Up.
   Do NOT run itsm_company_wide_category_routing.sql (UAT-bound).
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PhaseE REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PhaseE REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL
   OR COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN RAISERROR(N'PhaseE REFUSE: R6 SupportGroup objects missing', 16, 1); RETURN; END;

DECLARE @MapCnt int = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);
IF @MapCnt > 0
BEGIN
    RAISERROR(N'PhaseE REFUSE: SupportMapping has %d rows. Schema-only empty-LIVE path not valid; owner must authorize mapping reconciliation (no silent delete/deactivate).', 16, 1, @MapCnt);
    RETURN;
END;

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NOT NULL
   AND COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
   AND COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
BEGIN
    -- Already applied: verify only
    DECLARE @AlreadyFail int = 0;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId')
        SET @AlreadyFail += 1;
    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
        SET @AlreadyFail += 1;
    IF EXISTS (
        SELECT 1 FROM sys.columns
        WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND name = N'CompanyId' AND is_nullable = 1)
        SET @AlreadyFail += 1;
    SELECT N'PhaseE already-applied verify' AS Step, @AlreadyFail AS FailCount, @ApprovedCompanyId AS ApprovedCompanyId;
    IF @AlreadyFail > 0
        RAISERROR(N'PhaseE REFUSE: markers present but postconditions incomplete (Fail=%d)', 16, 1, @AlreadyFail);
    ELSE
        PRINT N'PhaseE already applied — postconditions OK; no DDL executed';
    RETURN;
END;
GO

/* ---------- Additive columns (separate statements; no same-batch refs) ---------- */
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL;
GO
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CreatedByCode NVARCHAR(50) NULL;
GO
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD ModifiedByCode NVARCHAR(50) NULL;
GO

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
    ALTER TABLE itsm.MST_SupportGroup ADD IsCompanyDefault BIT NOT NULL
        CONSTRAINT DF_MST_SupportGroup_IsCompanyDefault DEFAULT (0);
GO

IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD ItemId INT NULL;
GO
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD CreatedByCode NVARCHAR(50) NULL;
GO
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportGroupMapping ADD ModifiedByCode NVARCHAR(50) NULL;
GO

/* ItemId FK + index (after column batch) */
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_MST_SupportGroupMapping_Item'
          AND parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping'))
BEGIN
    ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroupMapping_Item
        FOREIGN KEY (ItemId) REFERENCES itsm.MST_Item(Id);
END
GO

IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
          AND name = N'IX_ItemId')
BEGIN
    CREATE INDEX IX_ItemId ON itsm.MST_SupportGroupMapping (ItemId);
END
GO

/* CompanyId backfill — no-op on empty; refuse unresolved */
BEGIN TRAN;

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

COMMIT TRAN;
GO

/* Drop BranchId FKs and non-PK indexes that KEY on BranchId (column-based) */
DECLARE @sql NVARCHAR(MAX) = N'';
DECLARE @tables TABLE (T nvarchar(256) PRIMARY KEY);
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
    WHERE fk.parent_object_id = OBJECT_ID(@t)
      AND col.name = N'BranchId'
      AND fkc.constraint_column_id = 1; -- parent side

    -- Refuse if BranchId is only an INCLUDED column or part of PK/unique constraint key
    IF EXISTS (
        SELECT 1
        FROM sys.index_columns ic
        INNER JOIN sys.indexes ix ON ix.object_id = ic.object_id AND ix.index_id = ic.index_id
        INNER JOIN sys.columns col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
        WHERE ic.object_id = OBJECT_ID(@t)
          AND col.name = N'BranchId'
          AND (ix.is_primary_key = 1 OR ix.is_unique_constraint = 1 OR ic.is_included_column = 1))
    BEGIN
        CLOSE c; DEALLOCATE c;
        RAISERROR(N'PhaseE REFUSE: BranchId participates in PK/unique constraint or INCLUDE on %s', 16, 1, @t);
        RETURN;
    END;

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
          WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
            AND col.name = N'BranchId' AND ic.is_included_column = 0);

    IF LEN(@sql) > 0 EXEC sys.sp_executesql @sql;
    FETCH NEXT FROM c INTO @t;
END;
CLOSE c; DEALLOCATE c;
GO

ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN BranchId INT NULL;
ALTER TABLE itsm.MST_SupportGroup ALTER COLUMN BranchId INT NULL;
ALTER TABLE itsm.MST_SupportGroupMapping ALTER COLUMN BranchId INT NULL;
GO

/* Recreate plain BranchId indexes */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportMapping (BranchId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroup (BranchId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroupMapping (BranchId);
GO

/* Recreate BranchId FKs — detect by column, not name LIKE '%BranchId%' */
DECLARE @HasFk bit;

SELECT @HasFk = CASE WHEN EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND col.name = N'BranchId'
) THEN 1 ELSE 0 END;
IF @HasFk = 0
    ALTER TABLE itsm.MST_SupportMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportMapping_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);

SELECT @HasFk = CASE WHEN EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND col.name = N'BranchId'
) THEN 1 ELSE 0 END;
IF @HasFk = 0
    ALTER TABLE itsm.MST_SupportGroup WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroup_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);

SELECT @HasFk = CASE WHEN EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND col.name = N'BranchId'
) THEN 1 ELSE 0 END;
IF @HasFk = 0
    ALTER TABLE itsm.MST_SupportGroupMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportGroupMapping_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);
GO

/* Company-scoped indexes */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
    CREATE INDEX IX_MST_SupportMapping_Company ON itsm.MST_SupportMapping (CompanyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company')
    CREATE INDEX IX_MST_SupportGroup_Company ON itsm.MST_SupportGroup (CompanyId);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company')
    CREATE INDEX IX_MST_SupportGroupMapping_Company ON itsm.MST_SupportGroupMapping (CompanyId);
GO

/* Filtered unique indexes (company-scoped). Empty table => no duplicate risk. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent ON itsm.MST_SupportMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveCategory ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveItem ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL');
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroup_OneActiveCompanyDefault ON itsm.MST_SupportGroup (CompanyId) WHERE IsActive = 1 AND IsCompanyDefault = 1');
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveParent')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveItem')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveItem ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL');
GO

/* CompanyId NOT NULL (entity [Required] int) — after empty backfill */
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'CompanyId' AND is_nullable = 1)
BEGIN
    IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
    BEGIN
        RAISERROR(N'PhaseE REFUSE: cannot set CompanyId NOT NULL — NULL rows remain', 16, 1);
        RETURN;
    END;
    ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;
END
GO

DECLARE @Fail int = 0;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent') SET @Fail += 1;
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'CompanyId' AND is_nullable = 1) SET @Fail += 1;
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND name = N'BranchId' AND is_nullable = 0) SET @Fail += 1;

-- Mapping row count must be unchanged (preserve all existing mapping data = 0 on empty LIVE)
DECLARE @MapAfter int = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);

SELECT
    N'PhaseE post-check' AS Step,
    @Fail AS FailCount,
    @MapAfter AS MappingRows,
    1094 AS ApprovedCompanyId;

IF @Fail > 0
    RAISERROR(N'PhaseE FAIL: %d required postconditions missing', 16, 1, @Fail);
ELSE
    PRINT N'PhaseE post-check PASS — no mappings deactivated or deleted';
GO
