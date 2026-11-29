// ========================================================================
// When: 2026-11-26
// What: Additive R7 SLA/TAT tables (calendars, policies, clocks, monitor)
//       + idempotent catalog SortOrder catch-up for fresh DBs.
// Why:  Persist Response+Resolution clocks with immutable snapshots.
//       EF model already maps SortOrder; Dev may already have columns via
//       quoted AddCatalogDisplayOrder — COL_LENGTH guards avoid duplicate.
// Safety: Created only — do NOT Update-Database / execute from this agent.
//         Empty untracked AddCatalogDisplayOrder* stubs are not modified.
// Target/resx: regenerated via Ef6SnapshotRefresh (≠ AddSupportGroups).
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class AddSlaTatMonitoring : DbMigration
    {
        public override void Up()
        {
            // Catalog SortOrder catch-up (idempotent). Separate Sql() batches:
            // ALTER then UPDATE (avoids Msg 207 same-batch compile).
            // Path A — Dev (column already present, catalog DF name): no-op.
            // Path B — fresh DB: add with DF_R7_* then number existing rows.
            Sql(@"
IF COL_LENGTH(N'itsm.MST_Category', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_Category
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_Category_SortOrder DEFAULT (0);
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_Category_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id, ROW_NUMBER() OVER (ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_Category
    )
    UPDATE c
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_Category AS c
    INNER JOIN ordered ON ordered.Id = c.Id
    WHERE c.SortOrder = 0;
END
");

            Sql(@"
IF COL_LENGTH(N'itsm.MST_SubCategory', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_SubCategory
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_SubCategory_SortOrder DEFAULT (0);
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_SubCategory_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id,
               ROW_NUMBER() OVER (PARTITION BY CategoryId ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_SubCategory
    )
    UPDATE s
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_SubCategory AS s
    INNER JOIN ordered ON ordered.Id = s.Id
    WHERE s.SortOrder = 0;
END
");

            Sql(@"
IF COL_LENGTH(N'itsm.MST_Item', N'SortOrder') IS NULL
BEGIN
    ALTER TABLE itsm.MST_Item
        ADD SortOrder INT NOT NULL
            CONSTRAINT DF_R7_MST_Item_SortOrder DEFAULT (0);
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_Item_SortOrder', N'D') IS NOT NULL
BEGIN
    ;WITH ordered AS (
        SELECT Id,
               ROW_NUMBER() OVER (PARTITION BY SubCategoryId ORDER BY Name, Id) AS DisplayOrder
        FROM itsm.MST_Item
    )
    UPDATE i
        SET SortOrder = ordered.DisplayOrder
    FROM itsm.MST_Item AS i
    INNER JOIN ordered ON ordered.Id = i.Id
    WHERE i.SortOrder = 0;
END
");

            CreateTable(
                "itsm.MST_SlaCalendar",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CompanyId = c.Int(nullable: false),
                        Name = c.String(nullable: false, maxLength: 100),
                        TimeZoneId = c.String(nullable: false, maxLength: 100),
                        IsActive = c.Boolean(nullable: false),
                        CreatedOn = c.DateTime(nullable: false),
                        ModifiedOn = c.DateTime(),
                        CreatedByCode = c.String(maxLength: 50),
                        ModifiedByCode = c.String(maxLength: 50),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => t.CompanyId, name: "IX_MST_SlaCalendar_Company");

            CreateTable(
                "itsm.MST_SlaCalendarVersion",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CalendarId = c.Int(nullable: false),
                        VersionNumber = c.Int(nullable: false),
                        EffectiveFrom = c.DateTime(nullable: false),
                        EffectiveTo = c.DateTime(),
                        CreatedOn = c.DateTime(nullable: false),
                        CreatedByCode = c.String(maxLength: 50),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaCalendar", t => t.CalendarId)
                .Index(t => t.CalendarId)
                .Index(t => new { t.CalendarId, t.VersionNumber }, unique: true, name: "UX_MST_SlaCalendarVersion_Cal_Ver");

            CreateTable(
                "itsm.MST_SlaBusinessHours",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CalendarVersionId = c.Int(nullable: false),
                        DayOfWeek = c.Byte(nullable: false),
                        OpenTime = c.Time(nullable: false, precision: 7),
                        CloseTime = c.Time(nullable: false, precision: 7),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaCalendarVersion", t => t.CalendarVersionId)
                .Index(t => t.CalendarVersionId)
                .Index(t => new { t.CalendarVersionId, t.DayOfWeek, t.OpenTime, t.CloseTime },
                    unique: true, name: "UX_MST_SlaBusinessHours_Ver_Day_Window");

            Sql(@"
ALTER TABLE itsm.MST_SlaBusinessHours
ADD CONSTRAINT CK_MST_SlaBusinessHours_OpenBeforeClose
CHECK (OpenTime < CloseTime);
");

            CreateTable(
                "itsm.MST_SlaCalendarHoliday",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CalendarVersionId = c.Int(nullable: false),
                        HolidayDate = c.DateTime(nullable: false, storeType: "date"),
                        Name = c.String(maxLength: 100),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaCalendarVersion", t => t.CalendarVersionId)
                .Index(t => t.CalendarVersionId)
                .Index(t => new { t.CalendarVersionId, t.HolidayDate }, unique: true, name: "UX_MST_SlaCalendarHoliday_Ver_Date");

            CreateTable(
                "itsm.MST_SlaMetricDefinition",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CompanyId = c.Int(),
                        Code = c.String(nullable: false, maxLength: 40),
                        Name = c.String(nullable: false, maxLength: 100),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .Index(t => new { t.CompanyId, t.Code }, unique: true, name: "UX_MST_SlaMetricDefinition_Co_Code");

            CreateTable(
                "itsm.MST_SlaPolicy",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        CompanyId = c.Int(nullable: false),
                        Name = c.String(nullable: false, maxLength: 100),
                        CalendarId = c.Int(nullable: false),
                        IsActive = c.Boolean(nullable: false),
                        EffectiveFrom = c.DateTime(nullable: false),
                        EffectiveTo = c.DateTime(),
                        WarningPercent = c.Int(nullable: false),
                        CreatedOn = c.DateTime(nullable: false),
                        ModifiedOn = c.DateTime(),
                        CreatedByCode = c.String(maxLength: 50),
                        ModifiedByCode = c.String(maxLength: 50),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaCalendar", t => t.CalendarId)
                .Index(t => t.CalendarId)
                .Index(t => t.CompanyId, name: "IX_MST_SlaPolicy_Company");

            CreateTable(
                "itsm.MST_SlaPolicyTarget",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PolicyId = c.Int(nullable: false),
                        MetricCode = c.String(nullable: false, maxLength: 40),
                        TargetHours = c.Int(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaPolicy", t => t.PolicyId)
                .Index(t => t.PolicyId)
                .Index(t => new { t.PolicyId, t.MetricCode }, unique: true, name: "UX_MST_SlaPolicyTarget_Pol_Metric");

            CreateTable(
                "itsm.MST_SlaPolicyPauseStatus",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PolicyId = c.Int(nullable: false),
                        StatusName = c.String(nullable: false, maxLength: 50),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaPolicy", t => t.PolicyId)
                .Index(t => t.PolicyId)
                .Index(t => new { t.PolicyId, t.StatusName }, unique: true, name: "UX_MST_SlaPolicyPauseStatus_Pol_Status");

            CreateTable(
                "itsm.MST_SlaApplicability",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PolicyId = c.Int(nullable: false),
                        CompanyId = c.Int(nullable: false),
                        BranchId = c.Int(),
                        RequestTypeId = c.Int(),
                        PriorityId = c.Int(),
                        CategoryId = c.Int(),
                        SubCategoryId = c.Int(),
                        ItemId = c.Int(),
                        SupportGroupId = c.Int(),
                        IsActive = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaPolicy", t => t.PolicyId)
                .Index(t => t.PolicyId)
                .Index(t => t.CompanyId, name: "IX_MST_SlaApplicability_Company");

            CreateTable(
                "itsm.MST_SlaPolicySnapshot",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        PolicyId = c.Int(nullable: false),
                        CompanyId = c.Int(nullable: false),
                        CalendarVersionId = c.Int(nullable: false),
                        CapturedOn = c.DateTime(nullable: false),
                        PayloadJson = c.String(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_SlaPolicy", t => t.PolicyId)
                .ForeignKey("itsm.MST_SlaCalendarVersion", t => t.CalendarVersionId)
                .Index(t => t.PolicyId)
                .Index(t => t.CalendarVersionId)
                .Index(t => t.CompanyId, name: "IX_MST_SlaPolicySnapshot_Company");

            CreateTable(
                "itsm.TicketSlaClock",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TicketId = c.Int(nullable: false),
                        CompanyId = c.Int(nullable: false),
                        MetricCode = c.String(nullable: false, maxLength: 40),
                        PolicyId = c.Int(nullable: false),
                        SnapshotId = c.Int(nullable: false),
                        CalendarVersionId = c.Int(nullable: false),
                        ClockStart = c.DateTime(nullable: false),
                        TargetDue = c.DateTime(nullable: false),
                        WarningDue = c.DateTime(),
                        PausedAt = c.DateTime(),
                        AccumulatedPauseMinutes = c.Int(nullable: false),
                        StoppedAt = c.DateTime(),
                        StopReason = c.String(maxLength: 40),
                        BreachState = c.String(nullable: false, maxLength: 20),
                        RowVersion = c.Binary(nullable: false, fixedLength: true, timestamp: true, storeType: "rowversion"),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.Tickets", t => t.TicketId)
                .ForeignKey("itsm.MST_SlaPolicySnapshot", t => t.SnapshotId)
                .Index(t => t.TicketId)
                .Index(t => t.SnapshotId)
                .Index(t => new { t.TicketId, t.MetricCode }, unique: true, name: "UX_TicketSlaClock_Ticket_Metric")
                .Index(t => t.CompanyId, name: "IX_TicketSlaClock_Company")
                .Index(t => new { t.CompanyId, t.BreachState, t.TargetDue }, name: "IX_TicketSlaClock_MonitorPoll");

            CreateTable(
                "itsm.TicketSlaMonitorEvent",
                c => new
                    {
                        Id = c.Int(nullable: false, identity: true),
                        TicketId = c.Int(nullable: false),
                        CompanyId = c.Int(nullable: false),
                        ClockId = c.Int(nullable: false),
                        MetricCode = c.String(nullable: false, maxLength: 40),
                        EventType = c.String(nullable: false, maxLength: 20),
                        DetectedOn = c.DateTime(nullable: false),
                    })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.TicketSlaClock", t => t.ClockId)
                .Index(t => t.ClockId)
                .Index(t => new { t.ClockId, t.EventType }, unique: true, name: "UX_TicketSlaMonitorEvent_Clock_Type")
                .Index(t => t.CompanyId, name: "IX_TicketSlaMonitorEvent_Company");

            Sql(@"
IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Response')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Response', N'Response', 1);

IF NOT EXISTS (SELECT 1 FROM itsm.MST_SlaMetricDefinition WHERE CompanyId IS NULL AND Code = N'Resolution')
    INSERT INTO itsm.MST_SlaMetricDefinition (CompanyId, Code, Name, IsActive)
    VALUES (NULL, N'Resolution', N'Resolution', 1);
");
        }

        public override void Down()
        {
            DropForeignKey("itsm.TicketSlaMonitorEvent", "ClockId", "itsm.TicketSlaClock");
            DropForeignKey("itsm.TicketSlaClock", "SnapshotId", "itsm.MST_SlaPolicySnapshot");
            DropForeignKey("itsm.TicketSlaClock", "TicketId", "itsm.Tickets");
            DropForeignKey("itsm.MST_SlaPolicySnapshot", "CalendarVersionId", "itsm.MST_SlaCalendarVersion");
            DropForeignKey("itsm.MST_SlaPolicySnapshot", "PolicyId", "itsm.MST_SlaPolicy");
            DropForeignKey("itsm.MST_SlaApplicability", "PolicyId", "itsm.MST_SlaPolicy");
            DropForeignKey("itsm.MST_SlaPolicyPauseStatus", "PolicyId", "itsm.MST_SlaPolicy");
            DropForeignKey("itsm.MST_SlaPolicyTarget", "PolicyId", "itsm.MST_SlaPolicy");
            DropForeignKey("itsm.MST_SlaPolicy", "CalendarId", "itsm.MST_SlaCalendar");
            DropForeignKey("itsm.MST_SlaCalendarHoliday", "CalendarVersionId", "itsm.MST_SlaCalendarVersion");
            DropForeignKey("itsm.MST_SlaBusinessHours", "CalendarVersionId", "itsm.MST_SlaCalendarVersion");
            DropForeignKey("itsm.MST_SlaCalendarVersion", "CalendarId", "itsm.MST_SlaCalendar");

            DropIndex("itsm.TicketSlaMonitorEvent", "IX_TicketSlaMonitorEvent_Company");
            DropIndex("itsm.TicketSlaMonitorEvent", "UX_TicketSlaMonitorEvent_Clock_Type");
            DropIndex("itsm.TicketSlaMonitorEvent", new[] { "ClockId" });
            DropIndex("itsm.TicketSlaClock", "IX_TicketSlaClock_MonitorPoll");
            DropIndex("itsm.TicketSlaClock", "IX_TicketSlaClock_Company");
            DropIndex("itsm.TicketSlaClock", "UX_TicketSlaClock_Ticket_Metric");
            DropIndex("itsm.TicketSlaClock", new[] { "SnapshotId" });
            DropIndex("itsm.TicketSlaClock", new[] { "TicketId" });
            Sql(@"
IF OBJECT_ID(N'itsm.CK_MST_SlaBusinessHours_OpenBeforeClose', N'C') IS NOT NULL
    ALTER TABLE itsm.MST_SlaBusinessHours DROP CONSTRAINT CK_MST_SlaBusinessHours_OpenBeforeClose;
");
            DropIndex("itsm.MST_SlaBusinessHours", "UX_MST_SlaBusinessHours_Ver_Day_Window");
            DropIndex("itsm.MST_SlaPolicySnapshot", "IX_MST_SlaPolicySnapshot_Company");
            DropIndex("itsm.MST_SlaPolicySnapshot", new[] { "CalendarVersionId" });
            DropIndex("itsm.MST_SlaPolicySnapshot", new[] { "PolicyId" });
            DropIndex("itsm.MST_SlaApplicability", "IX_MST_SlaApplicability_Company");
            DropIndex("itsm.MST_SlaApplicability", new[] { "PolicyId" });
            DropIndex("itsm.MST_SlaPolicyPauseStatus", "UX_MST_SlaPolicyPauseStatus_Pol_Status");
            DropIndex("itsm.MST_SlaPolicyPauseStatus", new[] { "PolicyId" });
            DropIndex("itsm.MST_SlaPolicyTarget", "UX_MST_SlaPolicyTarget_Pol_Metric");
            DropIndex("itsm.MST_SlaPolicyTarget", new[] { "PolicyId" });
            DropIndex("itsm.MST_SlaPolicy", "IX_MST_SlaPolicy_Company");
            DropIndex("itsm.MST_SlaPolicy", new[] { "CalendarId" });
            DropIndex("itsm.MST_SlaMetricDefinition", "UX_MST_SlaMetricDefinition_Co_Code");
            DropIndex("itsm.MST_SlaCalendarHoliday", "UX_MST_SlaCalendarHoliday_Ver_Date");
            DropIndex("itsm.MST_SlaCalendarHoliday", new[] { "CalendarVersionId" });
            DropIndex("itsm.MST_SlaBusinessHours", new[] { "CalendarVersionId" });
            DropIndex("itsm.MST_SlaCalendarVersion", "UX_MST_SlaCalendarVersion_Cal_Ver");
            DropIndex("itsm.MST_SlaCalendarVersion", new[] { "CalendarId" });
            DropIndex("itsm.MST_SlaCalendar", "IX_MST_SlaCalendar_Company");

            DropTable("itsm.TicketSlaMonitorEvent");
            DropTable("itsm.TicketSlaClock");
            DropTable("itsm.MST_SlaPolicySnapshot");
            DropTable("itsm.MST_SlaApplicability");
            DropTable("itsm.MST_SlaPolicyPauseStatus");
            DropTable("itsm.MST_SlaPolicyTarget");
            DropTable("itsm.MST_SlaPolicy");
            DropTable("itsm.MST_SlaMetricDefinition");
            DropTable("itsm.MST_SlaCalendarHoliday");
            DropTable("itsm.MST_SlaBusinessHours");
            DropTable("itsm.MST_SlaCalendarVersion");
            DropTable("itsm.MST_SlaCalendar");

            // Reverse SortOrder only when R7 added it (DF_R7_* present).
            // Dev path keeps pre-existing catalog SortOrder + DF_itsm_* intact.
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_Item_SortOrder', N'D') IS NOT NULL
BEGIN
    ALTER TABLE itsm.MST_Item DROP CONSTRAINT DF_R7_MST_Item_SortOrder;
    ALTER TABLE itsm.MST_Item DROP COLUMN SortOrder;
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_SubCategory_SortOrder', N'D') IS NOT NULL
BEGIN
    ALTER TABLE itsm.MST_SubCategory DROP CONSTRAINT DF_R7_MST_SubCategory_SortOrder;
    ALTER TABLE itsm.MST_SubCategory DROP COLUMN SortOrder;
END
");
            Sql(@"
IF OBJECT_ID(N'itsm.DF_R7_MST_Category_SortOrder', N'D') IS NOT NULL
BEGIN
    ALTER TABLE itsm.MST_Category DROP CONSTRAINT DF_R7_MST_Category_SortOrder;
    ALTER TABLE itsm.MST_Category DROP COLUMN SortOrder;
END
");
        }
    }
}
