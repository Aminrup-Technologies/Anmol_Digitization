/*
    VMS-06 D_Rollback.sql
    Set @ConfirmDatabase to DB_NAME() and @RollbackMode to R1, R2, or R3.
    R2 aborts when any audit row exists. R3 does not delete audit rows.
    R2/R3 never delete the permission row or any RolePermission mapping: no durable marker proves
    this deployment created them. Both are kept for manual owner review.
*/

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NOT NULL
    DROP TABLE #Vms06Gate;

DECLARE @ConfirmDatabase sysname = NULL;
DECLARE @RollbackMode char(2) = NULL;
DECLARE @AppPrincipal sysname = NULL;

IF @ConfirmDatabase IS NULL OR @ConfirmDatabase <> DB_NAME()
    THROW 57720, N'ABORT: set @ConfirmDatabase to DB_NAME() before running.', 1;
IF DB_NAME() NOT IN (N'AnmolDristiDev', N'AnmolDristi')
    THROW 57721, N'ABORT: database is not AnmolDristiDev or AnmolDristi.', 1;
IF @@TRANCOUNT <> 0
    THROW 57722, N'ABORT: this script must start with no open transaction.', 1;
IF @RollbackMode NOT IN (N'R1', N'R2', N'R3')
    THROW 57731, N'ABORT: set @RollbackMode to R1, R2, or R3.', 1;

CREATE TABLE #Vms06Gate (Ok bit NOT NULL, RollbackMode char(2) NOT NULL, AppPrincipal sysname NULL);
INSERT INTO #Vms06Gate (Ok, RollbackMode, AppPrincipal)
VALUES (1, @RollbackMode, @AppPrincipal);
GO

IF OBJECT_ID(N'tempdb..#Vms06Gate') IS NULL
    THROW 57720, N'ABORT: database confirmation did not pass.', 1;

DECLARE @RollbackMode char(2) = (SELECT RollbackMode FROM #Vms06Gate);
DECLARE @AppPrincipal sysname = (SELECT AppPrincipal FROM #Vms06Gate);
DECLARE @AuditRows int = 0;

IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NOT NULL
    SET @AuditRows = (SELECT COUNT(*) FROM dbo.VMS_AttendanceTimestampCorrectionAudit);

DECLARE @RetainNotice nvarchar(400) =
    N' Permission VMS.AttendanceTimestamp.Correct and its RolePermission mappings were kept: no durable evidence shows this deployment created them. Manual owner review required.';

BEGIN TRY
IF @RollbackMode = N'R1'
BEGIN
    PRINT N'R1: no database change. Redeploy the previous application build.';
END
ELSE IF @RollbackMode = N'R2'
BEGIN
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NOT NULL AND @AuditRows <> 0
        THROW 57732, N'ABORT: audit table has rows. R2 cannot drop it. Use R3.', 1;

    IF OBJECT_ID(N'dbo.usp_VMS_CorrectAttendanceTimestamp', N'P') IS NOT NULL
        DROP PROCEDURE dbo.usp_VMS_CorrectAttendanceTimestamp;

    IF OBJECT_ID(N'dbo.TR_VMS_ATCA_PreventMutation', N'TR') IS NOT NULL
        DROP TRIGGER dbo.TR_VMS_ATCA_PreventMutation;

    IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NOT NULL
        DROP TABLE dbo.VMS_AttendanceTimestampCorrectionAudit;

    COMMIT TRANSACTION;
    PRINT N'R2: empty audit objects were dropped. The VMS_Admin role row was kept.' + @RetainNotice;
END
ELSE IF @RollbackMode = N'R3'
BEGIN
    BEGIN TRANSACTION;
    IF OBJECT_ID(N'dbo.VMS_AttendanceTimestampCorrectionAudit', N'U') IS NULL OR @AuditRows = 0
        THROW 57732, N'ABORT: audit table is missing or empty. Use R2 to drop objects.', 1;

    PRINT N'R3:' + @RetainNotice;

    IF @AppPrincipal IS NULL
        OR LTRIM(RTRIM(@AppPrincipal)) = N''
        OR IS_SRVROLEMEMBER(N'sysadmin') = 1
        OR @AppPrincipal IN (N'sa', N'dbo')
    BEGIN
        PRINT N'R3: EXECUTE revoke skipped because the executing login is sysadmin or @AppPrincipal was not supplied. Audit rows were kept.';
    END
    ELSE IF OBJECT_ID(N'dbo.usp_VMS_CorrectAttendanceTimestamp', N'P') IS NOT NULL
    BEGIN
        DECLARE @RevokeSql nvarchar(400) =
            N'REVOKE EXECUTE ON dbo.usp_VMS_CorrectAttendanceTimestamp FROM ' + QUOTENAME(@AppPrincipal);
        EXEC sys.sp_executesql @RevokeSql;
        PRINT N'R3: EXECUTE revoked. Audit rows were kept.';
    END
    COMMIT TRANSACTION;
END
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH
GO
