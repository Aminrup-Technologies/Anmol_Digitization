// ========================================================================
// When: 2026-12-08
// What: Decision A — pure ITSM Agent assignment eligibility for agent-routed
//       tickets. RoleKey ITSM_Agent only (Gate 1 FreeBuff: ITSMAdmin alone
//       does not qualify; both roles qualify through ITSM_Agent).
// Why:  Agent-path assignment must not accept any Active company employee;
//       Active master status alone is insufficient. Fail closed when the
//       role capability is unknown or false.
// When: 2026-12-08 (Gate 1)
// What: IsEligibleAgentPathAssignee is the single pure predicate for
//       Active + same company + ITSM_Agent role presence. Callers must not
//       treat role presence alone as sufficient.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Pure Decision A / Gate 1 predicates — no EF, no System.Web.
    /// </summary>
    public static class ItsmAgentEligibilityRules
    {
        /// <summary>Established agent RoleKey from itsm_role_permissions.sql.</summary>
        public const string AgentRoleKey = "ITSM_Agent";

        public const string TargetMustBeItsmAgentMessage =
            "Target must be an eligible ITSM Agent.";

        /// <summary>
        /// True only for RoleKey ITSM_Agent. ITSMAdmin alone fails closed.
        /// An employee with both roles qualifies when this key is present.
        /// </summary>
        public static bool RoleKeyGrantsAgentAssignment(string roleKey)
        {
            if (string.IsNullOrWhiteSpace(roleKey))
            {
                return false;
            }

            return string.Equals(
                roleKey.Trim(),
                AgentRoleKey,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Centralized agent-path assignee predicate: Active employee of the
        /// ticket company AND holds ITSM_Agent (holdsItsmAgentRole). Role
        /// presence alone is never enough — Active and company must pass
        /// <see cref="SupportGroupRules.IsActiveEmployeeOfCompany"/>.
        /// </summary>
        public static bool IsEligibleAgentPathAssignee(
            EmployeeAuthRow employee,
            string employeeCode,
            int ticketCompanyId,
            bool holdsItsmAgentRole)
        {
            if (!holdsItsmAgentRole)
            {
                return false;
            }

            return SupportGroupRules.IsActiveEmployeeOfCompany(
                employee, employeeCode, ticketCompanyId);
        }
    }
}
