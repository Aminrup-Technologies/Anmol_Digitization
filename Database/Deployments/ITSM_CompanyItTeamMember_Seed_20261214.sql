/*
  ITSM R10 C6 — seed Company-Wide IT Team members for company 1094.
  Guarded for AnmolDristiDev only. Idempotent. Does not grant roles.
  AHO544 is omitted: MST_UserMaster.CompanyId is null, so a membership
  row would not make that employee eligible.
  AHO540 is included. Change Request creation stays prohibited for the
  configured Global IT Head even with an active membership row.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristiDev'
BEGIN
    RAISERROR(N'ITSM_CompanyItTeamMember_Seed_20261214: refused — database must be AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_CompanyItTeamMember', N'U') IS NULL
BEGIN
    RAISERROR(N'ITSM_CompanyItTeamMember_Seed_20261214: refused — itsm.MST_CompanyItTeamMember is missing.', 16, 1);
    RETURN;
END;

DECLARE @Members TABLE (EmployeeCode VARCHAR(50) NOT NULL PRIMARY KEY);
INSERT INTO @Members (EmployeeCode) VALUES
    ('AHO004'),
    ('AHO085'),
    ('AHO445'),
    ('AHO495'),
    ('AHO523'),
    ('AHO539'),
    ('AHO540'),
    ('B0704'),
    ('B0718'),
    ('BS582'),
    ('S307'),
    ('S450'),
    ('S462'),
    ('S522');

UPDATE member
SET IsActive = 1,
    ModifiedOn = GETDATE(),
    ModifiedByCode = 'ITSM_CompanyItTeam_Seed'
FROM itsm.MST_CompanyItTeamMember AS member
INNER JOIN @Members AS listed
    ON listed.EmployeeCode = member.EmployeeCode
INNER JOIN dbo.MST_UserMaster AS employee
    ON employee.EmployeeCode = member.EmployeeCode
WHERE member.CompanyId = 1094
  AND member.IsActive = 0
  AND employee.CompanyId = 1094
  AND employee.EmployeeStatus = 'Active';

INSERT INTO itsm.MST_CompanyItTeamMember
    (CompanyId, EmployeeCode, IsActive, CreatedOn, CreatedByCode)
SELECT
    1094,
    listed.EmployeeCode,
    1,
    GETDATE(),
    'ITSM_CompanyItTeam_Seed'
FROM @Members AS listed
INNER JOIN dbo.MST_UserMaster AS employee
    ON employee.EmployeeCode = listed.EmployeeCode
WHERE employee.CompanyId = 1094
  AND employee.EmployeeStatus = 'Active'
  AND NOT EXISTS (
      SELECT 1
      FROM itsm.MST_CompanyItTeamMember AS member
      WHERE member.CompanyId = 1094
        AND member.EmployeeCode = listed.EmployeeCode
  );

SELECT
    member.EmployeeCode,
    employee.EmployeeName,
    member.IsActive
FROM itsm.MST_CompanyItTeamMember AS member
INNER JOIN dbo.MST_UserMaster AS employee
    ON employee.EmployeeCode = member.EmployeeCode
WHERE member.CompanyId = 1094
  AND (
      member.CreatedByCode = 'ITSM_CompanyItTeam_Seed'
      OR member.ModifiedByCode = 'ITSM_CompanyItTeam_Seed'
  )
ORDER BY member.EmployeeCode;
