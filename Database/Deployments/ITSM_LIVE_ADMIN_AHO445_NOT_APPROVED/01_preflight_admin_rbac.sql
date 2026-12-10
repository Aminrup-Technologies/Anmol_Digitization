-- ============================================================================
-- When: 2026-12-10
-- Why:  Fail closed before any Admin RBAC write on the wrong target or
--       incomplete RBAC surface; resolve AHO445 tenant identity (M-1);
--       detect incompatible existing Admin grants (M-3); require sole
--       Admin holder AHO445 (M-4).
-- What: Read-only identity, column, procedure, employee, grant, and
--       exclusivity checks. No DML.
-- ============================================================================
-- NOT_APPROVED_FOR_EXECUTION
-- Package: ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED
-- ============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @AdminEmployeeCode nvarchar(50) = N'AHO445';
DECLARE @HardFail int = 0;
DECLARE @PackageTag nvarchar(200) = N'ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED';

IF @@SERVERNAME <> @ExpectedServer
BEGIN
    RAISERROR(N'Admin-Preflight REFUSE: @@SERVERNAME=%s expected %s', 16, 1, @@SERVERNAME, @ExpectedServer);
    RETURN;
END;
IF DB_NAME() <> @ExpectedDatabase
BEGIN
    DECLARE @ActualDatabase sysname = DB_NAME();
    RAISERROR(N'Admin-Preflight REFUSE: DB_NAME()=%s expected %s', 16, 1, @ActualDatabase, @ExpectedDatabase);
    RETURN;
END;

SELECT
    @@SERVERNAME AS ServerName,
    DB_NAME() AS DatabaseName,
    SUSER_SNAME() AS LoginName,
    CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) AS ProductVersion,
    CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS Edition,
    CONVERT(varchar(23), DATEADD(MINUTE, 330, SYSUTCDATETIME()), 121) AS ApproxIST,
    @PackageTag AS PackageTag;

IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.Role', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.Permission', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.RolePermission', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.UserRoleAudit', N'U') IS NULL SET @HardFail += 1;

IF COL_LENGTH(N'dbo.Role', N'RoleKey') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'RoleName') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'IsSystem') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'CreatedAtUTC') IS NULL SET @HardFail += 1;

IF COL_LENGTH(N'dbo.Permission', N'PermissionKey') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PermissionName') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PermissionType') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PagePath') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'ControlId') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'IsObsolete') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'CreatedBy') IS NULL SET @HardFail += 1;

IF COL_LENGTH(N'dbo.UserRole', N'UserId') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.UserRole', N'RoleId') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.UserRole', N'AssignedBy') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.UserRole', N'UserRoleId') IS NULL SET @HardFail += 1;

IF COL_LENGTH(N'dbo.MST_UserMaster', N'Id') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.MST_UserMaster', N'EmployeeCode') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.MST_UserMaster', N'CompanyId') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.MST_UserMaster', N'EmployeeStatus') IS NULL SET @HardFail += 1;

IF NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy')
   OR NOT EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId')
    SET @HardFail += 1;

/* ---- M-1: AHO445 Active @ 1094 exactly once; no cross-company duplicate code ---- */
DECLARE @MatchCount int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active');

SELECT
    u.Id AS UserId,
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus,
    u.EmployeeName
FROM dbo.MST_UserMaster AS u
WHERE u.EmployeeCode = @AdminEmployeeCode
  AND u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active';

IF @MatchCount <> 1
BEGIN
    RAISERROR(N'Admin-Preflight REFUSE (M-1): AHO445 Active CompanyId=1094 match count=%d (require exactly 1)', 16, 1, @MatchCount);
    RETURN;
END;

DECLARE @OtherCompanyCodeCount int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND (u.CompanyId IS NULL OR u.CompanyId <> @ApprovedCompanyId));

SELECT
    u.Id AS UserId,
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus
FROM dbo.MST_UserMaster AS u
WHERE u.EmployeeCode = @AdminEmployeeCode
  AND (u.CompanyId IS NULL OR u.CompanyId <> @ApprovedCompanyId);

IF @OtherCompanyCodeCount > 0
BEGIN
    RAISERROR(N'Admin-Preflight REFUSE (M-1): EmployeeCode AHO445 exists under another CompanyId (count=%d)', 16, 1, @OtherCompanyCodeCount);
    RETURN;
END;

DECLARE @AdminUserId int = (
    SELECT u.Id
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active');

/* ---- M-3: existing ITSMAdmin grants must be compatible with exact 12-key set ---- */
DECLARE @AdminRoleId int = (SELECT RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin');
DECLARE @AdminRoleCount int = (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'ITSMAdmin');
IF @AdminRoleCount > 1
BEGIN
    RAISERROR(N'Admin-Preflight REFUSE: ITSMAdmin RoleKey count=%d (require 0 or 1)', 16, 1, @AdminRoleCount);
    RETURN;
END;

IF @AdminRoleId IS NOT NULL
BEGIN
    /* M-2 preview: existing role must already be IsSystem = 0 (do not alter) */
    IF EXISTS (SELECT 1 FROM dbo.Role WHERE RoleId = @AdminRoleId AND IsSystem <> 0)
    BEGIN
        RAISERROR(N'Admin-Preflight REFUSE (M-2): existing ITSMAdmin.IsSystem <> 0 — owner decision IsSystem=0 not met; do not alter silently', 16, 1);
        RETURN;
    END;

    SELECT p.PermissionKey, p.IsObsolete
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE rp.RoleId = @AdminRoleId
    ORDER BY p.PermissionKey;

    DECLARE @UnexpectedGrants int = (
        SELECT COUNT(*)
        FROM dbo.RolePermission rp
        INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
        WHERE rp.RoleId = @AdminRoleId
          AND p.PermissionKey NOT IN (
            N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
            N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
            N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
            N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));

    DECLARE @ObsoleteGrants int = (
        SELECT COUNT(*)
        FROM dbo.RolePermission rp
        INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
        WHERE rp.RoleId = @AdminRoleId
          AND p.IsObsolete = 1);

    IF @UnexpectedGrants > 0 OR @ObsoleteGrants > 0
    BEGIN
        RAISERROR(N'Admin-Preflight REFUSE (M-3): existing ITSMAdmin grants incompatible — unexpected=%d obsolete=%d', 16, 1,
                  @UnexpectedGrants, @ObsoleteGrants);
        RETURN;
    END;
END;

/* ---- M-4: sole Admin holder must be AHO445 (never auto-remove others) ---- */
SELECT
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus,
    ur.UserRoleId,
    ur.AssignedBy
FROM dbo.UserRole AS ur
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
INNER JOIN dbo.MST_UserMaster AS u ON u.Id = ur.UserId
WHERE r.RoleKey = N'ITSMAdmin'
ORDER BY u.EmployeeCode, u.CompanyId;

DECLARE @OtherAdminHolders int = (
    SELECT COUNT(*)
    FROM dbo.UserRole AS ur
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    INNER JOIN dbo.MST_UserMaster AS u ON u.Id = ur.UserId
    WHERE r.RoleKey = N'ITSMAdmin'
      AND ur.UserId <> @AdminUserId);

IF @OtherAdminHolders > 0
BEGIN
    RAISERROR(N'Admin-Preflight REFUSE (M-4): %d other employee(s) already hold ITSMAdmin — will not auto-remove', 16, 1, @OtherAdminHolders);
    RETURN;
END;

/* Inventory (informational) */
SELECT RoleKey, RoleName, IsSystem, CreatedBy
FROM dbo.Role
WHERE RoleKey IN (N'ITSMAdmin', N'ITSM_Agent', N'ITSM_Manager')
ORDER BY RoleKey;

SELECT COUNT(*) AS UserRoleTotalBefore FROM dbo.UserRole;

SELECT
    @HardFail AS HardFailCount,
    @MatchCount AS Aho445Active1094Count,
    @OtherCompanyCodeCount AS Aho445OtherCompanyCount,
    @OtherAdminHolders AS OtherItsmAdminHolders,
    CASE WHEN @HardFail = 0 THEN N'PASS' ELSE N'FAIL' END AS PreflightResult;

IF @HardFail <> 0
BEGIN
    RAISERROR(N'Admin-Preflight FAIL: HardFailCount=%d', 16, 1, @HardFail);
    RETURN;
END;

PRINT N'Admin-Preflight PASS (M-1/M-3/M-4 gates closed)';
GO
