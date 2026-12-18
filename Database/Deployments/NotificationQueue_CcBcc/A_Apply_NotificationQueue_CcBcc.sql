/*
    A_Apply_NotificationQueue_CcBcc.sql

    Purpose : Add nullable CcEmails and BccEmails columns to dbo.NotificationQueue so one
              queued row can carry To (RecipientEmail) plus visible and hidden copies.
              Used by the VMS Admin Pending -> Notify "single combined email" mode.
    Rollout : Staged - UAT (AnmolDristiDev) first, followed by LIVE (AnmolDristi)
              after UAT verification and owner sign-off.
              Guards below restrict execution to AnmolDristiDev or AnmolDristi and
              do NOT grant permission to execute on their own.

    Sender dependency:
      The queue sender is a program outside this repository. Until it reads these
      columns, any address placed in them is NOT delivered. The application keeps the
      combined mode off unless appSettings VmsNotifyCombinedMailEnabled = true, which
      must only be set after the sender change is confirmed.
      Contract for the sender: RecipientEmail = To (single address, unchanged).
      CcEmails / BccEmails = NULL or a semicolon-separated list of addresses.

    Scope limits enforced below:
      - returns before any catalog read while @Execute is not 1;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts unless dbo.NotificationQueue has exactly the 14 known base columns, or
        those 14 plus both new columns in the approved shape (idempotent re-run);
      - aborts when only one of the two new columns exists or either has another shape;
      - adds ONLY the two nullable columns (no default, no index, no data change),
        which existing column-listed INSERTs in the app and procedures do not reference;
      - DDL runs in one transaction and rolls back if the post-check fails.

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
    PRINT N'ABORT 59700: @@TRANCOUNT is not 0. Start with no open transaction. No object was altered.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();

IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59701, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). No object altered.', 1;

DECLARE @ObjId int = OBJECT_ID(N'dbo.NotificationQueue', N'U');
IF @ObjId IS NULL
    THROW 59702, N'ABORT: dbo.NotificationQueue does not exist. No object altered.', 1;

/* ---- Known base shape (verified identical on UAT and LIVE, 2026-12-18) ---- */
DECLARE @BaseMatch int;
SELECT @BaseMatch = COUNT(*)
FROM sys.columns AS c
INNER JOIN sys.types AS ty
    ON ty.user_type_id = c.user_type_id
   AND ty.is_user_defined = 0
WHERE c.object_id = @ObjId
  AND (
        (c.column_id = 1  AND c.name = N'Id'               AND ty.name = N'int')
     OR (c.column_id = 2  AND c.name = N'FormSubmissionId' AND ty.name = N'int')
     OR (c.column_id = 3  AND c.name = N'EscalationLevel'  AND ty.name = N'int')
     OR (c.column_id = 4  AND c.name = N'RecipientEmail'   AND ty.name = N'nvarchar')
     OR (c.column_id = 5  AND c.name = N'RecipientName'    AND ty.name = N'nvarchar')
     OR (c.column_id = 6  AND c.name = N'Subject'          AND ty.name = N'nvarchar')
     OR (c.column_id = 7  AND c.name = N'Body'             AND ty.name = N'nvarchar')
     OR (c.column_id = 8  AND c.name = N'NotificationType' AND ty.name = N'nvarchar')
     OR (c.column_id = 9  AND c.name = N'Status'           AND ty.name = N'nvarchar')
     OR (c.column_id = 10 AND c.name = N'ErrorMessage'     AND ty.name = N'nvarchar')
     OR (c.column_id = 11 AND c.name = N'CreatedOn'        AND ty.name = N'datetime')
     OR (c.column_id = 12 AND c.name = N'UpdatedOn'        AND ty.name = N'datetime')
     OR (c.column_id = 13 AND c.name = N'SentOn'           AND ty.name = N'datetime')
     OR (c.column_id = 14 AND c.name = N'SourceModule'     AND ty.name = N'varchar')
  );

IF @BaseMatch <> 14
    THROW 59704, N'ABORT: dbo.NotificationQueue base columns differ from the verified 14-column shape. No object altered.', 1;

DECLARE @TotalColumns int = (SELECT COUNT(*) FROM sys.columns WHERE object_id = @ObjId);
DECLARE @NewMatch int;
SELECT @NewMatch = COUNT(*)
FROM sys.columns AS c
INNER JOIN sys.types AS ty
    ON ty.user_type_id = c.user_type_id
   AND ty.is_user_defined = 0
WHERE c.object_id = @ObjId
  AND c.name IN (N'CcEmails', N'BccEmails')
  AND ty.name = N'nvarchar'
  AND c.max_length = 4000
  AND c.is_nullable = 1
  AND c.is_computed = 0;

IF @TotalColumns = 16 AND @NewMatch = 2
BEGIN
    PRINT N'SKIPPED | dbo.NotificationQueue in ' + @Db + N' already has CcEmails and BccEmails in the approved shape.';
    RETURN;
END;

IF @TotalColumns <> 14
   OR COL_LENGTH(N'dbo.NotificationQueue', N'CcEmails') IS NOT NULL
   OR COL_LENGTH(N'dbo.NotificationQueue', N'BccEmails') IS NOT NULL
    THROW 59704, N'ABORT: dbo.NotificationQueue has unexpected extra columns or a partial/different CcEmails/BccEmails shape. No object altered.', 1;

BEGIN TRY
    BEGIN TRAN;

    ALTER TABLE dbo.NotificationQueue
        ADD CcEmails  nvarchar(2000) NULL,
            BccEmails nvarchar(2000) NULL;

    IF NOT (
        (SELECT COUNT(*) FROM sys.columns WHERE object_id = @ObjId) = 16
        AND (SELECT COUNT(*)
             FROM sys.columns AS c
             INNER JOIN sys.types AS ty ON ty.user_type_id = c.user_type_id
             WHERE c.object_id = @ObjId
               AND c.name IN (N'CcEmails', N'BccEmails')
               AND ty.name = N'nvarchar'
               AND c.max_length = 4000
               AND c.is_nullable = 1) = 2
    )
    BEGIN
        ROLLBACK TRAN;
        THROW 59703, N'ABORT: altered dbo.NotificationQueue did not pass post-check. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | dbo.NotificationQueue in ' + @Db
        + N' gained CcEmails and BccEmails (nvarchar(2000) NULL). No rows changed.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
