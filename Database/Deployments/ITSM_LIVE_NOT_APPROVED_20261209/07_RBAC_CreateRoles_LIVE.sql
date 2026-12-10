/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   07_RBAC_CreateRoles_LIVE.sql
   Creates ITSM_Agent and ITSMAdmin via dbo.usp_CreateRole when missing.
   Resolves by RoleKey. No hardcoded RoleId.
   ITSM_Manager: optional — Gate 1 agent path does not require it; left OFF.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_DB_PACKAGE_NOT_APPROVED';
DECLARE @OutId int;
DECLARE @CreateManager bit = 0; -- owner may set 1; not required for agent eligibility

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'RBAC-Role REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'RBAC-Role REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;
IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL
BEGIN RAISERROR(N'RBAC-Role REFUSE: dbo.usp_CreateRole missing', 16, 1); RETURN; END;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
BEGIN
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Agent',
        @RoleName = N'ITSM Agent',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSMAdmin',
        @RoleName = N'ITSM Admin',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
END;

IF @CreateManager = 1 AND NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Manager')
BEGIN
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSM_Manager',
        @RoleName = N'ITSM Manager',
        @IsSystem = 0,
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
END;

COMMIT TRAN;

SELECT RoleId, RoleKey, RoleName, IsSystem, CreatedBy
FROM dbo.Role
WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager')
ORDER BY RoleKey;
GO
