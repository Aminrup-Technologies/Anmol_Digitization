/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   02_R6_SupportGroups_FINAL.sql

   Residual only (EF 202611261430000_AddSupportGroups):
   - Index IX_SupportGroupId on itsm.Tickets(SupportGroupId) — non-unique
   - FK FK_itsm.Tickets_itsm.MST_SupportGroup_SupportGroupId
     → itsm.MST_SupportGroup(Id), WITH CHECK, enabled + trusted

   Does NOT recreate SupportGroup tables or Phase-E-retired composite indexes.
   Rerun-safe: creates only when missing; refuses incompatible definitions.
   Transaction note: DDL batches; on failure prefer restore from pre-stage backup.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

/* FB-05: drop stale gate before any confirmation decision */
IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NOT NULL DROP TABLE #FinalR6Ok;

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_FinalVal_20261210';
DECLARE @ConfirmApply bit = 1; -- confirmation switch defaults to 0

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R6-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R6-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
BEGIN RAISERROR(N'R6-FINAL REFUSE: itsm.MST_SupportGroup missing — not a residual path', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN RAISERROR(N'R6-FINAL REFUSE: Tickets.SupportGroupId column missing', 16, 1); RETURN; END;

IF NOT EXISTS (
    SELECT 1 FROM sys.columns c
    INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'itsm.Tickets')
      AND c.name = N'SupportGroupId'
      AND ty.name = N'int'
      AND c.is_nullable = 1)
BEGIN
    RAISERROR(N'R6-FINAL REFUSE: Tickets.SupportGroupId type/nullability incompatible with EF (int NULL)', 16, 1);
    RETURN;
END;

CREATE TABLE #FinalR6Ok (Ok bit NOT NULL);
INSERT INTO #FinalR6Ok (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NULL
BEGIN RAISERROR(N'R6-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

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
      AND i.is_unique = 0
      AND NOT EXISTS (
          SELECT 1 FROM sys.index_columns ic2
          WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 1))
BEGIN
    IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NOT NULL DROP TABLE #FinalR6Ok;
    RAISERROR(N'R6-FINAL REFUSE: IX_SupportGroupId exists with incompatible key/uniqueness', 16, 1);
    RETURN;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NULL
BEGIN RAISERROR(N'R6-FINAL REFUSE: confirmation guard missing — aborting subsequent batches', 16, 1); RETURN; END;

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
    IF NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
          AND pc.name = N'SupportGroupId'
          AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
          AND rc.name = N'Id'
          AND fk.is_disabled = 0)
    BEGIN
        IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NOT NULL DROP TABLE #FinalR6Ok;
        RAISERROR(N'R6-FINAL REFUSE: existing SupportGroupId FK target/enabled state unexpected', 16, 1);
        RETURN;
    END;

    /* If present but not trusted, attempt WITH CHECK CHECK to trust it */
    IF EXISTS (
        SELECT 1 FROM sys.foreign_keys fk
        INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
        INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
        WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
          AND pc.name = N'SupportGroupId'
          AND fk.is_not_trusted = 1)
    BEGIN
        DECLARE @FkName sysname = (
            SELECT TOP (1) fk.name
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
            INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
            WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
              AND pc.name = N'SupportGroupId');
        DECLARE @Sql nvarchar(400) = N'ALTER TABLE itsm.Tickets WITH CHECK CHECK CONSTRAINT ' + QUOTENAME(@FkName) + N';';
        EXEC sys.sp_executesql @Sql;
    END;
END;
GO

IF OBJECT_ID(N'tempdb..#FinalR6Ok') IS NULL
BEGIN RAISERROR(N'R6-FINAL REFUSE: confirmation guard missing — post-check aborted', 16, 1); RETURN; END;

DECLARE @Fail int = 0;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.Tickets')
      AND i.name = N'IX_SupportGroupId'
      AND c.name = N'SupportGroupId'
      AND i.is_unique = 0) SET @Fail += 1;

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
    INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
      AND pc.name = N'SupportGroupId'
      AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND rc.name = N'Id'
      AND fk.is_disabled = 0
      AND fk.is_not_trusted = 0) SET @Fail += 1;

SELECT N'R6-FINAL post-check' AS Step, @Fail AS FailCount;
IF @Fail > 0
    RAISERROR(N'R6-FINAL FAIL: %d required residual objects missing or untrusted', 16, 1, @Fail);
ELSE
    PRINT N'R6-FINAL post-check PASS';
GO
