-- ============================================================================
-- When: 2026-12-10
-- Why:  Assign ITSMAdmin to LIVE administrator AHO445 (CompanyId 1094).
-- What: Resolve exactly one Active employee (M-1); refuse cross-company
--       EmployeeCode duplicates; refuse other ITSMAdmin holders (M-4);
--       insert dbo.UserRole + UserRoleAudit GRANT matching UserRoleManager;
--       idempotent; never remove other employees' roles.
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
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @AdminEmployeeCode nvarchar(50) = N'AHO445';
DECLARE @AssignedBy nvarchar(200) = N'ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED';
DECLARE @AdminRoleId int;
DECLARE @UserId int;
DECLARE @BeforeUserRoleTotal int;
DECLARE @BeforeOtherUserRoles int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Admin-Assign REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Admin-Assign REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'dbo.UserRoleAudit', N'U') IS NULL
BEGIN
    RAISERROR(N'Admin-Assign REFUSE: dbo.UserRoleAudit missing — required for app-supported GRANT audit', 16, 1);
    RETURN;
END;
IF COL_LENGTH(N'dbo.UserRoleAudit', N'UserRoleId') IS NULL
   OR COL_LENGTH(N'dbo.UserRoleAudit', N'UserId') IS NULL
   OR COL_LENGTH(N'dbo.UserRoleAudit', N'RoleId') IS NULL
   OR COL_LENGTH(N'dbo.UserRoleAudit', N'ActionType') IS NULL
   OR COL_LENGTH(N'dbo.UserRoleAudit', N'ChangedBy') IS NULL
   OR COL_LENGTH(N'dbo.UserRoleAudit', N'Details') IS NULL
BEGIN
    RAISERROR(N'Admin-Assign REFUSE: dbo.UserRoleAudit required columns missing', 16, 1);
    RETURN;
END;

SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';
IF @AdminRoleId IS NULL OR (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'ITSMAdmin') <> 1
BEGIN
    RAISERROR(N'Admin-Assign REFUSE: ITSMAdmin RoleKey missing or not unique — run 02/04 first', 16, 1);
    RETURN;
END;

/* M-2: role must carry IsSystem = 0 before assignment */
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleId = @AdminRoleId AND IsSystem = 0)
BEGIN
    RAISERROR(N'Admin-Assign REFUSE (M-2): ITSMAdmin.IsSystem is not 0', 16, 1);
    RETURN;
END;

/* M-1 */
DECLARE @MatchCount int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active');
IF @MatchCount <> 1
BEGIN
    RAISERROR(N'Admin-Assign REFUSE (M-1): AHO445 Active CompanyId=1094 match count=%d', 16, 1, @MatchCount);
    RETURN;
END;

DECLARE @OtherCompanyCodeCount int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND (u.CompanyId IS NULL OR u.CompanyId <> @ApprovedCompanyId));
IF @OtherCompanyCodeCount > 0
BEGIN
    RAISERROR(N'Admin-Assign REFUSE (M-1): EmployeeCode AHO445 exists under another CompanyId (count=%d)', 16, 1, @OtherCompanyCodeCount);
    RETURN;
END;

SELECT @UserId = u.Id
FROM dbo.MST_UserMaster AS u
WHERE u.EmployeeCode = @AdminEmployeeCode
  AND u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active';

/* M-4: never auto-remove; refuse if another holder exists */
DECLARE @OtherAdminHolders int = (
    SELECT COUNT(*)
    FROM dbo.UserRole AS ur
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE r.RoleKey = N'ITSMAdmin'
      AND ur.UserId <> @UserId);
IF @OtherAdminHolders > 0
BEGIN
    RAISERROR(N'Admin-Assign REFUSE (M-4): %d other employee(s) hold ITSMAdmin — will not auto-remove', 16, 1, @OtherAdminHolders);
    RETURN;
END;

SELECT @BeforeUserRoleTotal = COUNT(*) FROM dbo.UserRole;

SELECT @BeforeOtherUserRoles = COUNT(*)
FROM dbo.UserRole AS ur
WHERE NOT (ur.UserId = @UserId AND ur.RoleId = @AdminRoleId);

IF EXISTS (
    SELECT 1 FROM dbo.UserRole
    WHERE UserId = @UserId AND RoleId = @AdminRoleId)
BEGIN
    SELECT ur.UserRoleId, ur.UserId, ur.RoleId, ur.AssignedBy
    FROM dbo.UserRole AS ur
    WHERE ur.UserId = @UserId AND ur.RoleId = @AdminRoleId;
    PRINT N'Admin-Assign: AHO445 already holds ITSMAdmin — left unchanged (idempotent)';
END
ELSE
BEGIN
    BEGIN TRAN;

    DECLARE @NewUrId int;
    INSERT INTO dbo.UserRole (UserId, RoleId, AssignedBy)
    VALUES (@UserId, @AdminRoleId, @AssignedBy);
    SET @NewUrId = SCOPE_IDENTITY();
    IF @NewUrId IS NULL
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'Admin-Assign FAIL: UserRole insert did not return UserRoleId', 16, 1);
        RETURN;
    END;

    INSERT INTO dbo.UserRoleAudit (UserRoleId, UserId, RoleId, ActionType, ChangedBy, Details)
    VALUES (
        @NewUrId,
        @UserId,
        @AdminRoleId,
        N'GRANT',
        @AssignedBy,
        N'ITSMAdmin assigned via ITSM_LIVE_ADMIN_AHO445_NOT_APPROVED');

    DECLARE @AfterOtherUserRoles int = (
        SELECT COUNT(*)
        FROM dbo.UserRole AS ur
        WHERE NOT (ur.UserId = @UserId AND ur.RoleId = @AdminRoleId));

    IF @AfterOtherUserRoles <> @BeforeOtherUserRoles
    BEGIN
        ROLLBACK TRAN;
        RAISERROR(N'Admin-Assign FAIL: unrelated UserRole rows changed (before=%d after=%d)', 16, 1,
                  @BeforeOtherUserRoles, @AfterOtherUserRoles);
        RETURN;
    END;

    COMMIT TRAN;
END;

IF (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE u.EmployeeCode = @AdminEmployeeCode
      AND u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active'
      AND r.RoleKey = N'ITSMAdmin') <> 1
BEGIN
    RAISERROR(N'Admin-Assign FAIL: expected exactly one AHO445↔ITSMAdmin assignment', 16, 1);
    RETURN;
END;

/* Re-assert M-4 after apply */
IF (
    SELECT COUNT(*)
    FROM dbo.UserRole AS ur
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE r.RoleKey = N'ITSMAdmin'
      AND ur.UserId <> @UserId) > 0
BEGIN
    RAISERROR(N'Admin-Assign FAIL (M-4): other ITSMAdmin holders present after apply', 16, 1);
    RETURN;
END;

DECLARE @AfterUserRoleTotal int = (SELECT COUNT(*) FROM dbo.UserRole);
DECLARE @AfterOtherFinal int = (
    SELECT COUNT(*) FROM dbo.UserRole AS ur
    WHERE NOT (ur.UserId = @UserId AND ur.RoleId = @AdminRoleId));
IF @AfterOtherFinal <> @BeforeOtherUserRoles
BEGIN
    RAISERROR(N'Admin-Assign FAIL: other UserRole rows changed', 16, 1);
    RETURN;
END;

SELECT
    u.Id AS UserId,
    u.EmployeeCode,
    u.CompanyId,
    u.EmployeeStatus,
    r.RoleKey,
    ur.UserRoleId,
    ur.AssignedBy,
    @BeforeUserRoleTotal AS UserRoleTotalBefore,
    @AfterUserRoleTotal AS UserRoleTotalAfter,
    @BeforeOtherUserRoles AS OtherUserRolesUnchanged
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.EmployeeCode = @AdminEmployeeCode
  AND u.CompanyId = @ApprovedCompanyId
  AND r.RoleKey = N'ITSMAdmin';

PRINT N'Admin-Assign post-check PASS (M-1/M-4)';
GO
