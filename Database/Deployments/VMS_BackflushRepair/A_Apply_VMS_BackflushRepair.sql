/*
    A_Apply_VMS_BackflushRepair.sql

    Purpose : Repair VMS visit records closed by the pre-fix "Backflush Expired (Nightly)" action
              (CheckedOutBy = 'NIGHTLY_BACKFLUSH') so they match the corrected backflush logic:
        R1  Parent closed as 'Checked-Out' although no day and the parent have any In time
            -> VisitStatus 'NoShow', ActualOutTime cleared, repair tag appended to ApprovalRemarks.
        R2  Approved day rows of R1 parents still 'Scheduled' (no In, no Out) inside the visit window
            -> VisitStatus 'NoShow', CheckedOutBy 'NIGHTLY_BACKFLUSH'.
        R3  Attended parent closed by the backflush whose ActualOutTime differs from its latest
            approved day Out -> ActualOutTime = latest day Out, repair tag appended.

    Observed on LIVE (AnmolDristi), read-only, 2026-12-18 ~19:10 IST:
        R1 = 8 parents  (LogID 2267, 2269, 2270, 2271, 2273, 2274, 2277, 2280)
        R2 = 4 days     (DayLogID 683, 699, 702, 705; LogID 2267, 2274, 2277, 2280; VisitDate 2026-12-18)
        R3 = 1 parent   (LogID 2276: Out 2026-12-17 18:30 -> 2026-12-17 23:59)
    The expected counts below are those LIVE figures. For UAT, run once with @Execute = 0,
    read the preview counts, and set the @Expected* values before executing.

    Rollout : Staged — UAT (AnmolDristiDev) first, then LIVE (AnmolDristi) after verification and
              owner sign-off. Guards below do NOT grant permission to execute on their own.
              Deploy the corrected backflush code before (or together with) this repair, otherwise
              a later backflush click can create new rows of the same shape.

    Scope limits enforced below:
      - @Execute = 0 (default) is PREVIEW ONLY: lists the rows each rule would touch, writes nothing;
      - returns without COMMIT or ROLLBACK when a caller transaction is open;
      - aborts unless DB_NAME() is AnmolDristiDev (UAT) or AnmolDristi (LIVE);
      - aborts when any rule's row count differs from its @Expected* value;
      - touches only dbo.VMS_VisitLog / dbo.VMS_VisitDayLog rows matched by R1-R3, and creates
        dbo.VMS_BackflushRepair_Backup (once) holding every prior value for D_Rollback;
      - aborts if the backup table already holds rows for RepairBatch 'BFR-20261218'
        (the repair was already applied);
      - all writes run in one transaction and roll back if any post-check fails.

    Execution: DISABLED by default (@Execute = 0).
    Status   : PREPARED - not executed by the authoring session.
*/

SET NOCOUNT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

DECLARE @ExpectedR1 int = 8;
DECLARE @ExpectedR2 int = 4;
DECLARE @ExpectedR3 int = 1;

DECLARE @Batch varchar(20) = 'BFR-20261218';

IF @@TRANCOUNT <> 0
BEGIN
    PRINT N'ABORT 59700: @@TRANCOUNT is not 0. Start with no open transaction. Nothing was changed.';
    RETURN;
END;

DECLARE @Db sysname = DB_NAME();
IF @Db NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 59701, N'ABORT: connected database must be AnmolDristiDev (UAT) or AnmolDristi (LIVE). Nothing changed.', 1;

/* ---- Candidate sets (same predicates are re-applied inside the transaction) ---- */
DECLARE @R1 TABLE (LogID int PRIMARY KEY);
DECLARE @R2 TABLE (DayLogID int PRIMARY KEY, LogID int NOT NULL);
DECLARE @R3 TABLE (LogID int PRIMARY KEY, NewOut datetime NOT NULL);

INSERT INTO @R1 (LogID)
SELECT v.LogID
FROM dbo.VMS_VisitLog v
WHERE v.ApprovalStatus = 'Approved'
  AND v.VisitStatus = 'Checked-Out'
  AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
  AND v.ActualInTime IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog d
                  WHERE d.LogID = v.LogID AND d.ActualInTime IS NOT NULL);

INSERT INTO @R2 (DayLogID, LogID)
SELECT d.DayLogID, d.LogID
FROM dbo.VMS_VisitDayLog d
INNER JOIN @R1 r ON r.LogID = d.LogID
INNER JOIN dbo.VMS_VisitLog v ON v.LogID = d.LogID
WHERE d.IsDayApproved = 1
  AND ISNULL(d.VisitStatus, 'Scheduled') = 'Scheduled'
  AND d.ActualInTime IS NULL
  AND d.ActualOutTime IS NULL
  AND d.VisitDate <= CAST(v.ValidUpto AS date);

INSERT INTO @R3 (LogID, NewOut)
SELECT v.LogID, x.MaxDayOut
FROM dbo.VMS_VisitLog v
CROSS APPLY (SELECT MAX(d.ActualOutTime) AS MaxDayOut
             FROM dbo.VMS_VisitDayLog d
             WHERE d.LogID = v.LogID AND d.IsDayApproved = 1) x
WHERE v.ApprovalStatus = 'Approved'
  AND v.VisitStatus = 'Checked-Out'
  AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
  AND v.ActualInTime IS NOT NULL
  AND x.MaxDayOut IS NOT NULL
  AND x.MaxDayOut >= v.ActualInTime
  AND (v.ActualOutTime IS NULL OR x.MaxDayOut <> v.ActualOutTime);

DECLARE @CountR1 int = (SELECT COUNT(*) FROM @R1);
DECLARE @CountR2 int = (SELECT COUNT(*) FROM @R2);
DECLARE @CountR3 int = (SELECT COUNT(*) FROM @R3);

PRINT N'PREVIEW | ' + @Db
    + N' | R1 parents->NoShow: ' + CAST(@CountR1 AS nvarchar(10))
    + N' | R2 days->NoShow: ' + CAST(@CountR2 AS nvarchar(10))
    + N' | R3 parent Out->last day Out: ' + CAST(@CountR3 AS nvarchar(10));

SELECT 'R1_ParentToNoShow' AS RuleName, v.LogID, NULL AS DayLogID, v.VisitStatus AS CurrentStatus,
       v.ActualOutTime AS CurrentOut, CAST(NULL AS datetime) AS NewOut
FROM dbo.VMS_VisitLog v INNER JOIN @R1 r ON r.LogID = v.LogID
UNION ALL
SELECT 'R2_DayToNoShow', d.LogID, d.DayLogID, ISNULL(d.VisitStatus, 'Scheduled'), d.ActualOutTime, NULL
FROM dbo.VMS_VisitDayLog d INNER JOIN @R2 r ON r.DayLogID = d.DayLogID
UNION ALL
SELECT 'R3_ParentOutToLastDayOut', v.LogID, NULL, v.VisitStatus, v.ActualOutTime, r.NewOut
FROM dbo.VMS_VisitLog v INNER JOIN @R3 r ON r.LogID = v.LogID
ORDER BY 1, 2, 3;

IF @Execute <> 1
BEGIN
    PRINT N'NOT RUN | @Execute is 0. Preview only; no row was changed.';
    RETURN;
END;

IF @CountR1 <> @ExpectedR1 OR @CountR2 <> @ExpectedR2 OR @CountR3 <> @ExpectedR3
    THROW 59702, N'ABORT: candidate counts differ from @ExpectedR1/@ExpectedR2/@ExpectedR3. Re-run the preview and confirm the scope. Nothing changed.', 1;

BEGIN TRY
    BEGIN TRAN;

    IF OBJECT_ID(N'dbo.VMS_BackflushRepair_Backup', N'U') IS NULL
    BEGIN
        CREATE TABLE dbo.VMS_BackflushRepair_Backup (
            BackupID            int IDENTITY(1,1) NOT NULL
                                CONSTRAINT PK_VMS_BackflushRepair_Backup PRIMARY KEY CLUSTERED,
            RepairBatch         varchar(20)   NOT NULL,
            RuleName            varchar(30)   NOT NULL,
            LogID               int           NOT NULL,
            DayLogID            int           NULL,
            OldVisitStatus      varchar(20)   NULL,
            OldActualOutTime    datetime      NULL,
            OldCheckedOutBy     varchar(50)   NULL,
            OldApprovalRemarks  nvarchar(max) NULL,
            RepairedAt          datetime      NOT NULL
                                CONSTRAINT DF_VMS_BackflushRepair_Backup_RepairedAt DEFAULT (GETDATE()),
            RepairedBy          nvarchar(128) NOT NULL
                                CONSTRAINT DF_VMS_BackflushRepair_Backup_RepairedBy DEFAULT (SUSER_SNAME())
        );
    END;

    IF EXISTS (SELECT 1 FROM dbo.VMS_BackflushRepair_Backup WITH (UPDLOCK, HOLDLOCK) WHERE RepairBatch = @Batch)
        THROW 59703, N'ABORT: RepairBatch BFR-20261218 already exists in dbo.VMS_BackflushRepair_Backup (already applied). Nothing changed.', 1;

    /* ---- Backup prior values ---- */
    INSERT INTO dbo.VMS_BackflushRepair_Backup
        (RepairBatch, RuleName, LogID, DayLogID, OldVisitStatus, OldActualOutTime, OldCheckedOutBy, OldApprovalRemarks)
    SELECT @Batch, 'R1_ParentToNoShow', v.LogID, NULL, v.VisitStatus, v.ActualOutTime, v.CheckedOutBy, v.ApprovalRemarks
    FROM dbo.VMS_VisitLog v WITH (UPDLOCK, HOLDLOCK) INNER JOIN @R1 r ON r.LogID = v.LogID;

    INSERT INTO dbo.VMS_BackflushRepair_Backup
        (RepairBatch, RuleName, LogID, DayLogID, OldVisitStatus, OldActualOutTime, OldCheckedOutBy, OldApprovalRemarks)
    SELECT @Batch, 'R2_DayToNoShow', d.LogID, d.DayLogID, d.VisitStatus, d.ActualOutTime, d.CheckedOutBy, NULL
    FROM dbo.VMS_VisitDayLog d WITH (UPDLOCK, HOLDLOCK) INNER JOIN @R2 r ON r.DayLogID = d.DayLogID;

    INSERT INTO dbo.VMS_BackflushRepair_Backup
        (RepairBatch, RuleName, LogID, DayLogID, OldVisitStatus, OldActualOutTime, OldCheckedOutBy, OldApprovalRemarks)
    SELECT @Batch, 'R3_ParentOutToLastDayOut', v.LogID, NULL, v.VisitStatus, v.ActualOutTime, v.CheckedOutBy, v.ApprovalRemarks
    FROM dbo.VMS_VisitLog v WITH (UPDLOCK, HOLDLOCK) INNER JOIN @R3 r ON r.LogID = v.LogID;

    DECLARE @RunTag nvarchar(100) = N' | [BACKFLUSH_REPAIR ' + CONVERT(nvarchar(20), GETDATE(), 106) + N' '
                                  + LEFT(CONVERT(nvarchar(20), GETDATE(), 108), 5) + N': ';
    DECLARE @Rows int;

    /* ---- R1: parent Checked-Out (never attended) -> NoShow ---- */
    UPDATE v
    SET v.VisitStatus = 'NoShow',
        v.ActualOutTime = NULL,
        v.ApprovalRemarks = ISNULL(v.ApprovalRemarks, N'') + @RunTag
                            + N'Checked-Out->NoShow, Out '
                            + ISNULL(CONVERT(nvarchar(20), v.ActualOutTime, 120), N'-') + N' cleared]'
    FROM dbo.VMS_VisitLog v
    INNER JOIN @R1 r ON r.LogID = v.LogID
    WHERE v.ApprovalStatus = 'Approved'
      AND v.VisitStatus = 'Checked-Out'
      AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
      AND v.ActualInTime IS NULL;
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @CountR1
        THROW 59704, N'ABORT: R1 changed a different number of parent rows than previewed. Rolled back.', 1;

    /* ---- R2: open day rows under R1 parents -> NoShow ---- */
    UPDATE d
    SET d.VisitStatus = 'NoShow',
        d.CheckedOutBy = 'NIGHTLY_BACKFLUSH'
    FROM dbo.VMS_VisitDayLog d
    INNER JOIN @R2 r ON r.DayLogID = d.DayLogID
    WHERE d.IsDayApproved = 1
      AND ISNULL(d.VisitStatus, 'Scheduled') = 'Scheduled'
      AND d.ActualInTime IS NULL
      AND d.ActualOutTime IS NULL;
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @CountR2
        THROW 59705, N'ABORT: R2 changed a different number of day rows than previewed. Rolled back.', 1;

    /* ---- R3: parent Out -> latest approved day Out ---- */
    UPDATE v
    SET v.ApprovalRemarks = ISNULL(v.ApprovalRemarks, N'') + @RunTag
                            + N'Out ' + ISNULL(CONVERT(nvarchar(20), v.ActualOutTime, 120), N'-')
                            + N'->' + CONVERT(nvarchar(20), r.NewOut, 120) + N' (last day Out)]',
        v.ActualOutTime = r.NewOut
    FROM dbo.VMS_VisitLog v
    INNER JOIN @R3 r ON r.LogID = v.LogID
    WHERE v.ApprovalStatus = 'Approved'
      AND v.VisitStatus = 'Checked-Out'
      AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH';
    SET @Rows = @@ROWCOUNT;
    IF @Rows <> @CountR3
        THROW 59706, N'ABORT: R3 changed a different number of parent rows than previewed. Rolled back.', 1;

    /* ---- Post-checks ---- */
    IF EXISTS (SELECT 1 FROM dbo.VMS_VisitLog v
               WHERE v.ApprovalStatus = 'Approved' AND v.VisitStatus = 'Checked-Out'
                 AND v.CheckedOutBy = 'NIGHTLY_BACKFLUSH' AND v.ActualInTime IS NULL
                 AND NOT EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog d
                                 WHERE d.LogID = v.LogID AND d.ActualInTime IS NOT NULL))
       OR EXISTS (SELECT 1 FROM dbo.VMS_VisitDayLog d INNER JOIN @R1 r ON r.LogID = d.LogID
                  INNER JOIN dbo.VMS_VisitLog v ON v.LogID = d.LogID
                  WHERE d.IsDayApproved = 1 AND ISNULL(d.VisitStatus, 'Scheduled') = 'Scheduled'
                    AND d.VisitDate <= CAST(v.ValidUpto AS date))
       OR (SELECT COUNT(*) FROM dbo.VMS_BackflushRepair_Backup WHERE RepairBatch = @Batch)
          <> @CountR1 + @CountR2 + @CountR3
    BEGIN
        ROLLBACK TRAN;
        THROW 59707, N'ABORT: post-check failed. Transaction rolled back.', 1;
    END;

    COMMIT TRAN;
    PRINT N'COMMITTED | ' + @Db + N' | batch ' + CAST(@Batch AS nvarchar(20))
        + N' | R1 parents->NoShow ' + CAST(@CountR1 AS nvarchar(10))
        + N' | R2 days->NoShow ' + CAST(@CountR2 AS nvarchar(10))
        + N' | R3 parent Out fixed ' + CAST(@CountR3 AS nvarchar(10))
        + N' | prior values saved in dbo.VMS_BackflushRepair_Backup.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRAN;
    THROW;
END CATCH;
