// ========================================================================
// When: 2026-12-05 (Phase E remediation)
// What: Pure company-scope predicate for active-agent picker rows.
// Why:  GetActiveAgents resolves tenant via ItsmTenantContext then filters;
//       tests assert the same inclusion rule without a database.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class ActiveAgentLookupRules
    {
        public static bool IncludeEmployee(
            int resolvedCompanyId,
            int? employeeCompanyId,
            string employeeStatus)
        {
            if (resolvedCompanyId <= 0)
            {
                return false;
            }

            if (!employeeCompanyId.HasValue
                || employeeCompanyId.Value != resolvedCompanyId)
            {
                return false;
            }

            return string.Equals(
                employeeStatus,
                "Active",
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
