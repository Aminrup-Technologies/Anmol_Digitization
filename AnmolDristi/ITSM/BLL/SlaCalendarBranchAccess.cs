// ========================================================================
// When: 2026-12-30
// What: Read/write itsm.MST_SlaCalendar.BranchId after the column exists.
// Why:  EF maps SlaCalendar without BranchId so ticket bind and SLA admin
//       keep working until the deployment script is run. Parameterized SQL
//       only. No System.Web. C# 5 compatible.
// ========================================================================

using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal sealed class SlaCalendarBranchRow
    {
        public int Id { get; set; }

        public int? BranchId { get; set; }
    }

    internal static class SlaCalendarBranchAccess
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
                    "SELECT CASE WHEN COL_LENGTH(N'itsm.MST_SlaCalendar', N'BranchId') "
                    + "IS NOT NULL THEN 1 ELSE 0 END").FirstOrDefault() == 1;
            }
            catch
            {
                return false;
            }

            return _installed;
        }

        public static Dictionary<int, int?> LoadBranchIds(ItsmDbContext context, int companyId)
        {
            var map = new Dictionary<int, int?>();
            if (context == null || companyId <= 0 || !IsInstalled(context))
            {
                return map;
            }

            var rows = context.Database.SqlQuery<SlaCalendarBranchRow>(
                "SELECT Id, BranchId FROM itsm.MST_SlaCalendar WHERE CompanyId = @p0",
                companyId).ToList();
            foreach (var row in rows)
            {
                map[row.Id] = row.BranchId;
            }

            return map;
        }

        public static int? GetBranchId(ItsmDbContext context, int calendarId)
        {
            if (context == null || calendarId <= 0 || !IsInstalled(context))
            {
                return null;
            }

            return context.Database.SqlQuery<int?>(
                "SELECT BranchId FROM itsm.MST_SlaCalendar WHERE Id = @p0",
                calendarId).FirstOrDefault();
        }

        public static void SetBranchId(ItsmDbContext context, int calendarId, int companyId, int? branchId)
        {
            if (context == null || calendarId <= 0 || companyId <= 0 || !IsInstalled(context))
            {
                return;
            }

            if (branchId.HasValue)
            {
                context.Database.ExecuteSqlCommand(
                    "UPDATE itsm.MST_SlaCalendar SET BranchId = @p0 WHERE Id = @p1 AND CompanyId = @p2",
                    branchId.Value,
                    calendarId,
                    companyId);
            }
            else
            {
                context.Database.ExecuteSqlCommand(
                    "UPDATE itsm.MST_SlaCalendar SET BranchId = NULL WHERE Id = @p0 AND CompanyId = @p1",
                    calendarId,
                    companyId);
            }
        }

        public static int? FindActiveCalendarId(ItsmDbContext context, int companyId, int branchId)
        {
            if (context == null || companyId <= 0 || branchId <= 0 || !IsInstalled(context))
            {
                return null;
            }

            return context.Database.SqlQuery<int?>(
                "SELECT TOP 1 Id FROM itsm.MST_SlaCalendar "
                + "WHERE CompanyId = @p0 AND BranchId = @p1 AND IsActive = 1 "
                + "ORDER BY Id",
                companyId,
                branchId).FirstOrDefault();
        }

        public static int CountEnrolledBranchesMissingCalendar(ItsmDbContext context, int companyId)
        {
            if (context == null || companyId <= 0 || !IsInstalled(context))
            {
                return 0;
            }

            return context.Database.SqlQuery<int>(
                "SELECT COUNT(*) FROM itsm.MST_CompanyBranch cb "
                + "WHERE cb.CompanyId = @p0 AND cb.IsActive = 1 "
                + "AND NOT EXISTS ("
                + "SELECT 1 FROM itsm.MST_SlaCalendar c "
                + "WHERE c.CompanyId = cb.CompanyId AND c.BranchId = cb.BranchId AND c.IsActive = 1)",
                companyId).FirstOrDefault();
        }
    }
}
