/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   01_PREFLIGHT.sql — identity, prerequisites, counts, procs, history, orphans
   SELECT / RAISERROR only. No DDL/DML apply.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @HardFail int = 0;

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

-- Migration history baseline
SELECT MigrationId, ContextKey, ProductVersion, DATALENGTH(Model) AS ModelBytes
FROM itsm.__MigrationHistory
ORDER BY MigrationId;

-- Required existing baseline objects
SELECT Obj, St FROM (
    SELECT N'dbo.MST_Branch' AS Obj, CASE WHEN OBJECT_ID(N'dbo.MST_Branch', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS St
    UNION ALL SELECT N'dbo.MST_UserMaster', CASE WHEN OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'dbo.Role', CASE WHEN OBJECT_ID(N'dbo.Role', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'dbo.Role.CreatedBy', CASE WHEN COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'dbo.Permission', CASE WHEN OBJECT_ID(N'dbo.Permission', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'dbo.RolePermission', CASE WHEN OBJECT_ID(N'dbo.RolePermission', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'dbo.usp_CreateRole', CASE WHEN OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.__MigrationHistory', CASE WHEN OBJECT_ID(N'itsm.__MigrationHistory', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.Tickets', CASE WHEN OBJECT_ID(N'itsm.Tickets', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.TicketAttachments', CASE WHEN OBJECT_ID(N'itsm.TicketAttachments', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_SupportMapping', CASE WHEN OBJECT_ID(N'itsm.MST_SupportMapping', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_Category', CASE WHEN OBJECT_ID(N'itsm.MST_Category', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
) x
ORDER BY Obj;

IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.__MigrationHistory', N'U') IS NULL SET @HardFail += 1;

-- Gap inventory (expected MISSING before apply)
SELECT Obj, St FROM (
    SELECT N'itsm.MST_SupportGroup' AS Obj, CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END AS St
    UNION ALL SELECT N'itsm.MST_SupportGroupMember', CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_SupportGroupMapping', CASE WHEN OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.Tickets.SupportGroupId', CASE WHEN COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_SlaCalendar', CASE WHEN OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.TicketAttachments.AttachmentPurpose', CASE WHEN COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_SupportMapping.CompanyId', CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
    UNION ALL SELECT N'itsm.MST_Category.SortOrder', CASE WHEN COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
) g
ORDER BY Obj;

-- Existing data counts
SELECT COUNT(*) AS SupportMappingRows FROM itsm.MST_SupportMapping;
SELECT COUNT(*) AS TicketRows FROM itsm.Tickets;
SELECT COUNT(*) AS TicketAttachmentRows FROM itsm.TicketAttachments;
SELECT COUNT(*) AS CategoryRows FROM itsm.MST_Category;
SELECT COUNT(*) AS TicketStatusRows FROM itsm.MST_TicketStatus;
SELECT COUNT(*) AS ApprovalConfigRows FROM itsm.MST_ApprovalConfiguration;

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

-- Duplicate / orphan conditions (pre-Phase E keys use BranchId when present)
IF COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
BEGIN
    SELECT BranchId, CategoryId, SubCategoryId, ItemId, COUNT(*) AS ActiveCnt
    FROM itsm.MST_SupportMapping
    WHERE IsActive = 1
    GROUP BY BranchId, CategoryId, SubCategoryId, ItemId
    HAVING COUNT(*) > 1;
END
ELSE
BEGIN
    SELECT CompanyId, CategoryId, SubCategoryId, ItemId, COUNT(*) AS ActiveCnt
    FROM itsm.MST_SupportMapping
    WHERE IsActive = 1
    GROUP BY CompanyId, CategoryId, SubCategoryId, ItemId
    HAVING COUNT(*) > 1;
END;

SELECT m.Id, m.SupportAgentCode
FROM itsm.MST_SupportMapping m
LEFT JOIN dbo.MST_UserMaster u ON u.EmployeeCode = m.SupportAgentCode
WHERE u.EmployeeCode IS NULL;

IF NOT EXISTS (SELECT 1 FROM dbo.MST_UserMaster WHERE CompanyId = @ApprovedCompanyId)
BEGIN
    RAISERROR(N'PREFLIGHT FAIL: no MST_UserMaster rows for CompanyId 1094', 16, 1);
    SET @HardFail += 1;
END;

IF @HardFail > 0
    RAISERROR(N'PREFLIGHT: %d hard prerequisite failure(s) — do not proceed', 16, 1, @HardFail);
ELSE
    PRINT N'PREFLIGHT complete — review result sets before any apply script. One stage at a time.';
GO
