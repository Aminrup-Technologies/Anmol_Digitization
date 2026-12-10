/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_RBAC_ONLY_NOT_APPROVED
   Source baseline: ITSM_LIVE_FINAL_NOT_APPROVED (90_POSTFLIGHT.sql)
   90_POSTFLIGHT.sql

   Reports STRUCTURAL readiness separately from OPERATIONAL readiness.
   Does NOT report the database as application-ready merely because DDL succeeded.
   Fails when required structural objects, history rows, RBAC roles/permissions,
   or required structural seeds (global metrics) are missing/inconsistent.
   Operational seeds (status/catalog/SLA policy/groups/agents) are reported
   separately and keep overall operational readiness BLOCKED when absent.

   F-02 (RBAC): ITSM_Agent total grants must be exactly 5; ITSMAdmin exactly 12;
   expected-key intersection AND unexpected/extra grants both fail structural.
   ============================================================================= */
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @StructuralFail int = 0;
DECLARE @OperationalFail int = 0;
DECLARE @ContextKey nvarchar(300) = N'AnmolDristi.ITSM.DAL.Migrations.Configuration';

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'POSTFLIGHT REFUSE: wrong server/database', 16, 1); RETURN; END;

/* ---- R6 residual (structural) ---- */
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.Tickets')
      AND i.name = N'IX_SupportGroupId'
      AND c.name = N'SupportGroupId'
      AND i.is_unique = 0) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
    INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
      AND pc.name = N'SupportGroupId'
      AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND rc.name = N'Id'
      AND fk.is_disabled = 0
      AND fk.is_not_trusted = 0) SET @StructuralFail += 1;

/* ---- R7 residual (structural metric seeds + prerequisites) ---- */
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @StructuralFail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @StructuralFail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @StructuralFail += 1;
/* R-02: MST_SlaMetricDefinition.CompanyId — COL_LENGTH + dynamic (no static column bind) */
IF COL_LENGTH(N'itsm.MST_SlaMetricDefinition', N'CompanyId') IS NULL
    SET @StructuralFail += 1;
ELSE
BEGIN
    DECLARE @MetricHave int = 0;
    EXEC sys.sp_executesql
        N'SELECT @cnt = COUNT(*) FROM itsm.MST_SlaMetricDefinition
WHERE CompanyId IS NULL AND Code IN (N''Response'', N''Resolution'') AND IsActive = 1;',
        N'@cnt int OUTPUT',
        @cnt = @MetricHave OUTPUT;
    IF @MetricHave <> 2 SET @StructuralFail += 1;
END;

/* ---- R8 residual (structural) ---- */
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @StructuralFail += 1;
IF OBJECT_ID(N'itsm.DF_itsm_TicketAttachments_AttachmentPurpose', N'D') IS NULL SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.check_constraints ck
    WHERE ck.parent_object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND ck.name = N'CK_itsm_TicketAttachments_AttachmentPurpose'
      AND ck.is_disabled = 0
      AND ck.is_not_trusted = 0) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes i
    INNER JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND i.name = N'UX_itsm_TicketAttachments_OneResolution'
      AND i.is_unique = 1
      AND i.has_filter = 1
      AND c.name = N'TicketId') SET @StructuralFail += 1;
/* R-01: AttachmentPurpose NULL probe — dynamic when column present; STRUCTURAL FAIL when absent */
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NOT NULL
BEGIN
    DECLARE @AttNullFail int = 0;
    EXEC sys.sp_executesql
        N'IF EXISTS (SELECT 1 FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL) SET @fail = 1;',
        N'@fail int OUTPUT',
        @fail = @AttNullFail OUTPUT;
    IF @AttNullFail = 1 SET @StructuralFail += 1;
END;

/* ---- Phase E SupportMapping residual (structural) ---- */
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @StructuralFail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 1) SET @StructuralFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CreatedByCode') IS NULL SET @StructuralFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'ModifiedByCode') IS NULL SET @StructuralFail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 0) SET @StructuralFail += 1;
/* N-04: structural index shape (keys / uniqueness / filter / no unexpected includes) */
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes AS i
    INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND i.name = N'IX_BranchId' AND i.is_unique = 0 AND c.name = N'BranchId'
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic2 WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 1)
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic3 WHERE ic3.object_id = i.object_id AND ic3.index_id = i.index_id AND ic3.is_included_column = 1)
) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes AS i
    INNER JOIN sys.index_columns AS ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1
    INNER JOIN sys.columns AS c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND i.name = N'IX_MST_SupportMapping_Company' AND i.is_unique = 0 AND c.name = N'CompanyId'
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic2 WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 1)
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic3 WHERE ic3.object_id = i.object_id AND ic3.index_id = i.index_id AND ic3.is_included_column = 1)
) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes AS i
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND i.name = N'UIX_MST_SupportMapping_ActiveParent' AND i.is_unique = 1 AND i.has_filter = 1
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1 AND c.name = N'CompanyId')
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 2 AND c.name = N'CategoryId')
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic2 WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 2)
) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes AS i
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND i.name = N'UIX_MST_SupportMapping_ActiveCategory' AND i.is_unique = 1 AND i.has_filter = 1
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1 AND c.name = N'CompanyId')
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 3 AND c.name = N'SubCategoryId')
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic2 WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 3)
) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes AS i
    WHERE i.object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND i.name = N'UIX_MST_SupportMapping_ActiveItem' AND i.is_unique = 1 AND i.has_filter = 1
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 1 AND c.name = N'CompanyId')
      AND EXISTS (SELECT 1 FROM sys.index_columns ic INNER JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.key_ordinal = 4 AND c.name = N'ItemId')
      AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic2 WHERE ic2.object_id = i.object_id AND ic2.index_id = i.index_id AND ic2.key_ordinal > 4)
) SET @StructuralFail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns col ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND col.name = N'BranchId'
      AND fk.referenced_object_id = OBJECT_ID(N'dbo.MST_Branch')
      AND fk.is_disabled = 0
      AND fk.is_not_trusted = 0) SET @StructuralFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @StructuralFail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault') SET @StructuralFail += 1;

/* ---- Migration history (structural) ---- */
DECLARE @HistHave int = (
    SELECT COUNT(*) FROM itsm.__MigrationHistory
    WHERE ContextKey = @ContextKey
      AND MigrationId IN (
        N'202611261430000_AddSupportGroups',
        N'202611262145000_AddSlaTatMonitoring',
        N'202611271610000_AddResolutionAttachmentPurpose',
        N'202612041200000_CompanyWideCategoryRouting')
      AND DATALENGTH(Model) > 0
      AND ProductVersion = N'6.4.4');
IF @HistHave <> 4 SET @StructuralFail += 1;

SELECT MigrationId, ContextKey, ProductVersion, DATALENGTH(Model) AS ModelBytes
FROM itsm.__MigrationHistory
WHERE MigrationId IN (
    N'202611261430000_AddSupportGroups',
    N'202611262145000_AddSlaTatMonitoring',
    N'202611271610000_AddResolutionAttachmentPurpose',
    N'202612041200000_CompanyWideCategoryRouting')
ORDER BY MigrationId;

IF EXISTS (
    SELECT 1 FROM itsm.__MigrationHistory
    WHERE MigrationId IN (
        N'202611261430000_AddSupportGroups',
        N'202611262145000_AddSlaTatMonitoring',
        N'202611271610000_AddResolutionAttachmentPurpose',
        N'202612041200000_CompanyWideCategoryRouting')
      AND (DATALENGTH(Model) IS NULL OR DATALENGTH(Model) = 0))
BEGIN
    RAISERROR(N'POSTFLIGHT FAIL: one or more required MigrationId rows have empty Model', 16, 1);
    SET @StructuralFail += 1;
END;

/* ---- RBAC (structural) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent') SET @StructuralFail += 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin') SET @StructuralFail += 1;

DECLARE @PermNeed int = 12;
DECLARE @PermHave int = (
    SELECT COUNT(*) FROM dbo.Permission
    WHERE PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));
IF @PermHave <> @PermNeed SET @StructuralFail += 1;

/* F-02: expected-key intersection AND exact total RolePermission counts. */
DECLARE @AgentExpectedGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE r.RoleKey = N'ITSM_Agent'
      AND p.PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'ITSM.Ticket.View', N'ITSM.Queue.View'));
DECLARE @AgentGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    WHERE r.RoleKey = N'ITSM_Agent');
IF @AgentExpectedGrants <> 5 OR @AgentGrants <> 5 SET @StructuralFail += 1;

DECLARE @AdminExpectedGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE r.RoleKey = N'ITSMAdmin'
      AND p.PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));
DECLARE @AdminGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    WHERE r.RoleKey = N'ITSMAdmin');
IF @AdminExpectedGrants <> 12 OR @AdminGrants <> 12 SET @StructuralFail += 1;

IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
    SET @StructuralFail += 1;
/*
   N-12 / A-03: tenant isolation via COL_LENGTH + sp_executesql.
   Missing SupportMapping.CompanyId → STRUCTURAL FAIL (not Msg 207).
   Column-present probes never appear as static identifiers in this batch.
*/
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
    SET @StructuralFail += 1; /* clear structural miss — do not probe the column */
ELSE
BEGIN
    DECLARE @MapTenantFail int = 0;
    DECLARE @MapTenantSql nvarchar(max) = N'
IF EXISTS (
    SELECT 1 FROM itsm.MST_SupportMapping
    WHERE CompanyId IS NULL OR CompanyId <> @cid)
    SET @fail = 1;';
    EXEC sys.sp_executesql
        @MapTenantSql,
        N'@cid int, @fail int OUTPUT',
        @cid = @ApprovedCompanyId,
        @fail = @MapTenantFail OUTPUT;
    IF @MapTenantFail = 1 SET @StructuralFail += 1;
END;

IF COL_LENGTH(N'itsm.MST_SupportGroup', N'CompanyId') IS NULL
    SET @StructuralFail += 1;
ELSE
BEGIN
    DECLARE @GrpNullFail int = 0;
    EXEC sys.sp_executesql
        N'IF EXISTS (SELECT 1 FROM itsm.MST_SupportGroup WHERE CompanyId IS NULL) SET @fail = 1;',
        N'@fail int OUTPUT',
        @fail = @GrpNullFail OUTPUT;
    IF @GrpNullFail = 1 SET @StructuralFail += 1;
END;

IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'CompanyId') IS NULL
    SET @StructuralFail += 1;
ELSE
BEGIN
    DECLARE @GmapNullFail int = 0;
    EXEC sys.sp_executesql
        N'IF EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE CompanyId IS NULL) SET @fail = 1;',
        N'@fail int OUTPUT',
        @fail = @GmapNullFail OUTPUT;
    IF @GmapNullFail = 1 SET @StructuralFail += 1;
END;

IF COL_LENGTH(N'itsm.MST_SlaPolicy', N'CompanyId') IS NULL
    SET @StructuralFail += 1;
ELSE
BEGIN
    DECLARE @PolNullFail int = 0;
    EXEC sys.sp_executesql
        N'IF EXISTS (SELECT 1 FROM itsm.MST_SlaPolicy WHERE CompanyId IS NULL) SET @fail = 1;',
        N'@fail int OUTPUT',
        @fail = @PolNullFail OUTPUT;
    IF @PolNullFail = 1 SET @StructuralFail += 1;
END;

/* Inventory non-1094 tenant-owned rows (informational; dynamic to stay compile-safe) */
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'CompanyId') IS NOT NULL
   AND COL_LENGTH(N'itsm.MST_SlaPolicy', N'CompanyId') IS NOT NULL
    EXEC sys.sp_executesql
        N'SELECT N''SupportGroup_non1094'' AS TenantInventory, COUNT(*) AS RowCnt
FROM itsm.MST_SupportGroup WHERE CompanyId IS NOT NULL AND CompanyId <> @cid
UNION ALL
SELECT N''SlaPolicy_non1094'', COUNT(*)
FROM itsm.MST_SlaPolicy WHERE CompanyId IS NOT NULL AND CompanyId <> @cid;',
        N'@cid int',
        @cid = @ApprovedCompanyId;

/* N-08: WHO-1 Option A — ITSM_Manager must not hold blanket approval/config grants */
IF EXISTS (
    SELECT 1
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE r.RoleKey = N'ITSM_Manager'
      AND (
          p.PermissionKey IN (
              N'ITSM.Approval.View',
              N'ITSM.ApprovalConfig.Manage',
              N'UI.ITSM_ApprovalConfig.View')
          OR p.PermissionKey LIKE N'%Approval%'
          OR p.PermissionKey LIKE N'%ApprovalConfig%'))
    SET @StructuralFail += 1;

/* ---- Operational readiness (separate) ---- */
DECLARE @StatusCnt int = (SELECT COUNT(*) FROM itsm.MST_TicketStatus);
DECLARE @CatCnt int = (SELECT COUNT(*) FROM itsm.MST_Category);
/* R-02: operational tenant counts — dynamic when CompanyId present; treat missing column as 0 (operational gap) */
DECLARE @SlaPolicyCnt int = 0;
DECLARE @GroupCnt int = 0;
IF COL_LENGTH(N'itsm.MST_SlaPolicy', N'CompanyId') IS NOT NULL
    EXEC sys.sp_executesql
        N'SELECT @cnt = COUNT(*) FROM itsm.MST_SlaPolicy WHERE CompanyId = @cid AND IsActive = 1;',
        N'@cid int, @cnt int OUTPUT',
        @cid = @ApprovedCompanyId,
        @cnt = @SlaPolicyCnt OUTPUT;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'CompanyId') IS NOT NULL
    EXEC sys.sp_executesql
        N'SELECT @cnt = COUNT(*) FROM itsm.MST_SupportGroup WHERE CompanyId = @cid;',
        N'@cid int, @cnt int OUTPUT',
        @cid = @ApprovedCompanyId,
        @cnt = @GroupCnt OUTPUT;
DECLARE @AgentAssignCnt int = (
    SELECT COUNT(*)
    FROM dbo.MST_UserMaster AS u
    INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
    INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
    WHERE u.CompanyId = @ApprovedCompanyId
      AND u.EmployeeStatus = N'Active'
      AND r.RoleKey = N'ITSM_Agent');

IF @StatusCnt = 0 SET @OperationalFail += 1;
IF @CatCnt = 0 SET @OperationalFail += 1;
IF @SlaPolicyCnt = 0 SET @OperationalFail += 1;
IF @GroupCnt = 0 SET @OperationalFail += 1;
IF @AgentAssignCnt = 0 SET @OperationalFail += 1;

SELECT
    N'STRUCTURAL' AS ReadinessClass,
    CASE WHEN @StructuralFail = 0 THEN N'PASS' ELSE N'FAIL' END AS Result,
    @StructuralFail AS FailCount
UNION ALL
SELECT
    N'OPERATIONAL',
    CASE WHEN @OperationalFail = 0 THEN N'PASS' ELSE N'BLOCKED' END,
    @OperationalFail;

DECLARE @AgentMaps1094 int = NULL;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NOT NULL
    EXEC sys.sp_executesql
        N'SELECT @cnt = COUNT(*) FROM itsm.MST_SupportMapping WHERE CompanyId = @cid;',
        N'@cid int, @cnt int OUTPUT',
        @cid = @ApprovedCompanyId,
        @cnt = @AgentMaps1094 OUTPUT;

DECLARE @GlobalMetricDefs int = NULL;
IF COL_LENGTH(N'itsm.MST_SlaMetricDefinition', N'CompanyId') IS NOT NULL
    EXEC sys.sp_executesql
        N'SELECT @cnt = COUNT(*) FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL;',
        N'@cnt int OUTPUT',
        @cnt = @GlobalMetricDefs OUTPUT;

SELECT
    @StatusCnt AS TicketStatusRows,
    @CatCnt AS CategoryRows,
    @SlaPolicyCnt AS ActiveSlaPolicies_1094,
    @GroupCnt AS SupportGroups_1094,
    @AgentMaps1094 AS AgentMaps_1094,
    @GlobalMetricDefs AS GlobalMetricDefs,
    @AgentAssignCnt AS ActiveItsmAgentAssignments_1094,
    @PermHave AS ItsmRequiredPermissionCount,
    @AgentGrants AS AgentGrantCount,
    @AdminGrants AS AdminGrantCount;

SELECT RoleKey FROM dbo.Role WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager');

IF @StructuralFail > 0
BEGIN
    RAISERROR(N'POSTFLIGHT STRUCTURAL FAIL: %d required structural check(s) failed — not schema-ready', 16, 1, @StructuralFail);
    RETURN;
END;

IF @OperationalFail > 0
BEGIN
    RAISERROR(N'POSTFLIGHT: STRUCTURAL PASS; OPERATIONAL BLOCKED (%d gaps). Database is NOT application-ready. Owner seeds/agents required (20_/21-27/10).', 16, 1, @OperationalFail);
    RETURN;
END;

PRINT N'POSTFLIGHT PASS — structural and operational checks OK. Still NOT APPROVED FOR LIVE without runbook authorization.';
GO
