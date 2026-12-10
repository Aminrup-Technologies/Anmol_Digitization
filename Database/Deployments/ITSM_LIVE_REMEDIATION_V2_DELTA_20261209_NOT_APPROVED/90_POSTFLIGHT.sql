/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   90_POSTFLIGHT.sql — fails explicitly when residual conditions remain unmet
   Does not report success based only on object existence.
   ============================================================================= */
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @Fail int = 0;
DECLARE @ContextKey nvarchar(300) = N'AnmolDristi.ITSM.DAL.Migrations.Configuration';

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'POSTFLIGHT REFUSE: wrong server/database', 16, 1); RETURN; END;

/* ---- R6 residual ---- */
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_SupportGroupId') SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys fk
    INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
    INNER JOIN sys.columns pc ON pc.object_id = fkc.parent_object_id AND pc.column_id = fkc.parent_column_id
    INNER JOIN sys.columns rc ON rc.object_id = fkc.referenced_object_id AND rc.column_id = fkc.referenced_column_id
    WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets')
      AND pc.name = N'SupportGroupId'
      AND fk.referenced_object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND rc.name = N'Id') SET @Fail += 1;

/* ---- R7 residual ---- */
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @Fail += 1;
IF (SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution') AND IsActive = 1) <> 2
    SET @Fail += 1;

/* ---- R8 residual ---- */
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL SET @Fail += 1;
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments')
      AND name = N'UX_itsm_TicketAttachments_OneResolution'
      AND has_filter = 1) SET @Fail += 1;
IF EXISTS (SELECT 1 FROM itsm.TicketAttachments WHERE AttachmentPurpose IS NULL) SET @Fail += 1;

/* ---- Phase E SupportMapping residual ---- */
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'CompanyId' AND is_nullable = 1) SET @Fail += 1;
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 0) SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'IX_MST_SupportMapping_Company') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveCategory') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveItem') SET @Fail += 1;
-- Group Phase E must remain present
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault') SET @Fail += 1;

SELECT N'SchemaResidualFailAccum' AS CheckName, @Fail AS Value;

/* ---- Migration history (non-empty Model required) ---- */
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
IF @HistHave <> 4 SET @Fail += 1;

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
    SET @Fail += 1;
END;

/* ---- RBAC ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSMAdmin') SET @Fail += 1;

DECLARE @PermNeed int = 12;
DECLARE @PermHave int = (
    SELECT COUNT(*) FROM dbo.Permission
    WHERE PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'UI.ITSM_ApprovalConfig.View', N'UI.ITSM_SlaConfig.View', N'UI.ITSM_CategoryConfig.View',
        N'ITSM.Ticket.View', N'ITSM.ApprovalConfig.Manage', N'ITSM.SlaConfig.Manage',
        N'ITSM.CategoryConfig.Manage', N'ITSM.Queue.View', N'ITSM.Approval.View'));
IF @PermHave <> @PermNeed SET @Fail += 1;

DECLARE @AgentGrants int = (
    SELECT COUNT(*)
    FROM dbo.RolePermission rp
    INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
    INNER JOIN dbo.Permission p ON p.PermissionId = rp.PermissionId
    WHERE r.RoleKey = N'ITSM_Agent'
      AND p.PermissionKey IN (
        N'UI.ITSM_Module.View', N'UI.ITSM_TicketList.View', N'UI.ITSM_CreateTicket.View',
        N'ITSM.Ticket.View', N'ITSM.Queue.View'));
IF @AgentGrants <> 5 SET @Fail += 1;

DECLARE @AdminGrants int = (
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
IF @AdminGrants <> 12 SET @Fail += 1;

/* WHO-1 Option A: do not require ITSM_Manager grants */
SELECT RoleKey FROM dbo.Role WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager');
SELECT @PermHave AS ItsmRequiredPermissionCount, @AgentGrants AS AgentGrantCount, @AdminGrants AS AdminGrantCount;

/* ---- Tenant ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
    SET @Fail += 1;
IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
    SET @Fail += 1;

DECLARE @StatusCnt int = (SELECT COUNT(*) FROM itsm.MST_TicketStatus);
DECLARE @CatCnt int = (SELECT COUNT(*) FROM itsm.MST_Category);
DECLARE @SlaPolicyCnt int = (
    SELECT COUNT(*) FROM itsm.MST_SlaPolicy WHERE CompanyId = @ApprovedCompanyId AND IsActive = 1);
DECLARE @GroupCnt int = (
    SELECT COUNT(*) FROM itsm.MST_SupportGroup WHERE CompanyId = @ApprovedCompanyId);

SELECT
    @StatusCnt AS TicketStatusRows,
    @CatCnt AS CategoryRows,
    @SlaPolicyCnt AS ActiveSlaPolicies_1094,
    @GroupCnt AS SupportGroups_1094,
    (SELECT COUNT(*) FROM itsm.MST_SupportMapping WHERE CompanyId = @ApprovedCompanyId) AS AgentMaps_1094,
    (SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL) AS GlobalMetricDefs;

IF @StatusCnt = 0 OR @CatCnt = 0
BEGIN
    RAISERROR(N'POSTFLIGHT FAIL: required status/catalog seed rows absent (Status=%d Category=%d). Owner seed package required.', 16, 1, @StatusCnt, @CatCnt);
    SET @Fail += 1;
END;

IF @Fail > 0
    RAISERROR(N'POSTFLIGHT FAIL: %d required check(s) failed', 16, 1, @Fail);
ELSE
    PRINT N'POSTFLIGHT PASS — residual schema, history, RBAC, tenant checks OK. Agent UserRole grants still owner-gated (10_*).';
GO
