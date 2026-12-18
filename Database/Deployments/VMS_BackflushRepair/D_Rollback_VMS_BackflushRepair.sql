/*
    D_Rollback_VMS_BackflushRepair.sql

    Purpose : Undo A_Apply_VMS_BackflushRepair.sql (RepairBatch 'BFR-20261218') by restoring the
              prior VisitStatus, ActualOutTime, CheckedOutBy and ApprovalRemarks values saved in
              dbo.VMS_BackflushRepair_Backup.

    Scope limits enforced below:
      - @Execute = 0 (default) is PREVIEW ONLY: lists the rows that would be restored;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - restores a row only while it is still in the repaired state (R1/R2 'NoShow',
        R3 'Checked-Out'), and aborts if any backed-up row has changed since the repair, so
        later gate, reception or admin edits are never overwritten;
      - ApprovalRemarks is restored only when the current text still begins with the saved text;
      - deletes the batch rows from dbo.VMS_BackflushRepair_Backup after a successful restore and
        leaves the (possibly empty) backup table in place;
      - all writes run in one transaction.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;
DECLARE @Batch varchar(20) = 'BFR-20261218';

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59710: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was changed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();
IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59711, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing changed.', 1;

IF OBJECT_ID(N'dbo.VMS_BackflushRepair_Backup', N'U') IS NULL
BEGIN
    PRINT N'NOT RUN | dbo.VMS_BackflushRepair_Backup does not exist; the repair was never applied in ' + @Db + N'.';
    RETURN;
END;

DECLARE @Total int = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup WHERE RepairBatch = @Batch);
IF @Total = 0
BEGIN
    PRINT N'NOT RUN | no rows for batch BFR-20261218 in dbo.VMS_BackflushRepair_Backup (not applied or already rolled back).';
    RETURN;
END;

/* Rows whose current state no longer matches the repaired state. */
DECLARE @Drifted int =
    (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup b
     INNER JOIN dbo.VMS_VisitLog v ON v.LogID = b.LogID
     WHERE b.RepairBatch = @Batch AND b.RuleName = 'R1_ParentToNoShow'
       AND NOT (v.VisitStatus = 'NoShow' AND v.ActualOutTime IS NULL AND v.ActualInTime IS NULL))
  + (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup b
     INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = b.DayLogID
     WHERE b.RepairBatch = @Batch AND b.RuleName = 'R2_DayToNoShow'
       AND NOT (d.VisitStatus = 'NoShow' AND d.ActualInTime IS NULL AND d.ActualOutTime IS NULL))
  + (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup b
     INNER JOIN dbo.VMS_VisitLog v ON v.LogID = b.LogID
     WHERE b.RepairBatch = @Batch AND b.RuleName = 'R3_ParentOutToLastDayOut'
       AND NOT (v.VisitStatus = 'Checked-Out' AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH'));

PRINT N'PREVIEW | ' + @Db + N' | batch rows: ' + CAST(@Total AS nvarchar(10))
    + N' | changed since repair: ' + CAST(@Drifted AS nvarchar(10));

SELECT b.RuleName, b.LogID, b.DayLogID, b.OldVisitStatus, b.OldActualOutTime, b.OldCheckedOutBy, b.RepairedAt, b.RepairedBy
FROM dbo.VMS_BackflushRepair_Backup b
WHERE b.RepairBatch = @Batch
ORDER BY b.RuleName, b.LogID, b.DayLogID;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. Preview only; no row was changed.';
    RETURN;
END;

IF @Drifted <> 0
    THROW 59712, N'ABORT: one or more repaired rows changed after the repair. Review them manually; nothing was restored.', 1;

BEGIN TRY
    BEGIN TRAN;

    DECLARE @Rows int;
    DECLARE @Expected int;

    /* Parents (R1 and R3) */
    SET @Expected = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup
                     WHERE RepairBatch = @Batch AND RuleName IN ('R1_ParentToNoShow', 'R3_ParentOutToLastDayOut'));

    UPDATE v
    SET v.VisitStatus = b.OldVisitStatus,
        v.ActualOutTime = b.OldActualOutTime,
        v.CheckedOutBy = b.OldCheckedOutBy,
        v.ApprovalRemarks = CASE
                               WHEN b.OldApprovalRemarks IS NULL THEN
                                   CASE WHEN LEFT(ISNULL(v.ApprovalRemarks, N''), 20) = N' | [BACKFLUSH_REPAIR'
                                        THEN NULL ELSE v.ApprovalRemarks END
                               WHEN LEFT(ISNULL(v.ApprovalRemarks, N''), LEN(b.OldApprovalRemarks + N'x') - 1) = b.OldApprovalRemarks
                                   THEN b.OldApprovalRemarks
                               ELSE v.ApprovalRemarks
                           END
    FROM dbo.VMS_VisitLog v
    INNER JOIN dbo.VMS_BackflushRepair_Backup b
        ON b.LogID = v.LogID
       AND b.RepairBatch = @Batch
       AND b.RuleName IN ('R1_ParentToNoShow', 'R3_ParentOutToLastDayOut');
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @Expected
        THROW 59713, N'ABORT: parent restore row count mismatch. Rolled back.', 1;

    /* Days (R2) */
    SET @Expected = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup
                     WHERE RepairBatch = @Batch AND RuleName = 'R2_DayToNoShow');

    UPDATE d
    SET d.VisitStatus = b.OldVisitStatus,
        d.ActualOutTime = b.OldActualOutTime,
        d.CheckedOutBy = b.OldCheckedOutBy
    FROM dbo.VMS_VisitDayLog d
    INNER JOIN dbo.VMS_BackflushRepair_Backup b
        ON b.DayLogID = d.DayLogID
       AND b.RepairBatch = @Batch
       AND b.RuleName = 'R2_DayToNoShow';
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @Expected
        THROW 59714, N'ABORT: day restore row count mismatch. Rolled back.', 1;

    DELETE FROM dbo.VMS_BackflushRepair_Backup WHERE RepairBatch = @Batch;
    IF @@ROWCOUNT <> @Total
        THROW 59715, N'ABORT: backup cleanup row count mismatch. Rolled back.', 1;

    COMMIT TRAN;
    PRINT N'COMMITTED | ' + @Db + N' | batch BFR-20261218 restored (' + CAST(@Total AS nvarchar(10))
        + N' rows). dbo.VMS_BackflushRepair_Backup was kept.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
