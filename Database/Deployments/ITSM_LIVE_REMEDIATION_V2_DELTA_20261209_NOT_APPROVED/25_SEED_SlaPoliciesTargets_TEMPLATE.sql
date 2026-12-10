/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   25_SEED_SlaPoliciesTargets_TEMPLATE.sql
   Owner-supplied SLA policies, targets, applicability for CompanyId 1094.
   Metric codes Response/Resolution already seeded by R7 (global).
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedPolicy REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedPolicy REFUSE: not authorized', 16, 1); RETURN; END;

IF (SELECT COUNT(*) FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code IN (N'Response', N'Resolution')) <> 2
BEGIN RAISERROR(N'SeedPolicy REFUSE: global metric definitions missing — run R7 first', 16, 1); RETURN; END;

/*
-- INSERT MST_SlaPolicy / MST_SlaPolicyTarget / MST_SlaApplicability / pause statuses
-- Targets: REPLACE_RESPONSE_MINUTES / REPLACE_RESOLUTION_MINUTES (owner contractual).
-- Stop on unexpected row counts.
*/

RAISERROR(N'SeedPolicy: template only — no DML executed', 16, 1);
GO

