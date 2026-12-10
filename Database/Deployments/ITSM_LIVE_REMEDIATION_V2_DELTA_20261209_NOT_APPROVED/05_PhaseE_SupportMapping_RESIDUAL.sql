/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   05_PhaseE_SupportMapping_RESIDUAL.sql

   Residual only for MST_SupportMapping (EF CompanyWideCategoryRouting):
   - Add CompanyId, CreatedByCode, ModifiedByCode
   - Make BranchId nullable (drop/recreate BranchId FK+index by column membership)
   - Add IX_MST_SupportMapping_Company + company-scoped filtered uniques
   - Set CompanyId NOT NULL after empty/safe backfill

   Does NOT repeat SupportGroup / SupportGroupMapping Phase E changes already
   present on LIVE (IsCompanyDefault, ItemId, group uniques verified in preflight).
   Does NOT deactivate, delete, or silently rewrite mappings.
   Fail closed if MappingRows > 0 without resolvable CompanyId backfill.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
DECLARE @MapCnt int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'PhaseE-SM REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'PhaseE-SM REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

-- Group Phase E must already be present (do not re-apply)
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
   OR COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId')
BEGIN
    RAISERROR(N'PhaseE-SM REFUSE: SupportGroup* Phase E incomplete — out of residual scope', 16, 1);
    RETURN;
END;

SET @MapCnt = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);
SELECT N'PhaseE-SM mapping rows before' AS Step, @MapCnt AS MappingRows, @ApprovedCompanyId AS ApprovedCompanyId;

-- Already complete?
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 0)
   AND EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 1)
   AND EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent')
BEGIN
    PRINT N'PhaseE-SM already applied — no DDL executed';
    RETURN;
END;

IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NOT NULL DROP TABLE #DeltaPhaseEOk;
CREATE TABLE #DeltaPhaseEOk (Ok bit NOT NULL);
INSERT INTO #DeltaPhaseEOk (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CompanyId INT NULL;
GO
IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD CreatedByCode NVARCHAR(50) NULL;
GO
IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL
    ALTER TABLE itsm.MST_SupportMapping ADD ModifiedByCode NVARCHAR(50) NULL;
GO

/* Backfill — empty table is a no-op; non-empty requires resolvable agent company */
BEGIN TRAN;

UPDATE m
SET m.CompanyId = u.CompanyId
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId IS NULL AND u.CompanyId IS NOT NULL;

IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE-SM REFUSE: unresolved SupportMapping.CompanyId after backfill — owner decision required; no silent 1094 assignment', 16, 1);
    RETURN;
END;

-- Do not assume every resolved CompanyId is 1094; report others for owner review
IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId <> 1094)
BEGIN
    SELECT DISTINCT CompanyId AS NonApprovedTenantCompanyId, COUNT(*) AS RowCnt
    FROM itsm.MST_SupportMapping
    WHERE CompanyId <> 1094
    GROUP BY CompanyId;
    ROLLBACK TRAN;
    RAISERROR(N'PhaseE-SM REFUSE: SupportMapping rows resolve to CompanyId other than 1094 — owner decision required', 16, 1);
    RETURN;
END;

COMMIT TRAN;
GO

IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

/* Drop BranchId FK and non-PK indexes keyed on BranchId — SupportMapping only */
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql = @sql
    + N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id))
    + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
    + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
INNER JOIN sys.columns AS col
    ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
  AND col.name = N'BranchId';

IF EXISTS (
    SELECT 1
    FROM sys.index_columns ic
    INNER JOIN sys.indexes ix ON ix.object_id = ic.object_id AND ix.index_id = ic.index_id
    INNER JOIN sys.columns col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
    WHERE ic.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND (ix.is_primary_key = 1 OR ix.is_unique_constraint = 1 OR ic.is_included_column = 1))
BEGIN
    RAISERROR(N'PhaseE-SM REFUSE: BranchId participates in PK/unique constraint or INCLUDE', 16, 1);
    RETURN;
END;

SELECT @sql = @sql
    + N'DROP INDEX ' + QUOTENAME(ix.name)
    + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
    + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
FROM sys.indexes AS ix
WHERE ix.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
  AND ix.is_primary_key = 0 AND ix.is_unique_constraint = 0 AND ix.type > 0
  AND EXISTS (
      SELECT 1 FROM sys.index_columns AS ic
      INNER JOIN sys.columns AS col ON col.object_id = ic.object_id AND col.column_id = ic.column_id
      WHERE ic.object_id = ix.object_id AND ic.index_id = ix.index_id
        AND col.name = N'BranchId' AND ic.is_included_column = 0);

IF LEN(@sql) > 0 EXEC sys.sp_executesql @sql;
GO

IF OBJECT_ID(N'tempdb..#DeltaPhaseEOk') IS NULL
BEGIN RAISERROR(N'PhaseE-SM REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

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
        ADD CONSTRAINT FK_MST_SupportMapping_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id);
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
        RAISERROR(N'PhaseE-SM REFUSE: cannot set CompanyId NOT NULL — NULL rows remain', 16, 1);
        RETURN;
    END;
    ALTER TABLE itsm.MST_SupportMapping ALTER COLUMN CompanyId INT NOT NULL;
END;
GO

DECLARE @Fail int = 0;
DECLARE @MapAfter int = (SELECT COUNT(*) FROM itsm.MST_SupportMapping);

IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 1) SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 0) SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem') SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND col.name = N'BranchId') SET @Fail += 1;

SELECT N'PhaseE-SM post-check' AS Step, @Fail AS FailCount, @MapAfter AS MappingRows;

IF @Fail > 0
    RAISERROR(N'PhaseE-SM FAIL: %d required postconditions missing', 16, 1, @Fail);
ELSE
    PRINT N'PhaseE-SM post-check PASS — no mappings deactivated or deleted';
GO

