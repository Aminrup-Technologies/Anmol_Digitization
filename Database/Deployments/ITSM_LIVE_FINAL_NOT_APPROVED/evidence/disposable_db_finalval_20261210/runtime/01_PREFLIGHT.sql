/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   01_PREFLIGHT.sql — identity + residual gap inventory (SELECT / RAISERROR only)

   Source lineage (unchanged packages retained for evidence):
   - ITSM_LIVE_NOT_APPROVED_20261209 (V1)
   - ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209 (V2)
   - ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED (V2 DELTA residual baseline)

   Quoted LIVE reconciliation (docs/06-implementation/ITSM_LIVE_SCHEMA_RECONCILIATION_20261209.md):
   partial manual schema; SupportGroup* / SLA / SortOrder present; R6 FK/IX, R8, SupportMapping
   Phase E, metric seeds, EF history R6-PhaseE, ITSM RBAC still missing.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_FinalVal_20261210';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @HardFail int = 0;
DECLARE @ContextKey nvarchar(300) = N'AnmolDristi.ITSM.DAL.Migrations.Configuration';

IF @@SERVERNAME <> @ExpectedServer
BEGIN
    RAISERROR(N'FINAL PREFLIGHT REFUSE: @@SERVERNAME=%s expected %s', 16, 1, @@SERVERNAME, @ExpectedServer);
    RETURN;
END;
IF DB_NAME() <> @ExpectedDatabase
BEGIN
    DECLARE @ActualDatabase sysname = DB_NAME();
    RAISERROR(N'FINAL PREFLIGHT REFUSE: DB_NAME()=%s expected %s', 16, 1, @ActualDatabase, @ExpectedDatabase);
    RETURN;
END;

SELECT
    @@SERVERNAME AS ServerName,
    DB_NAME() AS DatabaseName,
    SUSER_SNAME() AS LoginName,
    CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) AS ProductVersion,
    CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS Edition,
    CAST(SERVERPROPERTY('ProductLevel') AS nvarchar(128)) AS ProductLevel,
    d.compatibility_level AS CompatibilityLevel,
    CONVERT(varchar(23), DATEADD(MINUTE, 330, SYSUTCDATETIME()), 121) AS ApproxIST
FROM sys.databases AS d
WHERE d.name = DB_NAME();

/* Hard prerequisites that must already exist (manual / prior apply) */
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendarVersion', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaBusinessHours', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendarHoliday', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaMetricDefinition', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicy', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicyTarget', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicyPauseStatus', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaApplicability', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaPolicySnapshot', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.TicketSlaMonitorEvent', N'U') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL SET @HardFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault') SET @HardFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping')
      AND name = N'IX_ItemId') SET @HardFail += 1;
IF OBJECT_ID(N'itsm.TicketAttachments', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SupportMapping', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.Role', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.Permission', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.RolePermission', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.UserRole', N'U') IS NULL SET @HardFail += 1;
/* RBAC columns — evidenced from LIVE describe_table 2026-12-10 (see 00_RBAC_SCHEMA_EVIDENCE.md) */
IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'CreatedAtUTC') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'RoleKey') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'RoleName') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'IsSystem') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'CreatedBy') IS NULL SET @HardFail += 1; /* FB-09 */
IF COL_LENGTH(N'dbo.Permission', N'PermissionType') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PagePath') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'ControlId') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'IsObsolete') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PermissionKey') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Permission', N'PermissionName') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.__MigrationHistory', N'U') IS NULL SET @HardFail += 1;

SELECT N'HardFailCount' AS CheckName, @HardFail AS Value;

/* Residual gaps this FINAL package targets */
SELECT N'Tickets.SupportGroupId_FK' AS Gap,
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.foreign_keys fk
           INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
           INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
           WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets') AND c.name = N'SupportGroupId')
            THEN N'PRESENT' ELSE N'MISSING' END AS St
UNION ALL SELECT N'Tickets.SupportGroupId_FK_trusted_enabled',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.foreign_keys fk
           INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
           INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
           WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
             AND c.name = N'SupportGroupId'
             AND fk.is_disabled = 0
             AND fk.is_not_trusted = 0)
            THEN N'OK' ELSE N'ABSENT_OR_UNTRUSTED' END
UNION ALL SELECT N'IX_SupportGroupId_on_Tickets',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes i
           INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
           INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
           WHERE i.object_id = OBJECT_ID(N'itsm.Tickets')
             AND i.name = N'IX_SupportGroupId'
             AND c.name = N'SupportGroupId'
             AND i.is_unique = 0)
            THEN N'PRESENT_OK' ELSE N'MISSING_OR_INCOMPATIBLE' END
UNION ALL SELECT N'AttachmentPurpose',
       CASE WHEN COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'DF_AttachmentPurpose',
       CASE WHEN OBJECT_ID(N'itsm.DF_itsm_TicketAttachments_AttachmentPurpose', N'D') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'CK_AttachmentPurpose',
       CASE WHEN OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'UX_OneResolution',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments')
             AND name = N'UX_itsm_TicketAttachments_OneResolution'
             AND has_filter = 1)
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.CompanyId',
       CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'SupportMapping.CompanyId_NOT_NULL',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'CompanyId' AND is_nullable = 0)
            THEN N'YES' ELSE N'NO' END
UNION ALL SELECT N'SupportMapping.CreatedByCode',
       CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'SupportMapping.ModifiedByCode',
       CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'SupportMapping.BranchId_nullable',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.columns
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'BranchId' AND is_nullable = 1)
            THEN N'YES' ELSE N'NO' END
UNION ALL SELECT N'SupportMapping.IX_Company',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'IX_MST_SupportMapping_Company')
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.IX_BranchId',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'IX_BranchId')
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.UIX_ActiveParent',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'UIX_MST_SupportMapping_ActiveParent'
             AND is_unique = 1 AND has_filter = 1)
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.UIX_ActiveCategory',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'UIX_MST_SupportMapping_ActiveCategory'
             AND is_unique = 1 AND has_filter = 1)
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.UIX_ActiveItem',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND name = N'UIX_MST_SupportMapping_ActiveItem'
             AND is_unique = 1 AND has_filter = 1)
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'SupportMapping.BranchId_FK_trusted',
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.foreign_keys fk
           INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
           INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
           WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
             AND col.name = N'BranchId'
             AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
             AND fk.is_disabled = 0
             AND fk.is_not_trusted = 0)
            THEN N'OK' ELSE N'ABSENT_OR_UNTRUSTED' END
UNION ALL SELECT N'MetricDefRows_global_active',
       CAST((
           SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition
           WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution') AND IsActive = 1
       ) AS nvarchar(20));

SELECT MigrationId, ContextKey, ProductVersion, DATALENGTH(Model) AS ModelBytes
FROM itsm.__MigrationHistory
WHERE ContextKey = @ContextKey
ORDER BY MigrationId;

SELECT COUNT(*) AS SupportMappingRows FROM itsm.MST_SupportMapping;
SELECT COUNT(*) AS TicketAttachmentRows FROM itsm.TicketAttachments;
SELECT COUNT(*) AS TicketRows FROM itsm.Tickets;

SELECT RoleKey FROM dbo.Role WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager');

SELECT CompanyId, COUNT(*) AS UserRows,
       SUM(CASE WHEN EmployeeStatus = N'Active' THEN 1 ELSE 0 END) AS ActiveRows
FROM dbo.MST_UserMaster
GROUP BY CompanyId
ORDER BY CompanyId;

IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
BEGIN
    RAISERROR(N'FINAL PREFLIGHT FAIL: no MST_UserMaster rows for CompanyId 1094', 16, 1);
    SET @HardFail += 1;
END;

/* Stop on unexpected schema: SupportGroupId column type */
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.columns c
        INNER JOIN sys.types ty ON ty.user_type_id = c.user_type_id
        WHERE c.object_id = OBJECT_ID(N'itsm.Tickets')
          AND c.name = N'SupportGroupId'
          AND ty.name = N'int'
          AND c.is_nullable = 1)
BEGIN
    RAISERROR(N'FINAL PREFLIGHT FAIL: Tickets.SupportGroupId type/nullability unexpected', 16, 1);
    SET @HardFail += 1;
END;

IF @HardFail > 0
    RAISERROR(N'FINAL PREFLIGHT: %d hard prerequisite failure(s) — do not proceed', 16, 1, @HardFail);
ELSE
    PRINT N'FINAL PREFLIGHT complete — review residual gaps before any apply stage. NOT APPROVED FOR EXECUTION.';
GO
