// ========================================================================
// When: 2026-12-31
// What: When IT HOD hands a company-default group ticket to a Team Leader
//       who has team members, that leader's group becomes the working
//       group. Team members may take ownership from the leader or
//       reassign inside that team.
// Why:  Reassignment previously stayed inside IT HOD Group, so the
//       leader's own team was not offered.
// Language: C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// One active group a Team Leader leads, with the count of active
    /// same-company members (including the leader).
    /// </summary>
    public sealed class TeamLeaderGroupRow
    {
        public int SupportGroupId { get; set; }
        public int CompanyId { get; set; }
        public bool GroupIsActive { get; set; }
        public bool IsCompanyDefault { get; set; }
        public string TeamLeaderCode { get; set; }
        public int ActiveMemberCount { get; set; }
    }

    /// <summary>
    /// Pure HOD-to-Team-Leader handoff predicates. No EF, no System.Web.
    /// </summary>
    public static class HodTeamLeaderHandoffRules
    {
        public const int MinimumTeamMemberCount = 2;

        public static bool HasTeamMembers(int activeMemberCount)
        {
            return activeMemberCount >= MinimumTeamMemberCount;
        }

        /// <summary>
        /// Working group for authorization and pickers. A company-default
        /// ticket assigned to a Team Leader of exactly one other group that
        /// has team members is worked by that leader's group. Any other
        /// case keeps the stored SupportGroupId.
        /// </summary>
        public static int? ResolveWorkingGroupId(
            int? storedSupportGroupId,
            bool storedGroupIsCompanyDefault,
            string assigneeCode,
            IEnumerable<TeamLeaderGroupRow> assigneeLedGroups,
            int ticketCompanyId)
        {
            int ledGroupId;
            if (storedSupportGroupId.HasValue
                && storedGroupIsCompanyDefault
                && TryResolveUniqueLedTeamGroup(
                    assigneeCode, assigneeLedGroups, ticketCompanyId, storedSupportGroupId.Value, out ledGroupId))
            {
                return ledGroupId;
            }

            return storedSupportGroupId;
        }

        /// <summary>
        /// True when IT HOD may hand the ticket to this Team Leader and the
        /// ticket should move onto the leader's group.
        /// </summary>
        public static bool IsHodHandoffTarget(
            bool ticketIsOnCompanyDefaultGroup,
            bool actorIsCompanyDefaultMember,
            string targetCode,
            IEnumerable<TeamLeaderGroupRow> targetLedGroups,
            int ticketCompanyId,
            int companyDefaultGroupId,
            out int teamGroupId)
        {
            teamGroupId = 0;
            if (!ticketIsOnCompanyDefaultGroup || !actorIsCompanyDefaultMember)
            {
                return false;
            }

            return TryResolveUniqueLedTeamGroup(
                targetCode,
                targetLedGroups,
                ticketCompanyId,
                companyDefaultGroupId,
                out teamGroupId);
        }

        /// <summary>
        /// A team member may take a ticket that is currently assigned to
        /// that same group's Team Leader.
        /// </summary>
        public static bool CanTakeOwnershipFromTeamLeader(
            IEnumerable<GroupMemberRow> members,
            int workingGroupId,
            int ticketCompanyId,
            string currentAssigneeCode,
            string actorCode,
            EmployeeAuthRow actor)
        {
            if (workingGroupId <= 0
                || string.IsNullOrWhiteSpace(currentAssigneeCode)
                || !SupportGroupRules.IsActiveEmployeeOfCompany(actor, actorCode, ticketCompanyId))
            {
                return false;
            }

            if (SupportGroupRules.NormalizeEmployeeCode(currentAssigneeCode) == null
                || string.Equals(
                    SupportGroupRules.NormalizeEmployeeCode(currentAssigneeCode),
                    SupportGroupRules.NormalizeEmployeeCode(actorCode),
                    StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return SupportGroupRules.IsActiveGroupMember(
                    members, workingGroupId, actorCode, ticketCompanyId)
                && SupportGroupRules.IsActiveTeamLeader(
                    members, workingGroupId, currentAssigneeCode, ticketCompanyId);
        }

        public static bool TryResolveUniqueLedTeamGroup(
            string employeeCode,
            IEnumerable<TeamLeaderGroupRow> ledGroups,
            int ticketCompanyId,
            int excludeGroupId,
            out int teamGroupId)
        {
            teamGroupId = 0;
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (code == null || ticketCompanyId <= 0 || ledGroups == null)
            {
                return false;
            }

            var matches = ledGroups
                .Where(g => g != null
                    && g.GroupIsActive
                    && g.CompanyId == ticketCompanyId
                    && g.SupportGroupId != excludeGroupId
                    && !g.IsCompanyDefault
                    && HasTeamMembers(g.ActiveMemberCount)
                    && string.Equals(
                        SupportGroupRules.NormalizeEmployeeCode(g.TeamLeaderCode),
                        code,
                        StringComparison.OrdinalIgnoreCase))
                .Select(g => g.SupportGroupId)
                .Distinct()
                .ToList();

            if (matches.Count != 1)
            {
                return false;
            }

            teamGroupId = matches[0];
            return teamGroupId > 0;
        }
    }
}
