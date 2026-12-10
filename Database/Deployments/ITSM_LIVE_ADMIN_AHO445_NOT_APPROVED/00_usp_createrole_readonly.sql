-- ============================================================================
-- When: 2026-12-10
-- Why:  OD-RBAC-01 — confirm dbo.usp_CreateRole signature and @IsSystem
--       persistence before LIVE Admin role create.
-- What: Read-only catalog / module definition SELECT only.
-- ============================================================================
-- NOT_APPROVED_FOR_EXECUTION
-- Do not run against LIVE without separate written authorization.
-- ============================================================================
SET NOCOUNT ON;
GO

SELECT
    @@SERVERNAME AS ServerName,
    DB_NAME() AS DatabaseName,
    SUSER_SNAME() AS LoginName,
    CONVERT(varchar(23), DATEADD(MINUTE, 330, SYSUTCDATETIME()), 121) AS ApproxIST;

SELECT
    OBJECT_SCHEMA_NAME(object_id) AS SchemaName,
    name AS ProcedureName,
    create_date,
    modify_date
FROM sys.procedures
WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole', N'P');

SELECT
    p.parameter_id,
    p.name AS ParameterName,
    TYPE_NAME(p.user_type_id) AS TypeName,
    p.max_length,
    p.is_output
FROM sys.parameters AS p
WHERE p.object_id = OBJECT_ID(N'dbo.usp_CreateRole', N'P')
ORDER BY p.parameter_id;

SELECT m.definition
FROM sys.sql_modules AS m
WHERE m.object_id = OBJECT_ID(N'dbo.usp_CreateRole', N'P');

SELECT
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey') THEN 1 ELSE 0 END AS Has_RoleKey,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName') THEN 1 ELSE 0 END AS Has_RoleName,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem') THEN 1 ELSE 0 END AS Has_IsSystem,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy') THEN 1 ELSE 0 END AS Has_CreatedBy,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId') THEN 1 ELSE 0 END AS Has_OutRoleId;

PRINT N'usp_CreateRole read-only inspection complete — no objects modified.';
GO
