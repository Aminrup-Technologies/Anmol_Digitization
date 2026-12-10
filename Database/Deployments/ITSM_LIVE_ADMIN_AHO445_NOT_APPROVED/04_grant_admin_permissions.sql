-- ============================================================================
-- When: 2026-12-10
-- Why:  Grant ITSMAdmin every required ITSM permission for full admin UI.
-- What: Exact 12 RolePermission grants by RoleKey/PermissionKey; refuse
--       obsolete targets and unexpected Admin totals (F-02/F-03).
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
DECLARE @AdminRoleId int;
DECLARE @BeforeOtherGrants int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Admin-Grant REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Admin-Grant REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';
IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(N'Admin-Grant REFUSE: ITSMAdmin RoleKey missing — run 02 first', 16, 1);
    RETURN;
END;
IF (SELECT COUNT(*) FROM dbo.Role WHERE RoleKey = N'ITSMAdmin') <> 1
BEGIN
    RAISERROR(N'Admin-Grant REFUSE: ITSMAdmin RoleKey count must be exactly 1', 16, 1);
    RETURN;
END;

SELECT @BeforeOtherGrants = COUNT(*)
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
WHERE r.RoleKey <> N'ITSMAdmin';

DECLARE @Grants TABLE (PermissionKey nvarchar(200) NOT NULL PRIMARY KEY);
INSERT INTO @Grants (PermissionKey) VALUES
(N'UI.ITSM_Module.View'),
(N'UI.ITSM_TicketList.View'),
(N'UI.ITSM_CreateTicket.View'),
(N'UI.ITSM_ApprovalConfig.View'),
(N'UI.ITSM_SlaConfig.View'),
(N'UI.ITSM_CategoryConfig.View'),
(N'ITSM.Ticket.View'),
(N'ITSM.ApprovalConfig.Manage'),
(N'ITSM.SlaConfig.Manage'),
(N'ITSM.CategoryConfig.Manage'),
(N'ITSM.Queue.View'),
(N'ITSM.Approval.View');

DECLARE @MissingPerms int = (
    SELECT COUNT(*) FROM @Grants g
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionKey = g.PermissionKey));
IF @MissingPerms > 0
BEGIN
    RAISERROR(N'Admin-Grant REFUSE: %d required PermissionKey(s) missing — run 03 first', 16, 1, @MissingPerms);
    RETURN;
END;

IF EXISTS (
    SELECT 1
    FROM @Grants AS g
    INNER JOIN dbo.Permission AS p ON p.PermissionKey = g.PermissionKey
    WHERE p.IsObsolete = 1)
BEGIN
    RAISERROR(N'Admin-Grant REFUSE: required PermissionKey exists with IsObsolete = 1', 16, 1);
    RETURN;
END;

BEGIN TRAN;

INSERT INTO dbo.RolePermission (RoleId, PermissionId)
SELECT @AdminRoleId, p.PermissionId
FROM @Grants AS g
INNER JOIN dbo.Permission AS p ON p.PermissionKey = g.PermissionKey
WHERE p.IsObsolete = 0
  AND NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    WHERE rp.RoleId = @AdminRoleId AND rp.PermissionId = p.PermissionId);

DECLARE @Expected int = (SELECT COUNT(*) FROM @Grants);
DECLARE @ActualExpectedSet int = (
    SELECT COUNT(*)
    FROM @Grants g
    INNER JOIN dbo.Permission p ON p.PermissionKey = g.PermissionKey AND p.IsObsolete = 0
    INNER JOIN dbo.RolePermission rp ON rp.RoleId = @AdminRoleId AND rp.PermissionId = p.PermissionId);

DECLARE @AdminTotal int = (
    SELECT COUNT(*) FROM dbo.RolePermission WHERE RoleId = @AdminRoleId);

DECLARE @AfterOtherGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    WHERE r.RoleKey <> N'ITSMAdmin');

IF @ActualExpectedSet <> @Expected
   OR @AdminTotal <> 12
   OR @AfterOtherGrants <> @BeforeOtherGrants
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'Admin-Grant FAIL: expectedSet=%d/%d adminTotal=%d otherBefore=%d otherAfter=%d', 16, 1,
              @ActualExpectedSet, @Expected, @AdminTotal, @BeforeOtherGrants, @AfterOtherGrants);
    RETURN;
END;

COMMIT TRAN;

SELECT p.PermissionKey, p.IsObsolete
FROM dbo.RolePermission rp
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE rp.RoleId = @AdminRoleId
ORDER BY p.PermissionKey;

SELECT @AdminTotal AS AdminTotalGrants;

PRINT N'Admin-Grant post-check PASS (exact 12)';
GO
