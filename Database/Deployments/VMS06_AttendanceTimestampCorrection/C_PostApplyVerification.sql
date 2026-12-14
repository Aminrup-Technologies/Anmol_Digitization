/*
    VMS-06 C_PostApplyVerification.sql
    Read-only checks after 000 and B. Does not probe UPDATE or DELETE.
    A run as sa is not an audit-immutability pass.
    Set @ConfirmDatabase to DB_NAME() before running.
    Set @ExpectEmptyAudit = 0 only when re-checking after real corrections exist.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL READ COMMITTED;

DECLARE @ConfirmDatabase sysname = NULL;
DECLARE @ExpectEmptyAudit bit = 1;

IF @ConfirmDatabase IS NULL OR @ConfirmDatabase <> DB_NAME()
    THROW 57720, N'ABORT: set @ConfirmDatabase to DB_NAME() before running.', 1;
IF DB_NAME() NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 57721, N'ABORT: database is not AnmolDristiDev or AnmolDristi.', 1;

IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NULL
    OR OBJECT_ID(N'dbo.usp_VMS_CorrectAttendanceTimestamp', N'P') IS NULL
    OR OBJECT_ID(N'dbo.TR_VMS_ATCA_PreventMutation', N'TR') IS NULL
    THROW 57729, N'ABORT: audit table, procedure, or trigger is missing.', 1;

IF EXISTS (
    SELECT 1
    FROM sys.triggers
    WHERE name = N'TR_VMS_ATCA_PreventMutation'
      AND is_disabled = 1
)
    THROW 57729, N'ABORT: the mutation trigger is disabled.', 1;

IF OBJECT_DEFINITION(OBJECT_ID(N'dbo.usp_VMS_CorrectAttendanceTimestamp')) NOT LIKE N'%EXECUTE AS OWNER%'
    THROW 57729, N'ABORT: the procedure is not EXECUTE AS OWNER.', 1;

IF EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE parent_object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND name = N'CK_VMS_ATCA_Dates'
)
    THROW 57729, N'ABORT: same-calendar-day check CK_VMS_ATCA_Dates is present.', 1;

DECLARE @ExpectedChecks TABLE (ConstraintName sysname NOT NULL);
INSERT INTO @ExpectedChecks (ConstraintName)
VALUES
    (N'CK_VMS_ATCA_Path'),
    (N'CK_VMS_ATCA_Field'),
    (N'CK_VMS_ATCA_Change'),
    (N'CK_VMS_ATCA_OpenCycle'),
    (N'CK_VMS_ATCA_NotImpersonated'),
    (N'CK_VMS_ATCA_Permission'),
    (N'CK_VMS_ATCA_Reason'),
    (N'CK_VMS_ATCA_HistFlag'),
    (N'CK_VMS_ATCA_DayFlag'),
    (N'CK_VMS_ATCA_ParentFlag'),
    (N'CK_VMS_ATCA_PathShape');

IF EXISTS (
    SELECT 1
    FROM @ExpectedChecks expected
    WHERE NOT EXISTS (
        SELECT 1
        FROM sys.check_constraints cc
        WHERE cc.parent_object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
          AND cc.name = expected.ConstraintName
          AND cc.is_not_trusted = 0
          AND cc.is_disabled = 0
    )
)
    THROW 57729, N'ABORT: an audit check constraint is missing, disabled, or not trusted.', 1;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND name = N'UQ_VMS_ATCA_RequestId'
      AND is_unique = 1
)
    THROW 57729, N'ABORT: CorrectionRequestId is not unique.', 1;

IF (
    SELECT COUNT(*)
    FROM dbo.Permission
    WHERE PermissionKey = N'VMS.AttendanceTimestamp.Correct'
      AND IsObsolete = 0
      AND PermissionType = N'Business'
      AND PagePath = N'~/VMS_AdminPending.aspx'
      AND ControlId IS NULL
) <> 1
    THROW 57713, N'ABORT: the permission row is missing or does not match the approved shape.', 1;

IF (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE r.RoleKey = N'VMS_Admin'
      AND r.IsSystem = 1
      AND p.PermissionKey = N'VMS.AttendanceTimestamp.Correct'
) <> 1
    THROW 57711, N'ABORT: VMS_Admin is not mapped to the correction permission.', 1;

/* Covers public and named principals. Does not prove protection against sysadmin, db_owner, or dbo. */
DECLARE @DirectGrants nvarchar(1800) = STUFF((
    SELECT N'; ' + dp.permission_name + N' TO ' + QUOTENAME(pr.name)
    FROM sys.database_permissions dp
    INNER JOIN sys.database_principals pr ON pr.principal_id = dp.grantee_principal_id
    WHERE dp.major_id = OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit')
      AND dp.class_desc = N'OBJECT_OR_COLUMN'
      AND dp.state_desc IN (N'GRANT', N'GRANT_WITH_GRANT_OPTION')
      AND dp.permission_name IN (N'INSERT', N'UPDATE', N'DELETE', N'SELECT')
      AND pr.name <> N'dbo'
    FOR XML PATH(N''), TYPE).value(N'.', N'nvarchar(max)'), 1, 2, N'');
IF @DirectGrants IS NOT NULL
BEGIN
    DECLARE @GrantMessage nvarchar(2048) = N'ABORT: direct audit-table grant exists: ' + @DirectGrants + N'.';
    THROW 57730, @GrantMessage, 1;
END

DECLARE @AuditRows int = (SELECT COUNT(*) FROM dbo.VMS_AttendanceTimestampCorrectionAudit);
IF @ExpectEmptyAudit = 1 AND @AuditRows <> 0
    THROW 57729, N'ABORT: audit table is not empty. This check is for the immediate post-apply window.', 1;

SELECT
      DB_NAME() AS DatabaseName
    , ORIGINAL_LOGIN() AS OriginalLogin
    , IS_SRVROLEMEMBER(N'sysadmin') AS IsSysAdmin
    , @AuditRows AS AuditRows
    , N'Not an immutability pass when IsSysAdmin = 1' AS Immutability;

PRINT N'POST-APPLY VERIFICATION PASS';
GO
