/*
  ITSM R10 C6 — Company-Wide IT Team membership table.
  Guarded for AnmolDristi / AnmolDristiDev. Idempotent.
  Does NOT grant roles or seed members. DBA apply only when authorized.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    RAISERROR(N'ITSM_CompanyItTeamMember_20261214: refused — database must be AnmolDristi or AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_CompanyItTeamMember', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.MST_CompanyItTeamMember
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_CompanyItTeamMember PRIMARY KEY,
        CompanyId INT NOT NULL,
        EmployeeCode VARCHAR(50) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_MST_CompanyItTeamMember_IsActive DEFAULT (1),
        CreatedOn DATETIME NOT NULL CONSTRAINT DF_MST_CompanyItTeamMember_CreatedOn DEFAULT (GETDATE()),
        ModifiedOn DATETIME NULL,
        CreatedByCode VARCHAR(50) NULL,
        ModifiedByCode VARCHAR(50) NULL,
        CONSTRAINT FK_MST_CompanyItTeamMember_Employee
            FOREIGN KEY (EmployeeCode) REFERENCES dbo.MST_UserMaster (EmployeeCode)
    );

    CREATE UNIQUE INDEX UX_MST_CompanyItTeamMember_Company_Employee
        ON itsm.MST_CompanyItTeamMember (CompanyId, EmployeeCode);

    CREATE INDEX IX_MST_CompanyItTeamMember_Company_Active
        ON itsm.MST_CompanyItTeamMember (CompanyId, IsActive)
        INCLUDE (EmployeeCode);
END;

SELECT
    OBJECT_ID(N'itsm.MST_CompanyItTeamMember', N'U') AS TableObjectId,
    (SELECT COUNT(*) FROM itsm.MST_CompanyItTeamMember) AS MemberRowCount;
