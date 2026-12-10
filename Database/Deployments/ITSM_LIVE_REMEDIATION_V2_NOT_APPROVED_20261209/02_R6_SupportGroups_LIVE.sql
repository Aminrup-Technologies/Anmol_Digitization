/* =============================================================================
   STATUS: NOT APPROVED FOR EXECUTION
   Package: ITSM_LIVE_REMEDIATION_V2_NOT_APPROVED_20261209
   02_R6_SupportGroups_LIVE.sql

   Reconciled with EF 202611261430000_AddSupportGroups:
   - All EF indexes (BranchId / SupportGroupId / EmployeeCode / CategoryId /
     SubCategoryId / composite company-branch / unique member / filtered UX)
   - FKs match migration intent
   - Tickets.SupportGroupId: ADD column, then GO, then FK + index (Msg 207 safe)
   Idempotent: OBJECT_ID / COL_LENGTH / index existence guards.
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
IF OBJECT_ID(N'dbo.MST_Branch', N'U') IS NULL
   OR OBJECT_ID(N'dbo.MST_UserMaster', N'U') IS NULL
BEGIN
    RAISERROR(N'R6 REFUSE: dbo.MST_Branch or dbo.MST_UserMaster missing', 16, 1);
    RETURN;
END;
GO

/* ---- MST_SupportGroup ---- */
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
END
GO

IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroup (BranchId);

IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company_Branch')
    CREATE INDEX IX_MST_SupportGroup_Company_Branch ON itsm.MST_SupportGroup (CompanyId, BranchId);
GO

/* ---- MST_SupportGroupMember ---- */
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
END
GO

IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'IX_SupportGroupId')
    CREATE INDEX IX_SupportGroupId ON itsm.MST_SupportGroupMember (SupportGroupId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'IX_EmployeeCode')
    CREATE INDEX IX_EmployeeCode ON itsm.MST_SupportGroupMember (EmployeeCode);

IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'UX_MST_SupportGroupMember_Group_Employee')
    CREATE UNIQUE INDEX UX_MST_SupportGroupMember_Group_Employee
        ON itsm.MST_SupportGroupMember (SupportGroupId, EmployeeCode);

IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'UIX_MST_SupportGroupMember_OneActiveLeader')
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMember_OneActiveLeader
        ON itsm.MST_SupportGroupMember (SupportGroupId)
        WHERE IsActive = 1 AND IsTeamLeader = 1;
GO

/* ---- MST_SupportGroupMapping ---- */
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
END
GO

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_BranchId')
    CREATE INDEX IX_BranchId ON itsm.MST_SupportGroupMapping (BranchId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_CategoryId')
    CREATE INDEX IX_CategoryId ON itsm.MST_SupportGroupMapping (CategoryId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_SubCategoryId')
    CREATE INDEX IX_SubCategoryId ON itsm.MST_SupportGroupMapping (SubCategoryId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_SupportGroupId')
    CREATE INDEX IX_SupportGroupId ON itsm.MST_SupportGroupMapping (SupportGroupId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'IX_MST_SupportGroupMapping_Company_Branch')
    CREATE INDEX IX_MST_SupportGroupMapping_Company_Branch
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId);

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveParent')
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, CategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NULL;

IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory')
    CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory
        ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, SubCategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NOT NULL;
GO

/* ---- Tickets.SupportGroupId: column first, then FK/index in next batch ---- */
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL
BEGIN
    ALTER TABLE itsm.Tickets ADD SupportGroupId INT NULL;
END
GO

IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.foreign_keys
        WHERE name = N'FK_Tickets_SupportGroup'
          AND parent_object_id = OBJECT_ID(N'itsm.Tickets'))
BEGIN
    ALTER TABLE itsm.Tickets WITH CHECK
        ADD CONSTRAINT FK_Tickets_SupportGroup
        FOREIGN KEY (SupportGroupId) REFERENCES itsm.MST_SupportGroup(Id);
END
GO

IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NOT NULL
   AND NOT EXISTS (
        SELECT 1 FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.Tickets')
          AND name = N'IX_Tickets_SupportGroupId')
BEGIN
    CREATE INDEX IX_Tickets_SupportGroupId ON itsm.Tickets (SupportGroupId);
END
GO

DECLARE @Fail int = 0;
IF OBJECT_ID(N'itsm.MST_SupportGroup', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMember', N'U') IS NULL SET @Fail += 1;
IF OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL SET @Fail += 1;
IF COL_LENGTH(N'itsm.Tickets', N'SupportGroupId') IS NULL SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Tickets_SupportGroup') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroup') AND name = N'IX_MST_SupportGroup_Company_Branch') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'UX_MST_SupportGroupMember_Group_Employee') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMember') AND name = N'UIX_MST_SupportGroupMember_OneActiveLeader') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveParent') SET @Fail += 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'itsm.MST_SupportGroupMapping') AND name = N'UIX_MST_SupportGroupMapping_ActiveCategory') SET @Fail += 1;

SELECT N'R6 post-check' AS Step, @Fail AS FailCount;
IF @Fail > 0
    RAISERROR(N'R6 FAIL: %d required objects/indexes/FKs missing', 16, 1, @Fail);
ELSE
    PRINT N'R6 post-check PASS';
GO
