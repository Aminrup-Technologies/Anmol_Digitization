/*
    D_Rollback_NotificationQueue_CcBcc.sql

    Purpose : Remove the CcEmails and BccEmails columns added by
              A_Apply_NotificationQueue_CcBcc.sql.
    Rollout : Same order and guards as the apply script (AnmolDristiDev / AnmolDristi only).

    Safety:
      - set appSettings VmsNotifyCombinedMailEnabled to false (or remove it) first;
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless both columns exist in the approved shape;
      - under TABLOCKX, HOLDLOCK aborts if any row holds a non-NULL CcEmails or
        BccEmails value, so queued copy recipients are never silently discarded;
      - drops ONLY the two columns.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. dbo.NotificationQueue was not altered.';
    RETURN;
END;

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59710: @@TRANCOUNT is not 0. Start with no open transaction. No object was altered.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59711, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object altered.', 1;

DECLARE @ObjId int = OBJECT_ID(N'dbo.NotificationQueue', N'U');
IF @ObjId IS NULL
    THROW 59712, N'ABORT: dbo.NotificationQueue does not exist. No object altered.', 1;

IF COL_LENGTH(N'dbo.NotificationQueue', N'CcEmails') IS NULL
   AND COL_LENGTH(N'dbo.NotificationQueue', N'BccEmails') IS NULL
BEGIN
    PRINT N'SKIPPED | dbo.NotificationQueue in ' + @Db + N' has no CcEmails/BccEmails columns.';
    RETURN;
END;

IF (SELECT COUNT(*)
    FROM sys.columns AS c
    INNER JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
    WHERE c.object_id = @ObjId
      AND c.name IN (N'CcEmails', N'BccEmails')
      AND ty.name = N'nvarchar'
      AND c.max_length = 4000
      AND c.is_nullable = 1) <> 2
    THROW 59714, N'ABORT: CcEmails/BccEmails are partial or differ from the approved shape. No object altered.', 1;

BEGIN TRY
    BEGIN TRAN;

    /* Dynamic SQL: static references to these columns would fail to compile when they are absent. */
    DECLARE @HasValues bit = 0;
    EXEC sys.sp_executesql
        N'IF EXISTS (SELECT 1 FROM dbo.NotificationQueue WITH (TABLOCKX, HOLDLOCK)
                     WHERE CcEmails IS NOT NULL OR BccEmails IS NOT NULL)
              SET @h = 1;',
        N'@h bit OUTPUT',
        @h = @HasValues OUTPUT;

    IF @HasValues = 1
    BEGIN
        ROLLBACK TRAN;
        THROW 59715, N'ABORT: rows hold CcEmails/BccEmails values. Columns kept so copy recipients are not discarded.', 1;
    END;

    EXEC sys.sp_executesql N'ALTER TABLE dbo.NotificationQueue DROP COLUMN CcEmails, BccEmails;';

    IF COL_LENGTH(N'dbo.NotificationQueue', N'CcEmails') IS NOT NULL
       OR COL_LENGTH(N'dbo.NotificationQueue', N'BccEmails') IS NOT NULL
    BEGIN
        ROLLBACK TRAN;
        THROW 59713, N'ABORT: columns still present after DROP. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | CcEmails and BccEmails dropped from dbo.NotificationQueue in ' + @Db + N'.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
