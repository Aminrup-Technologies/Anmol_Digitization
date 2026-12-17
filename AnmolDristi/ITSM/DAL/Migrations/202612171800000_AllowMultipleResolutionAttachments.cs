// ========================================================================
// When: 2026-12-17
// What: Drop UX_itsm_TicketAttachments_OneResolution so a ticket may store
//       multiple AttachmentPurpose = Resolution rows.
// Why:  Owner request (2026-12-17): assignee may attach file(s) or a zip
//       while Resolved until Closed. Supersedes the hard one-active rule
//       recorded under R8-1-RULE (2026-11-30). This file is not executed by
//       the build. Do not Update-Database unless the environment is named
//       and authorized. Companion DBA script:
//       Database/Deployments/ITSM_AllowMultipleResolutionAttachments_20261217.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AllowMultipleResolutionAttachments : DbMigration
    {
        public override void Up()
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
        }

        public override void Down()
        {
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
    }
}
