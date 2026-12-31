// ========================================================================
// When: 2026-12-31
// What: Read/write itsm.MST_SupportMapping.AllowOtherHomeBranch and
//       OtherHomeBranchReason after those columns exist.
// Why:  EF maps SupportMapping without the override columns so Category
//       Config and ticket create keep working until the deployment
//       script is run. Parameterized SQL only. No System.Web. C# 5.
// ========================================================================

using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal sealed class SupportMappingHomeBranchOverrideRow
    {
        public int Id { get; set; }

        public bool AllowOtherHomeBranch { get; set; }

        public string OtherHomeBranchReason { get; set; }
    }

    internal static class SupportMappingHomeBranchOverrideAccess
    {
        private static bool _installed;

        public static bool IsInstalled(ItsmDbContext context)
        {
            if (context == null)
            {
                return false;
            }

            if (_installed)
            {
                return true;
            }

            try
            {
                _installed = context.Database.SqlQuery<int>(
                    "SELECT CASE WHEN COL_LENGTH(N'itsm.MST_SupportMapping', N'AllowOtherHomeBranch') "
                    + "IS NOT NULL AND COL_LENGTH(N'itsm.MST_SupportMapping', N'OtherHomeBranchReason') "
                    + "IS NOT NULL THEN 1 ELSE 0 END").FirstOrDefault() == 1;
            }
            catch
            {
                return false;
            }

            return _installed;
        }

        public static Dictionary<int, SupportMappingHomeBranchOverrideRow> LoadByCompany(
            ItsmDbContext context,
            int companyId)
        {
            var map = new Dictionary<int, SupportMappingHomeBranchOverrideRow>();
            if (context == null || companyId <= 0 || !IsInstalled(context))
            {
                return map;
            }

            var rows = context.Database.SqlQuery<SupportMappingHomeBranchOverrideRow>(
                "SELECT Id, AllowOtherHomeBranch, OtherHomeBranchReason "
                + "FROM itsm.MST_SupportMapping WHERE CompanyId = @p0",
                companyId).ToList();
            foreach (var row in rows)
            {
                map[row.Id] = row;
            }

            return map;
        }

        public static void Save(
            ItsmDbContext context,
            int mappingId,
            int companyId,
            bool allowOtherHomeBranch,
            string reason)
        {
            if (context == null || mappingId <= 0 || companyId <= 0 || !IsInstalled(context))
            {
                return;
            }

            if (allowOtherHomeBranch)
            {
                context.Database.ExecuteSqlCommand(
                    "UPDATE itsm.MST_SupportMapping "
                    + "SET AllowOtherHomeBranch = 1, OtherHomeBranchReason = @p0 "
                    + "WHERE Id = @p1 AND CompanyId = @p2",
                    reason,
                    mappingId,
                    companyId);
            }
            else
            {
                context.Database.ExecuteSqlCommand(
                    "UPDATE itsm.MST_SupportMapping "
                    + "SET AllowOtherHomeBranch = 0, OtherHomeBranchReason = NULL "
                    + "WHERE Id = @p0 AND CompanyId = @p1",
                    mappingId,
                    companyId);
            }
        }
    }
}
