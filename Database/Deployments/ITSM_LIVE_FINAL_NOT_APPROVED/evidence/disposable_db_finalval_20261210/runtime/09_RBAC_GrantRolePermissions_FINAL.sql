/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   09_RBAC_GrantRolePermissions_FINAL.sql

   Grants by RoleKey / PermissionKey. No hardcoded RoleId / PermissionId.
   Agent: 5 grants. Admin: 12 grants.
   WHO-1 Option A: no ITSM_Manager blanket approval grants.
   Does not assign users.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_FinalVal_20261210';
DECLARE @ConfirmApply bit = 1;
DECLARE @AgentRoleId int;
DECLARE @AdminRoleId int;
DECLARE @BeforeOtherGrants int;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'Grant-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Grant-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

SELECT @AgentRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent';
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AgentRoleId IS NULL OR @AdminRoleId IS NULL
BEGIN
    RAISERROR(N'Grant-FINAL REFUSE: ITSM_Agent and/or ITSMAdmin RoleKey missing — run 07 first', 16, 1);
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

DECLARE @MissingPerms int = (
    SELECT COUNT(*) FROM @Grants g
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.PermissionKey = g.PermissionKey));
IF @MissingPerms > 0
BEGIN
    RAISERROR(N'Grant-FINAL REFUSE: %d required PermissionKey(s) missing — run 08 first', 16, 1, @MissingPerms);
    RETURN;
END;

BEGIN TRAN;

INSERT INTO dbo.RolePermission (RoleId, PermissionId)
SELECT g.RoleId, p.PermissionId
FROM @Grants AS g
INNER JOIN dbo.Permission AS p ON p.PermissionKey = g.PermissionKey
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    WHERE rp.RoleId = g.RoleId AND rp.PermissionId = p.PermissionId);

DECLARE @Expected int = (SELECT COUNT(*) FROM @Grants);
DECLARE @Actual int = (
    SELECT COUNT(*)
    FROM @Grants g
    INNER JOIN dbo.Permission p ON p.PermissionKey = g.PermissionKey
    INNER JOIN dbo.RolePermission rp ON rp.RoleId = g.RoleId AND rp.PermissionId = p.PermissionId);

DECLARE @AfterOtherGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    WHERE r.RoleKey NOT IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager'));

IF @Actual <> @Expected OR @AfterOtherGrants <> @BeforeOtherGrants
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'Grant-FINAL FAIL: actual=%d expected=%d otherBefore=%d otherAfter=%d', 16, 1,
              @Actual, @Expected, @BeforeOtherGrants, @AfterOtherGrants);
    RETURN;
END;

COMMIT TRAN;

SELECT r.RoleKey, p.PermissionKey
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
ORDER BY r.RoleKey, p.PermissionKey;

PRINT N'Grant-FINAL post-check PASS';
GO
