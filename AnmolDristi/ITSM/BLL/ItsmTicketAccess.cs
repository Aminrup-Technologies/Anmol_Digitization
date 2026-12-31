// ========================================================================
// When: 2026-08-21
// What: Split ticket authorization by operation: CanViewTicket,
//       CanApproveTicket, CanProcessTicket. Pending approval is not
//       general processing. An approval row may view the ticket. It does
//       not grant process.
//       2026-08-24: Added RBAC-gated ITSM.Ticket.View authorization.
//       2026-11-25: Process is the assignee. The mapped agent may view an
//       unassigned ticket in order to take it. Requester comment and
//       confirmation are separate from process.
//       A user with the permission can view tickets belonging to their
//       authorized tenant (Ticket.CompanyId), not arbitrary tickets.
//       2026-12-04 (Phase E): the mapped-agent check in CanViewTicket uses
//       the ticket company (== authorizedCompanyId at that point), not
//       branch. branchId stays in the signature for ticket location only.
//       2026-12-07 (G-01/G-02): group membership is decided by
//       SupportGroupRules over EF-loaded rows (LoadGroupMemberRows,
//       LoadEmployee), the same predicates claim and reassignment use.
//       2026-12-08 (Decision A / Gate 1): HoldsItsmAgentAssignmentRole and
//       IsEligibleAgentPathAssignee resolve RoleKey ITSM_Agent only via
//       ItsmAgentRoleLookup (DAL). ITSMAdmin alone fails closed. Missing
//       role rows fail closed (false).
//       2026-12-21 (branch routing layer): the mapped-agent check reads the
//       ticket's RequestTypeId and ServiceBranchId so it names the same
//       agent routing would (docs/itsm_branch_routing_layer_design.md §5).
// Why: A TicketApprovals row must not make an approver a general processor.
//       Non-terminal status is not authorization. The permission gate
//       must be tenant-scoped to prevent cross-company access via ?id=.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Operation-specific ticket authorization from stored relationships.
    /// SupportMapping is create-time dispatch, not a live ACL.
    /// ITSM.Ticket.View permission is evaluated by the UI layer and passed
    /// in — BLL remains System.Web-agnostic.
    /// </summary>
    internal static class ItsmTicketAccess
    {
        /// <summary>
        /// Determines whether the actor may view ticket detail.
        /// The ticket company must equal the actor company first. A missing
        /// company denies access. Relationship and permission checks run
        /// only after that match:
        ///   1. Actor is the ticket requester
        ///   2. Actor is the ticket assignee
        ///   3. Actor has an approval row for the ticket (pending or completed;
        ///      a Superseded row from an admin re-trigger does not count)
        ///   4. Actor has ITSM.Ticket.View
        ///   5. Actor is the mapped agent of an unassigned ticket
        ///   6. Actor is an active member of the snapshotted support group
        ///      (unassigned, or assigned while the ticket is still open)
        ///   7. The ticket is Closed and the actor worked it (assignee,
        ///      approver, reassignment, or a later audit step)
        /// authorizedCompanyId is the company resolved from the actor's
        /// employee code. BLL never references System.Web.
        /// </summary>
        public static bool CanViewTicket(
            ItsmDbContext context,
            int ticketId,
            string actorCode,
            string requesterCode,
            string assigneeCode,
            bool hasTicketViewPermission,
            int authorizedCompanyId,
            int? ticketCompanyId,
            int branchId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            int? supportGroupId = null)
        {
            if (authorizedCompanyId <= 0
                || !ticketCompanyId.HasValue
                || ticketCompanyId.Value != authorizedCompanyId)
            {
                return false;
            }

            if (IsRequesterOrAssignee(actorCode, requesterCode, assigneeCode))
            {
                return true;
            }

            if (HasApprovalRow(context, ticketId, actorCode))
            {
                return true;
            }

            if (hasTicketViewPermission)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(assigneeCode)
                // Mapped-agent check routes with the ticket's request type and
                // service branch. branchId (home branch) is kept in the
                // signature for ticket location only (callers unchanged).
                && IsMappedAgentForTicket(
                    context, ticketId, ticketCompanyId.Value, categoryId, subCategoryId, itemId, actorCode))
            {
                return true;
            }

            // Agents who will act: an active member of the snapshotted
            // support group can read an unassigned ticket, and an open
            // ticket that already has an assignee. Membership does not
            // grant process. A closed ticket stays on the rule below.
            // After a HOD handoff, the working group is the Team Leader's
            // team even when the stored SupportGroupId is still the default.
            var workingGroupId = HodTeamLeaderHandoffAccess.ResolveWorkingGroupId(
                context, supportGroupId, assigneeCode, ticketCompanyId.Value);
            if (workingGroupId.HasValue
                && IsActiveGroupMember(context, workingGroupId.Value, actorCode, ticketCompanyId.Value)
                && (string.IsNullOrWhiteSpace(assigneeCode) || TicketIsOpen(context, ticketId)))
            {
                return true;
            }

            // Closed only for past assignment and later audit steps.
            // An approval row already opened the ticket above. The same
            // predicate fills the Closed tab.
            if (ClosedTicketInvolvement.ActorCanView(context, ticketId, actorCode))
            {
                return true;
            }

            return false;
        }

        private static bool IsMappedAgentForTicket(
            ItsmDbContext context,
            int ticketId,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            string actorCode)
        {
            var keys = context.Tickets
                .AsNoTracking()
                .Where(t => t.Id == ticketId)
                .Select(t => new { t.RequestTypeId, t.ServiceBranchId })
                .FirstOrDefault();
            if (keys == null)
            {
                return false;
            }

            return DispatchService.IsMappedAgent(
                context,
                companyId,
                keys.RequestTypeId,
                keys.ServiceBranchId,
                categoryId,
                subCategoryId,
                itemId,
                actorCode);
        }

        public static bool IsActiveGroupMember(
            ItsmDbContext context,
            int supportGroupId,
            string employeeCode,
            int ticketCompanyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (code == null || ticketCompanyId <= 0)
            {
                return false;
            }

            return SupportGroupRules.IsActiveGroupMember(
                LoadGroupMemberRows(context, supportGroupId, code),
                supportGroupId,
                code,
                ticketCompanyId);
        }

        public static bool IsActiveTeamLeader(
            ItsmDbContext context,
            int supportGroupId,
            string employeeCode,
            int ticketCompanyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (code == null || ticketCompanyId <= 0)
            {
                return false;
            }

            return SupportGroupRules.IsActiveTeamLeader(
                LoadGroupMemberRows(context, supportGroupId, code),
                supportGroupId,
                code,
                ticketCompanyId);
        }

        /// <summary>
        /// Membership rows of the given employees in one group, with the
        /// employee and group fields SupportGroupRules evaluates. A missing
        /// employee or group yields null / false fields, which fail closed.
        /// </summary>
        public static List<GroupMemberRow> LoadGroupMemberRows(
            ItsmDbContext context,
            int supportGroupId,
            params string[] employeeCodes)
        {
            var codes = (employeeCodes ?? new string[0])
                .Select(c => SupportGroupRules.NormalizeEmployeeCode(c))
                .Where(c => c != null)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (context == null || codes.Count == 0)
            {
                return new List<GroupMemberRow>();
            }

            return context.SupportGroupMembers.AsNoTracking()
                .Where(m => m.SupportGroupId == supportGroupId && codes.Contains(m.EmployeeCode))
                .Select(m => new GroupMemberRow
                {
                    SupportGroupId = m.SupportGroupId,
                    EmployeeCode = m.EmployeeCode,
                    IsTeamLeader = m.IsTeamLeader,
                    IsActive = m.IsActive,
                    EmployeeStatus = m.Employee != null ? m.Employee.EmployeeStatus : null,
                    EmployeeCompanyId = m.Employee != null ? m.Employee.CompanyId : (int?)null,
                    GroupIsActive = m.SupportGroup != null && m.SupportGroup.IsActive,
                    GroupCompanyId = m.SupportGroup != null ? (int?)m.SupportGroup.CompanyId : null
                })
                .ToList();
        }

        /// <summary>
        /// The employee row for an authorization decision, or null when the
        /// code is blank or does not identify exactly one employee.
        /// </summary>
        public static EmployeeAuthRow LoadEmployee(ItsmDbContext context, string employeeCode)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null)
            {
                return null;
            }

            var rows = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == code)
                .Select(u => new EmployeeAuthRow
                {
                    EmployeeCode = u.EmployeeCode,
                    EmployeeStatus = u.EmployeeStatus,
                    CompanyId = u.CompanyId
                })
                .Take(2)
                .ToList();
            return rows.Count == 1 ? rows[0] : null;
        }

        /// <summary>
        /// Gate 1: true when the employee holds RoleKey ITSM_Agent on a
        /// UserMaster row for <paramref name="companyId"/>. Role presence
        /// alone is not assignment eligibility — use
        /// <see cref="IsEligibleAgentPathAssignee"/> for Active + company +
        /// role. Blank code, non-positive company, or no matching row
        /// returns false (fail closed).
        /// </summary>
        public static bool HoldsItsmAgentAssignmentRole(
            ItsmDbContext context,
            string employeeCode,
            int companyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null || companyId <= 0)
            {
                return false;
            }

            return ItsmAgentRoleLookup.EmployeeHoldsItsmAgentRole(
                context, code, companyId);
        }

        /// <summary>
        /// Centralized Decision A / Gate 1 check: Active employee of the
        /// ticket company who holds ITSM_Agent on that same company row.
        /// Prefer this over combining HoldsItsmAgentAssignmentRole with a
        /// separate Active check.
        /// </summary>
        public static bool IsEligibleAgentPathAssignee(
            ItsmDbContext context,
            string employeeCode,
            int ticketCompanyId)
        {
            var code = SupportGroupRules.NormalizeEmployeeCode(employeeCode);
            if (context == null || code == null || ticketCompanyId <= 0)
            {
                return false;
            }

            var employee = LoadEmployee(context, code);
            var holdsRole = HoldsItsmAgentAssignmentRole(
                context, code, ticketCompanyId);
            return ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                employee, code, ticketCompanyId, holdsRole);
        }

        /// <summary>
        /// Gate 1: Active employees in the company who hold ITSM_Agent.
        /// Used to filter agent-path reassignment pickers.
        /// </summary>
        public static HashSet<string> LoadItsmAgentEmployeeCodes(
            ItsmDbContext context,
            int companyId)
        {
            var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (context == null || companyId <= 0)
            {
                return codes;
            }

            var rows = ItsmAgentRoleLookup.LoadActiveItsmAgentEmployeeCodes(
                context, companyId);
            for (var i = 0; i < rows.Count; i++)
            {
                var code = SupportGroupRules.NormalizeEmployeeCode(rows[i]);
                if (code != null)
                {
                    codes.Add(code);
                }
            }

            return codes;
        }

        /// <summary>
        /// Work actions belong to the current assignee. The requester is not
        /// a processor. Taking an unassigned ticket is a separate check.
        /// </summary>
        public static bool CanProcessTicket(string actorCode, string assigneeCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode) || string.IsNullOrWhiteSpace(assigneeCode))
            {
                return false;
            }

            return string.Equals(assigneeCode.Trim(), actorCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool CanComment(string actorCode, string requesterCode, string assigneeCode)
        {
            return AttachmentAccessRules.IsRequesterOrAssignee(
                actorCode,
                requesterCode,
                assigneeCode);
        }

        public static bool CanApproveTicket(
            ItsmDbContext context,
            int ticketId,
            string actorCode,
            string requesterCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            if (ApprovalAuthorityRules.IsOwnRequest(actorCode, requesterCode))
            {
                return false;
            }

            return HasPendingApproval(context, ticketId, actorCode);
        }

        private static bool TicketIsOpen(ItsmDbContext context, int ticketId)
        {
            return context.Tickets.AsNoTracking()
                .Any(t => t.Id == ticketId && t.Status != null && !t.Status.IsTerminal);
        }

        private static bool HasApprovalRow(
            ItsmDbContext context,
            int ticketId,
            string actorCode)
        {
            return context.TicketApprovals.AsNoTracking()
                .Any(a => a.TicketId == ticketId
                          && a.ApproverCode == actorCode
                          && a.ApprovalStatus != WorkflowRetriggerRules.SupersededStatus)
                || HasPendingApproval(context, ticketId, actorCode)
                || MasterDataApprovalAccess.ActedAsDelegate(context, ticketId, actorCode);
        }

        private static bool IsRequesterOrAssignee(
            string actorCode,
            string requesterCode,
            string assigneeCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            if (string.Equals(requesterCode, actorCode, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return !string.IsNullOrWhiteSpace(assigneeCode)
                && string.Equals(assigneeCode, actorCode, StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasPendingApproval(
            ItsmDbContext context,
            int ticketId,
            string actorCode)
        {
            // Own row, or the QA owner's row while a delegation runs (2026-12-28).
            var companyId = context.Tickets.AsNoTracking()
                .Where(t => t.Id == ticketId)
                .Select(t => t.CompanyId)
                .FirstOrDefault();
            return MasterDataApprovalAccess.FindActionable(context, ticketId, companyId, actorCode) != null;
        }
    }
}
