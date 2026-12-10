-- ============================================================================
-- When: 2026-12-10
-- Why:  RBAC-only verification for Admin AHO445 without schema/ops gates.
-- What: Assert ITSMAdmin uniqueness, IsSystem=0 (M-2), 12 keys, exact grants,
--       AHO445 tenant assignment, sole Admin holder (M-4), no package-created
--       Agent/Manager, GRANT audit presence or explicit L-1 condition.
-- ============================================================================
-- NOT_APPROVED_FOR_EXECUTION
-- Package: ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED
-- ============================================================================
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @AdminEmployeeCode nvarchar(50) = N'AHO445';
DECLARE @PackageTag nvarchar(200) = N'ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED';
DECLARE @Fail int = 0;
DECLARE @Condition int = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Admin-Postflight REFUSE: wrong server/database', 16, 1); RETURN; END;

/* 1. Exactly one ITSMAdmin role */
DECLARE @AdminRoleCount int = (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'ITSMAdmin');
IF @AdminRoleCount <> 1 SET @Fail += 1;

DECLARE @AdminRoleId int = (SELECT RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin');

/* M-2: IsSystem must be 0 */
IF @AdminRoleId IS NULL
   OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleId = @AdminRoleId AND IsSystem = 0)
    SET @Fail += 1;

/* M-1 cross-company duplicate */
DECLARE @OtherCompanyCodeCount int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND (u.CompanyId IS NULL OR u.CompanyId <> @ApprovedCompanyId));
IF @OtherCompanyCodeCount > 0 SET @Fail += 1;

/* 2. Every required permission registered and non-obsolete */
DECLARE @PermNeed int = 12;
DECLARE @PermHave int = (
    SELECT COUNT(*) FROM dbo.Permission
    WHERE IsObsolete = 0
      AND PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));
IF @PermHave <> @PermNeed SET @Fail += 1;

IF EXISTS (
    SELECT 1 FROM dbo.Permission
    WHERE IsObsolete = 1
      AND PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'))
    SET @Fail += 1;

/* 3–4. Exact Admin grants */
DECLARE @AdminExpected int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE rp.RoleId = @AdminRoleId
      AND p.PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));
DECLARE @AdminTotal int = (
    SELECT COUNT(*) FROM dbo.RolePermission WHERE RoleId = @AdminRoleId);
IF @AdminRoleId IS NULL OR @AdminExpected <> 12 OR @AdminTotal <> 12 SET @Fail += 1;

/* 5–6. AHO445 identity + assignment */
DECLARE @EmpMatches int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active');
IF @EmpMatches <> 1 SET @Fail += 1;

DECLARE @AssignMatches int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active'
      AND r.RoleKey = N'ITSMAdmin');
IF @AssignMatches <> 1 SET @Fail += 1;

DECLARE @AdminUserId int = (
    SELECT u.Id
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active');

DECLARE @AssignUserRoleId int = (
    SELECT ur.UserRoleId
    FROM dbo.UserRole AS ur
    WHERE ur.UserId = @AdminUserId
      AND ur.RoleId = @AdminRoleId);

DECLARE @AssignAssignedBy nvarchar(200) = (
    SELECT ur.AssignedBy
    FROM dbo.UserRole AS ur
    WHERE ur.UserId = @AdminUserId
      AND ur.RoleId = @AdminRoleId);

/* M-4: exclusive Admin assignment */
DECLARE @OtherAdminHolders int = (
    SELECT COUNT(*)
    FROM dbo.UserRole AS ur
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE r.RoleKey = N'ITSMAdmin'
      AND (@AdminUserId IS NULL OR ur.UserId <> @AdminUserId));
IF @OtherAdminHolders <> 0 SET @Fail += 1;

/* 8. No Agent/Manager created by this package */
IF EXISTS (
    SELECT 1 FROM dbo.Role
    WHERE RoleKey IN (N'ITSM_Agent', N'ITSM_Manager')
      AND CreatedBy = @PackageTag)
    SET @Fail += 1;

/* L-1: GRANT audit for AHO445 assignment — do not fabricate */
DECLARE @GrantAuditCount int = 0;
IF @AssignUserRoleId IS NOT NULL
    SET @GrantAuditCount = (
        SELECT COUNT(*)
        FROM dbo.UserRoleAudit AS a
        WHERE a.UserRoleId = @AssignUserRoleId
          AND a.UserId = @AdminUserId
          AND a.RoleId = @AdminRoleId
          AND a.ActionType = N'GRANT');

DECLARE @AuditStatus nvarchar(40);
IF @AssignUserRoleId IS NULL
    SET @AuditStatus = N'NO_ASSIGNMENT';
ELSE IF @GrantAuditCount > 0
    SET @AuditStatus = N'GRANT_AUDIT_PRESENT';
ELSE IF @AssignAssignedBy = @PackageTag
BEGIN
    /* This package created the row — audit must exist */
    SET @AuditStatus = N'MISSING_PACKAGE_GRANT_AUDIT';
    SET @Fail += 1;
END
ELSE
BEGIN
    /* Pre-existing assignment without historical GRANT audit — explicit condition */
    SET @AuditStatus = N'PREEXISTING_ASSIGNMENT_NO_GRANT_AUDIT';
    SET @Condition += 1;
END;

DECLARE @Result nvarchar(40) =
    CASE
        WHEN @Fail > 0 THEN N'FAIL'
        WHEN @Condition > 0 THEN N'PASS_WITH_CONDITIONS'
        ELSE N'PASS'
    END;

SELECT
    @Result AS AdminRbacResult,
    @Fail AS FailCount,
    @Condition AS ConditionCount,
    @AdminRoleCount AS ItsmAdminRoleCount,
    (SELECT IsSystem FROM dbo.Role WHERE RoleId = @AdminRoleId) AS ItsmAdminIsSystem,
    @PermHave AS RequiredPermissionCount,
    @AdminExpected AS AdminExpectedGrantCount,
    @AdminTotal AS AdminTotalGrantCount,
    @EmpMatches AS Aho445Active1094Count,
    @OtherCompanyCodeCount AS Aho445OtherCompanyCount,
    @AssignMatches AS Aho445ItsmAdminAssignmentCount,
    @OtherAdminHolders AS OtherItsmAdminHolders,
    @GrantAuditCount AS GrantAuditCount,
    @AuditStatus AS AuditStatus;

SELECT RoleKey, RoleName, IsSystem, CreatedBy
FROM dbo.Role
WHERE RoleKey IN (N'ITSMAdmin', N'ITSM_Agent', N'ITSM_Manager')
ORDER BY RoleKey;

SELECT p.PermissionKey, p.IsObsolete
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE r.RoleKey = N'ITSMAdmin'
ORDER BY p.PermissionKey;

SELECT
    u.Id AS UserId,
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus,
    r.RoleKey,
    ur.UserRoleId,
    ur.AssignedBy
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeCode = @AdminEmployeeCode
  AND r.RoleKey = N'ITSMAdmin';

SELECT
    a.UserRoleId,
    a.UserId,
    a.RoleId,
    a.ActionType,
    a.ChangedBy,
    a.Details
FROM dbo.UserRoleAudit AS a
WHERE @AssignUserRoleId IS NOT NULL
  AND a.UserRoleId = @AssignUserRoleId
  AND a.ActionType = N'GRANT';

IF @Condition > 0
    PRINT N'Admin-Postflight CONDITION (L-1): assignment exists without historical GRANT audit — not fabricated';

IF @Fail <> 0
BEGIN
    RAISERROR(N'Admin-Postflight FAIL: FailCount=%d — Admin RBAC not verified', 16, 1, @Fail);
    RETURN;
END;

IF @Condition > 0
    PRINT N'Admin-Postflight PASS_WITH_CONDITIONS — see AuditStatus; complete M-5 session refresh before UI verification';
ELSE
    PRINT N'Admin-Postflight PASS — complete M-5 IIS recycle + AHO445 re-login before UI verification';
GO
