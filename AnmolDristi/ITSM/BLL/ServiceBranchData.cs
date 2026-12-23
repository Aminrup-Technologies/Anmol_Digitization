// ========================================================================
// When: 2026-12-21
// What: Database reads for the branch routing layer: a company's enrolled
//       service branches, an employee's home branch, and branch display text.
// Why:  docs/itsm_branch_routing_layer_design.md §3.1, §3.2, §3.4.
//       MST_UserMaster.BranchId holds the legacy MST_Branch.Branch_ID, not
//       MST_Branch.Id, so the home branch is resolved through Branch_ID, the
//       same resolution ticket creation uses for Tickets.BranchId. The
//       UserMaster.Branch navigation keys on Id and must not be used here.
// ========================================================================

using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal static class ServiceBranchData
    {
        /// <summary>Active enrolled branches (MST_Branch.Id) of the company.</summary>
        public static List<int> LoadEnrolledBranchIds(ItsmDbContext context, int companyId)
        {
            if (context == null || companyId <= 0)
            {
                return new List<int>();
            }

            return context.CompanyBranches
                .AsNoTracking()
                .Where(cb => cb.CompanyId == companyId && cb.IsActive)
                .Select(cb => cb.BranchId)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// The employee's home branch as MST_Branch.Id, or null when the
        /// employee or the branch cannot be resolved.
        /// </summary>
        public static int? ResolveHomeBranchId(ItsmDbContext context, string employeeCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null)
            {
                return null;
            }

            var legacy = context.UserMasters
                .AsNoTracking()
                .Where(u => u.EmployeeCode == code)
                .Select(u => u.BranchId)
                .Take(2)
                .ToList();
            if (legacy.Count != 1)
            {
                return null;
            }

            var legacyBranchId = legacy[0];
            return context.Branches
                .AsNoTracking()
                .Where(b => b.Branch_ID == legacyBranchId)
                .OrderBy(b => b.Id)
                .Select(b => (int?)b.Id)
                .FirstOrDefault();
        }

        /// <summary>Legacy Branch_ID → MST_Branch.Id for each value that resolves.</summary>
        public static Dictionary<int, int> ResolveBranchIds(
            ItsmDbContext context,
            IEnumerable<int> legacyBranchIds)
        {
            var keys = (legacyBranchIds ?? Enumerable.Empty<int>()).Distinct().ToList();
            if (context == null || keys.Count == 0)
            {
                return new Dictionary<int, int>();
            }

            return context.Branches
                .AsNoTracking()
                .Where(b => keys.Contains(b.Branch_ID))
                .Select(b => new { b.Branch_ID, b.Id })
                .ToList()
                .GroupBy(b => b.Branch_ID)
                .ToDictionary(g => g.Key, g => g.Min(b => b.Id));
        }

        /// <summary>"Description (Id)" for audit rows; "None" for no branch.</summary>
        public static string BranchText(ItsmDbContext context, int? branchId)
        {
            if (!branchId.HasValue)
            {
                return "None";
            }

            var id = branchId.Value;
            var name = context == null
                ? null
                : context.Branches
                    .AsNoTracking()
                    .Where(b => b.Id == id)
                    .Select(b => b.Branch_Description)
                    .FirstOrDefault();
            var text = string.IsNullOrWhiteSpace(name)
                ? "Branch " + id
                : name.Trim() + " (" + id + ")";
            return text.Length > 200 ? text.Substring(0, 200) : text;
        }
    }
}
