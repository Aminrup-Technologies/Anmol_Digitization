// ========================================================================
// When: 2026-12-30
// What: Admin hint copy for Company IT Team membership versus dashboard roles.
// Why:  Membership grants Change Request eligibility only. Dashboard access
//       comes from assigned roles. Edit Employee is where those roles are saved.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Shared admin hint text. Pure copy and gates; no EF, no System.Web.
    /// </summary>
    public static class CompanyItTeamDashboardHint
    {
        public const string AdminPageHint =
            "Membership lets an active member of this company raise a Change Request. "
            + "Dashboard access comes from assigned roles. After adding a member, open "
            + "Edit Employee, check ITSM Agent on the Roles tab, then SAVE ROLES. "
            + "ITSM Agent already holds ITSM.Dashboard.View and ITSM.Queue.View. "
            + "Keep ITSM Admin for the ITSM administrator.";

        public const string AfterMemberSaved =
            "Member saved. Open Edit Employee for this person, check ITSM Agent on the Roles tab, then SAVE ROLES so they can open the ITSM Dashboard.";

        public const string AfterMemberActivated =
            "Member activated. Open Edit Employee for this person, check ITSM Agent on the Roles tab, then SAVE ROLES so they can open the ITSM Dashboard.";

        public static bool HoldsDashboardOpenPermission(string permissionKey)
        {
            return string.Equals(
                       permissionKey,
                       DashboardAccessRules.PermissionDashboardView,
                       StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                       permissionKey,
                       DashboardAccessRules.PermissionQueueView,
                       StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Hint for an active mapped member. Null when the employee is not mapped.
        /// </summary>
        public static string ForMappedEmployee(bool holdsAgentRole, bool dashboardAlreadyOpens)
        {
            if (holdsAgentRole)
            {
                return "This employee is an active Company IT Team member and already holds ITSM Agent. "
                    + "Confirm the Permissions tab lists ITSM.Dashboard.View.";
            }

            if (dashboardAlreadyOpens)
            {
                return "This employee is an active Company IT Team member. "
                    + "A current role already opens the ITSM Dashboard. "
                    + "Assign ITSM Agent on the Roles tab, then SAVE ROLES, if this person should also claim tickets.";
            }

            return "This employee is an active Company IT Team member. "
                + "Open the Roles tab, check ITSM Agent, then SAVE ROLES so they can open the ITSM Dashboard. "
                + "ITSM Agent already holds ITSM.Dashboard.View and ITSM.Queue.View.";
        }

        public static bool UseWarning(bool holdsAgentRole, bool dashboardAlreadyOpens)
        {
            return !holdsAgentRole && !dashboardAlreadyOpens;
        }
    }
}
