/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   06_MigrationHistory_LIVE.sql
   Insert EF history rows ONLY after schema postflight for each step PASSes.
   Do not insert ahead of schema apply.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;
DECLARE @ContextKey nvarchar(300) = N'AnmolDristi.ITSM.DAL.Migrations.Configuration';
DECLARE @ProductVersion nvarchar(32) = N'6.4.4';

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'History REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'History REFUSE: set @ConfirmApply = 1 after schema verification', 16, 1); RETURN; END;

-- Hard schema gates
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
   OR COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN RAISERROR(N'History REFUSE: R6 objects missing', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
BEGIN RAISERROR(N'History REFUSE: R7 SLA objects missing', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN RAISERROR(N'History REFUSE: R8 AttachmentPurpose missing', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
   OR COL_LENGTH(N'itsm.MST_SupportMapping', N'CompanyId') IS NULL
BEGIN RAISERROR(N'History REFUSE: Phase E schema columns missing', 16, 1); RETURN; END;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM itsm.__MigrationHistory WHERE MigrationId = N'202611261430000_AddSupportGroups')
    INSERT INTO itsm.__MigrationHistory (MigrationId, ContextKey, Model, ProductVersion)
    VALUES (N'202611261430000_AddSupportGroups', @ContextKey, 0x, @ProductVersion);

IF NOT EXISTS (SELECT 1 FROM itsm.__MigrationHistory WHERE MigrationId = N'202611262145000_AddSlaTatMonitoring')
    INSERT INTO itsm.__MigrationHistory (MigrationId, ContextKey, Model, ProductVersion)
    VALUES (N'202611262145000_AddSlaTatMonitoring', @ContextKey, 0x, @ProductVersion);

IF NOT EXISTS (SELECT 1 FROM itsm.__MigrationHistory WHERE MigrationId = N'202611271610000_AddResolutionAttachmentPurpose')
    INSERT INTO itsm.__MigrationHistory (MigrationId, ContextKey, Model, ProductVersion)
    VALUES (N'202611271610000_AddResolutionAttachmentPurpose', @ContextKey, 0x, @ProductVersion);

IF NOT EXISTS (SELECT 1 FROM itsm.__MigrationHistory WHERE MigrationId = N'202612041200000_CompanyWideCategoryRouting')
    INSERT INTO itsm.__MigrationHistory (MigrationId, ContextKey, Model, ProductVersion)
    VALUES (N'202612041200000_CompanyWideCategoryRouting', @ContextKey, 0x, @ProductVersion);

COMMIT TRAN;

SELECT MigrationId, ContextKey, ProductVersion
FROM itsm.__MigrationHistory
ORDER BY MigrationId;
GO

/*
  AMBIGUITY: Model column is varbinary(max) in EF. Inserting 0x is a marker only.
  If a later EF Update-Database requires a real model snapshot, DBA must reconcile
  with a proper migration apply from a matching build — do not invent a snapshot.
*/
