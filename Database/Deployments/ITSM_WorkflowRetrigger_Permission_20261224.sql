-- ========================================================================
-- When: 2026-12-24
-- What: Register ITSM.Workflow.Retrigger and grant it to RoleKey ITSMAdmin.
--       The key shows the "Re-trigger approval workflow (ITSM Admin)" card
--       on ITSM/UI/TicketDetail.aspx: restart the approval flow from step
--       one with the current employee master, or re-route one pending
--       approval step to another approver. Allowed only while the ticket is
--       New or Pending Approval and no approval has been granted. Replaced
--       rows stay in itsm.TicketApprovals with ApprovalStatus 'Superseded'.
-- Why:  Owner asked for an admin re-trigger when a ticket was raised while
--       the requester's reporting manager was not mapped or had a wrong
--       email. No schema change: ApprovalStatus is varchar(20) with no
--       CHECK constraint in the tracked schema.
--       Idempotent. NOT executed by the build. Apply on the named
--       environment (UAT AnmolDristiDev / LIVE AnmolDristi) yourself.
--       Users must sign in again to pick up the new permission.
-- ========================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Workflow.Retrigger')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'ITSM.Workflow.Retrigger',
     N'ITSM re-trigger ticket approval workflow',
     N'ITSM',
     N'ITSM/UI/TicketDetail.aspx',
     NULL,
     0);
END
GO

DECLARE @AdminRoleId INT;
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(
        N'ITSM_WorkflowRetrigger_Permission_20261224.sql: RoleKey ITSMAdmin was not found. The permission key was seeded, but the role grant was not applied. Create or restore ITSMAdmin, then re-run this script.',
        16,
        1);
    RETURN;
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'ITSM.Workflow.Retrigger'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'ITSM.Workflow.Retrigger';
END
GO

SELECT
    r.RoleKey,
    p.PermissionKey,
    p.PermissionName
FROM dbo.Role r
INNER JOIN dbo.RolePermission rp ON rp.RoleId = r.RoleId
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE r.RoleKey = N'ITSMAdmin'
  AND p.PermissionKey = N'ITSM.Workflow.Retrigger';
GO
