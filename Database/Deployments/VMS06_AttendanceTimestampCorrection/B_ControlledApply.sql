/*
    VMS-06 B_ControlledApply.sql
    Creates dbo.usp_VMS_CorrectAttendanceTimestamp, seeds VMS.AttendanceTimestamp.Correct
    onto the existing VMS_Admin role, and skips least-privilege grants under sysadmin.
    Set @ConfirmDatabase to DB_NAME() before running.
    Leave @AppPrincipal NULL on the current sa / sysadmin UAT login.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NOT NULL
    DROP TABLE #Vms06Gate;

DECLARE @ConfirmDatabase sysname = NULL;

IF @ConfirmDatabase IS NULL OR @ConfirmDatabase <> DB_NAME()
    THROW 57720, N'ABORT: set @ConfirmDatabase to DB_NAME() before running.', 1;
IF DB_NAME() NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 57721, N'ABORT: database is not AnmolDristiDev or AnmolDristi.', 1;
IF @@TRANCOUNT <> 0
    THROW 57722, N'ABORT: this script must start with no open transaction.', 1;
IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NULL
    THROW 57729, N'ABORT: run 000_CreateAuditTable.sql first.', 1;

CREATE TABLE #Vms06Gate (Ok bit NOT NULL);
INSERT INTO #Vms06Gate (Ok) VALUES (1);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;

IF OBJECT_ID(N'dbo.usp_VMS_CorrectAttendanceTimestamp', N'P') IS NOT NULL
    DROP PROCEDURE dbo.usp_VMS_CorrectAttendanceTimestamp;
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;
GO

CREATE PROCEDURE dbo.usp_VMS_CorrectAttendanceTimestamp
(
      @LogID int
    , @DayLogID int = NULL
    , @HistoryID int = NULL
    , @ExpectedPath varchar(20)
    , @FieldName varchar(10)
    , @ExpectedOldValue datetime
    , @NewValue datetime
    , @CorrectionRequestId uniqueidentifier
    , @ActorUserId int
    , @ActorEmployeeCode varchar(50)
    , @ActorDisplayName nvarchar(200) = NULL
    , @IsImpersonated bit
    , @Reason nvarchar(500)
    , @ClientIp varchar(64) = NULL
    , @AppSessionId nvarchar(100) = NULL
    , @HistoryUpdated bit = 0 OUTPUT
    , @DayLogUpdated bit = 0 OUTPUT
    , @ParentUpdated bit = 0 OUTPUT
)
WITH EXECUTE AS OWNER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @HistoryUpdated = 0;
    SET @DayLogUpdated = 0;
    SET @ParentUpdated = 0;

    BEGIN TRY
        IF @IsImpersonated IS NULL OR @IsImpersonated <> 0
            THROW 57702, N'Impersonated sessions cannot correct attendance timestamps.', 1;
        IF @ActorUserId IS NULL OR @ActorUserId <= 0 OR NULLIF(LTRIM(RTRIM(@ActorEmployeeCode)), N'') IS NULL
            THROW 57701, N'Actor is not authorized.', 1;
        IF @Reason IS NULL OR LEN(LTRIM(RTRIM(@Reason))) = 0 OR LEN(@Reason) > 500
            THROW 57717, N'A correction reason is required.', 1;
        IF @ExpectedPath NOT IN (N'DayLogHistory', N'DayLogSnapshot', N'LegacyParent')
            OR @FieldName NOT IN (N'CheckIn', N'CheckOut')
            THROW 57704, N'The correction path or field is not recognized.', 1;
        IF @ExpectedOldValue IS NULL OR @NewValue IS NULL OR @CorrectionRequestId IS NULL
            THROW 57704, N'The correction request is incomplete.', 1;
        IF @NewValue = @ExpectedOldValue
            THROW 57716, N'The new timestamp is the same as the current timestamp.', 1;
        IF (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'VMS_Admin') <> 1
            THROW 57701, N'VMS_Admin role is ambiguous.', 1;
        IF NOT EXISTS (
            SELECT 1
            FROM dbo.MST_UserMaster u
            INNER JOIN dbo.UserRole ur ON ur.UserId = u.Id
            INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
            INNER JOIN dbo.RolePermission rp ON rp.RoleId = r.RoleId
            INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
            WHERE u.Id = @ActorUserId
              AND u.EmployeeCode = @ActorEmployeeCode
              AND u.EmployeeStatus = N'Active'
              AND r.RoleKey = N'VMS_Admin'
              AND r.IsSystem = 1
              AND p.PermissionKey = N'VMS.AttendanceTimestamp.Correct'
              AND p.IsObsolete = 0
        )
            THROW 57701, N'Actor is not authorized.', 1;

        BEGIN TRANSACTION;

        DECLARE @LockDay int;
        SELECT @LockDay = COUNT(*)
        FROM dbo.VMS_VisitDayLog WITH (UPDLOCK, HOLDLOCK)
        WHERE LogID = @LogID;

        DECLARE @ApprovalStatus varchar(20);
        DECLARE @VisitStatus varchar(20);
        DECLARE @ApprovedOn datetime;
        DECLARE @ValidFrom datetime;
        DECLARE @ValidUpto datetime;
        DECLARE @ParentIn datetime;
        DECLARE @ParentOut datetime;

        SELECT
              @ApprovalStatus = ApprovalStatus
            , @VisitStatus = VisitStatus
            , @ApprovedOn = ApprovedOn
            , @ValidFrom = ValidFrom
            , @ValidUpto = ValidUpto
            , @ParentIn = ActualInTime
            , @ParentOut = ActualOutTime
        FROM dbo.VMS_VisitLog WITH (UPDLOCK, HOLDLOCK)
        WHERE LogID = @LogID;

        IF @@ROWCOUNT <> 1
            THROW 57703, N'The visit was not found.', 1;

        DECLARE @LockHist int;
        SELECT @LockHist = COUNT(*)
        FROM dbo.VMS_VisitAttendanceHistory WITH (UPDLOCK, HOLDLOCK)
        WHERE LogID = @LogID;

        IF EXISTS (
            SELECT 1
            FROM dbo.VMS_AttendanceTimestampCorrectionAudit WITH (UPDLOCK, HOLDLOCK)
            WHERE CorrectionRequestId = @CorrectionRequestId
        )
            THROW 57714, N'This correction request was already saved.', 1;

        IF @ApprovalStatus <> N'Approved'
            OR @VisitStatus NOT IN (N'Scheduled', N'Checked-In', N'Checked-Out')
            THROW 57703, N'The visit is not eligible for timestamp correction.', 1;

        DECLARE @Resolved varchar(20);
        IF @HistoryID IS NOT NULL
        BEGIN
            IF @DayLogID IS NULL
                OR NOT EXISTS (
                    SELECT 1
                    FROM dbo.VMS_VisitAttendanceHistory
                    WHERE HistoryID = @HistoryID
                      AND LogID = @LogID
                      AND DayLogID = @DayLogID
                )
                THROW 57704, N'The attendance history row does not belong to this visit.', 1;
            SET @Resolved = N'DayLogHistory';
        END
        ELSE IF @DayLogID IS NOT NULL
        BEGIN
            IF (
                SELECT COUNT(*)
                FROM dbo.VMS_VisitAttendanceHistory
                WHERE DayLogID = @DayLogID
            ) <> 0
                THROW 57704, N'History exists for this day. The snapshot path is rejected.', 1;
            IF NOT EXISTS (
                SELECT 1
                FROM dbo.VMS_VisitDayLog
                WHERE DayLogID = @DayLogID
                  AND LogID = @LogID
            )
                THROW 57704, N'The day record does not belong to this visit.', 1;
            SET @Resolved = N'DayLogSnapshot';
        END
        ELSE
        BEGIN
            IF @LockDay <> 0 OR @LockHist <> 0
                THROW 57704, N'A day or history row exists. The legacy path is rejected.', 1;
            SET @Resolved = N'LegacyParent';
        END

        IF @Resolved <> @ExpectedPath
            THROW 57704, N'The attendance path does not match the requested path.', 1;

        DECLARE @DayStatus varchar(20);
        DECLARE @DayApproved bit;
        DECLARE @DayIn datetime;
        DECLARE @DayOut datetime;
        DECLARE @DayFrom datetime;
        DECLARE @DayTo datetime;
        DECLARE @CorrectionDate date;

        IF @Resolved IN (N'DayLogHistory', N'DayLogSnapshot')
        BEGIN
            SELECT
                  @DayStatus = VisitStatus
                , @DayApproved = IsDayApproved
                , @DayIn = ActualInTime
                , @DayOut = ActualOutTime
                , @DayFrom = DayValidFrom
                , @DayTo = DayValidUpto
                , @CorrectionDate = VisitDate
            FROM dbo.VMS_VisitDayLog
            WHERE DayLogID = @DayLogID
              AND LogID = @LogID;

            IF @@ROWCOUNT <> 1
                THROW 57704, N'The day record does not belong to this visit.', 1;
            IF ISNULL(@DayApproved, 0) <> 1 OR ISNULL(@DayStatus, N'') = N'Cancelled'
                THROW 57703, N'The visit day is not an approved attendance day.', 1;

            DECLARE @OpenHist int = (
                SELECT COUNT(*)
                FROM dbo.VMS_VisitAttendanceHistory
                WHERE DayLogID = @DayLogID
                  AND CheckOutTime IS NULL
            );
            DECLARE @DayIsOpen bit = CASE
                WHEN @DayStatus = N'Checked-In' AND @DayOut IS NULL THEN 1
                ELSE 0
            END;
            IF @OpenHist > 1
                OR (@OpenHist = 1 AND @DayIsOpen = 0)
                OR (@OpenHist = 0 AND @DayIsOpen = 1)
                THROW 57709, N'Attendance history does not match the day record.', 1;
        END
        ELSE
        BEGIN
            IF @ParentIn IS NULL
                THROW 57703, N'The visit has no check-in timestamp to correct.', 1;
            SET @CorrectionDate = CAST(@ExpectedOldValue AS date);
        END

        IF @FieldName = N'CheckOut' AND @Resolved = N'DayLogSnapshot' AND ISNULL(@DayStatus, N'') <> N'Checked-Out'
            THROW 57708, N'Check-out correction requires a closed cycle.', 1;
        IF @FieldName = N'CheckOut' AND @Resolved = N'LegacyParent' AND @VisitStatus <> N'Checked-Out'
            THROW 57708, N'Check-out correction requires a closed cycle.', 1;

        DECLARE @BoundFrom datetime = CASE WHEN @Resolved = N'LegacyParent' THEN @ValidFrom ELSE @DayFrom END;
        DECLARE @BoundTo datetime = CASE WHEN @Resolved = N'LegacyParent' THEN @ValidUpto ELSE @DayTo END;
        IF @ApprovedOn IS NULL OR @BoundFrom IS NULL OR @BoundTo IS NULL
            OR @NewValue < @ApprovedOn
            OR @NewValue > GETDATE()
            OR @NewValue < @BoundFrom
            OR @NewValue > @BoundTo
            THROW 57707, N'The new timestamp is outside the approved bounds.', 1;

        DECLARE @Cycle TABLE
        (
              VisitDate date NOT NULL
            , CheckIn datetime NOT NULL
            , CheckOut datetime NULL
            , IsTarget bit NOT NULL
            , DayLogID int NULL
            , HistoryID int NULL
        );

        INSERT INTO @Cycle (VisitDate, CheckIn, CheckOut, IsTarget, DayLogID, HistoryID)
        SELECT
              d.VisitDate
            , h.CheckInTime
            , h.CheckOutTime
            , CASE WHEN h.HistoryID = @HistoryID THEN 1 ELSE 0 END
            , h.DayLogID
            , h.HistoryID
        FROM dbo.VMS_VisitAttendanceHistory h
        INNER JOIN dbo.VMS_VisitDayLog d ON d.DayLogID = h.DayLogID AND d.LogID = h.LogID
        WHERE h.LogID = @LogID;

        INSERT INTO @Cycle (VisitDate, CheckIn, CheckOut, IsTarget, DayLogID, HistoryID)
        SELECT
              d.VisitDate
            , d.ActualInTime
            , d.ActualOutTime
            , CASE WHEN @Resolved = N'DayLogSnapshot' AND d.DayLogID = @DayLogID THEN 1 ELSE 0 END
            , d.DayLogID
            , NULL
        FROM dbo.VMS_VisitDayLog d
        WHERE d.LogID = @LogID
          AND d.ActualInTime IS NOT NULL
          AND NOT EXISTS (
                SELECT 1
                FROM dbo.VMS_VisitAttendanceHistory h
                WHERE h.DayLogID = d.DayLogID
            );

        IF @Resolved = N'LegacyParent'
        BEGIN
            INSERT INTO @Cycle (VisitDate, CheckIn, CheckOut, IsTarget, DayLogID, HistoryID)
            VALUES (CAST(@ExpectedOldValue AS date), @ParentIn, @ParentOut, 1, NULL, NULL);
        END

        IF (SELECT COUNT(*) FROM @Cycle WHERE IsTarget = 1) <> 1
            THROW 57704, N'The correction target could not be resolved.', 1;

        DECLARE @TargetIn datetime;
        DECLARE @TargetOut datetime;
        DECLARE @WasOpen bit;
        SELECT @TargetIn = CheckIn, @TargetOut = CheckOut
        FROM @Cycle
        WHERE IsTarget = 1;
        SET @WasOpen = CASE WHEN @TargetOut IS NULL THEN 1 ELSE 0 END;

        IF @FieldName = N'CheckOut' AND @TargetOut IS NULL
            THROW 57708, N'Check-out cannot be added to an open cycle.', 1;
        IF @FieldName = N'CheckIn' AND @TargetIn <> @ExpectedOldValue
            THROW 57705, N'The current timestamp no longer matches.', 1;
        IF @FieldName = N'CheckOut' AND @TargetOut <> @ExpectedOldValue
            THROW 57705, N'The current timestamp no longer matches.', 1;

        IF @FieldName = N'CheckIn'
            UPDATE @Cycle SET CheckIn = @NewValue WHERE IsTarget = 1;
        ELSE
            UPDATE @Cycle SET CheckOut = @NewValue WHERE IsTarget = 1;

        IF EXISTS (SELECT CheckIn FROM @Cycle GROUP BY CheckIn HAVING COUNT(*) > 1)
            THROW 57706, N'The new timestamp duplicates another check-in.', 1;

        IF EXISTS (
            SELECT 1
            FROM @Cycle
            WHERE CheckOut IS NOT NULL
              AND CheckIn >= CheckOut
        )
            THROW 57706, N'The new timestamp breaks check-in and check-out order.', 1;

        DECLARE @ChronologyBreak int;
        ;WITH ordered AS (
            SELECT
                  CheckIn
                , CheckOut
                , ROW_NUMBER() OVER (ORDER BY CheckIn) AS rn
                , COUNT(*) OVER () AS cnt
            FROM @Cycle
        )
        SELECT @ChronologyBreak = COUNT(*)
        FROM ordered a
        LEFT JOIN ordered b ON b.rn = a.rn + 1
        WHERE (a.CheckOut IS NULL AND a.rn <> a.cnt)
           OR (b.CheckIn IS NOT NULL AND (a.CheckOut IS NULL OR a.CheckOut >= b.CheckIn));
        IF ISNULL(@ChronologyBreak, 0) > 0
            THROW 57706, N'The new timestamp overlaps another attendance cycle.', 1;

        DECLARE @MaxVisitDate date = (SELECT MAX(VisitDate) FROM @Cycle);
        DECLARE @MaxInOnDate datetime = (
            SELECT MAX(CheckIn) FROM @Cycle WHERE VisitDate = @MaxVisitDate
        );
        IF (
            SELECT COUNT(*)
            FROM @Cycle
            WHERE VisitDate = @MaxVisitDate
              AND CheckIn = @MaxInOnDate
        ) <> 1
            THROW 57706, N'The latest attendance cycle is tied.', 1;

        DECLARE @TargetIsLatest bit = CASE WHEN EXISTS (
            SELECT 1
            FROM @Cycle
            WHERE IsTarget = 1
              AND VisitDate = @MaxVisitDate
              AND CheckIn = @MaxInOnDate
        ) THEN 1 ELSE 0 END;

        DECLARE @TargetCheckIn datetime = (SELECT CheckIn FROM @Cycle WHERE IsTarget = 1);
        DECLARE @DayMaxIn datetime = (
            SELECT MAX(CheckIn) FROM @Cycle WHERE DayLogID = @DayLogID
        );
        DECLARE @IsDayLatest bit = CASE
            WHEN @DayLogID IS NOT NULL AND @TargetCheckIn = @DayMaxIn THEN 1
            ELSE 0
        END;

        IF @Resolved = N'DayLogHistory'
        BEGIN
            IF @FieldName = N'CheckIn'
                UPDATE dbo.VMS_VisitAttendanceHistory
                SET CheckInTime = @NewValue
                WHERE HistoryID = @HistoryID
                  AND LogID = @LogID
                  AND DayLogID = @DayLogID
                  AND CheckInTime = @ExpectedOldValue;
            ELSE
                UPDATE dbo.VMS_VisitAttendanceHistory
                SET CheckOutTime = @NewValue
                WHERE HistoryID = @HistoryID
                  AND LogID = @LogID
                  AND DayLogID = @DayLogID
                  AND CheckOutTime = @ExpectedOldValue;
            IF @@ROWCOUNT <> 1
                THROW 57705, N'The current timestamp no longer matches.', 1;
            SET @HistoryUpdated = 1;

            IF @IsDayLatest = 1
            BEGIN
                IF @FieldName = N'CheckIn' AND (@DayIn IS NULL OR @DayIn <> @ExpectedOldValue)
                    THROW 57705, N'The day snapshot does not match this cycle.', 1;
                IF @FieldName = N'CheckOut' AND (@DayOut IS NULL OR @DayOut <> @ExpectedOldValue)
                    THROW 57705, N'The day snapshot does not match this cycle.', 1;
                IF @FieldName = N'CheckIn'
                    UPDATE dbo.VMS_VisitDayLog
                    SET ActualInTime = @NewValue
                    WHERE DayLogID = @DayLogID
                      AND LogID = @LogID
                      AND ActualInTime = @ExpectedOldValue;
                ELSE
                    UPDATE dbo.VMS_VisitDayLog
                    SET ActualOutTime = @NewValue
                    WHERE DayLogID = @DayLogID
                      AND LogID = @LogID
                      AND ActualOutTime = @ExpectedOldValue;
                IF @@ROWCOUNT <> 1
                    THROW 57705, N'The day snapshot does not match this cycle.', 1;
                SET @DayLogUpdated = 1;
            END
        END
        ELSE IF @Resolved = N'DayLogSnapshot'
        BEGIN
            IF @FieldName = N'CheckIn'
                UPDATE dbo.VMS_VisitDayLog
                SET ActualInTime = @NewValue
                WHERE DayLogID = @DayLogID
                  AND LogID = @LogID
                  AND ActualInTime = @ExpectedOldValue;
            ELSE
                UPDATE dbo.VMS_VisitDayLog
                SET ActualOutTime = @NewValue
                WHERE DayLogID = @DayLogID
                  AND LogID = @LogID
                  AND ActualOutTime = @ExpectedOldValue;
            IF @@ROWCOUNT <> 1
                THROW 57705, N'The current timestamp no longer matches.', 1;
            SET @DayLogUpdated = 1;
        END

        IF @Resolved = N'LegacyParent' OR @TargetIsLatest = 1
        BEGIN
            IF @Resolved <> N'LegacyParent'
            BEGIN
                IF @FieldName = N'CheckIn' AND (@ParentIn IS NULL OR @ParentIn <> @ExpectedOldValue)
                    THROW 57710, N'The visit header time does not match this cycle.', 1;
                IF @FieldName = N'CheckOut' AND (@ParentOut IS NULL OR @ParentOut <> @ExpectedOldValue)
                    THROW 57710, N'The visit header time does not match this cycle.', 1;
            END
            ELSE IF @FieldName = N'CheckOut' AND (@ParentOut IS NULL OR @ParentOut <> @ExpectedOldValue)
                THROW 57705, N'The current timestamp no longer matches.', 1;
            ELSE IF @FieldName = N'CheckIn' AND (@ParentIn IS NULL OR @ParentIn <> @ExpectedOldValue)
                THROW 57705, N'The current timestamp no longer matches.', 1;

            IF @FieldName = N'CheckIn'
                UPDATE dbo.VMS_VisitLog
                SET ActualInTime = @NewValue
                WHERE LogID = @LogID
                  AND ActualInTime = @ExpectedOldValue
                  AND ApprovalStatus = N'Approved'
                  AND VisitStatus IN (N'Scheduled', N'Checked-In', N'Checked-Out');
            ELSE
                UPDATE dbo.VMS_VisitLog
                SET ActualOutTime = @NewValue
                WHERE LogID = @LogID
                  AND ActualOutTime = @ExpectedOldValue
                  AND ApprovalStatus = N'Approved'
                  AND VisitStatus IN (N'Scheduled', N'Checked-In', N'Checked-Out');
            IF @@ROWCOUNT <> 1
                THROW 57705, N'The visit header time does not match this cycle.', 1;
            SET @ParentUpdated = 1;
        END

        INSERT INTO dbo.VMS_AttendanceTimestampCorrectionAudit
        (
              CorrectionRequestId, LogID, DayLogID, HistoryID, CorrectionPath, FieldName
            , CorrectionDate, WasOpenCycle, OldValue, NewValue
            , HistoryUpdated, HistoryOldValue, HistoryNewValue
            , DayLogUpdated, DayLogOldValue, DayLogNewValue
            , ParentUpdated, ParentOldValue, ParentNewValue
            , ActorUserId, ActorEmployeeCode, ActorDisplayName
            , PermissionKey, IsImpersonated, Reason, ClientIp, AppSessionId
        )
        VALUES
        (
              @CorrectionRequestId
            , @LogID
            , CASE WHEN @Resolved = N'LegacyParent' THEN NULL ELSE @DayLogID END
            , CASE WHEN @Resolved = N'DayLogHistory' THEN @HistoryID ELSE NULL END
            , @Resolved
            , @FieldName
            , @CorrectionDate
            , @WasOpen
            , @ExpectedOldValue
            , @NewValue
            , @HistoryUpdated
            , CASE WHEN @HistoryUpdated = 1 THEN @ExpectedOldValue END
            , CASE WHEN @HistoryUpdated = 1 THEN @NewValue END
            , @DayLogUpdated
            , CASE WHEN @DayLogUpdated = 1 THEN @ExpectedOldValue END
            , CASE WHEN @DayLogUpdated = 1 THEN @NewValue END
            , @ParentUpdated
            , CASE WHEN @ParentUpdated = 1 THEN @ExpectedOldValue END
            , CASE WHEN @ParentUpdated = 1 THEN @NewValue END
            , @ActorUserId
            , @ActorEmployeeCode
            , LEFT(@ActorDisplayName, 200)
            , N'VMS.AttendanceTimestamp.Correct'
            , 0
            , @Reason
            , LEFT(@ClientIp, 64)
            , LEFT(@AppSessionId, 100)
        );
        IF @@ROWCOUNT <> 1
            THROW 57715, N'The correction audit row was not written.', 1;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;

SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'VMS_Admin') <> 1
    THROW 57711, N'ABORT: expected exactly one Role with RoleKey VMS_Admin.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'VMS_Admin' AND IsSystem = 1)
    THROW 57711, N'ABORT: the VMS_Admin role is not IsSystem = 1.', 1;

DECLARE @RoleId int = (
    SELECT RoleId
    FROM dbo.Role
    WHERE RoleKey = N'VMS_Admin'
      AND IsSystem = 1
);

IF EXISTS (
    SELECT 1
    FROM dbo.Permission WITH (UPDLOCK, HOLDLOCK)
    WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct'
      AND IsObsolete = 1
)
    THROW 57712, N'ABORT: permission exists but is obsolete.', 1;

DECLARE @IncludeCreatedAtIst bit = CASE WHEN EXISTS (
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID(N'dbo.Permission')
      AND name = N'CreatedAtIST'
      AND is_nullable = 0
      AND is_computed = 0
      AND default_object_id = 0
) THEN 1 ELSE 0 END;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.Permission WITH (UPDLOCK, HOLDLOCK)
    WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct'
)
BEGIN
    IF @IncludeCreatedAtIst = 1
        INSERT INTO dbo.Permission
        (
              PermissionKey, PermissionName, PermissionType, PagePath, ControlId
            , IsObsolete, CreatedBy, CreatedAtUTC, CreatedAtIST
        )
        VALUES
        (
              N'VMS.AttendanceTimestamp.Correct'
            , N'VMS attendance timestamp correction'
            , N'Business'
            , N'~/VMS_AdminPending.aspx'
            , NULL
            , 0
            , N'SYSTEM'
            , SYSUTCDATETIME()
            , SYSUTCDATETIME()
        );
    ELSE
        INSERT INTO dbo.Permission
        (
              PermissionKey, PermissionName, PermissionType, PagePath, ControlId
            , IsObsolete, CreatedBy, CreatedAtUTC
        )
        VALUES
        (
              N'VMS.AttendanceTimestamp.Correct'
            , N'VMS attendance timestamp correction'
            , N'Business'
            , N'~/VMS_AdminPending.aspx'
            , NULL
            , 0
            , N'SYSTEM'
            , SYSUTCDATETIME()
        );
END

IF (SELECT COUNT(*) FROM dbo.Permission WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct') <> 1
    THROW 57713, N'ABORT: permission key is not unique.', 1;

DECLARE @PermissionId int = (
    SELECT PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct'
      AND IsObsolete = 0
      AND PermissionType = N'Business'
      AND PagePath = N'~/VMS_AdminPending.aspx'
);

IF @PermissionId IS NULL
    THROW 57713, N'ABORT: the permission row does not match the approved type and path.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.RolePermission WITH (UPDLOCK, HOLDLOCK)
    WHERE RoleId = @RoleId
      AND PermissionId = @PermissionId
)
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    VALUES (@RoleId, @PermissionId);

COMMIT TRANSACTION;
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;

/*
    Leave @AppPrincipal NULL while the executing login is sa / sysadmin.
    This block never DENYs sa or dbo.
*/
DECLARE @AppPrincipal sysname = NULL;

IF IS_SRVROLEMEMBER(N'sysadmin') = 1
    OR @AppPrincipal IS NULL
    OR LTRIM(RTRIM(@AppPrincipal)) = N''
BEGIN
    PRINT N'SKIP least-privilege grants: executing login is sysadmin or @AppPrincipal was not supplied. Audit immutability is not established.';
END
ELSE IF @AppPrincipal IN (N'sa', N'dbo')
    OR IS_SRVROLEMEMBER(N'sysadmin', @AppPrincipal) = 1
    THROW 57730, N'ABORT: refusing grants for sa, dbo, or a sysadmin principal.', 1;
ELSE IF DATABASE_PRINCIPAL_ID(@AppPrincipal) IS NULL
    THROW 57730, N'ABORT: @AppPrincipal is not a user in this database.', 1;
ELSE IF EXISTS (
    SELECT 1
    FROM sys.database_role_members rm
    INNER JOIN sys.database_principals rolePrincipal ON rolePrincipal.principal_id = rm.role_principal_id
    INNER JOIN sys.database_principals memberPrincipal ON memberPrincipal.principal_id = rm.member_principal_id
    WHERE memberPrincipal.name = @AppPrincipal
      AND rolePrincipal.name IN (N'db_owner', N'db_ddladmin')
)
    THROW 57730, N'ABORT: @AppPrincipal is db_owner or db_ddladmin.', 1;
ELSE
BEGIN
    DECLARE @GrantSql nvarchar(400) =
        N'GRANT EXECUTE ON dbo.usp_VMS_CorrectAttendanceTimestamp TO ' + QUOTENAME(@AppPrincipal);
    DECLARE @DenySql nvarchar(400) =
        N'DENY INSERT, UPDATE, DELETE, ALTER ON dbo.VMS_AttendanceTimestampCorrectionAudit TO ' + QUOTENAME(@AppPrincipal);
    EXEC sys.sp_executesql @GrantSql;
    EXEC sys.sp_executesql @DenySql;
    PRINT N'Least-privilege EXECUTE grant and audit-table DENY applied to the supplied principal. SELECT was not granted.';
END
GO
