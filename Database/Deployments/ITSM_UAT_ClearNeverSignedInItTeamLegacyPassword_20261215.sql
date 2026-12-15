/*
  Clear the leftover plain password for Company IT members who have
  never signed in and have no password hash.

  Guarded for AnmolDristiDev only. Does not run on LIVE.
  Does not touch a row that already has PasswordHash.
  Does not touch a row that already has LastLoginDate.
  A second run updates nothing.

  After this, those members sign in with the employee code in both
  boxes and land on the First Time Login panel.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristiDev'
BEGIN
    RAISERROR(N'ITSM_UAT_ClearNeverSignedInItTeamLegacyPassword_20261215: refused — database must be AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_CompanyItTeamMember', N'U') IS NULL
   OR OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL
BEGIN
    RAISERROR(N'ITSM_UAT_ClearNeverSignedInItTeamLegacyPassword_20261215: refused — membership or user table is missing.', 16, 1);
    RETURN;
END;

UPDATE employee
SET Password = NULL
FROM dbo.MST_UserMaster AS employee
INNER JOIN itsm.MST_CompanyItTeamMember AS member
    ON member.EmployeeCode = employee.EmployeeCode
   AND member.IsActive = 1
WHERE employee.EmployeeStatus = 'Active'
  AND employee.LastLoginDate IS NULL
  AND (employee.PasswordHash IS NULL OR LTRIM(RTRIM(employee.PasswordHash)) = '')
  AND employee.Password IS NOT NULL
  AND LTRIM(RTRIM(employee.Password)) <> '';

SELECT
    employee.EmployeeCode,
    employee.EmployeeName,
    employee.LastLoginDate,
    CASE WHEN employee.Password IS NULL OR LTRIM(RTRIM(employee.Password)) = '' THEN 0 ELSE 1 END AS HasLegacy
FROM dbo.MST_UserMaster AS employee
INNER JOIN itsm.MST_CompanyItTeamMember AS member
    ON member.EmployeeCode = employee.EmployeeCode
   AND member.IsActive = 1
WHERE employee.EmployeeStatus = 'Active'
  AND employee.LastLoginDate IS NULL
  AND (employee.PasswordHash IS NULL OR LTRIM(RTRIM(employee.PasswordHash)) = '')
ORDER BY employee.EmployeeCode;
