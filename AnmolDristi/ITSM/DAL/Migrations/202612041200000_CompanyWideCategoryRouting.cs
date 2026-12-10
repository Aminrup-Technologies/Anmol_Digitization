// ========================================================================
// When: 2026-12-04
// What: Phase E company-wide category routing.
//       MST_SupportMapping: add CompanyId (nullable), CreatedByCode,
//       ModifiedByCode; BranchId becomes nullable.
//       MST_SupportGroup: add IsCompanyDefault (bit, default 0); BranchId
//       becomes nullable.
//       MST_SupportGroupMapping: add ItemId (nullable, FK to MST_Item),
//       CreatedByCode, ModifiedByCode; BranchId becomes nullable.
//       Filtered unique indexes: one active agent mapping per
//       (CompanyId, Category, SubCategory, Item) node, one active group
//       mapping per node (BranchId removed from the keys), and one active
//       company default group per company.
// Why:  Owner-confirmed company-wide routing. Branch leaves the routing
//       model; BranchId stays on old rows for history. This file is not
//       executed by the build. Do not Update-Database from an agent task.
//       Companion DBA script:
//       AnmolDristi/Database/itsm_company_wide_category_routing.sql
//       EF-vs-script deltas, by design:
//       - EF Up backfills SupportMapping.CompanyId from MST_UserMaster so the
//         entity (non-null int) can read every row, but leaves the column
//         NULLABLE. The DBA script finishes the backfill reconciliation,
//         deactivates the retired branch defaults, and sets NOT NULL.
//       - The DBA script takes backup tables first; EF does not.
//       Existing foreign keys and indexes on BranchId are found by column in
//       sys.* so the same migration works whether the tables were created by
//       EF (AddSupportGroups) or by itsm_r6_support_groups.sql.
//       Language level: C# 5 compatible.
// ========================================================================

namespace AnmolDristi.ITSM.DAL.Migrations
{
    using System.Data.Entity.Migrations;

    public partial class CompanyWideCategoryRouting : DbMigration
    {
        public override void Up()
        {
            // 1. New columns -------------------------------------------------
            AddColumn("itsm.MST_SupportMapping", "CompanyId", c => c.Int());
            AddColumn("itsm.MST_SupportMapping", "CreatedByCode", c => c.String(maxLength: 50));
            AddColumn("itsm.MST_SupportMapping", "ModifiedByCode", c => c.String(maxLength: 50));

            AddColumn("itsm.MST_SupportGroup", "IsCompanyDefault", c => c.Boolean(nullable: false, defaultValue: false));

            AddColumn("itsm.MST_SupportGroupMapping", "ItemId", c => c.Int());
            AddColumn("itsm.MST_SupportGroupMapping", "CreatedByCode", c => c.String(maxLength: 50));
            AddColumn("itsm.MST_SupportGroupMapping", "ModifiedByCode", c => c.String(maxLength: 50));

            CreateIndex("itsm.MST_SupportGroupMapping", "ItemId");
            AddForeignKey("itsm.MST_SupportGroupMapping", "ItemId", "itsm.MST_Item", "Id");

            // Idempotent, non-destructive: the agent's employee company. Rows
            // whose agent has no company stay NULL for the DBA reconciliation.
            Sql(@"
UPDATE m
SET m.CompanyId = u.CompanyId
FROM itsm.MST_SupportMapping AS m
INNER JOIN dbo.MST_UserMaster AS u ON u.EmployeeCode = m.SupportAgentCode
WHERE m.CompanyId IS NULL
  AND u.CompanyId IS NOT NULL;
");

            // 2. BranchId becomes nullable ----------------------------------
            // Drop the FK and every non-PK index that includes BranchId
            // (this also removes the old BranchId-keyed unique indexes),
            // alter, then recreate the FK and a plain BranchId index.
            Sql(DropBranchDependentsSql("itsm.MST_SupportMapping"));
            Sql(DropBranchDependentsSql("itsm.MST_SupportGroup"));
            Sql(DropBranchDependentsSql("itsm.MST_SupportGroupMapping"));

            AlterColumn("itsm.MST_SupportMapping", "BranchId", c => c.Int());
            AlterColumn("itsm.MST_SupportGroup", "BranchId", c => c.Int());
            AlterColumn("itsm.MST_SupportGroupMapping", "BranchId", c => c.Int());

            CreateIndex("itsm.MST_SupportMapping", "BranchId");
            CreateIndex("itsm.MST_SupportGroup", "BranchId");
            CreateIndex("itsm.MST_SupportGroupMapping", "BranchId");
            AddForeignKey("itsm.MST_SupportMapping", "BranchId", "dbo.MST_Branch", "Id");
            AddForeignKey("itsm.MST_SupportGroup", "BranchId", "dbo.MST_Branch", "Id");
            AddForeignKey("itsm.MST_SupportGroupMapping", "BranchId", "dbo.MST_Branch", "Id");

            // 3. Company-scoped lookup indexes -------------------------------
            CreateIndex("itsm.MST_SupportMapping", "CompanyId", name: "IX_MST_SupportMapping_Company");
            CreateIndex("itsm.MST_SupportGroup", "CompanyId", name: "IX_MST_SupportGroup_Company");
            CreateIndex("itsm.MST_SupportGroupMapping", "CompanyId", name: "IX_MST_SupportGroupMapping_Company");

            // 4. Filtered unique indexes ------------------------------------
            Sql(@"
CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveParent
ON itsm.MST_SupportMapping (CompanyId, CategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL AND CategoryId IS NOT NULL;

CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveCategory
ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL;

CREATE UNIQUE INDEX UIX_MST_SupportMapping_ActiveItem
ON itsm.MST_SupportMapping (CompanyId, CategoryId, SubCategoryId, ItemId)
WHERE IsActive = 1 AND ItemId IS NOT NULL;

CREATE UNIQUE INDEX UIX_MST_SupportGroup_OneActiveCompanyDefault
ON itsm.MST_SupportGroup (CompanyId)
WHERE IsActive = 1 AND IsCompanyDefault = 1;

CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent
ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NULL AND ItemId IS NULL;

CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory
ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NOT NULL AND ItemId IS NULL;

CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveItem
ON itsm.MST_SupportGroupMapping (CompanyId, CategoryId, SubCategoryId, ItemId)
WHERE IsActive = 1 AND ItemId IS NOT NULL;
");
        }

        public override void Down()
        {
            // Reverse 4: drop the Phase E unique indexes.
            Sql(@"
DROP INDEX UIX_MST_SupportGroupMapping_ActiveItem ON itsm.MST_SupportGroupMapping;
DROP INDEX UIX_MST_SupportGroupMapping_ActiveCategory ON itsm.MST_SupportGroupMapping;
DROP INDEX UIX_MST_SupportGroupMapping_ActiveParent ON itsm.MST_SupportGroupMapping;
DROP INDEX UIX_MST_SupportGroup_OneActiveCompanyDefault ON itsm.MST_SupportGroup;
DROP INDEX UIX_MST_SupportMapping_ActiveItem ON itsm.MST_SupportMapping;
DROP INDEX UIX_MST_SupportMapping_ActiveCategory ON itsm.MST_SupportMapping;
DROP INDEX UIX_MST_SupportMapping_ActiveParent ON itsm.MST_SupportMapping;
");

            // Reverse 3.
            DropIndex("itsm.MST_SupportGroupMapping", "IX_MST_SupportGroupMapping_Company");
            DropIndex("itsm.MST_SupportGroup", "IX_MST_SupportGroup_Company");
            DropIndex("itsm.MST_SupportMapping", "IX_MST_SupportMapping_Company");

            // Reverse 2: BranchId back to NOT NULL. Refuse if rows created
            // under Phase E have no branch; the data cannot be invented.
            Sql(@"
IF EXISTS (SELECT 1 FROM itsm.MST_SupportMapping WHERE BranchId IS NULL)
   OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroup WHERE BranchId IS NULL)
   OR EXISTS (SELECT 1 FROM itsm.MST_SupportGroupMapping WHERE BranchId IS NULL)
BEGIN
    RAISERROR (N'Cannot restore NOT NULL BranchId: rows with a NULL BranchId exist. Restore BranchId from the itsm._bak_* tables or delete those rows first.', 16, 1);
END
");
            Sql(DropBranchDependentsSql("itsm.MST_SupportMapping"));
            Sql(DropBranchDependentsSql("itsm.MST_SupportGroup"));
            Sql(DropBranchDependentsSql("itsm.MST_SupportGroupMapping"));

            AlterColumn("itsm.MST_SupportMapping", "BranchId", c => c.Int(nullable: false));
            AlterColumn("itsm.MST_SupportGroup", "BranchId", c => c.Int(nullable: false));
            AlterColumn("itsm.MST_SupportGroupMapping", "BranchId", c => c.Int(nullable: false));

            CreateIndex("itsm.MST_SupportMapping", "BranchId");
            CreateIndex("itsm.MST_SupportGroup", "BranchId");
            CreateIndex("itsm.MST_SupportGroupMapping", "BranchId");
            CreateIndex("itsm.MST_SupportGroup", new[] { "CompanyId", "BranchId" }, name: "IX_MST_SupportGroup_Company_Branch");
            CreateIndex("itsm.MST_SupportGroupMapping", new[] { "CompanyId", "BranchId" }, name: "IX_MST_SupportGroupMapping_Company_Branch");
            AddForeignKey("itsm.MST_SupportMapping", "BranchId", "dbo.MST_Branch", "Id");
            AddForeignKey("itsm.MST_SupportGroup", "BranchId", "dbo.MST_Branch", "Id");
            AddForeignKey("itsm.MST_SupportGroupMapping", "BranchId", "dbo.MST_Branch", "Id");

            // Restore the AddSupportGroups group-mapping unique indexes.
            Sql(@"
CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveParent
ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, CategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NULL;

CREATE UNIQUE INDEX UIX_MST_SupportGroupMapping_ActiveCategory
ON itsm.MST_SupportGroupMapping (CompanyId, BranchId, SubCategoryId)
WHERE IsActive = 1 AND SubCategoryId IS NOT NULL;
");

            // Reverse 1.
            DropForeignKey("itsm.MST_SupportGroupMapping", "ItemId", "itsm.MST_Item");
            DropIndex("itsm.MST_SupportGroupMapping", new[] { "ItemId" });

            DropColumn("itsm.MST_SupportGroupMapping", "ModifiedByCode");
            DropColumn("itsm.MST_SupportGroupMapping", "CreatedByCode");
            DropColumn("itsm.MST_SupportGroupMapping", "ItemId");

            DropColumn("itsm.MST_SupportGroup", "IsCompanyDefault");

            DropColumn("itsm.MST_SupportMapping", "ModifiedByCode");
            DropColumn("itsm.MST_SupportMapping", "CreatedByCode");
            DropColumn("itsm.MST_SupportMapping", "CompanyId");
        }

        // Drops the foreign key(s) and all non-primary-key indexes that include
        // BranchId on the table, whatever their names, so BranchId can be
        // altered. Safe to run when nothing matches.
        private static string DropBranchDependentsSql(string table)
        {
            return @"
DECLARE @sql NVARCHAR(MAX) = N'';

SELECT @sql = @sql
    + N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(fk.parent_object_id))
    + N'.' + QUOTENAME(OBJECT_NAME(fk.parent_object_id))
    + N' DROP CONSTRAINT ' + QUOTENAME(fk.name) + N';'
FROM sys.foreign_keys AS fk
INNER JOIN sys.foreign_key_columns AS fkc ON fkc.constraint_object_id = fk.object_id
INNER JOIN sys.columns AS col
    ON col.object_id = fkc.parent_object_id AND col.column_id = fkc.parent_column_id
WHERE fk.parent_object_id = OBJECT_ID(N'" + table + @"')
  AND col.name = N'BranchId';

SELECT @sql = @sql
    + N'DROP INDEX ' + QUOTENAME(ix.name)
    + N' ON ' + QUOTENAME(OBJECT_SCHEMA_NAME(ix.object_id))
    + N'.' + QUOTENAME(OBJECT_NAME(ix.object_id)) + N';'
FROM sys.indexes AS ix
WHERE ix.object_id = OBJECT_ID(N'" + table + @"')
  AND ix.is_primary_key = 0
  AND ix.is_unique_constraint = 0
  AND ix.type > 0
  AND EXISTS (
      SELECT 1
      FROM sys.index_columns AS ic
      INNER JOIN sys.columns AS col
          ON col.object_id = ic.object_id AND col.column_id = ic.column_id
      WHERE ic.object_id = ix.object_id
        AND ic.index_id = ix.index_id
        AND col.name = N'BranchId');

IF LEN(@sql) > 0
    EXEC sys.sp_executesql @sql;
";
        }
    }
}
