/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_RBAC_ONLY_NOT_APPROVED
   00_usp_CreateRole_READONLY_INSPECTION.sql

   Read-only inspection of dbo.usp_CreateRole for OD-RBAC-01 (IsSystem) and
   stage-07 signature gates. SELECT / catalog metadata only.

   DO NOT RUN AGAINST LIVE without separate written authorization naming this
   file hash and the target server/database. Prefer disposable / read-only
   login when authorized.
   ============================================================================= */
SET NOCOUNT ON;
GO

/* Optional identity banner — does not refuse; operator confirms target. */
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

/* Full module definition (read-only). Confirm how @IsSystem is persisted. */
SELECT
    m.definition
FROM sys.sql_modules AS m
WHERE m.object_id = OBJECT_ID(N'dbo.usp_CreateRole', N'P');

/*
   Expected parameter names for stage 07 (presence check only):
   @RoleKey, @RoleName, @IsSystem, @CreatedBy, @OutRoleId
*/
SELECT
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleKey') THEN 1 ELSE 0 END AS Has_RoleKey,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@RoleName') THEN 1 ELSE 0 END AS Has_RoleName,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@IsSystem') THEN 1 ELSE 0 END AS Has_IsSystem,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@CreatedBy') THEN 1 ELSE 0 END AS Has_CreatedBy,
    CASE WHEN EXISTS (SELECT 1 FROM sys.parameters WHERE object_id = OBJECT_ID(N'dbo.usp_CreateRole') AND name = N'@OutRoleId') THEN 1 ELSE 0 END AS Has_OutRoleId;

PRINT N'usp_CreateRole read-only inspection script complete — no objects modified.';
GO
