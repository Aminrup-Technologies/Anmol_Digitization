/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_RBAC_ONLY_NOT_APPROVED
   Source baseline: ITSM_LIVE_FINAL_NOT_APPROVED (07_RBAC_CreateRoles_FINAL.sql)
   07_RBAC_CreateRoles_FINAL.sql

   Verified LIVE contract (read-only reconciliation 2026-12-09):
   - dbo.usp_CreateRole(@RoleKey,@RoleName,@IsSystem,@CreatedBy,@OutRoleId OUTPUT)
   - dbo.Role.CreatedBy present; UQ_Role_RoleKey present

   Creates only ITSM_Agent and ITSMAdmin. Does not hardcode RoleId.
   Does not create UserRole assignments.
   ITSM_Manager remains OFF (@CreateManager = 0) — WHO-1 Option A:
   Manager must not receive blanket approval authority via this package.

   OWNER DECISION REQUIRED — IsSystem (OD-RBAC-01):
   This package passes @IsSystem = 0 for ITSM_Agent / ITSMAdmin (and optional
   ITSM_Manager). That value is intentionally UNCHANGED pending owner approval.
   Do not flip IsSystem to 1 without a recorded owner decision. See
   00_OWNER_DECISIONS.md. Target dbo.usp_CreateRole behaviour must be confirmed
   with 00_usp_CreateRole_READONLY_INSPECTION.sql before LIVE apply.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_RBAC_ONLY_NOT_APPROVED';
DECLARE @OutId int;
DECLARE @CreateManager bit = 0; -- WHO-1 Option A: do not create by default
/* OD-RBAC-01: @IsSystem = 0 is the pending owner-decision baseline — do not change without approval. */

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: dbo.usp_CreateRole missing', 16, 1); RETURN; END;
IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: dbo.Role.CreatedBy column missing', 16, 1); RETURN; END;
IF COL_LENGTH(N'dbo.Role', N'CreatedAtUTC') IS NULL
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: dbo.Role.CreatedAtUTC column missing', 16, 1); RETURN; END;
IF COL_LENGTH(N'dbo.Role', N'RoleKey') IS NULL
   OR COL_LENGTH(N'dbo.Role', N'RoleName') IS NULL
   OR COL_LENGTH(N'dbo.Role', N'IsSystem') IS NULL
BEGIN RAISERROR(N'RBAC-Role-FINAL REFUSE: dbo.Role required columns missing', 16, 1); RETURN; END;

IF NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId')
BEGIN
    RAISERROR(N'RBAC-Role-FINAL REFUSE: dbo.usp_CreateRole signature mismatch', 16, 1);
    RETURN;
END;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Agent',
        @RoleName = N'ITSM Agent',
        @IsSystem = 0, /* OD-RBAC-01 pending — leave 0 until owner decides */
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role-FINAL FAIL: ITSM_Agent was not created', 16, 1);
        RETURN;
    END;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSMAdmin',
        @RoleName = N'ITSM Admin',
        @IsSystem = 0, /* OD-RBAC-01 pending — leave 0 until owner decides */
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role-FINAL FAIL: ITSMAdmin was not created', 16, 1);
        RETURN;
    END;
END;

IF @CreateManager = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Manager')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Manager',
        @RoleName = N'ITSM Manager',
        @IsSystem = 0, /* OD-RBAC-01 pending — leave 0 until owner decides */
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Manager')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role-FINAL FAIL: ITSM_Manager was not created', 16, 1);
        RETURN;
    END;
END;

COMMIT TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
   OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    RAISERROR(N'RBAC-Role-FINAL FAIL: required RoleKeys missing after apply', 16, 1);
    RETURN;
END;

SELECT RoleId, RoleKey, RoleName, IsSystem, CreatedBy, CreatedAtUTC
FROM dbo.Role
WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager')
ORDER BY RoleKey;

PRINT N'RBAC roles post-check PASS (WHO-1 Option A: ITSM_Manager not required)';
GO
