-- ========================================================================
-- When:    2026-11-26
-- What:    R7 companion — register ITSM.SlaConfig.Manage + nav UI key.
-- Why:     Dedicated permission; do not reuse ApprovalConfig.Manage.
-- Safety:  Idempotent. NOT executed by build or this agent.
-- Note:    Table DDL lives in EF migration 202611262145000_AddSlaTatMonitoring
--          (created, not applied by agent). Run this only after authorized
--          migration apply and owner SQL authorization.
-- ========================================================================

SET NOCOUNT ON;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_SlaConfig.View')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'UI.ITSM_SlaConfig.View', N'ITSM SLA configuration navigation', N'UI', N'ITSM/UI/SlaConfig.aspx', N'ITSM_SlaConfig', 0);
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE PermissionKey = N'ITSM.SlaConfig.Manage')
BEGIN
    INSERT INTO dbo.Permission
    (PermissionKey, PermissionName, PermissionType, PagePath, ControlId, IsObsolete)
    VALUES
    (N'ITSM.SlaConfig.Manage', N'ITSM SLA configuration management', N'ITSM', N'ITSM/UI/SlaConfig.aspx', NULL, 0);
END
GO

DECLARE @AdminRoleId INT;
SELECT @AdminRoleId = RoleId FROM dbo.Role WHERE RoleKey = N'ITSMAdmin';

-- Fail closed: do not leave permissions seeded without a role grant target.
IF @AdminRoleId IS NULL
BEGIN
    RAISERROR(
        N'itsm_r7_sla_tat.sql: RoleKey ITSMAdmin was not found. Permission keys were seeded, but role grants were not applied. Create or restore ITSMAdmin, then re-run this script.',
        16,
        1);
    RETURN;
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'UI.ITSM_SlaConfig.View'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId FROM dbo.Permission WHERE PermissionKey = N'UI.ITSM_SlaConfig.View';
END

IF NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    INNER JOIN dbo.Permission p ON rp.PermissionId = p.PermissionId
    WHERE rp.RoleId = @AdminRoleId AND p.PermissionKey = N'ITSM.SlaConfig.Manage'
)
BEGIN
    INSERT INTO dbo.RolePermission (RoleId, PermissionId)
    SELECT @AdminRoleId, PermissionId FROM dbo.Permission WHERE PermissionKey = N'ITSM.SlaConfig.Manage';
END
GO
