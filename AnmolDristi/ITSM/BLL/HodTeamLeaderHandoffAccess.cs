// ========================================================================
// When: 2026-12-31
// What: EF reads for the HOD-to-Team-Leader handoff. Working group,
//       company-default membership, and Team Leader lists stay in one
//       place so Ticket Detail, reassignment, and the team queue agree.
// Why:  SupportGroupId on an in-flight HOD ticket may still be the
//       company default until the next take-ownership or reassignment.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal static class HodTeamLeaderHandoffAccess
    {
        public static int? ResolveWorkingGroupId(
            ItsmDbContext context,
            int? storedSupportGroupId,
            string assigneeCode,
            int ticketCompanyId)
        {
            if (context == null || ticketCompanyId <= 0)
            {
                return storedSupportGroupId;
            }

            var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(context, ticketCompanyId);
            var storedIsDefault = storedSupportGroupId.HasValue
                && defaultGroupId.HasValue
                && storedSupportGroupId.Value == defaultGroupId.Value;
            var led = string.IsNullOrWhiteSpace(assigneeCode)
                ? new List<TeamLeaderGroupRow>()
                : LoadLedGroups(context, assigneeCode, ticketCompanyId);

            return HodTeamLeaderHandoffRules.ResolveWorkingGroupId(
                storedSupportGroupId,
                storedIsDefault,
                assigneeCode,
                led,
                ticketCompanyId);
        }

        public static bool IsCompanyDefaultGroup(
            ItsmDbContext context,
            int? supportGroupId,
            int ticketCompanyId)
        {
            if (!supportGroupId.HasValue || context == null || ticketCompanyId <= 0)
            {
                return false;
            }

            var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(context, ticketCompanyId);
            return defaultGroupId.HasValue && defaultGroupId.Value == supportGroupId.Value;
        }

        public static bool IsCompanyDefaultMember(
            ItsmDbContext context,
            string actorCode,
            int ticketCompanyId)
        {
            var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(context, ticketCompanyId);
            if (!defaultGroupId.HasValue)
            {
                return false;
            }

            return ItsmTicketAccess.IsActiveGroupMember(
                context, defaultGroupId.Value, actorCode, ticketCompanyId);
        }

        public static List<TeamLeaderGroupRow> LoadLedGroups(
            ItsmDbContext context,
            string employeeCode,
            int ticketCompanyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            var rows = new List<TeamLeaderGroupRow>();
            if (context == null || code == null || ticketCompanyId <= 0)
            {
                return rows;
            }

            var ledGroupIds = context.SupportGroupMembers.AsNoTracking()
                .Where(m => m.EmployeeCode == code
                    && m.IsTeamLeader
                    && m.IsActive
                    && m.SupportGroup != null
                    && m.SupportGroup.IsActive
                    && m.SupportGroup.CompanyId == ticketCompanyId)
                .Select(m => m.SupportGroupId)
                .Distinct()
                .ToList();
            if (ledGroupIds.Count == 0)
            {
                return rows;
            }

            return LoadGroupSummaries(context, ledGroupIds, ticketCompanyId);
        }

        public static List<AgentLookupDto> ListHandoffTeamLeaders(
            ItsmDbContext context,
            int ticketCompanyId)
        {
            var result = new List<AgentLookupDto>();
            if (context == null || ticketCompanyId <= 0)
            {
                return result;
            }

            var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(context, ticketCompanyId);
            var summaries = LoadAllActiveGroupSummaries(context, ticketCompanyId);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < summaries.Count; i++)
            {
                var row = summaries[i];
                int teamGroupId;
                if (!HodTeamLeaderHandoffRules.TryResolveUniqueLedTeamGroup(
                    row.TeamLeaderCode,
                    summaries,
                    ticketCompanyId,
                    defaultGroupId.HasValue ? defaultGroupId.Value : 0,
                    out teamGroupId))
                {
                    continue;
                }

                var code = SupportGroupRules.NormalizeEmployeeCode(row.TeamLeaderCode);
                if (code == null || !seen.Add(code))
                {
                    continue;
                }

                var name = context.UserMasters.AsNoTracking()
                    .Where(u => u.EmployeeCode == code)
                    .Select(u => u.EmployeeName)
                    .FirstOrDefault();
                result.Add(new AgentLookupDto
                {
                    EmployeeCode = code,
                    EmployeeName = string.IsNullOrWhiteSpace(name) ? code : name
                });
            }

            return result.OrderBy(r => r.EmployeeName).ToList();
        }

        public static List<string> LoadTeamLeaderCodesForActorGroups(
            ItsmDbContext context,
            string actorCode,
            int ticketCompanyId)
        {
            var codes = new List<string>();
            var actor = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (context == null || actor == null || ticketCompanyId <= 0)
            {
                return codes;
            }

            var groupIds = context.SupportGroupMembers.AsNoTracking()
                .Where(m => m.EmployeeCode == actor
                    && m.IsActive
                    && m.SupportGroup != null
                    && m.SupportGroup.IsActive
                    && !m.SupportGroup.IsCompanyDefault
                    && m.SupportGroup.CompanyId == ticketCompanyId)
                .Select(m => m.SupportGroupId)
                .Distinct()
                .ToList();
            if (groupIds.Count == 0)
            {
                return codes;
            }

            return context.SupportGroupMembers.AsNoTracking()
                .Where(m => groupIds.Contains(m.SupportGroupId)
                    && m.IsTeamLeader
                    && m.IsActive
                    && m.Employee != null
                    && m.Employee.EmployeeStatus == "Active"
                    && m.Employee.CompanyId == ticketCompanyId)
                .Select(m => m.EmployeeCode)
                .Distinct()
                .ToList();
        }

        public static string GroupName(ItsmDbContext context, int? supportGroupId)
        {
            if (context == null || !supportGroupId.HasValue)
            {
                return "No support group";
            }

            var name = context.SupportGroups.AsNoTracking()
                .Where(g => g.Id == supportGroupId.Value)
                .Select(g => g.Name)
                .FirstOrDefault();
            return string.IsNullOrWhiteSpace(name) ? "Support group " + supportGroupId.Value : name;
        }

        private static List<TeamLeaderGroupRow> LoadAllActiveGroupSummaries(
            ItsmDbContext context,
            int ticketCompanyId)
        {
            var groupIds = context.SupportGroups.AsNoTracking()
                .Where(g => g.CompanyId == ticketCompanyId && g.IsActive)
                .Select(g => g.Id)
                .ToList();
            return LoadGroupSummaries(context, groupIds, ticketCompanyId);
        }

        private static List<TeamLeaderGroupRow> LoadGroupSummaries(
            ItsmDbContext context,
            List<int> groupIds,
            int ticketCompanyId)
        {
            var rows = new List<TeamLeaderGroupRow>();
            if (groupIds == null || groupIds.Count == 0)
            {
                return rows;
            }

            var groups = context.SupportGroups.AsNoTracking()
                .Where(g => groupIds.Contains(g.Id))
                .Select(g => new
                {
                    g.Id,
                    g.CompanyId,
                    g.IsActive,
                    g.IsCompanyDefault
                })
                .ToList();

            var members = context.SupportGroupMembers.AsNoTracking()
                .Where(m => groupIds.Contains(m.SupportGroupId)
                    && m.IsActive
                    && m.Employee != null
                    && m.Employee.EmployeeStatus == "Active"
                    && m.Employee.CompanyId == ticketCompanyId)
                .Select(m => new
                {
                    m.SupportGroupId,
                    m.EmployeeCode,
                    m.IsTeamLeader
                })
                .ToList();

            for (var i = 0; i < groups.Count; i++)
            {
                var group = groups[i];
                var groupMembers = members.Where(m => m.SupportGroupId == group.Id).ToList();
                var leader = groupMembers.FirstOrDefault(m => m.IsTeamLeader);
                rows.Add(new TeamLeaderGroupRow
                {
                    SupportGroupId = group.Id,
                    CompanyId = group.CompanyId,
                    GroupIsActive = group.IsActive,
                    IsCompanyDefault = group.IsCompanyDefault,
                    TeamLeaderCode = leader == null ? null : leader.EmployeeCode,
                    ActiveMemberCount = groupMembers.Count
                });
            }

            return rows;
        }
    }
}
