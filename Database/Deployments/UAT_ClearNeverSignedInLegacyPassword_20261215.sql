/*
  Clear the leftover plain password for every active employee who has
  never signed in and has no password hash.

  This is the wider script. It is not limited to Company IT members.
  The earlier IT-only script can stay unused once this one has been applied.

  Guarded for AnmolDristiDev only. Does not run on LIVE.
  Does not touch a row that already has PasswordHash.
  Does not touch a row that already has LastLoginDate.
  Does not touch an inactive employee.
  Does not print the password or the hash.
  A second run updates nothing.

  After this, those employees sign in with the employee code in both
  boxes and land on the First Time Login panel.

  How to apply
  1. Connect to AnmolDristiDev. Confirm DB_NAME() is AnmolDristiDev.
  2. Leave @Execute at 0 and run. Read the two result sets. No row changes.
  3. Set @Execute to 1 and run again.
  4. The first result set must show HasLegacy = 0 for every listed employee.
     The second result set is the people left unchanged because they
     already have a password hash. They keep that password.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Execute bit = 0;

IF DB_NAME() <> N'AnmolDristiDev'
BEGIN
    RAISERROR(N'UAT_ClearNeverSignedInLegacyPassword_20261215: refused — database must be AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL
BEGIN
    RAISERROR(N'UAT_ClearNeverSignedInLegacyPassword_20261215: refused — dbo.MST_UserMaster is missing.', 16, 1);
    RETURN;
END;

IF @Execute = 1
BEGIN
    BEGIN TRANSACTION;

    UPDATE dbo.MST_UserMaster
    SET Password = NULL
    WHERE EmployeeStatus = 'Active'
      AND LastLoginDate IS NULL
      AND (PasswordHash IS NULL OR LTRIM(RTRIM(PasswordHash)) = '')
      AND Password IS NOT NULL
      AND LTRIM(RTRIM(Password)) <> '';

    COMMIT TRANSACTION;
END
ELSE
BEGIN
    PRINT N'NOT RUN | @Execute is 0. No password was cleared. Set @Execute = 1 to apply on AnmolDristiDev.';
END;

/* Employees who can use the employee code in both boxes after the clear. */
SELECT
    EmployeeCode,
    EmployeeName,
    EmployeeStatus,
    LastLoginDate,
    CASE WHEN Password IS NULL OR LTRIM(RTRIM(Password)) = '' THEN 0 ELSE 1 END AS HasLegacy
FROM dbo.MST_UserMaster
WHERE EmployeeStatus = 'Active'
  AND LastLoginDate IS NULL
  AND (PasswordHash IS NULL OR LTRIM(RTRIM(PasswordHash)) = '')
ORDER BY EmployeeCode;

/* Never signed in, but a password hash is already stored. Left unchanged. */
SELECT
    EmployeeCode,
    EmployeeName,
    EmployeeStatus,
    LastLoginDate
FROM dbo.MST_UserMaster
WHERE EmployeeStatus = 'Active'
  AND LastLoginDate IS NULL
  AND PasswordHash IS NOT NULL
  AND LTRIM(RTRIM(PasswordHash)) <> ''
ORDER BY EmployeeCode;
