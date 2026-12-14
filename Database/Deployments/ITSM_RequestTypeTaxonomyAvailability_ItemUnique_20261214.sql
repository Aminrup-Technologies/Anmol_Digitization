/*
  ITSM R10 TAX-DISP-1 / C5 — unique active category and item rows.
  Guarded for AnmolDristi / AnmolDristiDev. Idempotent index create only.
  Does not seed or change existing rows. Parent-only rows keep the index
  created with the table. Run this after that table exists.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    RAISERROR(N'ITSM_RequestTypeTaxonomyAvailability_ItemUnique_20261214: refused — database must be AnmolDristi or AnmolDristiDev.', 16, 1);
    RETURN;
END;

IF OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability', N'U') IS NULL
BEGIN
    RAISERROR(N'ITSM_RequestTypeTaxonomyAvailability_ItemUnique_20261214: refused — itsm.MST_RequestTypeTaxonomyAvailability is missing.', 16, 1);
    RETURN;
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_MST_RTTA_Active_Category'
      AND object_id = OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability'))
BEGIN
    CREATE UNIQUE INDEX UX_MST_RTTA_Active_Category
        ON itsm.MST_RequestTypeTaxonomyAvailability (RequestTypeId, CategoryId, SubCategoryId)
        WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL;
END;

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_MST_RTTA_Active_Item'
      AND object_id = OBJECT_ID(N'itsm.MST_RequestTypeTaxonomyAvailability'))
BEGIN
    CREATE UNIQUE INDEX UX_MST_RTTA_Active_Item
        ON itsm.MST_RequestTypeTaxonomyAvailability (RequestTypeId, CategoryId, SubCategoryId, ItemId)
        WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NOT NULL;
END;
