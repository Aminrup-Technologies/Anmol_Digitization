/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_RBAC_ONLY_NOT_APPROVED
   Source baseline: ITSM_LIVE_FINAL_NOT_APPROVED (09_RBAC_GrantRolePermissions_FINAL.sql)
   09_RBAC_GrantRolePermissions_FINAL.sql

   Grants by RoleKey / PermissionKey. No hardcoded RoleId / PermissionId.
   Agent: exactly 5 grants total. Admin: exactly 12 grants total (F-02).
   Unexpected grants on either role cause structural failure.
   F-03: refuses to grant a PermissionKey that is missing or IsObsolete = 1;
   does not rely exclusively on stage 08 having run.
   WHO-1 Option A: no ITSM_Manager blanket approval grants.
   Does not assign users.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @AgentRoleId int;
DECLARE @AdminRoleId int;
DECLARE @BeforeOtherGrants int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Grant-RBAC-ONLY REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Grant-RBAC-ONLY REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

SELECT @AgentRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent';
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AgentRoleId IS NULL OR @AdminRoleId IS NULL
BEGIN
    RAISERROR(N'Grant-RBAC-ONLY REFUSE: ITSM_Agent and/or ITSMAdmin RoleKey missing — run 07 first', 16, 1);
    RETURN;
END;

SELECT @BeforeOtherGrants = COUNT(*)
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
WHERE r.RoleKey NOT IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager');

DECLARE @Grants TABLE (RoleId int NOT NULL, PermissionKey nvarchar(200) NOT NULL, PRIMARY KEY (RoleId, PermissionKey));
INSERT INTO @Grants (RoleId, PermissionKey) VALUES
(@AgentRoleId, N'UI.ITSM_Module.View'),
(@AgentRoleId, N'UI.ITSM_TicketList.View'),
(@AgentRoleId, N'UI.ITSM_CreateTicket.View'),
(@AgentRoleId, N'ITSM.Ticket.View'),
(@AgentRoleId, N'ITSM.Queue.View'),
(@AdminRoleId, N'UI.ITSM_Module.View'),
(@AdminRoleId, N'UI.ITSM_TicketList.View'),
(@AdminRoleId, N'UI.ITSM_CreateTicket.View'),
(@AdminRoleId, N'UI.ITSM_ApprovalConfig.View'),
(@AdminRoleId, N'UI.ITSM_SlaConfig.View'),
(@AdminRoleId, N'UI.ITSM_CategoryConfig.View'),
(@AdminRoleId, N'ITSM.Ticket.View'),
(@AdminRoleId, N'ITSM.ApprovalConfig.Manage'),
(@AdminRoleId, N'ITSM.SlaConfig.Manage'),
(@AdminRoleId, N'ITSM.CategoryConfig.Manage'),
(@AdminRoleId, N'ITSM.Queue.View'),
(@AdminRoleId, N'ITSM.Approval.View');

/* F-03: refuse missing or obsolete permission targets (independent of stage 08). */
DECLARE @MissingPerms int = (
    SELECT COUNT(*) FROM @Grants g
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Permission p
        WHERE p.PermissionKey = g.PermissionKey));
IF @MissingPerms > 0
BEGIN
    RAISERROR(N'Grant-RBAC-ONLY REFUSE: %d required PermissionKey(s) missing — run 08 first', 16, 1, @MissingPerms);
    RETURN;
END;

IF EXISTS (
    SELECT 1
    FROM @Grants AS g
    INNER JOIN dbo.Permission AS p ON p.PermissionKey = g.PermissionKey
    WHERE p.IsObsolete = 1)
BEGIN
    RAISERROR(N'Grant-RBAC-ONLY REFUSE: required PermissionKey exists with IsObsolete = 1', 16, 1);
    RETURN;
END;

BEGIN TRAN;

INSERT INTO dbo.RolePermission (RoleId, PermissionId)
SELECT g.RoleId, p.PermissionId
FROM @Grants AS g
INNER JOIN dbo.Permission AS p ON p.PermissionKey = g.PermissionKey
WHERE p.IsObsolete = 0
  AND NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    WHERE rp.RoleId = g.RoleId AND rp.PermissionId = p.PermissionId);

DECLARE @Expected int = (SELECT COUNT(*) FROM @Grants);
DECLARE @ActualExpectedSet int = (
    SELECT COUNT(*)
    FROM @Grants g
    INNER JOIN dbo.Permission p ON p.PermissionKey = g.PermissionKey AND p.IsObsolete = 0
    INNER JOIN dbo.RolePermission rp ON rp.RoleId = g.RoleId AND rp.PermissionId = p.PermissionId);

/* F-02: exact total-grant assertions — unexpected grants fail closed. */
DECLARE @AgentTotal int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    WHERE rp.RoleId = @AgentRoleId);
DECLARE @AdminTotal int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    WHERE rp.RoleId = @AdminRoleId);

DECLARE @AfterOtherGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    WHERE r.RoleKey NOT IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager'));

IF @ActualExpectedSet <> @Expected
   OR @AgentTotal <> 5
   OR @AdminTotal <> 12
   OR @AfterOtherGrants <> @BeforeOtherGrants
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'Grant-RBAC-ONLY FAIL: expectedSet=%d/%d agentTotal=%d adminTotal=%d otherBefore=%d otherAfter=%d', 16, 1,
              @ActualExpectedSet, @Expected, @AgentTotal, @AdminTotal, @BeforeOtherGrants, @AfterOtherGrants);
    RETURN;
END;

COMMIT TRAN;

SELECT r.RoleKey, p.PermissionKey, p.IsObsolete
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
ORDER BY r.RoleKey, p.PermissionKey;

SELECT
    (SELECT COUNT(*) FROM dbo.RolePermission WHERE RoleId = @AgentRoleId) AS AgentTotalGrants,
    (SELECT COUNT(*) FROM dbo.RolePermission WHERE RoleId = @AdminRoleId) AS AdminTotalGrants;

PRINT N'Grant-RBAC-ONLY post-check PASS (F-02 totals 5/12; F-03 no obsolete grants)';
GO
