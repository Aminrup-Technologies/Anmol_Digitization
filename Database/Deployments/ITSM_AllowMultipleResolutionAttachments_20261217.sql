-- =============================================================================
-- ITSM — allow multiple resolution attachments per ticket
-- Date: 2026-12-17
-- What: Drop filtered unique index UX_itsm_TicketAttachments_OneResolution.
-- Why:  Owner request: while Resolved (until Closed), the assignee may upload
--       one or more resolution files, including .zip. Prior one-active rule
--       (R8-1-RULE, 2026-11-30) is superseded for this behaviour.
-- Idempotent. Does not change AttachmentPurpose check constraint or Create rows.
-- Does NOT authorize deployment by itself — run only when the environment is
-- named and authorized by the release owner.
-- =============================================================================

SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT IN (N'AnmolDristi', N'AnmolDristiDev')
BEGIN
    DECLARE @db sysname = DB_NAME();
    RAISERROR(N'Refusing to run: expected AnmolDristi or AnmolDristiDev, current is %s.', 16, 1, @db);
    RETURN;
END;
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
      AND object_id = OBJECT_ID(N'itsm.TicketAttachments'))
BEGIN
    DROP INDEX UX_itsm_TicketAttachments_OneResolution ON itsm.TicketAttachments;
END;
GO

IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
      AND object_id = OBJECT_ID(N'itsm.TicketAttachments'))
BEGIN
    RAISERROR(N'Post-apply guard failed: UX_itsm_TicketAttachments_OneResolution still present.', 16, 1);
END;
GO
