-- =============================================================================
-- ITSM - Change Request drafts: rollback
-- Date: 2026-12-25
-- What: Drops itsm.TicketDraftAttachments and itsm.TicketDrafts.
-- Safety: refuses while any draft exists, because dropping would destroy
--       work the IT Team has not submitted. It lists the count and stops.
--       Delete the drafts first (the owners can do it on the drafts page),
--       or accept the loss by clearing the tables yourself, then re-run.
--       Uploaded draft files under UploadedFiles/ITSM/drafts are not touched.
-- Idempotent. Does NOT authorize deployment by itself.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;

IF OBJECT_ID(N'itsm.TicketDrafts', N'U') IS NOT NULL
   AND EXISTS (SELECT 1 FROM itsm.TicketDrafts)
BEGIN
    SELECT COUNT(*) AS DraftsStillPresent FROM itsm.TicketDrafts;
    RAISERROR(N'Refusing to roll back: drafts still exist (count above). Nothing was changed.', 16, 1);
    RETURN;
END;

BEGIN TRY
    BEGIN TRANSACTION;

    IF OBJECT_ID(N'itsm.TicketDraftAttachments', N'U') IS NOT NULL
    BEGIN
        EXEC (N'DROP TABLE itsm.TicketDraftAttachments;');
        PRINT N'Dropped itsm.TicketDraftAttachments.';
    END;

    IF OBJECT_ID(N'itsm.TicketDrafts', N'U') IS NOT NULL
    BEGIN
        EXEC (N'DROP TABLE itsm.TicketDrafts;');
        PRINT N'Dropped itsm.TicketDrafts.';
    END;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    DECLARE @message nvarchar(2048) = ERROR_MESSAGE();
    RAISERROR(N'CR drafts rollback failed and was rolled back: %s', 16, 1, @message);
END CATCH;
