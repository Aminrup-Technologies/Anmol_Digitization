// ========================================================================
// When: 2026-12-21
// What: Branch routing layer schema: Tickets.ServiceBranchId; company-wide
//       filter (BranchId IS NULL) on the six Phase E mapping indexes plus a
//       "_Branch" twin for each; itsm.MST_CompanyBranch,
//       itsm.MST_RoutingPolicyStep, itsm.MST_BranchRoutingApplicability.
// Why:  docs/itsm_branch_routing_layer_design.md §4. Neither LIVE nor UAT has
//       __MigrationHistory; the schema is DBA-owned and applied by the
//       companion script. This file records the same change for the model
//       and, like 202612171800000, is not compiled or executed by the build.
//       Do not Update-Database unless the environment is named and authorized.
//       Companion DBA scripts:
//       Database/Deployments/ITSM_BranchRoutingLayer_Schema_20261221.sql
//       Database/Deployments/ITSM_BranchRoutingLayer_Rollback_20261221.sql
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class BranchRoutingLayer : DbMigration
    {
        private static readonly string[][] MappingIndexes =
        {
            new[] { "MST_SupportMapping", "UIX_MST_SupportMapping_ActiveParent", "CategoryId",
                "IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL" },
            new[] { "MST_SupportMapping", "UIX_MST_SupportMapping_ActiveCategory", "CategoryId, SubCategoryId",
                "IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL" },
            new[] { "MST_SupportMapping", "UIX_MST_SupportMapping_ActiveItem", "CategoryId, SubCategoryId, ItemId",
                "IsActive = 1 AND ItemId IS NOT NULL" },
            new[] { "MST_SupportGroupMapping", "UIX_MST_SupportGroupMapping_ActiveParent", "CategoryId",
                "IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL" },
            new[] { "MST_SupportGroupMapping", "UIX_MST_SupportGroupMapping_ActiveCategory", "CategoryId, SubCategoryId",
                "IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL" },
            new[] { "MST_SupportGroupMapping", "UIX_MST_SupportGroupMapping_ActiveItem", "CategoryId, SubCategoryId, ItemId",
                "IsActive = 1 AND ItemId IS NOT NULL" }
        };

        public override void Up()
        {
            Sql(@"
IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
   OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
    RAISERROR (N'Active mappings carry a BranchId and would become branch-only. Resolve them first (decision D-1).', 16, 1);
");

            AddColumn("itsm.Tickets", "ServiceBranchId", c => c.Int());
            CreateIndex("itsm.Tickets", "ServiceBranchId");
            AddForeignKey("itsm.Tickets", "ServiceBranchId", "dbo.MST_Branch", "Id");

            foreach (var ix in MappingIndexes)
            {
                Sql("DROP INDEX " + ix[1] + " ON itsm." + ix[0] + ";");
                Sql("CREATE UNIQUE INDEX " + ix[1] + " ON itsm." + ix[0]
                    + " (CompanyId, " + ix[2] + ") WHERE " + ix[3] + " AND BranchId IS NULL;");
                Sql("CREATE UNIQUE INDEX " + ix[1] + "_Branch ON itsm." + ix[0]
                    + " (CompanyId, BranchId, " + ix[2] + ") WHERE " + ix[3] + " AND BranchId IS NOT NULL;");
            }

            CreateTable(
                "itsm.MST_CompanyBranch",
                c => new
                {
                    Id = c.Int(nullable: false, identity: true),
                    CompanyId = c.Int(nullable: false),
                    BranchId = c.Int(nullable: false),
                    IsActive = c.Boolean(nullable: false, defaultValue: true),
                    CreatedOn = c.DateTime(nullable: false),
                    CreatedByCode = c.String(maxLength: 50, unicode: false),
                    ModifiedOn = c.DateTime(),
                    ModifiedByCode = c.String(maxLength: 50, unicode: false)
                })
                .PrimaryKey(t => t.Id)
                .ForeignKey("dbo.MST_Branch", t => t.BranchId)
                .Index(t => new { t.CompanyId, t.BranchId }, unique: true, name: "UX_MST_CompanyBranch_Company_Branch");

            CreateTable(
                "itsm.MST_RoutingPolicyStep",
                c => new
                {
                    Id = c.Int(nullable: false, identity: true),
                    CompanyId = c.Int(nullable: false),
                    RequestTypeId = c.Int(),
                    StepOrder = c.Int(nullable: false),
                    Kind = c.String(nullable: false, maxLength: 10, unicode: false),
                    Scope = c.String(nullable: false, maxLength: 10, unicode: false),
                    Level = c.String(nullable: false, maxLength: 15, unicode: false),
                    IsActive = c.Boolean(nullable: false, defaultValue: true),
                    CreatedOn = c.DateTime(nullable: false),
                    CreatedByCode = c.String(maxLength: 50, unicode: false),
                    ModifiedOn = c.DateTime(),
                    ModifiedByCode = c.String(maxLength: 50, unicode: false)
                })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_RequestType", t => t.RequestTypeId)
                .Index(t => new { t.CompanyId, t.RequestTypeId, t.Kind, t.Scope, t.Level }, unique: true, name: "UX_MST_RoutingPolicyStep_Step")
                .Index(t => new { t.CompanyId, t.RequestTypeId, t.StepOrder }, unique: true, name: "UX_MST_RoutingPolicyStep_Order");

            Sql(@"
ALTER TABLE itsm.MST_RoutingPolicyStep ADD
    CONSTRAINT CK_MST_RoutingPolicyStep_StepOrder CHECK (StepOrder BETWEEN 1 AND 12),
    CONSTRAINT CK_MST_RoutingPolicyStep_Kind CHECK (Kind IN ('Agent', 'Group')),
    CONSTRAINT CK_MST_RoutingPolicyStep_Scope CHECK (Scope IN ('Branch', 'Company')),
    CONSTRAINT CK_MST_RoutingPolicyStep_Level CHECK ([Level] IN ('SubCategory', 'Category', 'Parent'));
");

            CreateTable(
                "itsm.MST_BranchRoutingApplicability",
                c => new
                {
                    Id = c.Int(nullable: false, identity: true),
                    CompanyId = c.Int(nullable: false),
                    RequestTypeId = c.Int(),
                    CategoryId = c.Int(nullable: false),
                    BranchRoutingApplies = c.Boolean(nullable: false),
                    CreatedOn = c.DateTime(nullable: false),
                    CreatedByCode = c.String(maxLength: 50, unicode: false),
                    ModifiedOn = c.DateTime(),
                    ModifiedByCode = c.String(maxLength: 50, unicode: false)
                })
                .PrimaryKey(t => t.Id)
                .ForeignKey("itsm.MST_RequestType", t => t.RequestTypeId)
                .ForeignKey("itsm.MST_Category", t => t.CategoryId)
                .Index(t => new { t.CompanyId, t.RequestTypeId, t.CategoryId }, unique: true, name: "UX_MST_BranchRoutingApplicability_Company_Type_Category");
        }

        public override void Down()
        {
            Sql(@"
IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
   OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE IsActive = 1 AND BranchId IS NOT NULL)
   OR EXISTS (SELECT 1 FROM itsm.Tickets WHERE ServiceBranchId IS NOT NULL)
    RAISERROR (N'Branch routing data exists; remove it deliberately before rolling back.', 16, 1);
");

            DropTable("itsm.MST_BranchRoutingApplicability");
            DropTable("itsm.MST_RoutingPolicyStep");
            DropTable("itsm.MST_CompanyBranch");

            foreach (var ix in MappingIndexes)
            {
                Sql("DROP INDEX " + ix[1] + "_Branch ON itsm." + ix[0] + ";");
                Sql("DROP INDEX " + ix[1] + " ON itsm." + ix[0] + ";");
                Sql("CREATE UNIQUE INDEX " + ix[1] + " ON itsm." + ix[0]
                    + " (CompanyId, " + ix[2] + ") WHERE " + ix[3] + ";");
            }

            DropForeignKey("itsm.Tickets", "ServiceBranchId", "dbo.MST_Branch");
            DropIndex("itsm.Tickets", new[] { "ServiceBranchId" });
            DropColumn("itsm.Tickets", "ServiceBranchId");
        }
    }
}
