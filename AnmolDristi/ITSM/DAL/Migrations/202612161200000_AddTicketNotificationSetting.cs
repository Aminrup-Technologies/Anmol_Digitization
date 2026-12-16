// ========================================================================
// When: 2026-12-16
// What: itsm.TicketNotificationSetting — company and request-type mail gates.
// Why:  Owner-confirmed matrix. This file is not executed by the build.
//       Do not Update-Database unless the environment is named and authorized.
//       Companion DBA script:
//       Database/Deployments/ITSM_TicketNotificationSetting_20261216.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddTicketNotificationSetting : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "itsm.TicketNotificationSetting",
                c => new
                {
                    Id = c.Int(nullable: false, identity: true),
                    CompanyId = c.Int(nullable: false),
                    RequestTypeId = c.Int(),
                    EventKey = c.String(nullable: false, maxLength: 50, unicode: false),
                    IsEnabled = c.Boolean(nullable: false),
                    ModifiedOn = c.DateTime(nullable: false),
                    ModifiedByCode = c.String(maxLength: 50, unicode: false)
                })
                .PrimaryKey(t => t.Id);

            CreateIndex(
                "itsm.TicketNotificationSetting",
                new[] { "CompanyId", "EventKey", "RequestTypeId" },
                unique: true,
                name: "UX_TicketNotificationSetting_Company_Type_Event");
        }

        public override void Down()
        {
            DropIndex(
                "itsm.TicketNotificationSetting",
                "UX_TicketNotificationSetting_Company_Type_Event");
            DropTable("itsm.TicketNotificationSetting");
        }
    }
}
