-- ========================================================================
-- When: 2026-11-27
-- What: Add itsm.TicketAttachments.AttachmentPurpose NVARCHAR(20) NOT NULL
--       default N'Create', a check constraint for Create and Resolution,
--       and a filtered unique index so a ticket has one Resolution row.
-- Why:  R8. Existing rows become Create. A later resolution updates that
--       Resolution row in place and keeps its Id. There is no delete column.
--       The index predicate is WHERE AttachmentPurpose = N'Resolution'.
--       This script is not executed by the application build.
--       No USE database name. Run the whole file in a GO-aware client.
--       Deploy this column before the build that writes it.
-- ========================================================================

SET NOCOUNT ON;
GO

IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD AttachmentPurpose NVARCHAR(20) NOT NULL
            CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create');
END
GO

IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose
        CHECK (AttachmentPurpose IN (N'Create', N'Resolution'));
END
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
      AND object_id = OBJECT_ID(N'itsm.TicketAttachments'))
BEGIN
    CREATE UNIQUE INDEX UX_itsm_TicketAttachments_OneResolution
        ON itsm.TicketAttachments (TicketId)
        WHERE AttachmentPurpose = N'Resolution';
END
GO
