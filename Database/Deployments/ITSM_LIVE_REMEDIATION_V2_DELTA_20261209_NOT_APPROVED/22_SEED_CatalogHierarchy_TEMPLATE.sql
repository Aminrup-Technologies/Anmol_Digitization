/* =============================================================================
   NOT APPROVED FOR EXECUTION — DISPOSABLE DATABASE VALIDATION REQUIRED
   22_SEED_CatalogHierarchy_TEMPLATE.sql
   Category / SubCategory / Item hierarchy — owner values only.
   ============================================================================= */
SET NOCOUNT ON;
GO
DECLARE @ExpectedServer sysname = N'MUMANMOAPP01\SQLEXPRESS';
DECLARE @ExpectedDatabase sysname = N'AnmolDristi';
DECLARE @ApprovedCompanyId int = 1094;
DECLARE @ConfirmApply bit = 0;
IF @@SERVERNAME <> @ExpectedServer OR DB_NAME() <> @ExpectedDatabase
BEGIN RAISERROR(N'SeedCatalog REFUSE: wrong server/database', 16, 1); RETURN; END;
IF @ConfirmApply <> 1
BEGIN RAISERROR(N'SeedCatalog REFUSE: not authorized', 16, 1); RETURN; END;

/*
-- Example shape only; align columns to LIVE itsm.MST_Category / SubCategory / Item.
-- INSERT Category (CompanyId=@ApprovedCompanyId, Name=N'REPLACE_CATEGORY', ...)
-- INSERT SubCategory (... CategoryId=..., Name=N'REPLACE_SUBCATEGORY', ...)
-- INSERT Item (... SubCategoryId=..., Name=N'REPLACE_ITEM', ...)
-- Stop on unexpected row counts.
*/

RAISERROR(N'SeedCatalog: template only — no DML executed', 16, 1);
GO

