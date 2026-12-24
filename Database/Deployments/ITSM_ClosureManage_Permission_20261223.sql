-- ========================================================================
-- When: 2026-12-23
-- What: Register ITSM.Closure.Manage and grant it to RoleKey ITSMAdmin.
--       The key shows the "72 Hours Closure (Manual)" button on
--       ITSM/UI/TicketList.aspx, which closes Resolved tickets whose
--       72-hour reopen window has ended (same rules as the scheduled
--       ItsmTicketClosureHost run).
-- Why:  Owner asked for the manual closure to be visible to the ITSM
--       Admin only, through a dedicated permission.
--       Idempotent. NOT executed by the build. Apply on the named
--       environment (UAT AnmolDristiDev / LIVE AnmolDristi) yourself.
--       Users must sign in again to pick up the new permission.
-- ========================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Closure.Manage')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'ITSM.Closure.Manage',
     N'ITSM manual 72-hour ticket closure',
     N'ITSM',
     N'ITSM/UI/TicketList.aspx',
     NULL,
     0);
END
GO

DECLARE @AdminRoleId INT;
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(
        N'ITSM_ClosureManage_Permission_20261223.sql: RoleKey ITSMAdmin was not found. The permission key was seeded, but the role grant was not applied. Create or restore ITSMAdmin, then re-run this script.',
        16,
        1);
    RETURN;
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'ITSM.Closure.Manage'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'ITSM.Closure.Manage';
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
  AND p.PermissionKey = N'ITSM.Closure.Manage';
GO
