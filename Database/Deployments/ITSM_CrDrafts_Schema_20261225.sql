-- =============================================================================
-- ITSM - Change Request drafts: schema
-- Date: 2026-12-25
-- What: Creates itsm.TicketDrafts and itsm.TicketDraftAttachments.
--       A draft is a Change Request an IT Team member keeps unfinished and
--       submits later. It is NOT a ticket: no ticket number, status,
--       approvals, SLA clock, queue entry or mail. Only the owner (OwnerCode)
--       reads it. Submitting calls the existing ticket creation path and then
--       deletes the draft, so every create-time gate runs at submit.
-- Why:  docs/itsm-cr-drafts-as-is-to-be-20261225.md
-- Data: inserts, updates and deletes no existing row. Touches no existing
--       table, index or constraint. No permission row is added: the feature
--       follows the existing Change Request eligibility (active Company-Wide
--       IT Team member, or the Global IT Head).
-- Idempotent. Single batch, one transaction: nothing is applied on failure.
-- Does NOT authorize deployment by itself - run only when the environment is
-- named and authorized. Apply BEFORE the application build that maps the
-- tables; until then the build hides the feature and nothing else changes.
-- Rollback: ITSM_CrDrafts_Rollback_20261225.sql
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

IF OBJECT_ID(N'itsm.MST_RequestType', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Category', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_SubCategory', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Item', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Impact', N'U') IS NULL
   OR OBJECT_ID(N'itsm.MST_Urgency', N'U') IS NULL
   OR OBJECT_ID(N'dbo.MST_Branch', N'U') IS NULL
BEGIN
    RAISERROR(N'Refusing to run: a required ITSM or dbo master table is missing (Phase E schema expected).', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. itsm.TicketDrafts ----------------------------------------------------
    IF OBJECT_ID(N'itsm.TicketDrafts', N'U') IS NULL
    BEGIN
        EXEC (N'
        CREATE TABLE itsm.TicketDrafts
        (
            Id                int IDENTITY(1,1) NOT NULL,
            OwnerCode         nvarchar(50)      NOT NULL,
            CompanyId         int               NOT NULL,
            RequestTypeId     int               NOT NULL,
            CategoryId        int               NULL,
            SubCategoryId     int               NULL,
            ItemId            int               NULL,
            ImpactId          int               NULL,
            UrgencyId         int               NULL,
            ServiceBranchId   int               NULL,
            Title             nvarchar(200)     NOT NULL,
            Description       nvarchar(max)     NULL,
            PlannedSubmitDate date              NULL,
            CreatedOn         datetime2(7)      NOT NULL,
            UpdatedOn         datetime2(7)      NOT NULL,
            CONSTRAINT [PK_itsm.TicketDrafts] PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_RequestType_RequestTypeId]
                FOREIGN KEY (RequestTypeId) REFERENCES itsm.MST_RequestType (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_Category_CategoryId]
                FOREIGN KEY (CategoryId) REFERENCES itsm.MST_Category (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_SubCategory_SubCategoryId]
                FOREIGN KEY (SubCategoryId) REFERENCES itsm.MST_SubCategory (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_Item_ItemId]
                FOREIGN KEY (ItemId) REFERENCES itsm.MST_Item (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_Impact_ImpactId]
                FOREIGN KEY (ImpactId) REFERENCES itsm.MST_Impact (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_itsm.MST_Urgency_UrgencyId]
                FOREIGN KEY (UrgencyId) REFERENCES itsm.MST_Urgency (Id),
            CONSTRAINT [FK_itsm.TicketDrafts_dbo.MST_Branch_ServiceBranchId]
                FOREIGN KEY (ServiceBranchId) REFERENCES dbo.MST_Branch (Id)
        );');
        PRINT N'Created itsm.TicketDrafts.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.TicketDrafts')
                     AND name = N'IX_TicketDrafts_OwnerCode')
    BEGIN
        EXEC (N'CREATE INDEX IX_TicketDrafts_OwnerCode
                ON itsm.TicketDrafts (OwnerCode, PlannedSubmitDate);');
    END;

    -- 2. itsm.TicketDraftAttachments -----------------------------------------
    IF OBJECT_ID(N'itsm.TicketDraftAttachments', N'U') IS NULL
    BEGIN
        EXEC (N'
        CREATE TABLE itsm.TicketDraftAttachments
        (
            Id         int IDENTITY(1,1) NOT NULL,
            DraftId    int               NOT NULL,
            FileName   nvarchar(255)     NOT NULL,
            FilePath   nvarchar(500)     NOT NULL,
            UploadedOn datetime2(7)      NOT NULL,
            CONSTRAINT [PK_itsm.TicketDraftAttachments] PRIMARY KEY CLUSTERED (Id),
            CONSTRAINT [FK_itsm.TicketDraftAttachments_itsm.TicketDrafts_DraftId]
                FOREIGN KEY (DraftId) REFERENCES itsm.TicketDrafts (Id)
        );');
        PRINT N'Created itsm.TicketDraftAttachments.';
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes
                   WHERE object_id = OBJECT_ID(N'itsm.TicketDraftAttachments')
                     AND name = N'IX_TicketDraftAttachments_DraftId')
    BEGIN
        EXEC (N'CREATE INDEX IX_TicketDraftAttachments_DraftId
                ON itsm.TicketDraftAttachments (DraftId);');
    END;

    COMMIT TRANSACTION;
    PRINT N'ITSM Change Request drafts schema is in place.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @message nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'CR drafts schema failed and was rolled back: %s', 16, 1, @message);
END CATCH;
