// ========================================================================
// When: 2026-12-29
// What: Pure dashboard org-scope selection: Self, full reportee tree
//       including the actor, same company+RegionId, same company+DepartmentId.
// Why: Cycle cut, Edit Employee depth/row caps, and empty RegionId or
//      DepartmentId must yield an empty scope rather than another org's data.
//      Inactive reportees stay in the tree and are flagged by the caller.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class DashboardEmployeeRow
    {
        public string EmployeeCode { get; set; }

        public string EmployeeName { get; set; }

        public string EmployeeStatus { get; set; }

        public int? CompanyId { get; set; }

        public string ReportingManagerCode { get; set; }

        public int? RegionId { get; set; }

        public int? DepartmentId { get; set; }

        public bool IsActive
        {
            get
            {
                return string.Equals(
                    EmployeeStatus == null ? null : EmployeeStatus.Trim(),
                    "Active",
                    StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    /// <summary>
    /// Pure org-scope selection over already-loaded employee rows. No EF.
    /// </summary>
    public static class DashboardScopeRules
    {
        /// <summary>Matches EditEmployee.aspx.cs OrgMaxDepth.</summary>
        public const int OrgMaxDepth = 6;

        /// <summary>Matches EditEmployee.aspx.cs OrgMaxRows.</summary>
        public const int OrgMaxRows = 600;

        public static bool HasSameCompanyReportee(
            string actorCode,
            int companyId,
            IEnumerable<DashboardEmployeeRow> employees)
        {
            var actor = NormalizeCode(actorCode);
            if (actor == null || companyId <= 0 || employees == null)
            {
                return false;
            }

            foreach (var row in employees)
            {
                if (row == null || !SameCompany(row, companyId))
                {
                    continue;
                }

                var code = NormalizeCode(row.EmployeeCode);
                if (code == null || string.Equals(code, actor, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var manager = NormalizeCode(row.ReportingManagerCode);
                if (manager != null && string.Equals(manager, actor, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public static List<DashboardEmployeeRow> SelectScope(
            string scope,
            string actorCode,
            int companyId,
            IEnumerable<DashboardEmployeeRow> employees)
        {
            var empty = new List<DashboardEmployeeRow>();
            var actor = NormalizeCode(actorCode);
            if (actor == null || companyId <= 0)
            {
                return empty;
            }

            var companyRows = (employees ?? Enumerable.Empty<DashboardEmployeeRow>())
                .Where(r => r != null && SameCompany(r, companyId) && NormalizeCode(r.EmployeeCode) != null)
                .ToList();

            var actorRow = FindByCode(companyRows, actor);
            var normalized = DashboardAccessRules.NormalizeScope(scope);
            if (normalized == null)
            {
                normalized = DashboardAccessRules.ScopeSelf;
            }

            if (string.Equals(normalized, DashboardAccessRules.ScopeSelf, StringComparison.OrdinalIgnoreCase))
            {
                if (actorRow != null)
                {
                    empty.Add(Clone(actorRow));
                }

                return empty;
            }

            if (string.Equals(normalized, DashboardAccessRules.ScopeReportee, StringComparison.OrdinalIgnoreCase))
            {
                return SelectReporteeTree(actor, actorRow, companyRows);
            }

            if (string.Equals(normalized, DashboardAccessRules.ScopeRegion, StringComparison.OrdinalIgnoreCase))
            {
                return SelectByRegion(actorRow, companyRows);
            }

            if (string.Equals(normalized, DashboardAccessRules.ScopeDepartment, StringComparison.OrdinalIgnoreCase))
            {
                return SelectByDepartment(actorRow, companyRows);
            }

            if (actorRow != null)
            {
                empty.Add(Clone(actorRow));
            }

            return empty;
        }

        private static List<DashboardEmployeeRow> SelectReporteeTree(
            string actor,
            DashboardEmployeeRow actorRow,
            List<DashboardEmployeeRow> companyRows)
        {
            var result = new List<DashboardEmployeeRow>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (actorRow != null)
            {
                result.Add(Clone(actorRow));
            }

            visited.Add(actor);

            var byManager = new Dictionary<string, List<DashboardEmployeeRow>>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in companyRows)
            {
                var manager = NormalizeCode(row.ReportingManagerCode);
                var code = NormalizeCode(row.EmployeeCode);
                if (manager == null || code == null)
                {
                    continue;
                }

                List<DashboardEmployeeRow> list;
                if (!byManager.TryGetValue(manager, out list))
                {
                    list = new List<DashboardEmployeeRow>();
                    byManager[manager] = list;
                }

                list.Add(row);
            }

            var queue = new Queue<Tuple<string, int>>();
            queue.Enqueue(Tuple.Create(actor, 0));
            var descendantCount = 0;

            while (queue.Count > 0 && descendantCount < OrgMaxRows)
            {
                var current = queue.Dequeue();
                var managerCode = current.Item1;
                var depth = current.Item2;
                if (depth >= OrgMaxDepth)
                {
                    continue;
                }

                List<DashboardEmployeeRow> children;
                if (!byManager.TryGetValue(managerCode, out children))
                {
                    continue;
                }

                foreach (var child in children.OrderBy(c => c.EmployeeName).ThenBy(c => c.EmployeeCode))
                {
                    var code = NormalizeCode(child.EmployeeCode);
                    if (code == null || !visited.Add(code))
                    {
                        continue;
                    }

                    result.Add(Clone(child));
                    descendantCount++;
                    if (descendantCount >= OrgMaxRows)
                    {
                        break;
                    }

                    queue.Enqueue(Tuple.Create(code, depth + 1));
                }
            }

            return result;
        }

        private static List<DashboardEmployeeRow> SelectByRegion(
            DashboardEmployeeRow actorRow,
            List<DashboardEmployeeRow> companyRows)
        {
            var result = new List<DashboardEmployeeRow>();
            if (actorRow == null || !actorRow.RegionId.HasValue)
            {
                return result;
            }

            var regionId = actorRow.RegionId.Value;
            foreach (var row in companyRows
                .Where(r => r.RegionId.HasValue && r.RegionId.Value == regionId)
                .OrderBy(r => r.EmployeeName)
                .ThenBy(r => r.EmployeeCode))
            {
                result.Add(Clone(row));
            }

            return result;
        }

        private static List<DashboardEmployeeRow> SelectByDepartment(
            DashboardEmployeeRow actorRow,
            List<DashboardEmployeeRow> companyRows)
        {
            var result = new List<DashboardEmployeeRow>();
            if (actorRow == null || !actorRow.DepartmentId.HasValue)
            {
                return result;
            }

            var departmentId = actorRow.DepartmentId.Value;
            foreach (var row in companyRows
                .Where(r => r.DepartmentId.HasValue && r.DepartmentId.Value == departmentId)
                .OrderBy(r => r.EmployeeName)
                .ThenBy(r => r.EmployeeCode))
            {
                result.Add(Clone(row));
            }

            return result;
        }

        private static DashboardEmployeeRow FindByCode(List<DashboardEmployeeRow> rows, string code)
        {
            return rows.FirstOrDefault(r =>
                string.Equals(NormalizeCode(r.EmployeeCode), code, StringComparison.OrdinalIgnoreCase));
        }

        private static bool SameCompany(DashboardEmployeeRow row, int companyId)
        {
            return row.CompanyId.HasValue && row.CompanyId.Value == companyId;
        }

        private static string NormalizeCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        }

        private static DashboardEmployeeRow Clone(DashboardEmployeeRow row)
        {
            return new DashboardEmployeeRow
            {
                EmployeeCode = row.EmployeeCode,
                EmployeeName = row.EmployeeName,
                EmployeeStatus = row.EmployeeStatus,
                CompanyId = row.CompanyId,
                ReportingManagerCode = row.ReportingManagerCode,
                RegionId = row.RegionId,
                DepartmentId = row.DepartmentId
            };
        }
    }
}
