// ========================================================================
// When: 2026-12-11
// What: MST_RequestType.IsVisibleOnCreate — CreateTicket visibility flag.
// Why:  Owner-confirmed; IR/SR visible, CR hidden by default.
//       This file is not executed by the build. Do not Update-Database.
//       UAT AnmolDristiDev already has the column (read 2026-12-14):
//       IR=1, SR=1, CR=0. Up() is not idempotent.
//       Companion DBA script:
//       Database/Deployments/ITSM_RequestType_IsVisibleOnCreate_20261211.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddRequestTypeVisibleOnCreate : DbMigration
    {
        public override void Up()
        {
            AddColumn(
                "itsm.MST_RequestType",
                "IsVisibleOnCreate",
                c => c.Boolean(nullable: false, defaultValue: true));

            Sql(@"
UPDATE itsm.MST_RequestType SET IsVisibleOnCreate = 1 WHERE Code IN (N'IR', N'SR');
UPDATE itsm.MST_RequestType SET IsVisibleOnCreate = 0 WHERE Code = N'CR';
");
        }

        public override void Down()
        {
            DropColumn("itsm.MST_RequestType", "IsVisibleOnCreate");
        }
    }
}
