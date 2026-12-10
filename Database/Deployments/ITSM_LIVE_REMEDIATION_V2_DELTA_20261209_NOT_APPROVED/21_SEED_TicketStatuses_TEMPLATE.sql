/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   21_SEED_TicketStatuses_TEMPLATE.sql
   Owner must replace REPLACE_* values. Do not invent statuses.
   Expected: eight ticket statuses (owner-defined codes/names).
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedStatus REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedStatus REFUSE: not authorized — fill owner values first', 16, 1); RETURN; END;

/*
INSERT INTO itsm.MST_TicketStatus ( /* columns per LIVE table shape — verify before use */ )
SELECT v.*
FROM (VALUES
    (N'REPLACE_CODE_1', N'REPLACE_NAME_1'),
    (N'REPLACE_CODE_2', N'REPLACE_NAME_2'),
    (N'REPLACE_CODE_3', N'REPLACE_NAME_3'),
    (N'REPLACE_CODE_4', N'REPLACE_NAME_4'),
    (N'REPLACE_CODE_5', N'REPLACE_NAME_5'),
    (N'REPLACE_CODE_6', N'REPLACE_NAME_6'),
    (N'REPLACE_CODE_7', N'REPLACE_NAME_7'),
    (N'REPLACE_CODE_8', N'REPLACE_NAME_8')
) AS v(Code, Name);
-- Stop if rowcount <> 8.
*/

RAISERROR(N'SeedStatus: template only — no DML executed', 16, 1);
GO

