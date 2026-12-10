/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   01_PREFLIGHT.sql — LIVE identity + gap inventory (SELECT / RAISERROR only)
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;

IF @@SERVERNAME <> @ExpectedServer
BEGIN
    RAISERROR(N'PREFLIGHT REFUSE: @@SERVERNAME=%s expected %s', 16, 1, @@SERVERNAME, @ExpectedServer);
    RETURN;
END;

IF DB_NAME() <> @ExpectedDatabase
BEGIN
    RAISERROR(N'PREFLIGHT REFUSE: DB_NAME()=%s expected %s', 16, 1, DB_NAME(), @ExpectedDatabase);
    RETURN;
END;

SELECT
    @@SERVERNAME AS ServerName,
    DB_NAME() AS DatabaseName,
    SUSER_SNAME() AS LoginName,
    CAST(SERVERPROPERTY('ProductVersion') AS nvarchar(128)) AS ProductVersion,
    CAST(SERVERPROPERTY('Edition') AS nvarchar(128)) AS Edition,
    d.compatibility_level AS CompatibilityLevel,
    CONVERT(varchar(23), DATEADD(MINUTE, 330, SYSUTCDATETIME()), 121) AS ApproxIST
FROM sys.databases AS d
WHERE d.name = DB_NAME();

SELECT MigrationId, ContextKey, ProductVersion
FROM itsm.__MigrationHistory
ORDER BY MigrationId;

SELECT N'itsm.MST_SupportGroup' AS Obj,
       CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS St
UNION ALL SELECT N'itsm.MST_SupportGroupMember',
       CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.MST_SupportGroupMapping',
       CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.Tickets.SupportGroupId',
       CASE WHEN COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.MST_SlaCalendar',
       CASE WHEN OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.TicketAttachments.AttachmentPurpose',
       CASE WHEN COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.MST_SupportMapping.CompanyId',
       CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'itsm.MST_Category.SortOrder',
       CASE WHEN COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL THEN N'MISSING' ELSE N'PRESENT' END;

SELECT COUNT(*) AS SupportMappingRows FROM itsm.MST_SupportMapping;
SELECT COUNT(*) AS TicketRows FROM itsm.Tickets;

SELECT RoleKey FROM dbo.Role
WHERE RoleKey IN (N'ITSM_Agent', N'ITSMAdmin', N'ITSM_Manager');

SELECT COUNT(*) AS ItsmPermissionKeys
FROM dbo.Permission
WHERE PermissionKey LIKE N'%ITSM%' OR PermissionKey LIKE N'UI.ITSM%';

SELECT CompanyId, COUNT(*) AS UserRows,
       SUM(CASE WHEN EmployeeStatus = N'Active' THEN 1 ELSE 0 END) AS ActiveRows
FROM dbo.MST_UserMaster
GROUP BY CompanyId
ORDER BY CompanyId;

-- Duplicate active agent mappings (pre-Phase E keys use BranchId)
SELECT BranchId, CategoryId, SubCategoryId, ItemId, COUNT(*) AS ActiveCnt
FROM itsm.MST_SupportMapping
WHERE IsActive = 1
GROUP BY BranchId, CategoryId, SubCategoryId, ItemId
HAVING COUNT(*) > 1;

IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
    RAISERROR(N'PREFLIGHT WARN: no MST_UserMaster rows for CompanyId 1094', 10, 1);

PRINT N'PREFLIGHT complete — review result sets before any apply script.';
GO
