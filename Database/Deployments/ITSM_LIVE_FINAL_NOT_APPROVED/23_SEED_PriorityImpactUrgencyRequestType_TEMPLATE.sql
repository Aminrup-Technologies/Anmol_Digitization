/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   23_SEED_PriorityImpactUrgencyRequestType_TEMPLATE.sql
   Owner-supplied Priority, Impact, Urgency, RequestType (+ matrix if used).
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedPrio REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedPrio REFUSE: not authorized', 16, 1); RETURN; END;

/*
-- INSERT itsm.MST_Priority / MST_Impact / MST_Urgency / MST_RequestType / MST_PriorityMatrix
-- using owner REPLACE_* values for CompanyId 1094. Stop on unexpected row counts.
*/

RAISERROR(N'SeedPrio: template only — no DML executed', 16, 1);
GO

