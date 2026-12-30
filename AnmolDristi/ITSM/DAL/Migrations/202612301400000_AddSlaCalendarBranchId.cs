// ========================================================================
// When: 2026-12-30
// What: itsm.MST_SlaCalendar.BranchId — optional branch service calendar.
// Why:  Enrolled Company Branches can keep different working hours.
//       This file is not executed by the build. Do not Update-Database
//       unless the environment is named and authorized.
//       Companion DBA script:
//       Database/Deployments/ITSM_SlaCalendarBranchId_20261230.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddSlaCalendarBranchId : DbMigration
    {
        public override void Up()
        {
            AddColumn("itsm.MST_SlaCalendar", "BranchId", c => c.Int());
            Sql(@"
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_MST_SlaCalendar_Company_Branch_Active'
      AND object_id = OBJECT_ID(N'itsm.MST_SlaCalendar'))
BEGIN
    CREATE UNIQUE INDEX UX_MST_SlaCalendar_Company_Branch_Active
        ON itsm.MST_SlaCalendar (CompanyId, BranchId)
        WHERE BranchId IS NOT NULL AND IsActive = 1;
END");
        }

        public override void Down()
        {
            Sql(@"
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_MST_SlaCalendar_Company_Branch_Active'
      AND object_id = OBJECT_ID(N'itsm.MST_SlaCalendar'))
    DROP INDEX UX_MST_SlaCalendar_Company_Branch_Active ON itsm.MST_SlaCalendar;");
            DropColumn("itsm.MST_SlaCalendar", "BranchId");
        }
    }
}
