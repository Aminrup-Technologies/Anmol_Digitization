// ========================================================================
// When: 2026-11-27
// What: itsm.TicketAttachments.AttachmentPurpose (Create | Resolution),
//       check constraint, and one filtered unique Resolution row per ticket.
// Why:  R8 hard rule. Re-resolution updates that row in place and keeps Id.
//       This file is not executed by the build. Do not Update-Database from
//       an agent task. Deploy the column before the build that writes it.
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddResolutionAttachmentPurpose : DbMigration
    {
        public override void Up()
        {
            Sql(@"
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD AttachmentPurpose NVARCHAR(20) NOT NULL
            CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose DEFAULT (N'Create');
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        ADD CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose
        CHECK (AttachmentPurpose IN (N'Create', N'Resolution'));
END
");
            Sql(@"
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
");
        }

        public override void Down()
        {
            Sql(@"
IF EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'UX_itsm_TicketAttachments_OneResolution'
      AND object_id = OBJECT_ID(N'itsm.TicketAttachments'))
BEGIN
    DROP INDEX UX_itsm_TicketAttachments_OneResolution ON itsm.TicketAttachments;
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.CK_itsm_TicketAttachments_AttachmentPurpose', N'C') IS NOT NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        DROP CONSTRAINT CK_itsm_TicketAttachments_AttachmentPurpose;
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_itsm_TicketAttachments_AttachmentPurpose', N'D') IS NOT NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments
        DROP CONSTRAINT DF_itsm_TicketAttachments_AttachmentPurpose;
END
");
            Sql(@"
IF COL_LENGTH(N'itsm.TicketAttachments', N'AttachmentPurpose') IS NOT NULL
BEGIN
    ALTER TABLE itsm.TicketAttachments DROP COLUMN AttachmentPurpose;
END
");
        }
    }
}
