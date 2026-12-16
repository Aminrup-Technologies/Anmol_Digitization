-- ========================================================================
-- When: 2026-12-16
-- What: Register Notification Config UI + Manage permissions and grant
--       both to RoleKey ITSMAdmin.
-- Why:  Owner asked for a dedicated permission on the ITSM Admin role.
--       Idempotent. NOT executed by the build. Apply on the named
--       environment (UAT AnmolDristiDev / LIVE AnmolDristi) yourself.
-- ========================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_NotificationConfig.View')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'UI.ITSM_NotificationConfig.View',
     N'ITSM notification configuration navigation',
     N'UI',
     N'ITSM/UI/NotificationConfig.aspx',
     N'ITSM_NotificationConfig',
     0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.NotificationConfig.Manage')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'ITSM.NotificationConfig.Manage',
     N'ITSM notification configuration management',
     N'ITSM',
     N'ITSM/UI/NotificationConfig.aspx',
     NULL,
     0);
END
GO

DECLARE @AdminRoleId INT;
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(
        N'ITSM_NotificationConfig_Permission_20261216.sql: RoleKey ITSMAdmin was not found. Permission keys were seeded, but role grants were not applied. Create or restore ITSMAdmin, then re-run this script.',
        16,
        1);
    RETURN;
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'UI.ITSM_NotificationConfig.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'UI.ITSM_NotificationConfig.View';
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'ITSM.NotificationConfig.Manage'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'ITSM.NotificationConfig.Manage';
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
  AND p.PermissionKey IN (
        N'UI.ITSM_NotificationConfig.View',
        N'ITSM.NotificationConfig.Manage')
ORDER BY p.PermissionKey;
GO
