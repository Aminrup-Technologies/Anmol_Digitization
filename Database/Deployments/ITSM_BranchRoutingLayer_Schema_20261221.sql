-- =============================================================================
-- ITSM — Branch routing layer: schema
-- Date: 2026-12-21
-- What: 1. itsm.Tickets.ServiceBranchId (int NULL, FK dbo.MST_Branch.Id).
--       2. Phase E filtered unique indexes on itsm.MST_SupportMapping and
--          itsm.MST_SupportGroupMapping become company-wide only
--          (AND BranchId IS NULL); a "_Branch" twin keyed by BranchId is
--          added for each (AND BranchId IS NOT NULL).
--       3. itsm.MST_CompanyBranch, itsm.MST_RoutingPolicyStep,
--          itsm.MST_BranchRoutingApplicability.
-- Why:  docs/itsm_branch_routing_layer_design.md §4 and
--       docs/itsm_branch_routing_layer_build_plan.md Phase 1.
-- Data: inserts and updates no rows. With no enrolled branch, no branch
--       mapping and no policy row, routing is unchanged.
-- Precondition: on first apply, no ACTIVE mapping may carry a BranchId,
--       because such a row would turn from company-wide into branch-only.
--       The script stops and lists them. On UAT run
--       ITSM_BranchRoutingLayer_UatLegacyBranchCleanup_20261221.sql first
--       (decision D-1).
-- Idempotent. Single batch, one transaction: nothing is applied on failure.
-- Does NOT authorize deployment by itself — run only when the environment is
-- named and authorized. Apply BEFORE the application build that maps
-- Tickets.ServiceBranchId and the new tables.
-- Rollback: ITSM_BranchRoutingLayer_Rollback_20261221.sql
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_SupportMapping', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_SupportGroupMapping', N'U') IS NULL
   OR OBJECT_ID(N'itsm.Tickets', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_RequestType', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Category', N'U') IS NULL
   OR OBJECT_ID(N'dbo.MST_Branch', N'U') IS NULL
BEGIN
    RAISERROR(N'Refusing to run: a required ITSM or dbo table is missing (Phase E schema expected).', 16, 1);
    RETURN;
END;

-- Precondition (first apply only: the branch twin indexes do not exist yet).
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID(N'itsm.MST_SupportMapping')
                 AND name = N'UIX_MST_SupportMapping_ActiveParent_Branch')
   AND (EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
        OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE IsActive = 1 AND BranchId IS NOT NULL))
BEGIN
    SELECT N'MST_SupportMapping' AS TableName, Id, CompanyId, BranchId, CategoryId, SubCategoryId, ItemId,
           SupportAgentCode AS Target
    FROM itsm.MST_SupportMapping
    WHERE IsActive = 1 AND BranchId IS NOT NULL
    UNION ALL
    SELECT N'MST_SupportGroupMapping', Id, CompanyId, BranchId, CategoryId, SubCategoryId, ItemId,
           CONVERT(nvarchar(50), SupportGroupId)
    FROM itsm.MST_SupportGroupMapping
    WHERE IsActive = 1 AND BranchId IS NOT NULL
    ORDER BY 1, 2;

    RAISERROR(N'Precondition failed: active mappings carry a BranchId (listed above). They would become branch-only. Resolve them (decision D-1) and re-run. Nothing was changed.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. Tickets.ServiceBranchId ---------------------------------------------
    IF COL_LENGTH(N'itsm.Tickets', N'ServiceBranchId') IS NULL
    BEGIN
        EXEC (N'ALTER TABLE itsm.Tickets ADD ServiceBranchId int NULL;');
        PRINT N'Added itsm.Tickets.ServiceBranchId.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys
                   WHERE name = N'FK_itsm.Tickets_dbo.MST_Branch_ServiceBranchId'
                     AND parent_object_id = OBJECT_ID(N'itsm.Tickets'))
    BEGIN
        EXEC (N'ALTER TABLE itsm.Tickets WITH CHECK
                ADD CONSTRAINT [FK_itsm.Tickets_dbo.MST_Branch_ServiceBranchId]
                FOREIGN KEY (ServiceBranchId) REFERENCES dbo.MST_Branch (Id);');
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_ServiceBranchId')
    BEGIN
        EXEC (N'CREATE INDEX IX_ServiceBranchId ON itsm.Tickets (ServiceBranchId);');
    END;

    -- 2. Mapping indexes: company-wide filter + branch twins -----------------
    DECLARE @ix TABLE
    (
        TableName  nvarchar(128) NOT NULL,
        IndexName  nvarchar(128) NOT NULL,
        KeyColumns nvarchar(200) NOT NULL,
        BaseFilter nvarchar(400) NOT NULL
    );

    INSERT INTO @ix (TableName, IndexName, KeyColumns, BaseFilter)
    VALUES
    (N'MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveParent', N'CategoryId',
     N'IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL'),
    (N'MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveCategory', N'CategoryId, SubCategoryId',
     N'IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL'),
    (N'MST_SupportMapping', N'UIX_MST_SupportMapping_ActiveItem', N'CategoryId, SubCategoryId, ItemId',
     N'IsActive = 1 AND ItemId IS NOT NULL'),
    (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveParent', N'CategoryId',
     N'IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL'),
    (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveCategory', N'CategoryId, SubCategoryId',
     N'IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL'),
    (N'MST_SupportGroupMapping', N'UIX_MST_SupportGroupMapping_ActiveItem', N'CategoryId, SubCategoryId, ItemId',
     N'IsActive = 1 AND ItemId IS NOT NULL');

    DECLARE @table nvarchar(128), @name nvarchar(128), @keys nvarchar(200), @filter nvarchar(400);
    DECLARE @sql nvarchar(max), @current nvarchar(max);

    DECLARE ix_cursor CURSOR LOCAL FAST_FORWARD FOR
        SELECT TableName, IndexName, KeyColumns, BaseFilter FROM @ix;
    OPEN ix_cursor;
    FETCH NEXT FROM ix_cursor INTO @table, @name, @keys, @filter;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        SELECT @current = filter_definition
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.' + @table) AND name = @name;

        IF @current IS NULL OR @current NOT LIKE N'%BranchId%'
        BEGIN
            SET @sql = N'';
            IF @current IS NOT NULL
                SET @sql = N'DROP INDEX ' + QUOTENAME(@name) + N' ON itsm.' + QUOTENAME(@table) + N'; ';
            SET @sql = @sql + N'CREATE UNIQUE INDEX ' + QUOTENAME(@name)
                + N' ON itsm.' + QUOTENAME(@table) + N' (CompanyId, ' + @keys + N')'
                + N' WHERE ' + @filter + N' AND BranchId IS NULL;';
            EXEC sys.sp_executesql @sql;
            PRINT N'Company-wide filter applied: ' + @name;
        END;

        IF NOT EXISTS (SELECT 1 FROM sys.indexes
                       WHERE object_id = OBJECT_ID(N'itsm.' + @table) AND name = @name + N'_Branch')
        BEGIN
            SET @sql = N'CREATE UNIQUE INDEX ' + QUOTENAME(@name + N'_Branch')
                + N' ON itsm.' + QUOTENAME(@table) + N' (CompanyId, BranchId, ' + @keys + N')'
                + N' WHERE ' + @filter + N' AND BranchId IS NOT NULL;';
            EXEC sys.sp_executesql @sql;
            PRINT N'Branch twin created: ' + @name + N'_Branch';
        END;

        SET @current = NULL;
        FETCH NEXT FROM ix_cursor INTO @table, @name, @keys, @filter;
    END;
    CLOSE ix_cursor;
    DEALLOCATE ix_cursor;

    -- 3. New tables -----------------------------------------------------------
    IF OBJECT_ID(N'itsm.MST_CompanyBranch', N'U') IS NULL
    BEGIN
        EXEC (N'
CREATE TABLE itsm.MST_CompanyBranch
(
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_CompanyBranch PRIMARY KEY,
    CompanyId int NOT NULL,
    BranchId int NOT NULL
        CONSTRAINT [FK_itsm.MST_CompanyBranch_dbo.MST_Branch_BranchId] REFERENCES dbo.MST_Branch (Id),
    IsActive bit NOT NULL CONSTRAINT DF_MST_CompanyBranch_IsActive DEFAULT (1),
    CreatedOn datetime NOT NULL CONSTRAINT DF_MST_CompanyBranch_CreatedOn DEFAULT (GETDATE()),
    CreatedByCode varchar(50) NULL,
    ModifiedOn datetime NULL,
    ModifiedByCode varchar(50) NULL
);
CREATE UNIQUE INDEX UX_MST_CompanyBranch_Company_Branch
    ON itsm.MST_CompanyBranch (CompanyId, BranchId);');
        PRINT N'Created itsm.MST_CompanyBranch.';
    END;

    IF OBJECT_ID(N'itsm.MST_RoutingPolicyStep', N'U') IS NULL
    BEGIN
        EXEC (N'
CREATE TABLE itsm.MST_RoutingPolicyStep
(
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_RoutingPolicyStep PRIMARY KEY,
    CompanyId int NOT NULL,
    RequestTypeId int NULL
        CONSTRAINT [FK_itsm.MST_RoutingPolicyStep_itsm.MST_RequestType_RequestTypeId] REFERENCES itsm.MST_RequestType (Id),
    StepOrder int NOT NULL
        CONSTRAINT CK_MST_RoutingPolicyStep_StepOrder CHECK (StepOrder BETWEEN 1 AND 12),
    Kind varchar(10) NOT NULL
        CONSTRAINT CK_MST_RoutingPolicyStep_Kind CHECK (Kind IN (''Agent'', ''Group'')),
    Scope varchar(10) NOT NULL
        CONSTRAINT CK_MST_RoutingPolicyStep_Scope CHECK (Scope IN (''Branch'', ''Company'')),
    [Level] varchar(15) NOT NULL
        CONSTRAINT CK_MST_RoutingPolicyStep_Level CHECK ([Level] IN (''SubCategory'', ''Category'', ''Parent'')),
    IsActive bit NOT NULL CONSTRAINT DF_MST_RoutingPolicyStep_IsActive DEFAULT (1),
    CreatedOn datetime NOT NULL CONSTRAINT DF_MST_RoutingPolicyStep_CreatedOn DEFAULT (GETDATE()),
    CreatedByCode varchar(50) NULL,
    ModifiedOn datetime NULL,
    ModifiedByCode varchar(50) NULL
);
CREATE UNIQUE INDEX UX_MST_RoutingPolicyStep_Step
    ON itsm.MST_RoutingPolicyStep (CompanyId, RequestTypeId, Kind, Scope, [Level]);
CREATE UNIQUE INDEX UX_MST_RoutingPolicyStep_Order
    ON itsm.MST_RoutingPolicyStep (CompanyId, RequestTypeId, StepOrder);');
        PRINT N'Created itsm.MST_RoutingPolicyStep.';
    END;

    IF OBJECT_ID(N'itsm.MST_BranchRoutingApplicability', N'U') IS NULL
    BEGIN
        EXEC (N'
CREATE TABLE itsm.MST_BranchRoutingApplicability
(
    Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_MST_BranchRoutingApplicability PRIMARY KEY,
    CompanyId int NOT NULL,
    RequestTypeId int NULL
        CONSTRAINT [FK_itsm.MST_BranchRoutingApplicability_itsm.MST_RequestType_RequestTypeId] REFERENCES itsm.MST_RequestType (Id),
    CategoryId int NOT NULL
        CONSTRAINT [FK_itsm.MST_BranchRoutingApplicability_itsm.MST_Category_CategoryId] REFERENCES itsm.MST_Category (Id),
    BranchRoutingApplies bit NOT NULL,
    CreatedOn datetime NOT NULL CONSTRAINT DF_MST_BranchRoutingApplicability_CreatedOn DEFAULT (GETDATE()),
    CreatedByCode varchar(50) NULL,
    ModifiedOn datetime NULL,
    ModifiedByCode varchar(50) NULL
);
CREATE UNIQUE INDEX UX_MST_BranchRoutingApplicability_Company_Type_Category
    ON itsm.MST_BranchRoutingApplicability (CompanyId, RequestTypeId, CategoryId);');
        PRINT N'Created itsm.MST_BranchRoutingApplicability.';
    END;

    -- Post-apply guard ---------------------------------------------------------
    IF COL_LENGTH(N'itsm.Tickets', N'ServiceBranchId') IS NULL
       OR OBJECT_ID(N'itsm.MST_CompanyBranch', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_RoutingPolicyStep', N'U') IS NULL
       OR OBJECT_ID(N'itsm.MST_BranchRoutingApplicability', N'U') IS NULL
       OR (SELECT COUNT(*) FROM sys.indexes i
           JOIN @ix x ON i.object_id = OBJECT_ID(N'itsm.' + x.TableName)
                     AND i.name = x.IndexName
                     AND i.filter_definition LIKE N'%BranchId] IS NULL%') <> 6
       OR (SELECT COUNT(*) FROM sys.indexes i
           JOIN @ix x ON i.object_id = OBJECT_ID(N'itsm.' + x.TableName)
                     AND i.name = x.IndexName + N'_Branch'
                     AND i.filter_definition LIKE N'%BranchId] IS NOT NULL%') <> 6
    BEGIN
        RAISERROR(N'Post-apply guard failed: branch routing schema is incomplete. Rolling back.', 16, 1);
    END;

    COMMIT TRANSACTION;
    PRINT N'ITSM branch routing layer schema applied.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
