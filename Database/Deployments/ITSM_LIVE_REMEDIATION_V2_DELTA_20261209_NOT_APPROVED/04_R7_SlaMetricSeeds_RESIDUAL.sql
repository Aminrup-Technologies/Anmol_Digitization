/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   Package: ITSM_LIVE_REMEDIATION_V2_DELTA_20261209_NOT_APPROVED
   04_R7_SlaMetricSeeds_RESIDUAL.sql

   Residual only (EF 202611262145000_AddSlaTatMonitoring seed portion):
   - Insert global MST_SlaMetricDefinition Response / Resolution when absent.
   - Preserve existing SLA tables and catalog SortOrder columns (already on LIVE).
   - Does NOT invent calendar/policy/target/business-hours values.
   Owner-dependent SLA configuration remains in 24_/25_ templates.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R7-DELTA REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R7-DELTA REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.MST_SlaMetricDefinition', N'U') IS NULL
BEGIN RAISERROR(N'R7-DELTA REFUSE: MST_SlaMetricDefinition missing — not a residual path', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
   OR OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL
BEGIN RAISERROR(N'R7-DELTA REFUSE: SLA schema incomplete', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL
   OR COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL
   OR COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL
BEGIN RAISERROR(N'R7-DELTA REFUSE: catalog SortOrder columns missing', 16, 1); RETURN; END;
GO

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Response')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Response', N'Response', 1);

IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Resolution')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Resolution', N'Resolution', 1);

DECLARE @Have int = (
    SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution') AND IsActive = 1);

IF @Have <> 2
BEGIN
    ROLLBACK TRAN;
    RAISERROR(N'R7-DELTA FAIL: expected 2 active global metric defs, have %d', 16, 1, @Have);
    RETURN;
END;

COMMIT TRAN;

SELECT CompanyId, Code, Name, IsActive
FROM itsm.MST_SlaMetricDefinition
WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution')
ORDER BY Code;

PRINT N'R7-DELTA metric seed post-check PASS';
PRINT N'OWNER BLOCKED: calendar/policy/target/business-hours seeds remain in templates 24_/25_.';
GO
