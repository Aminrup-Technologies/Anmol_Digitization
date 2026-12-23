-- =============================================================================
-- ITSM — Branch routing layer: UAT legacy branch-tagged mappings (decision D-1)
-- Date: 2026-12-21
-- What: Deactivates ACTIVE rows of itsm.MST_SupportMapping and
--       itsm.MST_SupportGroupMapping that still carry a BranchId from before
--       Phase E. Rows are kept (IsActive = 0) with ModifiedOn / ModifiedByCode.
-- Why:  Phase E ignores BranchId, so these rows act company-wide today. The
--       branch routing layer gives BranchId the meaning "this branch only".
--       Decision D-1 (2026-12-21, docs/itsm_branch_routing_layer_build_plan.md
--       §2): deactivate them. Read-only check on 2026-12-21 found 6 such agent
--       mappings on AnmolDristiDev (Ids 5-10, BranchId 6 "Corporate East") and
--       none on LIVE.
-- Effect: those categories route by group mapping or the company default
--       group until new mappings are made.
-- Guarded to AnmolDristiDev. Run BEFORE ITSM_BranchRoutingLayer_Schema_20261221.sql.
-- Idempotent: a second run finds nothing to change.
-- Does NOT authorize execution by itself — run only when UAT is named and
-- authorized for this change.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() <> N'AnmolDristiDev'
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: this cleanup is for AnmolDristiDev only; current is %s.', 16, 1, @db);
    RETURN;
END;

DECLARE @actor varchar(50) = 'ITSM_BRANCH_LAYER_D1';
DECLARE @now datetime = GETDATE();

PRINT N'Before: active branch-tagged mappings';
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

BEGIN TRY
    BEGIN TRANSACTION;

    UPDATE itsm.MST_SupportMapping
    SET IsActive = 0, ModifiedOn = @now, ModifiedByCode = @actor
    OUTPUT N'MST_SupportMapping' AS TableName, inserted.Id AS DeactivatedId
    WHERE IsActive = 1 AND BranchId IS NOT NULL;

    UPDATE itsm.MST_SupportGroupMapping
    SET IsActive = 0, ModifiedOn = @now, ModifiedByCode = @actor
    OUTPUT N'MST_SupportGroupMapping' AS TableName, inserted.Id AS DeactivatedId
    WHERE IsActive = 1 AND BranchId IS NOT NULL;

    IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
       OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
    BEGIN
        RAISERROR(N'Post-apply guard failed: active branch-tagged mappings remain. Rolling back.', 16, 1);
    END;

    COMMIT TRANSACTION;
    PRINT N'UAT legacy branch-tagged mappings deactivated.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
