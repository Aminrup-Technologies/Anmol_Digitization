/*
    VMS-06 A_Preflight.sql
    Read-only. No INSERT, UPDATE, DELETE, MERGE, or DDL.
    Set @ConfirmDatabase to DB_NAME() before running.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

DECLARE @ConfirmDatabase sysname = NULL;

IF @ConfirmDatabase IS NULL OR @ConfirmDatabase <> DB_NAME()
    THROW 57720, N'ABORT: set @ConfirmDatabase to DB_NAME() before running.', 1;
IF DB_NAME() NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 57721, N'ABORT: database is not AnmolDristiDev or AnmolDristi.', 1;
IF @@TRANCOUNT <> 0
    THROW 57722, N'ABORT: preflight must start with no open transaction.', 1;

SELECT
      DB_NAME() AS DatabaseName
    , @@SERVERNAME AS ServerName
    , ORIGINAL_LOGIN() AS OriginalLogin
    , USER_NAME() AS DatabaseUser
    , IS_SRVROLEMEMBER(N'sysadmin') AS IsSysAdmin
    , IS_MEMBER(N'db_owner') AS IsDbOwner;

IF OBJECT_ID(N'dbo.VMS_VisitAttendanceHistory', N'U') IS NULL
    THROW 57726, N'ABORT: dbo.VMS_VisitAttendanceHistory is missing.', 1;

IF COL_LENGTH(N'dbo.VMS_VisitAttendanceHistory', N'HistoryID') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitAttendanceHistory', N'LogID') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitAttendanceHistory', N'DayLogID') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitAttendanceHistory', N'CheckInTime') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitAttendanceHistory', N'CheckOutTime') IS NULL
    THROW 57726, N'ABORT: VMS_VisitAttendanceHistory is missing an expected column.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VMS_VisitAttendanceHistory')
      AND name = N'UQ_VMS_VisitAttendanceHistory_OpenDayLog'
      AND has_filter = 1
)
    THROW 57726, N'ABORT: filtered unique index UQ_VMS_VisitAttendanceHistory_OpenDayLog is missing.', 1;

IF COL_LENGTH(N'dbo.VMS_VisitDayLog', N'VisitDate') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitDayLog', N'DayValidFrom') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitDayLog', N'DayValidUpto') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitDayLog', N'ActualInTime') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitDayLog', N'ActualOutTime') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitDayLog', N'IsDayApproved') IS NULL
    THROW 57726, N'ABORT: VMS_VisitDayLog is missing an expected column.', 1;

IF COL_LENGTH(N'dbo.VMS_VisitLog', N'ApprovalStatus') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'VisitStatus') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'ActualInTime') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'ActualOutTime') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'ApprovedOn') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'ValidFrom') IS NULL
    OR COL_LENGTH(N'dbo.VMS_VisitLog', N'ValidUpto') IS NULL
    THROW 57726, N'ABORT: VMS_VisitLog is missing an expected column.', 1;

IF EXISTS (
    SELECT 1
    FROM sys.triggers
    WHERE parent_id IN (
            OBJECT_ID(N'dbo.VMS_VisitLog'),
            OBJECT_ID(N'dbo.VMS_VisitDayLog'),
            OBJECT_ID(N'dbo.VMS_VisitAttendanceHistory')
        )
)
    THROW 57727, N'ABORT: a trigger exists on a VMS attendance table. Refusing to apply under unknown trigger side effects.', 1;

IF (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'VMS_Admin') <> 1
    THROW 57711, N'ABORT: expected exactly one Role with RoleKey VMS_Admin.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'VMS_Admin' AND IsSystem = 1)
    THROW 57711, N'ABORT: the VMS_Admin role is not IsSystem = 1.', 1;

IF (SELECT COUNT(*) FROM dbo.Permission WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct') > 1
    THROW 57713, N'ABORT: permission key is not unique.', 1;
IF EXISTS (
    SELECT 1
    FROM dbo.Permission
    WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct'
      AND IsObsolete = 1
)
    THROW 57712, N'ABORT: permission exists but is obsolete.', 1;

SELECT c.name AS ColumnName, c.is_nullable, c.is_computed, c.default_object_id
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.Permission')
  AND c.name IN (N'ControlId', N'CreatedAtUTC', N'CreatedAtIST', N'PermissionType', N'PagePath');

SELECT DISTINCT PermissionType
FROM dbo.Permission
WHERE PermissionType IS NOT NULL
ORDER BY PermissionType;

SELECT c.name AS ColumnName
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.Role')
ORDER BY c.column_id;

SELECT c.name AS ColumnName
FROM sys.columns c
WHERE c.object_id = OBJECT_ID(N'dbo.UserRole')
ORDER BY c.column_id;

IF EXISTS (
    SELECT 1
    FROM sys.messages
    WHERE message_id BETWEEN 57701 AND 57799
)
    THROW 57728, N'ABORT: sys.messages already defines a VMS-06 error number.', 1;

IF EXISTS (
    SELECT 1
    FROM sys.sql_modules m
    INNER JOIN sys.objects o ON o.object_id = m.object_id
    WHERE o.name NOT IN (N'usp_VMS_CorrectAttendanceTimestamp', N'TR_VMS_ATCA_PreventMutation')
      AND m.definition LIKE N'%THROW 577%'
)
    THROW 57728, N'ABORT: another module already uses a THROW 577xx error.', 1;

IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NOT NULL
BEGIN
    IF COL_LENGTH(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'CorrectionRequestId') IS NULL
        OR COL_LENGTH(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'CorrectionDate') IS NULL
        OR COL_LENGTH(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'OldValue') IS NULL
        OR COL_LENGTH(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'NewValue') IS NULL
        THROW 57729, N'ABORT: audit table exists but is missing an expected column.', 1;
    IF EXISTS (
        SELECT 1
        FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
          AND name = N'CK_VMS_ATCA_Dates'
    )
        THROW 57729, N'ABORT: same-calendar-day check CK_VMS_ATCA_Dates is present.', 1;
END

PRINT N'PREFLIGHT PASS';
GO
