/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   26_SEED_ApprovalConfiguration_TEMPLATE.sql
   Owner-supplied approval configuration for CompanyId 1094.
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedAppr REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedAppr REFUSE: not authorized', 16, 1); RETURN; END;

/*
-- INSERT itsm.MST_ApprovalConfiguration rows using owner REPLACE_* values.
-- Stop on unexpected row counts.
*/

RAISERROR(N'SeedAppr: template only — no DML executed', 16, 1);
GO

