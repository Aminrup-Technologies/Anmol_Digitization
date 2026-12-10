-- ============================================================================
-- When: 2026-12-10
-- Why:  Create the ITSMAdmin role required for LIVE administrator access.
-- What: Idempotent usp_CreateRole for ITSMAdmin only; IsSystem=0 (OD-RBAC-01).
--       Assert stored IsSystem = 0 after create/idempotent path (M-2).
--       Does not create ITSM_Agent or ITSM_Manager. Does not assign users.
-- ============================================================================
-- NOT_APPROVED_FOR_EXECUTION
-- Package: ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @CreatedBy nvarchar(200) = N'ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED';
DECLARE @OutId int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Admin-Role REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Admin-Role REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL
BEGIN RAISERROR(N'Admin-Role REFUSE: dbo.usp_CreateRole missing', 16, 1); RETURN; END;

IF NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId')
BEGIN
    RAISERROR(N'Admin-Role REFUSE: dbo.usp_CreateRole signature mismatch', 16, 1);
    RETURN;
END;

/* Do not overwrite an existing ITSMAdmin row's attributes. */
IF EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
BEGIN
    SELECT RoleId, RoleKey, RoleName, IsSystem, CreatedBy, CreatedAtUTC
    FROM dbo.Role
    WHERE RoleKey = N'ITSMAdmin';
    PRINT N'Admin-Role: ITSMAdmin already present — left unchanged (idempotent)';
END
ELSE
BEGIN
    BEGIN TRAN;
    SET @OutId = NULL;
    EXEC dbo.usp_CreateRole
        @RoleKey = N'ITSMAdmin',
        @RoleName = N'ITSM Admin',
        @IsSystem = 0, /* OD-RBAC-01 — leave 0; do not silently change */
        @CreatedBy = @CreatedBy,
        @OutRoleId = @OutId OUTPUT;
    IF @OutId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin')
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'Admin-Role FAIL: ITSMAdmin was not created', 16, 1);
        RETURN;
    END;
    COMMIT TRAN;
END;

/* M-2: stored procedure must persist IsSystem = 0; never alter silently */
IF NOT EXISTS (
    SELECT 1 FROM dbo.Role
    WHERE RoleKey = N'ITSMAdmin'
      AND IsSystem = 0)
BEGIN
    RAISERROR(N'Admin-Role FAIL (M-2): ITSMAdmin.IsSystem is not 0 after create/idempotent path — usp_CreateRole did not persist owner value', 16, 1);
    RETURN;
END;

/* Refuse if this package somehow created Agent/Manager (should be unreachable). */
IF EXISTS (
    SELECT 1 FROM dbo.Role
    WHERE RoleKey IN (N'ITSM_Agent', N'ITSM_Manager')
      AND CreatedBy = @CreatedBy)
BEGIN
    RAISERROR(N'Admin-Role FAIL: package must not create ITSM_Agent or ITSM_Manager', 16, 1);
    RETURN;
END;

IF (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'ITSMAdmin') <> 1
BEGIN
    RAISERROR(N'Admin-Role FAIL: ITSMAdmin RoleKey count must be exactly 1', 16, 1);
    RETURN;
END;

SELECT RoleId, RoleKey, RoleName, IsSystem, CreatedBy, CreatedAtUTC
FROM dbo.Role
WHERE RoleKey = N'ITSMAdmin';

PRINT N'Admin-Role post-check PASS (M-2 IsSystem=0 asserted)';
GO
