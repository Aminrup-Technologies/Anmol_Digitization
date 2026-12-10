/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   02_R6_SupportGroups_LIVE.sql
   Source of truth body: AnmolDristi/Database/itsm_r6_support_groups.sql
   Creates: MST_SupportGroup, Member, GroupMapping, Tickets.SupportGroupId
   Idempotent: IF OBJECT_ID / IF COL_LENGTH
   Do NOT also run EF AddSupportGroups Up.
   ============================================================================= */
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ConfirmApply bit = 0; -- set to 1 only when authorized

IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN
    RAISERROR(N'R6 REFUSE: wrong server/database', 16, 1);
    RETURN;
END;
IF @ConfirmApply <> 1
BEGIN
    RAISERROR(N'R6 REFUSE: set @ConfirmApply = 1 after authorization', 16, 1);
    RETURN;
END;
GO

BEGIN TRAN;

IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.MST_SupportGroup
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_SupportGroup PRIMARY KEY,
        CompanyId INT NOT NULL,
        BranchId INT NOT NULL,
        Name NVARCHAR(100) NOT NULL,
        IsActive BIT NOT NULL,
        CreatedOn DATETIME NOT NULL,
        ModifiedOn DATETIME NULL,
        CreatedByCode NVARCHAR(50) NULL,
        ModifiedByCode NVARCHAR(50) NULL,
        CONSTRAINT FK_MST_SupportGroup_Branch FOREIGN KEY (BranchId) REFERENCES dbo.MST_Branch(Id)
    );
    CREATE INDEX IX_MST_SupportGroup_Company_Branch
        ON itsm.MST_SupportGroup (CompanyId, BranchId);
END;

IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.MST_SupportGroupMember
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_SupportGroupMember PRIMARY KEY,
        SupportGroupId INT NOT NULL,
        EmployeeCode VARCHAR(50) NOT NULL,
        IsTeamLeader BIT NOT NULL,
        IsActive BIT NOT NULL,
        CreatedOn DATETIME NOT NULL,
        ModifiedOn DATETIME NULL,
        CONSTRAINT FK_MST_SupportGroupMember_Group FOREIGN KEY (SupportGroupId)
            REFERENCES itsm.MST_SupportGroup(Id),
        CONSTRAINT FK_MST_SupportGroupMember_User FOREIGN KEY (EmployeeCode)
            REFERENCES dbo.MST_UserMaster(EmployeeCode)
    );
    CREATE UNIQUE INDEX UX_MST_SupportGroupMember_Group_Employee
        ON itsm.MST_SupportGroupMember (SupportGroupId, EmployeeCode);
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMember_OneActiveLeader
        ON itsm.MST_SupportGroupMember (SupportGroupId)
        WHERE IsActive = 1 AND IsTeamLeader = 1;
END;

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.MST_SupportGroupMapping
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_SupportGroupMapping PRIMARY KEY,
        CompanyId INT NOT NULL,
        BranchId INT NOT NULL,
        CategoryId INT NOT NULL,
        SubCategoryId INT NULL,
        SupportGroupId INT NOT NULL,
        IsActive BIT NOT NULL,
        CreatedOn DATETIME NOT NULL,
        ModifiedOn DATETIME NULL,
        CONSTRAINT FK_MST_SupportGroupMapping_Branch FOREIGN KEY (BranchId)
            REFERENCES dbo.MST_Branch(Id),
        CONSTRAINT FK_MST_SupportGroupMapping_Category FOREIGN KEY (CategoryId)
            REFERENCES itsm.MST_Category(Id),
        CONSTRAINT FK_MST_SupportGroupMapping_SubCategory FOREIGN KEY (SubCategoryId)
            REFERENCES itsm.MST_SubCategory(Id),
        CONSTRAINT FK_MST_SupportGroupMapping_Group FOREIGN KEY (SupportGroupId)
            REFERENCES itsm.MST_SupportGroup(Id)
    );
    CREATE INDEX IX_MST_SupportGroupMapping_Company_Branch
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId);
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, CategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NULL;
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, SubCategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NOT NULL;
END;

IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN
    ALTER TABLE itsm.Tickets ADD SupportGroupId INT NULL;
    ALTER TABLE itsm.Tickets WITH CHECK
        ADD CONSTRAINT FK_Tickets_SupportGroup
        FOREIGN KEY (SupportGroupId) REFERENCES itsm.MST_SupportGroup(Id);
    CREATE INDEX IX_Tickets_SupportGroupId ON itsm.Tickets (SupportGroupId);
END;

COMMIT TRAN;

SELECT N'R6 post-check' AS Step,
       OBJECT_ID(N'itsm.MST_SupportGroup') AS SupportGroup,
       OBJECT_ID(N'itsm.MST_SupportGroupMember') AS SupportGroupMember,
       OBJECT_ID(N'itsm.MST_SupportGroupMapping') AS SupportGroupMapping,
       COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') AS TicketsSupportGroupId;
GO
