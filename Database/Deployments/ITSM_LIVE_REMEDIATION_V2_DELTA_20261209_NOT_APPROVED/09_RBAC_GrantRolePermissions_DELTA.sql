/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   09_RBAC_GrantRolePermissions_DELTA.sql

   Grants by RoleKey / PermissionKey. No hardcoded RoleId.
   No USE AnmolDristiDev.
   Fails when required roles or permissions are absent.
   Fails when expected grant count is not met.
   Does not modify non-ITSM RolePermission rows.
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
BEGIN RAISERROR(N'Grant REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'Grant REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

SELECT @AgentRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent';
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AgentRoleId IS NULL OR @AdminRoleId IS NULL
BEGIN
    RAISERROR(N'Grant REFUSE: ITSM_Agent and/or ITSMAdmin RoleKey missing — run 07 first', 16, 1);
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
    RAISERROR(N'Grant REFUSE: %d required PermissionKey(s) missing — run 08 first', 16, 1, @MissingPerms);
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
    RAISERROR(N'Grant FAIL: actual=%d expected=%d otherBefore=%d otherAfter=%d', 16, 1,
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

PRINT N'Grant post-check PASS';
GO

