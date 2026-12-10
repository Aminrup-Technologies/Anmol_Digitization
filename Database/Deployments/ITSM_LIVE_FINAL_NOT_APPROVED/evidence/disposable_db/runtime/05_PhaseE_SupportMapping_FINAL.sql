/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   05_PhaseE_SupportMapping_FINAL.sql

   Residual only for itsm.MST_SupportMapping (EF CompanyWideCategoryRouting):
   - Add CompanyId, CreatedByCode, ModifiedByCode
   - Make BranchId nullable
   - Explicit obsolete index to replace: IX_BranchId on MST_SupportMapping only
     (plain BranchId key from InitialItsmSchema). Do NOT drop CategoryId /
     SubCategoryId / ItemId / SupportAgentCode indexes. Do NOT drop indexes on
     SupportGroup* tables. Unexpected BranchId-keyed indexes refuse closed.
   - Recreate IX_BranchId + FK_MST_SupportMapping_Branch → dbo.MST_Branch(Id)
     WITH CHECK, enabled + trusted
   - IX_MST_SupportMapping_Company + three company-scoped filtered uniques
   - Backfill CompanyId only when every row maps unambiguously to tenant 1094
   - Already-applied gate validates EVERY required column/index/FK; partial FAIL

   Does NOT re-apply SupportGroup / SupportGroupMapping Phase E (preflight).
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_Validation';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 1;
DECLARE @MapCnt int;
DECLARE @Complete int = 0;
DECLARE @PartialFail int = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
   OR COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId')
BEGIN
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: SupportGroup* Phase E incomplete - out of residual scope', 16, 1);
    RETURN;
END;

SET @MapCnt = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);
SELECT N'PhaseE-SM mapping rows before' AS Step, @MapCnt AS MappingRows, @ApprovedCompanyId AS ApprovedCompanyId;

/* Full already-applied checklist - partial state must FAIL, not report success */
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 0)
   AND COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NOT NULL
   AND COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 1)
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
   AND EXISTS (
        SELECT 1 FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND col.name = N'BranchId'
          AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
          AND fk.is_disabled = 0
          AND fk.is_not_trusted = 0)
BEGIN
    SET @Complete = 1;
END
ELSE IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
     OR COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NOT NULL
     OR COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NOT NULL
     OR EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 1)
     OR EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
     OR EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
     OR EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
     OR EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
BEGIN
    /* Some Phase E pieces present, not all - fail closed rather than "already applied" */
    SET @PartialFail = 1;
END;

IF @Complete = 1
BEGIN
    /* Still validate filtered unique key shapes */
    IF NOT EXISTS (
        SELECT 1 FROM sys.indexes i
        WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND i.name = N'UIX_MST_SupportMapping_ActiveParent'
          AND i.is_unique = 1 AND i.has_filter = 1)
       OR NOT EXISTS (
        SELECT 1 FROM sys.indexes i
        WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND i.name = N'UIX_MST_SupportMapping_ActiveCategory'
          AND i.is_unique = 1 AND i.has_filter = 1)
       OR NOT EXISTS (
        SELECT 1 FROM sys.indexes i
        WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND i.name = N'UIX_MST_SupportMapping_ActiveItem'
          AND i.is_unique = 1 AND i.has_filter = 1)
    BEGIN
        RAISERROR(N'PhaseE-SM-FINAL REFUSE: SupportMapping indexes present but unique/filter shape incomplete', 16, 1);
        RETURN;
    END;
    PRINT N'PhaseE-SM-FINAL already fully applied - validated all required columns/indexes/FK; no DDL executed';
    RETURN;
END;

IF @PartialFail = 1
BEGIN
    SELECT
        CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS CompanyId,
        CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS CreatedByCode,
        CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS ModifiedByCode,
        CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 1) THEN N'NULLABLE' ELSE N'NOT_NULL' END AS BranchIdNullability,
        CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company') THEN N'PRESENT' ELSE N'MISSING' END AS IX_Company,
        CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent') THEN N'PRESENT' ELSE N'MISSING' END AS UIX_Parent,
        CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory') THEN N'PRESENT' ELSE N'MISSING' END AS UIX_Category,
        CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem') THEN N'PRESENT' ELSE N'MISSING' END AS UIX_Item;
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: partially applied SupportMapping Phase E detected - fail closed; owner reconcile before residual apply', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NOT NULL DROP TABLE #FinalPhaseEOk;
CREATE TABLE #FinalPhaseEOk (Ok bit NOT NULL, ApprovedCompanyId int NOT NULL);
INSERT INTO #FinalPhaseEOk (Ok, ApprovedCompanyId) VALUES (1, @ApprovedCompanyId);
GO

IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: confirmation guard missing - aborting subsequent batches', 16, 1); RETURN; END;

IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL;
GO
IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: confirmation guard missing - aborting subsequent batches', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CreatedByCode NVARCHAR(50) NULL;
GO
IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: confirmation guard missing - aborting subsequent batches', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD ModifiedByCode NVARCHAR(50) NULL;
GO

/* Backfill - only unambiguous CompanyId = 1094 mappings; empty table is no-op */
BEGIN TRAN;

DECLARE @ApprovedCompanyId int = (SELECT ApprovedCompanyId FROM #FinalPhaseEOk);

/* Ambiguous agent codes (multiple UserMaster rows) */
IF EXISTS (
    SELECT m.SupportAgentCode
    FROM itsm.MST_SupportMapping AS m
    INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
    WHERE m.CompanyId IS NULL
    GROUP BY m.SupportAgentCode
    HAVING COUNT(DISTINCT u.CompanyId) > 1 OR COUNT(*) > 1)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: ambiguous SupportAgentCode → UserMaster mapping - owner decision required', 16, 1);
    RETURN;
END;

UPDATE m
SET m.CompanyId = u.CompanyId
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId IS NULL
  AND u.CompanyId = @ApprovedCompanyId;

IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: unresolved SupportMapping.CompanyId after unambiguous 1094 backfill - no silent assignment', 16, 1);
    RETURN;
END;

IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId <> @ApprovedCompanyId)
BEGIN
    SELECT DISTINCT CompanyId AS NonApprovedTenantCompanyId, COUNT(*) AS RowCnt
    FROM itsm.MST_SupportMapping
    WHERE CompanyId <> @ApprovedCompanyId
    GROUP BY CompanyId;
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: SupportMapping rows resolve outside approved tenant 1094', 16, 1);
    RETURN;
END;

COMMIT TRAN;
GO

IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: confirmation guard missing - aborting subsequent batches', 16, 1); RETURN; END;

/*
   Explicit obsolete object set for SupportMapping BranchId nullability:
   1) BranchId FK on itsm.MST_SupportMapping (any name; column-based detect)
   2) Index IX_BranchId on itsm.MST_SupportMapping only (EF plain BranchId index)

   Preserve all other SupportMapping indexes (CategoryId, SubCategoryId, ItemId,
   SupportAgentCode, etc.). Refuse unexpected BranchId-keyed non-PK indexes.
*/
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql = @sql
    + N'ALTER TABLE itsm.MST_SupportMapping DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
INNER JOIN sys.columns AS col
    ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
  AND col.name = N'BranchId';

/* Unexpected BranchId-keyed indexes other than IX_BranchId → refuse */
IF EXISTS (
    SELECT 1
    FROM sys.indexes AS ix
    WHERE ix.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND ix.is_primary_key = 0 AND ix.is_unique_constraint = 0 AND ix.type > 0
      AND ix.name <> N'IX_BranchId'
      AND EXISTS (
          SELECT 1 FROM sys.index_columns AS ic
          INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
          WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
            AND col.name = N'BranchId' AND ic.is_included_column = 0))
BEGIN
    SELECT ix.name AS UnexpectedBranchIdKeyedIndex
    FROM sys.indexes AS ix
    WHERE ix.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND ix.is_primary_key = 0 AND ix.is_unique_constraint = 0 AND ix.type > 0
      AND ix.name <> N'IX_BranchId'
      AND EXISTS (
          SELECT 1 FROM sys.index_columns AS ic
          INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
          WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
            AND col.name = N'BranchId' AND ic.is_included_column = 0);
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: unexpected BranchId-keyed index on SupportMapping - will not drop blindly', 16, 1);
    RETURN;
END;

IF EXISTS (
    SELECT 1
    FROM sys.index_columns ic
    INNER JOIN sys.indexes ix ON ix.object_id = ic.object_id AND ix.index_id = ic.index_id
    INNER JOIN sys.columns col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
    WHERE ic.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND (ix.is_primary_key = 1 OR ix.is_unique_constraint = 1 OR ic.is_included_column = 1))
BEGIN
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: BranchId participates in PK/unique constraint or INCLUDE', 16, 1);
    RETURN;
END;

/* Drop only the explicitly identified obsolete IX_BranchId on SupportMapping */
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
    SET @sql = @sql + N'DROP INDEX [IX_BranchId] ON itsm.MST_SupportMapping;';

IF LEN(@sql) > 0 EXEC sys.sp_executesql @sql;
GO

IF OBJECT_ID(N'tempdb..#FinalPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM-FINAL REFUSE: confirmation guard missing - aborting subsequent batches', 16, 1); RETURN; END;

ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN BranchId INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportMapping (BranchId);
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND col.name = N'BranchId')
BEGIN
    ALTER TABLE itsm.MST_SupportMapping WITH CHECK
        ADD CONSTRAINT FK_MST_SupportMapping_Branch
        FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);
END
ELSE IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
      AND rc.name = N'Id'
      AND fk.is_disabled = 0)
BEGIN
    RAISERROR(N'PhaseE-SM-FINAL REFUSE: existing BranchId FK target/enabled state unexpected', 16, 1);
    RETURN;
END;
GO

IF EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND fk.is_not_trusted = 1)
BEGIN
    DECLARE @FkTrust sysname = (
        SELECT TOP (1) fk.name
        FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
          AND col.name = N'BranchId');
    DECLARE @FkTrustSql nvarchar(400) =
        N'ALTER TABLE itsm.MST_SupportMapping WITH CHECK CHECK CONSTRAINT ' + QUOTENAME(@FkTrust) + N';';
    EXEC sys.sp_executesql @FkTrustSql;
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company')
    CREATE INDEX IX_MST_SupportMapping_Company ON itsm.MST_SupportMapping (CompanyId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent ON itsm.MST_SupportMapping (CompanyId, CategoryId) WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveCategory ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId) WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL');
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem')
    EXEC(N'CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveItem ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId, ItemId) WHERE IsActive = 1 AND ItemId IS NOT NULL');
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'CompanyId' AND is_nullable = 1)
BEGIN
    IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
    BEGIN
        RAISERROR(N'PhaseE-SM-FINAL REFUSE: cannot set CompanyId NOT NULL - NULL rows remain', 16, 1);
        RETURN;
    END;
    ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;
END;
GO

DECLARE @Fail int = 0;
DECLARE @MapAfter int = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);

IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 1) SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 0) SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_BranchId') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company') SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'UIX_MST_SupportMapping_ActiveParent' AND is_unique = 1 AND has_filter = 1) SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'UIX_MST_SupportMapping_ActiveCategory' AND is_unique = 1 AND has_filter = 1) SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'UIX_MST_SupportMapping_ActiveItem' AND is_unique = 1 AND has_filter = 1) SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
      AND rc.name = N'Id'
      AND fk.is_disabled = 0
      AND fk.is_not_trusted = 0) SET @Fail += 1;

SELECT N'PhaseE-SM-FINAL post-check' AS Step, @Fail AS FailCount, @MapAfter AS MappingRows;

IF @Fail > 0
    RAISERROR(N'PhaseE-SM-FINAL FAIL: %d required postconditions missing', 16, 1, @Fail);
ELSE
    PRINT N'PhaseE-SM-FINAL post-check PASS - no mappings deactivated or deleted';
GO
