/*
    E_Rollback_VMS_BackflushRepair_Batch2.sql

    Purpose : Undo B_Apply_VMS_BackflushRepair_Batch2.sql (RepairBatch 'BFR2-20261218') by restoring
              the prior day VisitStatus / ActualInTime / ActualOutTime / CheckedOutBy (R4) and the
              prior history CheckOutTime (R5) saved in dbo.VMS_BackflushRepair2_Backup.

    Scope limits enforced below:
      - @Execute = 0 (default) is PREVIEW ONLY: lists the rows that would be restored;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - restores a row only while it is still in the repaired state (R4 day 'Checked-Out' with an
        In and Out time; R5 history row with a CheckOutTime), and aborts if any backed-up row has
        changed state since the repair, so later gate, reception or admin edits are never overwritten;
      - deletes the batch rows from dbo.VMS_BackflushRepair2_Backup after a successful restore and
        leaves the (possibly empty) backup table in place;
      - all writes run in one transaction.

    Note    : restoring R4 returns the days to 'NoShow', which the Reception View now still lists.
              Restoring R5 re-opens the history rows (shown as Checked-Out in Reception View while the
              day is closed).

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;
DECLARE @Batch varchar(20) = 'BFR2-20261218';

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59730: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was changed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();
IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59731, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing changed.', 1;

IF OBJECT_ID(N'dbo.VMS_BackflushRepair2_Backup', N'U') IS NULL
BEGIN
    PRINT N'NOT RUN | dbo.VMS_BackflushRepair2_Backup does not exist; the repair was never applied in ' + @Db + N'.';
    RETURN;
END;

DECLARE @Total int = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup WHERE RepairBatch = @Batch);
IF @Total = 0
BEGIN
    PRINT N'NOT RUN | no rows for batch BFR2-20261218 in dbo.VMS_BackflushRepair2_Backup (not applied or already rolled back).';
    RETURN;
END;

/* Rows whose current state no longer matches the repaired state. */
DECLARE @Drifted int =
    (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup b
     INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = b.DayLogID
     WHERE b.RepairBatch = @Batch AND b.RuleName = 'R4_DayHealFromParent'
       AND NOT (d.VisitStatus = 'Checked-Out' AND d.ActualInTime IS NOT NULL AND d.ActualOutTime IS NOT NULL))
  + (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup b
     INNER JOIN dbo.VMS_VisitAttendanceHistory h ON h.HistoryID = b.HistoryID
     WHERE b.RepairBatch = @Batch AND b.RuleName = 'R5_CloseOpenHistory'
       AND h.CheckOutTime IS NULL);

PRINT N'PREVIEW | ' + @Db + N' | batch rows: ' + CAST(@Total AS nvarchar(10))
    + N' | changed since repair: ' + CAST(@Drifted AS nvarchar(10));

SELECT b.RuleName, b.LogID, b.DayLogID, b.HistoryID, b.OldVisitStatus, b.OldActualInTime, b.OldActualOutTime,
       b.OldCheckedOutBy, b.OldCheckOutTime, b.RepairedAt, b.RepairedBy
FROM dbo.VMS_BackflushRepair2_Backup b
WHERE b.RepairBatch = @Batch
ORDER BY b.RuleName, b.LogID, b.DayLogID;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. Preview only; no row was changed.';
    RETURN;
END;

IF @Drifted <> 0
    THROW 59732, N'ABORT: one or more repaired rows changed after the repair. Review them manually; nothing was restored.', 1;

BEGIN TRY
    BEGIN TRAN;

    DECLARE @Rows int;
    DECLARE @Expected int;

    /* Days (R4) */
    SET @Expected = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup
                     WHERE RepairBatch = @Batch AND RuleName = 'R4_DayHealFromParent');

    UPDATE d
    SET d.VisitStatus = b.OldVisitStatus,
        d.ActualInTime = b.OldActualInTime,
        d.ActualOutTime = b.OldActualOutTime,
        d.CheckedOutBy = b.OldCheckedOutBy
    FROM dbo.VMS_VisitDayLog d
    INNER JOIN dbo.VMS_BackflushRepair2_Backup b
        ON b.DayLogID = d.DayLogID
       AND b.RepairBatch = @Batch
       AND b.RuleName = 'R4_DayHealFromParent';
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @Expected
        THROW 59733, N'ABORT: day restore row count mismatch. Rolled back.', 1;

    /* History (R5) */
    SET @Expected = (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup
                     WHERE RepairBatch = @Batch AND RuleName = 'R5_CloseOpenHistory');

    UPDATE h
    SET h.CheckOutTime = b.OldCheckOutTime
    FROM dbo.VMS_VisitAttendanceHistory h
    INNER JOIN dbo.VMS_BackflushRepair2_Backup b
        ON b.HistoryID = h.HistoryID
       AND b.RepairBatch = @Batch
       AND b.RuleName = 'R5_CloseOpenHistory';
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @Expected
        THROW 59734, N'ABORT: history restore row count mismatch. Rolled back.', 1;

    DELETE FROM dbo.VMS_BackflushRepair2_Backup WHERE RepairBatch = @Batch;
    IF @@ROWCOUNT <> @Total
        THROW 59735, N'ABORT: backup cleanup row count mismatch. Rolled back.', 1;

    COMMIT TRAN;
    PRINT N'COMMITTED | ' + @Db + N' | batch BFR2-20261218 restored (' + CAST(@Total AS nvarchar(10))
        + N' rows). dbo.VMS_BackflushRepair2_Backup was kept.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
