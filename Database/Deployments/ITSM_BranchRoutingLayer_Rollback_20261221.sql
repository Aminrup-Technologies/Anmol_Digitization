-- =============================================================================
-- ITSM — Branch routing layer: rollback of
-- ITSM_BranchRoutingLayer_Schema_20261221.sql
-- Date: 2026-12-21
-- What: Drops itsm.MST_BranchRoutingApplicability, itsm.MST_RoutingPolicyStep,
--       itsm.MST_CompanyBranch, the "_Branch" twin indexes and
--       itsm.Tickets.ServiceBranchId, and restores the Phase E filters on the
--       six mapping indexes.
-- Refuses while branch data exists: any active branch-scoped mapping, any
--       policy / applicability / enrolled-branch row, or any ticket with a
--       ServiceBranchId. Those are business records; remove or export them
--       deliberately first. Nothing is deleted by this script.
-- Order: redeploy the previous application package FIRST, then run this.
-- The UAT D-1 cleanup is not reversed here (re-activate rows by Id if needed).
-- Single batch, one transaction. Does NOT authorize execution by itself.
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

DECLARE @blockers TABLE (Item nvarchar(200) NOT NULL, RowsFound int NOT NULL);

INSERT INTO @blockers
SELECT N'Active branch-scoped agent mappings', COUNT(*)
FROM itsm.MST_SupportMapping WHERE IsActive = 1 AND BranchId IS NOT NULL
UNION ALL
SELECT N'Active branch-scoped group mappings', COUNT(*)
FROM itsm.MST_SupportGroupMapping WHERE IsActive = 1 AND BranchId IS NOT NULL;

IF OBJECT_ID(N'itsm.MST_CompanyBranch', N'U') IS NOT NULL
    INSERT INTO @blockers EXEC (N'SELECT N''itsm.MST_CompanyBranch rows'', COUNT(*) FROM itsm.MST_CompanyBranch;');
IF OBJECT_ID(N'itsm.MST_RoutingPolicyStep', N'U') IS NOT NULL
    INSERT INTO @blockers EXEC (N'SELECT N''itsm.MST_RoutingPolicyStep rows'', COUNT(*) FROM itsm.MST_RoutingPolicyStep;');
IF OBJECT_ID(N'itsm.MST_BranchRoutingApplicability', N'U') IS NOT NULL
    INSERT INTO @blockers EXEC (N'SELECT N''itsm.MST_BranchRoutingApplicability rows'', COUNT(*) FROM itsm.MST_BranchRoutingApplicability;');
IF COL_LENGTH(N'itsm.Tickets', N'ServiceBranchId') IS NOT NULL
    INSERT INTO @blockers EXEC (N'SELECT N''Tickets with ServiceBranchId'', COUNT(*) FROM itsm.Tickets WHERE ServiceBranchId IS NOT NULL;');

IF EXISTS (SELECT 1 FROM @blockers WHERE RowsFound > 0)
BEGIN
    SELECT Item, RowsFound FROM @blockers WHERE RowsFound > 0;
    RAISERROR(N'Rollback refused: branch routing data exists (listed above). Nothing was changed.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'itsm.MST_BranchRoutingApplicability', N'U') IS NOT NULL
        EXEC (N'DROP TABLE itsm.MST_BranchRoutingApplicability;');
    IF OBJECT_ID(N'itsm.MST_RoutingPolicyStep', N'U') IS NOT NULL
        EXEC (N'DROP TABLE itsm.MST_RoutingPolicyStep;');
    IF OBJECT_ID(N'itsm.MST_CompanyBranch', N'U') IS NOT NULL
        EXEC (N'DROP TABLE itsm.MST_CompanyBranch;');

    DECLARE @ix TABLE
    (
        TableName  nvarchar(128) NOT NULL,
        IndexName  nvarchar(128) NOT NULL,
        KeyColumns nvarchar(200) NOT NULL,
        BaseFilter nvarchar(400) NOT NULL
    );

    -- Phase E definitions as read from LIVE and UAT on 2026-12-21.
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
        IF EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.' + @table) AND name = @name + N'_Branch')
        BEGIN
            SET @sql = N'DROP INDEX ' + QUOTENAME(@name + N'_Branch') + N' ON itsm.' + QUOTENAME(@table) + N';';
            EXEC sys.sp_executesql @sql;
        END;

        SELECT @current = filter_definition
        FROM sys.indexes
        WHERE object_id = OBJECT_ID(N'itsm.' + @table) AND name = @name;

        IF @current IS NULL OR @current LIKE N'%BranchId%'
        BEGIN
            SET @sql = N'';
            IF @current IS NOT NULL
                SET @sql = N'DROP INDEX ' + QUOTENAME(@name) + N' ON itsm.' + QUOTENAME(@table) + N'; ';
            SET @sql = @sql + N'CREATE UNIQUE INDEX ' + QUOTENAME(@name)
                + N' ON itsm.' + QUOTENAME(@table) + N' (CompanyId, ' + @keys + N')'
                + N' WHERE ' + @filter + N';';
            EXEC sys.sp_executesql @sql;
        END;

        SET @current = NULL;
        FETCH NEXT FROM ix_cursor INTO @table, @name, @keys, @filter;
    END;
    CLOSE ix_cursor;
    DEALLOCATE ix_cursor;

    IF EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID(N'itsm.Tickets') AND name = N'IX_ServiceBranchId')
        EXEC (N'DROP INDEX IX_ServiceBranchId ON itsm.Tickets;');
    IF EXISTS (SELECT 1 FROM sys.foreign_keys
               WHERE name = N'FK_itsm.Tickets_dbo.MST_Branch_ServiceBranchId'
                 AND parent_object_id = OBJECT_ID(N'itsm.Tickets'))
        EXEC (N'ALTER TABLE itsm.Tickets DROP CONSTRAINT [FK_itsm.Tickets_dbo.MST_Branch_ServiceBranchId];');
    IF COL_LENGTH(N'itsm.Tickets', N'ServiceBranchId') IS NOT NULL
        EXEC (N'ALTER TABLE itsm.Tickets DROP COLUMN ServiceBranchId;');

    COMMIT TRANSACTION;
    PRINT N'ITSM branch routing layer schema rolled back.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
