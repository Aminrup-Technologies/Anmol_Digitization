/* =============================================================================
   NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_FINAL_NOT_APPROVED
   10_AgentAssignment_Inventory_FINAL.sql

   Inventory only by default. No UserRole grants unless owner authorizes
   named EmployeeCodes belonging to CompanyId 1094 and sets
   @ConfirmUserRoleGrants = 1. Does not invent codes.
   Agent assignment must use verified Active employees + ITSM_Agent role.
   ============================================================================= */
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi_ITSM_FinalVal_20261210';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmUserRoleGrants bit = 0;

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'AgentPrep-FINAL REFUSE: wrong server/database', 16, 1); RETURN; END;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE RoleKey = N'ITSM_Agent')
BEGIN
    RAISERROR(N'AgentPrep-FINAL REFUSE: ITSM_Agent role missing — run 07/09 first', 16, 1);
    RETURN;
END;

SELECT COUNT(*) AS ActiveItsmAgentAssignments_1094
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active'
  AND r.RoleKey = N'ITSM_Agent';

SELECT COUNT(*) AS ActiveItsmAdminWithoutAgent_1094
FROM dbo.MST_UserMaster AS u
WHERE u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active'
  AND EXISTS (
      SELECT 1 FROM dbo.UserRole ur
      INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
      WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSMAdmin')
  AND NOT EXISTS (
      SELECT 1 FROM dbo.UserRole ur
      INNER JOIN dbo.Role r ON r.RoleId = ur.RoleId
      WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent');

SELECT COUNT(*) AS ActiveUsers_1094
FROM dbo.MST_UserMaster
WHERE CompanyId = @ApprovedCompanyId AND EmployeeStatus = N'Active';

IF @ConfirmUserRoleGrants <> 1
BEGIN
    PRINT N'No UserRole grants applied. Owner must set @ConfirmUserRoleGrants=1 and supply named Active EmployeeCodes for CompanyId 1094.';
    PRINT N'Operational readiness BLOCKED until agents are assigned.';
    RETURN;
END;

RAISERROR(N'AgentPrep-FINAL REFUSE: grant template remains commented — no DML in default package path. Prefer UserRoleManager UI with owner-named codes.', 16, 1);
GO

/*
-- OWNER-AUTHORIZED GRANT TEMPLATE (disabled). Uncomment only with named codes.

DECLARE @AgentRoleId int = (SELECT RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent');
DECLARE @AssignedBy nvarchar(200) = N'OWNER_AUTHORIZED_LIVE_GRANT';
DECLARE @ApprovedCompanyId int = 1094;

;WITH Wanted AS (
    SELECT v.EmployeeCode
    FROM (VALUES
        (N'REPLACE_CODE_1'),
        (N'REPLACE_CODE_2')
    ) AS v(EmployeeCode)
)
INSERT INTO dbo.UserRole (UserId, RoleId, AssignedBy)
SELECT u.Id, @AgentRoleId, @AssignedBy
FROM Wanted w
INNER JOIN dbo.MST_UserMaster u ON u.EmployeeCode = w.EmployeeCode
WHERE u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active'
  AND NOT EXISTS (
      SELECT 1 FROM dbo.UserRole ur
      WHERE ur.UserId = u.Id AND ur.RoleId = @AgentRoleId);
*/
