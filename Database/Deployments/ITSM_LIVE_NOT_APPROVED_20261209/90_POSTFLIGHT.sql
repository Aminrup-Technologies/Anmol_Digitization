/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   90_POSTFLIGHT.sql — validation only (SELECT / RAISERROR)
   ============================================================================= */
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @Fail int = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'POSTFLIGHT REFUSE: wrong server/database', 16, 1); RETURN; END;

-- Schema required objects
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL SET @Fail += 1;

SELECT N'SchemaFailCount' AS CheckName, @Fail AS Value;

-- Migration history expected ids
SELECT MigrationId
FROM itsm.__MigrationHistory
WHERE MigrationId IN (
    N'202611261430000_AddSupportGroups',
    N'202611262145000_AddSlaTatMonitoring',
    N'202611271610000_AddResolutionAttachmentPurpose',
    N'202612041200000_CompanyWideCategoryRouting')
ORDER BY MigrationId;

-- Indexes (presence)
SELECT i.name AS IndexName, OBJECT_NAME(i.object_id) AS TableName
FROM sys.indexes i
WHERE i.name IN (
    N'UIX_MST_SupportGroupMember_OneActiveLeader',
    N'UIX_MST_SupportGroup_OneActiveCompanyDefault',
    N'UIX_MST_SupportMapping_ActiveParent',
    N'UX_itsm_TicketAttachments_OneResolution')
ORDER BY TableName, IndexName;

-- RBAC
SELECT RoleKey FROM dbo.Role WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin');
SELECT COUNT(*) AS ItsmPermissionCount
FROM dbo.Permission
WHERE PermissionKey LIKE N'%ITSM%' OR PermissionKey LIKE N'UI.ITSM%';

SELECT r.RoleKey, COUNT(*) AS GrantCount
FROM dbo.RolePermission rp
INNER JOIN dbo.Role r ON r.RoleId = rp.RoleId
WHERE r.RoleKey IN (N'ITSM_Agent', N'ITSMAdmin')
GROUP BY r.RoleKey;

-- Positive/negative agent eligibility inventory (Company 1094)
SELECT N'ActiveItsmAgents_1094' AS Class, COUNT(DISTINCT u.EmployeeCode) AS Cnt
FROM dbo.MST_UserMaster u
INNER JOIN dbo.UserRole ur ON ur.UserId = u.Id
INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @ApprovedCompanyId AND u.EmployeeStatus = N'Active' AND r.RoleKey = N'ITSM_Agent'
UNION ALL
SELECT N'AdminWithoutAgent_1094', COUNT(*)
FROM dbo.MST_UserMaster u
WHERE u.CompanyId = @ApprovedCompanyId AND u.EmployeeStatus = N'Active'
  AND EXISTS (SELECT 1 FROM dbo.UserRole ur INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
              WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSMAdmin')
  AND NOT EXISTS (SELECT 1 FROM dbo.UserRole ur INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
                  WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent');

-- Duplicate / orphan mapping detection (post Phase E keys)
SELECT CompanyId, CategoryId, SubCategoryId, ItemId, COUNT(*) AS ActiveCnt
FROM itsm.MST_SupportMapping
WHERE IsActive = 1
GROUP BY CompanyId, CategoryId, SubCategoryId, ItemId
HAVING COUNT(*) > 1;

SELECT m.Id, m.SupportAgentCode
FROM itsm.MST_SupportMapping m
LEFT JOIN dbo.MST_UserMaster u ON u.EmployeeCode = m.SupportAgentCode
WHERE u.EmployeeCode IS NULL;

-- Unsupported app deps if still empty
SELECT
    (SELECT COUNT(*) FROM itsm.MST_Category) AS CategoryRows,
    (SELECT COUNT(*) FROM itsm.MST_TicketStatus) AS StatusRows,
    (SELECT COUNT(*) FROM itsm.MST_SupportGroup WHERE CompanyId = @ApprovedCompanyId) AS Groups_1094,
    (SELECT COUNT(*) FROM itsm.MST_SupportMapping WHERE CompanyId = @ApprovedCompanyId) AS AgentMaps_1094;

IF @Fail > 0
    RAISERROR(N'POSTFLIGHT: %d required schema objects/columns missing', 16, 1, @Fail);
ELSE
    PRINT N'POSTFLIGHT: required schema gates passed (data seed / agent grants may still be pending).';
GO
