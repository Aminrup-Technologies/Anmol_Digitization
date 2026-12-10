/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   27_SEED_SupportGroupsRouting_TEMPLATE.sql
   Owner-supplied support groups, members, company default, and routing mappings.
   CompanyId 1094. Does not silently deactivate/delete mappings.
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedRoute REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedRoute REFUSE: not authorized', 16, 1); RETURN; END;
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
   OR COL_LENGTH(N'itsm.MST_SupportGroup', N'IsCompanyDefault') IS NULL
BEGIN RAISERROR(N'SeedRoute REFUSE: R6/PhaseE objects missing', 16, 1); RETURN; END;

/*
-- INSERT MST_SupportGroup (CompanyId=1094, BranchId=NULL or REPLACE_BRANCH, Name=..., IsCompanyDefault=...)
-- INSERT MST_SupportGroupMember (EmployeeCode=N'REPLACE_CODE', IsTeamLeader=...)
-- INSERT MST_SupportGroupMapping / MST_SupportMapping with CompanyId=1094
-- Enforce filtered unique keys; refuse duplicates; never silent deactivate.
-- Stop on unexpected row counts.
*/

RAISERROR(N'SeedRoute: template only — no DML executed', 16, 1);
GO

