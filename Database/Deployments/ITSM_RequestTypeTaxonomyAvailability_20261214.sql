/*
  ITSM R10 TAX-DISP-1 / C5 — Request Type taxonomy availability mapping.
  Guarded for AnmolDristi / AnmolDristiDev. Idempotent table create only.
  Does NOT seed availability rows. Until rows exist, app uses legacy shared
  catalog; once any active rows exist, Create Ticket enforces RT-specific
  availability and hides Request Types with no Parent Category mappings.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    RAISERROR(N'ITSM_RequestTypeTaxonomyAvailability_20261214: refused — database must be AnmolDristi or AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability', N'U') IS NULL
BEGIN
    CREATE TABLE itsm.MST_RequestTypeTaxonomyAvailability
    (
        Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_RequestTypeTaxonomyAvailability PRIMARY KEY,
        RequestTypeId INT NOT NULL,
        CategoryId INT NOT NULL,
        SubCategoryId INT NULL,
        ItemId INT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_MST_RTTA_IsActive DEFAULT (1),
        CreatedOn DATETIME NOT NULL CONSTRAINT DF_MST_RTTA_CreatedOn DEFAULT (GETDATE()),
        ModifiedOn DATETIME NULL,
        CreatedByCode VARCHAR(50) NULL,
        ModifiedByCode VARCHAR(50) NULL,
        CONSTRAINT FK_MST_RTTA_RequestType FOREIGN KEY (RequestTypeId) REFERENCES itsm.MST_RequestType (Id),
        CONSTRAINT FK_MST_RTTA_Category FOREIGN KEY (CategoryId) REFERENCES itsm.MST_Category (Id),
        CONSTRAINT FK_MST_RTTA_SubCategory FOREIGN KEY (SubCategoryId) REFERENCES itsm.MST_SubCategory (Id),
        CONSTRAINT FK_MST_RTTA_Item FOREIGN KEY (ItemId) REFERENCES itsm.MST_Item (Id)
    );

    CREATE UNIQUE INDEX UX_MST_RTTA_Active_Parent
        ON itsm.MST_RequestTypeTaxonomyAvailability (RequestTypeId, CategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL;

    CREATE INDEX IX_MST_RTTA_RequestType_Active
        ON itsm.MST_RequestTypeTaxonomyAvailability (RequestTypeId, IsActive)
        INCLUDE (CategoryId, SubCategoryId, ItemId);
END;

SELECT OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability', N'U') AS TableObjectId;
