// ========================================================================
// When: 2026-12-08 (Gate 1 / M-2)
// What: Narrow DAL wrapper for ITSM_Agent RoleKey lookup against dbo.Role /
//       dbo.UserRole. These tables are not EF-mapped ITSM entities; the
//       production permission loader (BasePage) already joins them by
//       MST_UserMaster.Id → UserRole.UserId. Parameterized SqlQuery only —
//       no entity projections for standard ticket reads.
// Why:  Encapsulate the unmapped RBAC surface so BLL callers do not embed
//       raw SQL. Gate 1: RoleKey ITSM_Agent only (matches
//       ItsmAgentEligibilityRules.AgentRoleKey; ITSMAdmin alone does not
//       qualify).
// When: 2026-12-08 (Gate 1 review correction)
// What: EmployeeHoldsItsmAgentRole requires a validated companyId and
//       filters u.CompanyId so a role row on another company's employee
//       record cannot satisfy ticket-company eligibility.
// ========================================================================

using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.DAL
{
    /// <summary>
    /// Employee-scoped / company-scoped ITSM_Agent role presence. Fail closed
    /// on blank input or non-positive companyId. Role presence alone is not
    /// assignment eligibility — BLL must still call
    /// ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee for Active +
    /// same-company employee checks.
    /// </summary>
    internal static class ItsmAgentRoleLookup
    {
        /// <summary>Must stay equal to ItsmAgentEligibilityRules.AgentRoleKey.</summary>
        private const string ItsmAgentRoleKey = "ITSM_Agent";

        /// <summary>
        /// True when the employee holds RoleKey ITSM_Agent on a UserMaster row
        /// whose CompanyId equals <paramref name="companyId"/>. Blank code,
        /// non-positive company, or no matching row returns false.
        /// </summary>
        public static bool EmployeeHoldsItsmAgentRole(
            ItsmDbContext context,
            string employeeCode,
            int companyId)
        {
            if (context == null
                || string.IsNullOrWhiteSpace(employeeCode)
                || companyId <= 0)
            {
                return false;
            }

            var code = employeeCode.Trim();
            var matches = context.Database.SqlQuery<int>(
                "SELECT TOP 1 1 "
                + "FROM dbo.MST_UserMaster AS u "
                + "INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id "
                + "INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId "
                + "WHERE u.EmployeeCode = @p0 "
                + "AND r.RoleKey = @p1 "
                + "AND u.CompanyId = @p2",
                code,
                ItsmAgentRoleKey,
                companyId).ToList();
            return matches.Count > 0;
        }

        /// <summary>
        /// Distinct Active employee codes in the company that hold ITSM_Agent.
        /// Used by agent-path pickers and mapping stamps.
        /// </summary>
        public static List<string> LoadActiveItsmAgentEmployeeCodes(
            ItsmDbContext context,
            int companyId)
        {
            if (context == null || companyId <= 0)
            {
                return new List<string>();
            }

            return context.Database.SqlQuery<string>(
                "SELECT DISTINCT u.EmployeeCode "
                + "FROM dbo.MST_UserMaster AS u "
                + "INNER JOIN dbo.UserRole AS ur ON ur.UserId = u.Id "
                + "INNER JOIN dbo.Role AS r ON r.RoleId = ur.RoleId "
                + "WHERE u.CompanyId = @p0 "
                + "AND u.EmployeeStatus = N'Active' "
                + "AND r.RoleKey = @p1",
                companyId,
                ItsmAgentRoleKey).ToList();
        }
    }
}
