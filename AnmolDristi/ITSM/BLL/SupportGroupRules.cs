// What: Phase E company-wide ITSM routing. Agent-before-group precedence,
//       company-scoped eligibility, company default group, and fail-closed
//       outcome when no destination exists. Branch is no longer an input.
// Why:  Owner-confirmed company-wide category routing (Phase E). A Parent
//       Category agent now beats ANY group mapping, including an Item-level
//       group, and a ticket with no destination must not be created silently
//       unrouted.
// When: 2026-12-04.
//
// Routing priority (no branchId anywhere):
//   1. Most-specific eligible AGENT:  Item -> Category (SubCategory) -> Parent Category
//   2. Most-specific eligible GROUP:  Item -> Category (SubCategory) -> Parent Category
//   3. Active company default group (companyDefaultGroupId > 0)
//   4. Fail closed: IsRoutable=false, ConfigurationError set, no assignee/group.
// Agent precedence is global: any eligible agent level beats every group level.
//
// Language level: C# 5 compatible (no ?., no nameof, no interpolation, no
// expression-bodied members, no auto-property initializers).

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Pure R6 / Phase E dispatch and membership rules — no EF, no System.Web.
    /// Unit tests compile this file directly.
    /// </summary>
    public sealed class DispatchOutcome
    {
        public string AssigneeCode { get; set; }

        public int? SupportGroupId { get; set; }

        /// <summary>
        /// True when an agent or a group (category or company default) won.
        /// False means fail-closed: the caller must not create the ticket.
        /// </summary>
        public bool IsRoutable { get; set; }

        /// <summary>
        /// Set only when the outcome is fail-closed (IsRoutable == false).
        /// </summary>
        public string ConfigurationError { get; set; }

        public bool IsGroupQueue
        {
            get
            {
                return SupportGroupId.HasValue
                    && string.IsNullOrWhiteSpace(AssigneeCode);
            }
        }

        /// <summary>
        /// Fail-closed outcome: no assignee, no group, not routable.
        /// </summary>
        public static DispatchOutcome FailCreate(string message)
        {
            return new DispatchOutcome
            {
                AssigneeCode = null,
                SupportGroupId = null,
                IsRoutable = false,
                ConfigurationError = string.IsNullOrWhiteSpace(message)
                    ? SupportGroupRules.NoDestinationMessage
                    : message
            };
        }
    }

    public sealed class GroupMappingRow
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int CategoryId { get; set; }
        public int? SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public int SupportGroupId { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class IndividualMappingRow
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int? CategoryId { get; set; }
        public int? SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public string SupportAgentCode { get; set; }

        /// <summary>Agent's employee company (null = unknown, ineligible).</summary>
        public int? AgentCompanyId { get; set; }

        /// <summary>Agent's employee status; "Active" is required.</summary>
        public string AgentStatus { get; set; }

        public bool IsActive { get; set; }
    }

    public sealed class GroupMemberRow
    {
        public int SupportGroupId { get; set; }
        public string EmployeeCode { get; set; }
        public bool IsTeamLeader { get; set; }
        public bool IsActive { get; set; }
        public string EmployeeStatus { get; set; }
        public int? EmployeeCompanyId { get; set; }
    }

    public static class SupportGroupRules
    {
        public const string NoDestinationMessage =
            "No eligible support agent, support group, or company default group is "
            + "configured for this category. Configure ITSM routing before creating the ticket.";

        /// <summary>
        /// Phase E precedence: eligible Agent (Item, Category, Parent) →
        /// eligible Group (Item, Category, Parent) → company default group →
        /// fail closed. Requester branch is not an input.
        /// </summary>
        public static DispatchOutcome ResolveDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<GroupMappingRow> groupMappings,
            IEnumerable<IndividualMappingRow> individualMappings,
            int? companyDefaultGroupId = null)
        {
            if (companyId <= 0)
            {
                return DispatchOutcome.FailCreate(NoDestinationMessage);
            }

            // 1. Agent precedence is global: beats every group level.
            var agent = ResolveEligibleAgent(
                companyId, categoryId, subCategoryId, itemId, individualMappings);
            if (agent != null)
            {
                return AgentWin(agent);
            }

            // 2. Most-specific eligible group.
            var groups = (groupMappings ?? Enumerable.Empty<GroupMappingRow>())
                .Where(m => m.IsActive && m.CompanyId == companyId)
                .OrderBy(m => m.Id)
                .ToList();

            if (itemId.HasValue)
            {
                var itemGroup = groups.FirstOrDefault(m =>
                    m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue
                    && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue
                    && m.ItemId.Value == itemId.Value);
                if (itemGroup != null)
                {
                    return GroupWin(itemGroup.SupportGroupId);
                }
            }

            // Category-level mappings must match both SubCategoryId and parent CategoryId.
            var categoryGroup = groups.FirstOrDefault(m =>
                m.CategoryId == categoryId
                && m.SubCategoryId.HasValue
                && m.SubCategoryId.Value == subCategoryId
                && !m.ItemId.HasValue);
            if (categoryGroup != null)
            {
                return GroupWin(categoryGroup.SupportGroupId);
            }

            var parentGroup = groups.FirstOrDefault(m =>
                m.CategoryId == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue);
            if (parentGroup != null)
            {
                return GroupWin(parentGroup.SupportGroupId);
            }

            // 3. Company default group (caller supplies only an active one).
            if (companyDefaultGroupId.HasValue && companyDefaultGroupId.Value > 0)
            {
                return GroupWin(companyDefaultGroupId.Value);
            }

            // 4. Fail closed.
            return DispatchOutcome.FailCreate(NoDestinationMessage);
        }

        public static DispatchOutcome GroupWin(int supportGroupId)
        {
            return new DispatchOutcome
            {
                AssigneeCode = null,
                SupportGroupId = supportGroupId,
                IsRoutable = true,
                ConfigurationError = null
            };
        }

        public static DispatchOutcome AgentWin(string assigneeCode)
        {
            return new DispatchOutcome
            {
                AssigneeCode = assigneeCode,
                SupportGroupId = null,
                IsRoutable = true,
                ConfigurationError = null
            };
        }

        /// <summary>
        /// Company-scoped agent resolution. Cascade: Item → Category →
        /// Parent Category. A mapping is eligible only when it is active, its
        /// CompanyId and AgentCompanyId both equal companyId, AgentStatus is
        /// "Active" and the agent code is non-blank. Ineligible mappings are
        /// skipped so resolution falls through to the next level.
        /// </summary>
        public static string ResolveEligibleAgent(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<IndividualMappingRow> individualMappings)
        {
            if (companyId <= 0)
            {
                return null;
            }

            var rows = (individualMappings ?? Enumerable.Empty<IndividualMappingRow>())
                .Where(m => IsEligibleAgentMapping(m, companyId))
                .OrderBy(m => m.Id)
                .ToList();

            if (itemId.HasValue)
            {
                var item = rows.FirstOrDefault(m =>
                    m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);
                if (item != null)
                {
                    return NormalizeAgent(item.SupportAgentCode);
                }
            }

            var sub = rows.FirstOrDefault(m =>
                m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                && !m.ItemId.HasValue);
            if (sub != null)
            {
                return NormalizeAgent(sub.SupportAgentCode);
            }

            var cat = rows.FirstOrDefault(m =>
                m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue);
            if (cat != null)
            {
                return NormalizeAgent(cat.SupportAgentCode);
            }

            return null;
        }

        private static bool IsEligibleAgentMapping(IndividualMappingRow m, int companyId)
        {
            return m != null
                && m.IsActive
                && m.CompanyId == companyId
                && m.AgentCompanyId.HasValue
                && m.AgentCompanyId.Value == companyId
                && string.Equals(m.AgentStatus, "Active", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(m.SupportAgentCode);
        }

        public static bool IsActiveTeamLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string actorCode,
            int ticketCompanyId)
        {
            if (string.IsNullOrWhiteSpace(actorCode) || ticketCompanyId <= 0)
            {
                return false;
            }

            return (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && m.IsTeamLeader
                && string.Equals(m.EmployeeCode, actorCode, StringComparison.OrdinalIgnoreCase)
                && string.Equals(m.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase)
                && m.EmployeeCompanyId.HasValue
                && m.EmployeeCompanyId.Value == ticketCompanyId);
        }

        public static bool IsActiveGroupMember(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string employeeCode,
            int ticketCompanyId)
        {
            if (string.IsNullOrWhiteSpace(employeeCode) || ticketCompanyId <= 0)
            {
                return false;
            }

            return (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && string.Equals(m.EmployeeCode, employeeCode, StringComparison.OrdinalIgnoreCase)
                && string.Equals(m.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase)
                && m.EmployeeCompanyId.HasValue
                && m.EmployeeCompanyId.Value == ticketCompanyId);
        }

        /// <summary>
        /// TakeOwnership for a group-owned ticket requires group membership.
        /// Mapped-agent alone is insufficient when SupportGroupId is set.
        /// Group-less tickets keep the mapped-agent claim path.
        /// </summary>
        public static bool AllowTakeOwnership(
            int? supportGroupId,
            bool isMappedAgent,
            bool isActiveGroupMember)
        {
            if (supportGroupId.HasValue)
            {
                return isActiveGroupMember;
            }

            return isMappedAgent || isActiveGroupMember;
        }

        /// <summary>
        /// Unassigned group ticket: any active same-company group member may
        /// claim (self-assign). Team Leaders remain eligible because they are
        /// active members with IsTeamLeader.
        /// </summary>
        public static bool CanClaimAsGroupMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId);
        }

        /// <summary>
        /// Kept for call-site clarity: TL claim is a subset of group-member claim.
        /// </summary>
        public static bool CanClaimAsTeamLeader(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            return IsActiveTeamLeader(members, supportGroupId.Value, actorCode, ticketCompanyId);
        }

        /// <summary>
        /// Unassigned group ticket: an active group member may assign to another
        /// (or the same) active member of that group. Cross-group / cross-company
        /// targets fail IsActiveGroupMember.
        /// </summary>
        public static bool CanGroupMemberAssignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        /// <summary>
        /// Already-assigned group ticket: an active group member may reassign
        /// to an active member of the same group and company. Requires a
        /// non-blank currentAssigneeCode; use CanGroupMemberAssignMember for an
        /// unassigned ticket.
        /// </summary>
        public static bool CanGroupMemberReassignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        /// <summary>
        /// Kept for call-site clarity: TL assign is a subset of group-member assign.
        /// </summary>
        public static bool CanTeamLeaderAssignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveTeamLeader(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        public static string ValidateOneActiveLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string candidateEmployeeCode,
            bool candidateIsLeader,
            bool candidateIsActive)
        {
            if (!candidateIsActive || !candidateIsLeader)
            {
                return null;
            }

            var other = (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && m.IsTeamLeader
                && !string.Equals(m.EmployeeCode, candidateEmployeeCode, StringComparison.OrdinalIgnoreCase));

            return other
                ? "Only one active Team Leader is allowed per support group."
                : null;
        }

        public static string ValidateActiveGroupHasLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            bool groupIsActive)
        {
            if (!groupIsActive)
            {
                return null;
            }

            var hasLeader = (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && m.IsTeamLeader
                && string.Equals(m.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase));

            return hasLeader
                ? null
                : "An active support group requires one active Team Leader.";
        }

        /// <summary>
        /// Company-scoped conflict check for a new group mapping against the
        /// individual (agent) mappings already present in the company.
        /// Shape: Item when itemId is set; otherwise Category when
        /// isCategoryLevel; otherwise Parent Category.
        /// </summary>
        public static string ValidateNoConflictingIndividual(
            bool isCategoryLevel,
            int categoryId,
            int? subCategoryId,
            IEnumerable<IndividualMappingRow> individualsAtCompany,
            int? itemId = null)
        {
            var rows = individualsAtCompany ?? Enumerable.Empty<IndividualMappingRow>();

            if (itemId.HasValue)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Item-level mapping requires SubCategoryId.";
                }

                var itemConflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);

                return itemConflict
                    ? "An individual support mapping already exists at this Item level."
                    : null;
            }

            if (isCategoryLevel)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Category-level group mapping requires SubCategoryId.";
                }

                var conflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && !m.ItemId.HasValue);

                return conflict
                    ? "An individual support mapping already exists at this Category level."
                    : null;
            }

            var parentConflict = rows.Any(m =>
                m.IsActive
                && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue);

            return parentConflict
                ? "An individual support mapping already exists at this Parent Category level."
                : null;
        }

        /// <summary>
        /// Company-scoped conflict check for a new mapping against the group
        /// mappings already present in the company.
        /// Shape: Item when itemId is set; otherwise Category when
        /// isCategoryLevel; otherwise Parent Category.
        /// </summary>
        public static string ValidateNoConflictingGroup(
            bool isCategoryLevel,
            int categoryId,
            int? subCategoryId,
            IEnumerable<GroupMappingRow> groupsAtCompany,
            int? itemId = null)
        {
            var rows = groupsAtCompany ?? Enumerable.Empty<GroupMappingRow>();

            if (itemId.HasValue)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Item-level check requires SubCategoryId.";
                }

                var itemConflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);

                return itemConflict
                    ? "A support group mapping already exists at this Item level."
                    : null;
            }

            if (isCategoryLevel)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Category-level check requires SubCategoryId.";
                }

                var conflict = rows.Any(m =>
                    m.IsActive
                    && m.SubCategoryId.HasValue
                    && m.SubCategoryId.Value == subCategoryId.Value
                    && !m.ItemId.HasValue);

                return conflict
                    ? "A support group mapping already exists at this Category level."
                    : null;
            }

            var parentConflict = rows.Any(m =>
                m.IsActive
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue
                && m.CategoryId == categoryId);

            return parentConflict
                ? "A support group mapping already exists at this Parent Category level."
                : null;
        }

        public static string ValidateDeactivateGroup(bool hasUnresolvedTickets)
        {
            return hasUnresolvedTickets
                ? "Cannot deactivate a support group that still owns unresolved tickets."
                : null;
        }

        private static string NormalizeAgent(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        }
    }
}
