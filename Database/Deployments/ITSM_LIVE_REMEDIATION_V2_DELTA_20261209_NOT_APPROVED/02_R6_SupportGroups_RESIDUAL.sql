/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   02_R6_SupportGroups_RESIDUAL.sql

   Residual only (EF 202611261430000_AddSupportGroups):
   - FK itsm.Tickets.SupportGroupId -> itsm.MST_SupportGroup(Id)
     name: FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId
   - Index IX_SupportGroupId on itsm.Tickets

   Does NOT recreate SupportGroup tables.
   Does NOT recreate Phase-E-retired Company_Branch composite indexes.
   Fail if SupportGroupId column missing or FK/index definition incompatible.
   Transaction: single batch DDL; on failure restore from backup preferred.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R6-DELTA REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R6-DELTA REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
BEGIN RAISERROR(N'R6-DELTA REFUSE: itsm.MST_SupportGroup missing — not a residual path', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN RAISERROR(N'R6-DELTA REFUSE: Tickets.SupportGroupId column missing', 16, 1); RETURN; END;

-- Incompatible type check
IF NOT EXISTS (
    SELECT 1 FROM sys.columns c
    INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'itsm.Tickets')
      AND c.name = N'SupportGroupId'
      AND ty.name = N'int'
      AND c.is_nullable = 1)
BEGIN
    RAISERROR(N'R6-DELTA REFUSE: Tickets.SupportGroupId type/nullability incompatible with EF (int NULL)', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'tempdb..#DeltaR6Ok') IS NOT NULL DROP TABLE #DeltaR6Ok;
CREATE TABLE #DeltaR6Ok (Ok bit NOT NULL);
INSERT INTO #DeltaR6Ok (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#DeltaR6Ok') IS NULL
BEGIN RAISERROR(N'R6-DELTA REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

/* Index: EF CreateIndex("itsm.Tickets", "SupportGroupId") => IX_SupportGroupId */
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_SupportGroupId')
BEGIN
    CREATE INDEX IX_SupportGroupId ON itsm.Tickets (SupportGroupId);
END
ELSE IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.Tickets')
      AND i.name = N'IX_SupportGroupId'
      AND c.name = N'SupportGroupId'
      AND i.is_unique = 0)
BEGIN
    RAISERROR(N'R6-DELTA REFUSE: IX_SupportGroupId exists with incompatible definition', 16, 1);
    RETURN;
END;
GO

IF OBJECT_ID(N'tempdb..#DeltaR6Ok') IS NULL
BEGIN RAISERROR(N'R6-DELTA REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

/* FK: EF AddForeignKey default name */
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
      AND c.name = N'SupportGroupId')
BEGIN
    ALTER TABLE itsm.Tickets WITH CHECK
        ADD CONSTRAINT [FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId]
        FOREIGN KEY (SupportGroupId) REFERENCES itsm.MST_SupportGroup (Id);
END
ELSE
BEGIN
    -- Validate existing FK points to MST_SupportGroup(Id)
    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
          AND pc.name = N'SupportGroupId'
          AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
          AND rc.name = N'Id')
    BEGIN
        RAISERROR(N'R6-DELTA REFUSE: existing SupportGroupId FK references unexpected target', 16, 1);
        RETURN;
    END;
END;
GO

DECLARE @Fail int = 0;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_SupportGroupId')
    SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets') AND c.name = N'SupportGroupId')
    SET @Fail += 1;

SELECT N'R6-DELTA post-check' AS Step, @Fail AS FailCount;
IF @Fail > 0
    RAISERROR(N'R6-DELTA FAIL: %d required residual objects missing', 16, 1, @Fail);
ELSE
    PRINT N'R6-DELTA post-check PASS';
GO
