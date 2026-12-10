/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   07_RBAC_CreateRoles_DELTA.sql

   LIVE-verified (read-only 2026-12-09):
   - dbo.usp_CreateRole exists
   - Params: @RoleKey nvarchar(100), @RoleName nvarchar(200), @IsSystem bit,
             @CreatedBy nvarchar(200), @OutRoleId int OUTPUT
   - dbo.Role.CreatedBy nvarchar(200) NULL present; CreatedAtUTC has default
   - UQ_Role_RoleKey unique constraint present

   Missing role creation after EXEC => explicit FAIL.
   Does not assign users. ITSM_Manager remains OFF unless owner sets flag.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_REMEDIATION_V2_DELTA_20261209';
DECLARE @OutId int;
DECLARE @CreateManager bit = 0; -- owner may set 1; not required for Gate 1 agent path

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'RBAC-Role REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'RBAC-Role REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL
BEGIN RAISERROR(N'RBAC-Role REFUSE: dbo.usp_CreateRole missing', 16, 1); RETURN; END;

IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL
BEGIN RAISERROR(N'RBAC-Role REFUSE: dbo.Role.CreatedBy column missing', 16, 1); RETURN; END;

-- Signature sanity: required parameters must exist
IF NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId')
BEGIN
    RAISERROR(N'RBAC-Role REFUSE: dbo.usp_CreateRole signature mismatch', 16, 1);
    RETURN;
END;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Agent',
        @RoleName = N'ITSM Agent',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role FAIL: ITSM_Agent was not created', 16, 1);
        RETURN;
    END;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSMAdmin',
        @RoleName = N'ITSM Admin',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role FAIL: ITSMAdmin was not created', 16, 1);
        RETURN;
    END;
END;

IF @CreateManager = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Manager')
BEGIN
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Manager',
        @RoleName = N'ITSM Manager',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Manager')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'RBAC-Role FAIL: ITSM_Manager was not created', 16, 1);
        RETURN;
    END;
END;

COMMIT TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
   OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    RAISERROR(N'RBAC-Role FAIL: required RoleKeys missing after apply', 16, 1);
    RETURN;
END;

SELECT RoleId, RoleKey, RoleName, IsSystem, CreatedBy, CreatedAtUTC
FROM dbo.Role
WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager')
ORDER BY RoleKey;

PRINT N'RBAC roles post-check PASS';
GO

