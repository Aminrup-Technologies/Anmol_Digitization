/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   10_AgentAssignment_Prerequisites_LIVE.sql

   Gate 1 eligibility needs UserRole(ITSM_Agent) on Active CompanyId=1094 users.
   This script:
   - Inventories current Active agents for 1094 (expect empty before grants)
   - Provides DISABLED grant template — owner must fill EmployeeCodes
   - Never invents codes; never grants without @ConfirmUserRoleGrants = 1
   ============================================================================= */
SET NOCOUNT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmUserRoleGrants bit = 0; -- remains 0 until owner authorizes named codes

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'AgentPrep REFUSE: wrong server/database', 16, 1); RETURN; END;

-- Production inventory shape (ItsmAgentRoleLookup.LoadActiveItsmAgentEmployeeCodes)
SELECT u.CompanyId, u.EmployeeCode, u.EmployeeName, u.EmployeeStatus
FROM dbo.MST_UserMaster AS u
INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id
INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId
WHERE u.CompanyId = @ApprovedCompanyId
  AND u.EmployeeStatus = N'Active'
  AND r.RoleKey = N'ITSM_Agent'
ORDER BY u.EmployeeCode;

-- Admin-without-Agent negatives (Gate 1 shape)
SELECT u.EmployeeCode, u.EmployeeName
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
      WHERE ur.UserId = u.Id AND r.RoleKey = N'ITSM_Agent')
ORDER BY u.EmployeeCode;

IF @ConfirmUserRoleGrants <> 1
BEGIN
    PRINT N'No UserRole grants applied. Owner must set @ConfirmUserRoleGrants=1 and supply codes.';
    RETURN;
END;

/*
-- OWNER-AUTHORIZED GRANT TEMPLATE (disabled). Uncomment only with named codes.
-- Prefer UserRoleManager UI or usp paths used by admin. Example using INSERT:

DECLARE @AgentRoleId int = (SELECT RoleId FROM dbo.Role WHERE RoleKey = N'ITSM_Agent');
DECLARE @AssignedBy nvarchar(200) = N'OWNER_AUTHORIZED_LIVE_GRANT';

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

-- AMBIGUITY STOP: if EmployeeCode matches multiple UserMaster rows, refuse (LoadEmployee fails closed).
*/

RAISERROR(N'AgentPrep: grant template is commented; no DML executed in default package path', 10, 1);
GO
