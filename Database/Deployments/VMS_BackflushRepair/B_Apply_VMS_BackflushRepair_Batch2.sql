/*
    B_Apply_VMS_BackflushRepair_Batch2.sql

    Purpose : Second repair batch for visits touched by the pre-fix "Backflush Expired (Nightly)"
              action (CheckedOutBy = 'NIGHTLY_BACKFLUSH'). Batch 1 (A_Apply_VMS_BackflushRepair.sql,
              RepairBatch 'BFR-20261218') is already applied and is NOT modified by this script.

        R4  Attended visits whose attendance was recorded only on the parent row (Admin Inline /
            gate override: parent ActualInTime and ActualOutTime set, no day-level In) but whose
            day row the backflush marked 'NoShow'.
            -> the day gets the parent's In and Out and VisitStatus 'Checked-Out'.
            Scope: Approved parent, VisitStatus 'Checked-Out', parent In and Out on the same date,
            no day of the visit has an In time, and either the visit has exactly one day row or
            the day is the one whose VisitDate equals the parent In date. Other days of a
            multi-day visit stay 'NoShow'.
        R5  Open attendance-history rows (CheckOutTime NULL) whose day is already 'Checked-Out'
            with an Out time that is not before the history CheckInTime
            -> history CheckOutTime = the day's ActualOutTime.

    Observed on LIVE (AnmolDristi), read-only, 2026-12-18 ~19:40 IST:
        R4 = 94 day rows (92 visits with one day row, plus LogID 1855 and 1887 with one healed day each)
        R5 = 35 history rows (14 under days closed by NIGHTLY_BACKFLUSH, 21 with no CheckedOutBy)
    The expected counts below are those LIVE figures. For UAT, run once with @Execute = 0,
    read the preview counts, and set the @Expected* values before executing.

    Rollout : Staged — UAT (AnmolDristiDev) first, then LIVE (AnmolDristi) after verification and
              owner sign-off. Guards below do NOT grant permission to execute on their own.
              Deploy the corrected backflush code before (or together with) this repair.

    Scope limits enforced below:
      - @Execute = 0 (default) is PREVIEW ONLY: lists the rows each rule would touch, writes nothing;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when any rule's row count differs from its @Expected* value;
      - touches only dbo.VMS_VisitDayLog (R4) and dbo.VMS_VisitAttendanceHistory (R5), and creates
        dbo.VMS_BackflushRepair2_Backup (once) holding every prior value for E_Rollback;
      - aborts if the backup table already holds rows for RepairBatch 'BFR2-20261218'
        (this batch was already applied);
      - all writes run in one transaction and roll back if any post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

DECLARE @ExpectedR4 int = 94;
DECLARE @ExpectedR5 int = 35;

DECLARE @Batch varchar(20) = 'BFR2-20261218';

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59720: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was changed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();
IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59721, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing changed.', 1;

/* ---- Candidate sets (same predicates are re-applied inside the transaction) ---- */
DECLARE @R4 TABLE (DayLogID int PRIMARY KEY, LogID int NOT NULL, NewIn datetime NOT NULL, NewOut datetime NOT NULL);
DECLARE @R5 TABLE (HistoryID int PRIMARY KEY, DayLogID int NOT NULL, LogID int NOT NULL, NewOut datetime NOT NULL);

INSERT INTO @R4 (DayLogID, LogID, NewIn, NewOut)
SELECT d.DayLogID, d.LogID, v.ActualInTime, v.ActualOutTime
FROM dbo.VMS_VisitDayLog d
INNER JOIN dbo.VMS_VisitLog v ON v.LogID = d.LogID
WHERE v.ApprovalStatus = 'Approved'
  AND v.VisitStatus = 'Checked-Out'
  AND v.ActualInTime IS NOT NULL
  AND v.ActualOutTime IS NOT NULL
  AND v.ActualOutTime >= v.ActualInTime
  AND CAST(v.ActualOutTime AS date) = CAST(v.ActualInTime AS date)
  AND d.IsDayApproved = 1
  AND d.VisitStatus = 'NoShow'
  AND d.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
  AND d.ActualInTime IS NULL
  AND d.ActualOutTime IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog x
                  WHERE x.LogID = v.LogID AND x.ActualInTime IS NOT NULL)
  AND ((SELECT COUNT(*) FROM dbo.VMS_VisitDayLog y WHERE y.LogID = v.LogID) = 1
       OR d.VisitDate = CAST(v.ActualInTime AS date));

INSERT INTO @R5 (HistoryID, DayLogID, LogID, NewOut)
SELECT h.HistoryID, h.DayLogID, h.LogID, d.ActualOutTime
FROM dbo.VMS_VisitAttendanceHistory h
INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = h.DayLogID
WHERE h.CheckOutTime IS NULL
  AND d.VisitStatus = 'Checked-Out'
  AND d.ActualOutTime IS NOT NULL
  AND d.ActualOutTime >= h.CheckInTime;

DECLARE @CountR4 int = (SELECT COUNT(*) FROM @R4);
DECLARE @CountR5 int = (SELECT COUNT(*) FROM @R5);

PRINT N'PREVIEW | ' + @Db
    + N' | R4 days healed from parent attendance: ' + CAST(@CountR4 AS nvarchar(10))
    + N' | R5 open history rows closed: ' + CAST(@CountR5 AS nvarchar(10));

SELECT 'R4_DayHealFromParent' AS RuleName, d.LogID, d.DayLogID, CAST(NULL AS int) AS HistoryID,
       d.VisitStatus AS CurrentStatus, d.ActualInTime AS CurrentIn, d.ActualOutTime AS CurrentOut,
       r.NewIn, r.NewOut
FROM dbo.VMS_VisitDayLog d INNER JOIN @R4 r ON r.DayLogID = d.DayLogID
UNION ALL
SELECT 'R5_CloseOpenHistory', h.LogID, h.DayLogID, h.HistoryID,
       'Open', h.CheckInTime, h.CheckOutTime, h.CheckInTime, r.NewOut
FROM dbo.VMS_VisitAttendanceHistory h INNER JOIN @R5 r ON r.HistoryID = h.HistoryID
ORDER BY 1, 2, 3;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. Preview only; no row was changed.';
    RETURN;
END;

IF @CountR4 <> @ExpectedR4 OR @CountR5 <> @ExpectedR5
    THROW 59722, N'ABORT: candidate counts differ from @ExpectedR4/@ExpectedR5. Re-run the preview and confirm the scope. Nothing changed.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.VMS_BackflushRepair2_Backup', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.VMS_BackflushRepair2_Backup (
            BackupID            int IDENTITY(1,1) NOT NULL
                                CONSTRAINT PK_VMS_BackflushRepair2_Backup PRIMARY KEY CLUSTERED,
            RepairBatch         varchar(20)   NOT NULL,
            RuleName            varchar(30)   NOT NULL,
            LogID               int           NOT NULL,
            DayLogID            int           NOT NULL,
            HistoryID           int           NULL,
            OldVisitStatus      varchar(20)   NULL,
            OldActualInTime     datetime      NULL,
            OldActualOutTime    datetime      NULL,
            OldCheckedOutBy     varchar(50)   NULL,
            OldCheckOutTime     datetime      NULL,
            RepairedAt          datetime      NOT NULL
                                CONSTRAINT DF_VMS_BackflushRepair2_Backup_RepairedAt DEFAULT (GETDATE()),
            RepairedBy          nvarchar(128) NOT NULL
                                CONSTRAINT DF_VMS_BackflushRepair2_Backup_RepairedBy DEFAULT (SUSER_SNAME())
        );
    END;

    IF EXISTS (SELECT 1 FROM dbo.VMS_BackflushRepair2_Backup WITH (UPDLOCK, HOLDLOCK) WHERE RepairBatch = @Batch)
        THROW 59723, N'ABORT: RepairBatch BFR2-20261218 already exists in dbo.VMS_BackflushRepair2_Backup (already applied). Nothing changed.', 1;

    /* ---- Backup prior values ---- */
    INSERT INTO dbo.VMS_BackflushRepair2_Backup
        (RepairBatch, RuleName, LogID, DayLogID, HistoryID, OldVisitStatus, OldActualInTime, OldActualOutTime, OldCheckedOutBy, OldCheckOutTime)
    SELECT @Batch, 'R4_DayHealFromParent', d.LogID, d.DayLogID, NULL, d.VisitStatus, d.ActualInTime, d.ActualOutTime, d.CheckedOutBy, NULL
    FROM dbo.VMS_VisitDayLog d WITH (UPDLOCK, HOLDLOCK) INNER JOIN @R4 r ON r.DayLogID = d.DayLogID;

    INSERT INTO dbo.VMS_BackflushRepair2_Backup
        (RepairBatch, RuleName, LogID, DayLogID, HistoryID, OldVisitStatus, OldActualInTime, OldActualOutTime, OldCheckedOutBy, OldCheckOutTime)
    SELECT @Batch, 'R5_CloseOpenHistory', h.LogID, h.DayLogID, h.HistoryID, NULL, NULL, NULL, NULL, h.CheckOutTime
    FROM dbo.VMS_VisitAttendanceHistory h WITH (UPDLOCK, HOLDLOCK) INNER JOIN @R5 r ON r.HistoryID = h.HistoryID;

    DECLARE @Rows int;

    /* ---- R4: day heal from parent attendance ---- */
    UPDATE d
    SET d.VisitStatus = 'Checked-Out',
        d.ActualInTime = r.NewIn,
        d.ActualOutTime = r.NewOut
    FROM dbo.VMS_VisitDayLog d
    INNER JOIN @R4 r ON r.DayLogID = d.DayLogID
    WHERE d.IsDayApproved = 1
      AND d.VisitStatus = 'NoShow'
      AND d.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
      AND d.ActualInTime IS NULL
      AND d.ActualOutTime IS NULL;
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @CountR4
        THROW 59724, N'ABORT: R4 changed a different number of day rows than previewed. Rolled back.', 1;

    /* ---- R5: close open history rows of closed days ---- */
    UPDATE h
    SET h.CheckOutTime = r.NewOut
    FROM dbo.VMS_VisitAttendanceHistory h
    INNER JOIN @R5 r ON r.HistoryID = h.HistoryID
    WHERE h.CheckOutTime IS NULL;
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @CountR5
        THROW 59725, N'ABORT: R5 changed a different number of history rows than previewed. Rolled back.', 1;

    /* ---- Post-checks ---- */
    IF EXISTS (SELECT 1 FROM dbo.VMS_VisitAttendanceHistory h
               INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = h.DayLogID
               WHERE h.CheckOutTime IS NULL AND d.VisitStatus = 'Checked-Out'
                 AND d.ActualOutTime IS NOT NULL AND d.ActualOutTime >= h.CheckInTime)
       OR EXISTS (SELECT 1 FROM @R4 r
                  INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = r.DayLogID
                  WHERE d.VisitStatus <> 'Checked-Out' OR d.ActualInTime IS NULL OR d.ActualOutTime IS NULL)
       OR (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair2_Backup WHERE RepairBatch = @Batch)
          <> @CountR4 + @CountR5
    BEGIN
        ROLLBACK TRAN;
        THROW 59726, N'ABORT: post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | ' + @Db + N' | batch ' + CAST(@Batch AS nvarchar(20))
        + N' | R4 days healed ' + CAST(@CountR4 AS nvarchar(10))
        + N' | R5 history rows closed ' + CAST(@CountR5 AS nvarchar(10))
        + N' | prior values saved in dbo.VMS_BackflushRepair2_Backup.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
