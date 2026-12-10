/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   04_R7_SlaMetricSeeds_FINAL.sql

   Residual only (EF 202611262145000_AddSlaTatMonitoring seed portion):
   - Insert global MST_SlaMetricDefinition Response / Resolution when absent.
   - Codes and active-state match SlaMetricDefinition.Response / .Resolution
     and application lookup of active global (CompanyId IS NULL) metrics.
   - Catalog SortOrder already present on LIVE - verified, not re-created.
   - Does NOT invent calendars, policy versions, targets, working hours,
     applicability rules, or other operational SLA seeds.

   Owner-dependent SLA configuration remains in templates 24_/25_.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_Validation';
DECLARE @ConfirmApply bit = 1;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'R7-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'R7-FINAL REFUSE: set @ConfirmApply = 1 after authorization', 16, 1); RETURN; END;

IF OBJECT_ID(N'itsm.MST_SlaMetricDefinition', N'U') IS NULL
BEGIN RAISERROR(N'R7-FINAL REFUSE: MST_SlaMetricDefinition missing - not a residual path', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SlaCalendar', N'U') IS NULL
   OR OBJECT_ID(N'itsm.TicketSlaClock', N'U') IS NULL
BEGIN RAISERROR(N'R7-FINAL REFUSE: SLA schema incomplete', 16, 1); RETURN; END;
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL
   OR COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL
   OR COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL
BEGIN RAISERROR(N'R7-FINAL REFUSE: catalog SortOrder columns missing (R7 SortOrder catch-up required elsewhere)', 16, 1); RETURN; END;

/* Refuse inactive-only or wrong-code collisions that would leave lookup broken */
IF EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Response' AND IsActive = 0)
   AND NOT EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Response' AND IsActive = 1)
BEGIN
    RAISERROR(N'R7-FINAL REFUSE: global Response metric exists but IsActive=0 - owner decision required', 16, 1);
    RETURN;
END;
IF EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Resolution' AND IsActive = 0)
   AND NOT EXISTS (
    SELECT 1 FROM itsm.MST_SlaMetricDefinition
    WHERE CompanyId IS NULL AND Code = N'Resolution' AND IsActive = 1)
BEGIN
    RAISERROR(N'R7-FINAL REFUSE: global Resolution metric exists but IsActive=0 - owner decision required', 16, 1);
    RETURN;
END;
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
    RAISERROR(N'R7-FINAL FAIL: expected 2 active global metric defs, have %d', 16, 1, @Have);
    RETURN;
END;

COMMIT TRAN;

SELECT CompanyId, Code, Name, IsActive
FROM itsm.MST_SlaMetricDefinition
WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution')
ORDER BY Code;

PRINT N'R7-FINAL metric seed post-check PASS';
PRINT N'OWNER BLOCKED: calendar/policy/target/business-hours seeds remain in templates 24_/25_.';
PRINT N'Structural R7 residual complete; operational SLA readiness is separate.';
GO
