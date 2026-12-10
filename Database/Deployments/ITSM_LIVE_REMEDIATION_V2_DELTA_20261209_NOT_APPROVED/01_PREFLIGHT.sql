/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   01_PREFLIGHT.sql — identity + residual gap inventory (SELECT / RAISERROR only)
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
    RAISERROR(N'DELTA PREFLIGHT REFUSE: @@SERVERNAME=%s expected %s', 16, 1, @@SERVERNAME, @ExpectedServer);
    RETURN;
END;
IF DB_NAME() <> @ExpectedDatabase
BEGIN
    RAISERROR(N'DELTA PREFLIGHT REFUSE: DB_NAME()=%s expected %s', 16, 1, DB_NAME(), @ExpectedDatabase);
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

-- Prerequisites that must already exist (manual apply)
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'itsm.MST_SupportGroupMapping', N'ItemId') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'dbo.usp_CreateRole', N'P') IS NULL SET @HardFail += 1;
IF COL_LENGTH(N'dbo.Role', N'CreatedBy') IS NULL SET @HardFail += 1;
IF OBJECT_ID(N'itsm.__MigrationHistory', N'U') IS NULL SET @HardFail += 1;

SELECT N'HardFailCount' AS CheckName, @HardFail AS Value;

-- Residual gaps this delta package targets
SELECT N'Tickets.SupportGroupId_FK' AS Gap,
       CASE WHEN EXISTS (
           SELECT 1 FROM sys.foreign_keys fk
           INNER JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
           INNER JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
           WHERE fk.parent_object_id = OBJECT_ID(N'itsm.Tickets') AND c.name = N'SupportGroupId')
            THEN N'PRESENT' ELSE N'MISSING' END AS St
UNION ALL SELECT N'IX_SupportGroupId_on_Tickets',
       CASE WHEN EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_SupportGroupId')
            THEN N'PRESENT' ELSE N'MISSING' END
UNION ALL SELECT N'AttachmentPurpose',
       CASE WHEN COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'SupportMapping.CompanyId',
       CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL THEN N'MISSING' ELSE N'PRESENT' END
UNION ALL SELECT N'SupportMapping.BranchId_nullable',
       CASE WHEN EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping') AND name = N'BranchId' AND is_nullable = 1)
            THEN N'YES' ELSE N'NO' END
UNION ALL SELECT N'MetricDefRows',
       CAST((SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition) AS nvarchar(20));

SELECT MigrationId, ContextKey, ProductVersion, DATALENGTH(Model) AS ModelBytes
FROM itsm.__MigrationHistory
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
    RAISERROR(N'DELTA PREFLIGHT FAIL: no MST_UserMaster rows for CompanyId 1094', 16, 1);
    SET @HardFail += 1;
END;

IF @HardFail > 0
    RAISERROR(N'DELTA PREFLIGHT: %d hard prerequisite failure(s) — do not proceed', 16, 1, @HardFail);
ELSE
    PRINT N'DELTA PREFLIGHT complete — review residual gaps before any apply stage.';
GO
