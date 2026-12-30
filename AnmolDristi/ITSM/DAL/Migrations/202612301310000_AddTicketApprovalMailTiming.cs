// ========================================================================
// When: 2026-12-30
// What: itsm.TicketApprovalMailTiming — company L2 approval mail timing.
// Why:  Owner-confirmed sequential default. This file is not executed by
//       the build. Do not Update-Database unless the environment is named
//       and authorized.
//       Companion DBA script:
//       Database/Deployments/ITSM_TicketApprovalMailTiming_20261230.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddTicketApprovalMailTiming : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "itsm.TicketApprovalMailTiming",
                c => new
                {
                    CompanyId = c.Int(nullable: false),
                    NotifyLaterApproverInParallel = c.Boolean(nullable: false),
                    ModifiedOn = c.DateTime(nullable: false),
                    ModifiedByCode = c.String(maxLength: 50, unicode: false)
                })
                .PrimaryKey(t => t.CompanyId);
        }

        public override void Down()
        {
            DropTable("itsm.TicketApprovalMailTiming");
        }
    }
}
