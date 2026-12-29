-- ========================================================================
-- When: 2026-12-29
-- What: Register ITSM Dashboard UI + View permissions and grant both to
--       RoleKey ITSM_Agent and RoleKey ITSMAdmin.
--       UI.ITSM_Dashboard.View  — PagePath ITSM/UI/ItsmDashboard.aspx,
--                                 ControlId ITSM_Dashboard
--       ITSM.Dashboard.View     — business/page key for the same page
-- Why:  Planning input 2026-12-29 for an ITSM ops dashboard and assignee
--       scorecards. Chat decisions that day are not signed owner decisions.
--       Idempotent. NOT executed by the build. Apply on the named
--       environment (UAT AnmolDristiDev / LIVE AnmolDristi) yourself.
--       Users must sign in again to pick up the new permission.
--       This file does not authorize a commit, a SQL run, or a deployment.
-- ========================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_Dashboard.View')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'UI.ITSM_Dashboard.View',
     N'ITSM dashboard navigation',
     N'UI',
     N'ITSM/UI/ItsmDashboard.aspx',
     N'ITSM_Dashboard',
     0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.Dashboard.View')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'ITSM.Dashboard.View',
     N'ITSM dashboard view',
     N'ITSM',
     N'ITSM/UI/ItsmDashboard.aspx',
     NULL,
     0);
END
GO

DECLARE @AgentRoleId INT;
DECLARE @AdminRoleId INT;

SELECT @AgentRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent';
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

IF @AgentRoleId IS NULL
BEGIN
    RAISERROR(
        N'ITSM_Dashboard_Permission_20261229.sql: RoleKey ITSM_Agent was not found. Permission keys were seeded, but role grants were not applied. Create or restore ITSM_Agent, then re-run this script.',
        16,
        1);
    RETURN;
END

IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(
        N'ITSM_Dashboard_Permission_20261229.sql: RoleKey ITSMAdmin was not found. Permission keys were seeded, but role grants were not applied. Create or restore ITSMAdmin, then re-run this script.',
        16,
        1);
    RETURN;
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AgentRoleId AND p.PermissionKey = N'UI.ITSM_Dashboard.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AgentRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'UI.ITSM_Dashboard.View';
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AgentRoleId AND p.PermissionKey = N'ITSM.Dashboard.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AgentRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'ITSM.Dashboard.View';
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'UI.ITSM_Dashboard.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'UI.ITSM_Dashboard.View';
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'ITSM.Dashboard.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId
    FROM dbo.Permission
    WHERE PermissionKey = N'ITSM.Dashboard.View';
END
GO

SELECT
    r.RoleKey,
    p.PermissionKey,
    p.PermissionName
FROM dbo.Role r
INNER JOIN dbo.RolePermission rp ON rp.RoleId = r.RoleId
INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
  AND p.PermissionKey IN (
        N'UI.ITSM_Dashboard.View',
        N'ITSM.Dashboard.View')
ORDER BY r.RoleKey, p.PermissionKey;
GO
