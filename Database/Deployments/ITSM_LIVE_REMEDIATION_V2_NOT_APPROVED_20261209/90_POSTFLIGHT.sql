/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   90_POSTFLIGHT.sql — fails explicitly on missing prerequisites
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

/* ---- Schema ---- */
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL SET @Fail += 1;
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
      AND name = N'CompanyId' AND is_nullable = 1) SET @Fail += 1;
IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup')
      AND name = N'BranchId' AND is_nullable = 0) SET @Fail += 1;

/* ---- Indexes / FKs ---- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'UIX_MST_SupportGroupMember_OneActiveLeader') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'UIX_MST_SupportGroup_OneActiveCompanyDefault') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'UIX_MST_SupportMapping_ActiveParent') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_ItemId') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.TicketAttachments') AND name = N'UX_itsm_TicketAttachments_OneResolution') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Tickets_SupportGroup') SET @Fail += 1;

SELECT N'SchemaIndexFkFailAccum' AS CheckName, @Fail AS Value;

/* ---- Migration history (non-empty Model required) ---- */
DECLARE @HistHave int = (
    SELECT COUNT(*) FROM itsm.__MigrationHistory
    WHERE ContextKey = @ContextKey
      AND MigrationId IN (
        N'202611261430000_AddSupportGroups',
        N'202611262145000_AddSlaTatMonitoring',
        N'202611271610000_AddResolutionAttachmentPurpose',
        N'202612041200000_CompanyWideCategoryRouting')
      AND DATALENGTH(Model) > 0);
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

SELECT RoleKey FROM dbo.Role WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin');
SELECT @PermHave AS ItsmRequiredPermissionCount, @AgentGrants AS AgentGrantCount, @AdminGrants AS AdminGrantCount;

/* ---- Tenant isolation / mapping integrity ---- */
IF EXISTS (
    SELECT CompanyId, CategoryId, SubCategoryId, ItemId
    FROM itsm.MST_SupportMapping
    WHERE IsActive = 1
    GROUP BY CompanyId, CategoryId, SubCategoryId, ItemId
    HAVING COUNT(*) > 1)
    SET @Fail += 1;

IF EXISTS (
    SELECT 1 FROM itsm.MST_SupportMapping m
    LEFT JOIN dbo.MST_UserMaster u ON u.EmployeeCode = m.SupportAgentCode
    WHERE u.EmployeeCode IS NULL)
    SET @Fail += 1;

IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE CompanyId IS NULL)
    SET @Fail += 1;

IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
    SET @Fail += 1;

/* ---- Operational seed presence (schema package does not invent seeds) ---- */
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

-- Soft warning for empty operational seeds (explicit failure flag separate)
IF @StatusCnt = 0 OR @CatCnt = 0
BEGIN
    RAISERROR(N'POSTFLIGHT FAIL: required status/catalog seed rows absent (Status=%d Category=%d). Owner seed package required before app create path.', 16, 1, @StatusCnt, @CatCnt);
    SET @Fail += 1;
END;

IF @Fail > 0
    RAISERROR(N'POSTFLIGHT FAIL: %d required check(s) failed', 16, 1, @Fail);
ELSE
    PRINT N'POSTFLIGHT PASS — schema, history, RBAC, tenant checks OK. Agent UserRole grants may still be pending (10_*).';
GO
