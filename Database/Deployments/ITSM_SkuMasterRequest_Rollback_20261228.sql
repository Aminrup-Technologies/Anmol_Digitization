-- =============================================================================
-- ITSM - SKU and tare weight requests: rollback
-- Date: 2026-12-28
-- What: Drops dbo.usp_ApplyApprovedSkuRequest, itsm.SkuMasterRequest,
--       itsm.ApprovalDelegation and itsm.MST_MasterDataOwner. Deactivates the
--       MD request type, its availability rows and the "SKU Master Data"
--       category. Those rows are kept because other ITSM settings may
--       reference them; the schema script switches them on again.
-- Safety: refuses while any SKU request or delegation row exists, because
--       both are audit records. It lists the counts and stops.
--       SKUs already added to dbo.MST_Brand_SKU are not touched.
-- GetBrandSKUs: the current-database fix is kept. Set @RestoreGetBrandSkus = 1
--       to put the hard-coded [AnmolDristi] name back.
-- Order: roll the application build back first.
-- Idempotent. Does NOT authorize deployment by itself.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @RestoreGetBrandSkus bit = 0;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;

DECLARE @requests int = 0, @delegations int = 0;
IF OBJECT_ID(N'itsm.SkuMasterRequest', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT @n = COUNT(*) FROM itsm.SkuMasterRequest;', N'@n int OUTPUT', @n = @requests OUTPUT;
IF OBJECT_ID(N'itsm.ApprovalDelegation', N'U') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT @n = COUNT(*) FROM itsm.ApprovalDelegation;', N'@n int OUTPUT', @n = @delegations OUTPUT;

IF @requests > 0 OR @delegations > 0
BEGIN
    SELECT @requests AS SkuRequestsPresent, @delegations AS DelegationsPresent;
    RAISERROR(N'Refusing to roll back: request or delegation records exist (counts above). Nothing was changed.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'dbo.usp_ApplyApprovedSkuRequest', N'P') IS NOT NULL
        EXEC (N'DROP PROCEDURE dbo.usp_ApplyApprovedSkuRequest;');
    IF OBJECT_ID(N'itsm.SkuMasterRequest', N'U') IS NOT NULL
        EXEC (N'DROP TABLE itsm.SkuMasterRequest;');
    IF OBJECT_ID(N'itsm.ApprovalDelegation', N'U') IS NOT NULL
        EXEC (N'DROP TABLE itsm.ApprovalDelegation;');
    IF OBJECT_ID(N'itsm.MST_MasterDataOwner', N'U') IS NOT NULL
    BEGIN
        EXEC (N'SELECT CompanyId, OwnerCode, IsActive, CreatedOn FROM itsm.MST_MasterDataOwner;');
        EXEC (N'DROP TABLE itsm.MST_MasterDataOwner;');
    END;

    UPDATE a
    SET a.IsActive = 0, a.ModifiedOn = GETDATE()
    FROM itsm.MST_RequestTypeTaxonomyAvailability a
    INNER JOIN itsm.MST_RequestType r ON r.Id = a.RequestTypeId
    WHERE r.Code = N'MD' AND a.IsActive = 1;

    UPDATE itsm.MST_RequestType SET IsActive = 0 WHERE Code = N'MD' AND IsActive = 1;

    UPDATE s
    SET s.IsActive = 0
    FROM itsm.MST_SubCategory s
    INNER JOIN itsm.MST_Category c ON c.Id = s.CategoryId
    WHERE c.Name IN (N'Non-SAP Apps', N'Non-SAP Applications')
      AND s.Name = N'SKU Master Data' AND s.IsActive = 1;

    IF @RestoreGetBrandSkus = 1
    BEGIN
        DECLARE @body nvarchar(max) = OBJECT_DEFINITION(OBJECT_ID(N'dbo.GetBrandSKUs', N'P'));
        DECLARE @createAt int = CHARINDEX(N'CREATE PROCEDURE', @body);
        IF @body IS NOT NULL AND @createAt > 0
           AND CHARINDEX(N'[AnmolDristi].[dbo].[MST_Brand_SKU]', @body) = 0
           AND CHARINDEX(N'[dbo].[MST_Brand_SKU]', @body) > 0
        BEGIN
            SET @body = STUFF(@body, @createAt, LEN(N'CREATE'), N'ALTER');
            SET @body = REPLACE(@body, N'[dbo].[MST_Brand_SKU]', N'[AnmolDristi].[dbo].[MST_Brand_SKU]');
            EXEC (@body);
        END;
    END;

    COMMIT TRANSACTION;
    PRINT N'ITSM SKU and tare weight requests were rolled back.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @error nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'SKU request rollback failed and was rolled back: %s', 16, 1, @error);
END CATCH;
