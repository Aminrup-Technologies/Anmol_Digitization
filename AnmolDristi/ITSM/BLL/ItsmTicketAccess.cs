// ========================================================================
// When: 2026-08-21
// What: Split ticket authorization by operation: CanViewTicket,
//       CanApproveTicket, CanProcessTicket. Pending approval is not
//       general processing. Historical approval rows are not view/process.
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
        ///   3. Actor has a pending approval for the ticket
        ///   4. Actor has ITSM.Ticket.View
        ///   5. Actor is the mapped agent of an unassigned ticket
        ///   6. Actor is an active member of the snapshotted support group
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

            if (HasPendingApproval(context, ticketId, actorCode))
            {
                return true;
            }

            if (hasTicketViewPermission)
            {
                return true;
            }

            if (string.IsNullOrWhiteSpace(assigneeCode)
                // Phase E: mapped-agent check is company-scoped. branchId is kept
                // in the signature for ticket location only (callers unchanged).
                && DispatchService.IsMappedAgent(
                    context, ticketCompanyId.Value, categoryId, subCategoryId, itemId, actorCode))
            {
                return true;
            }

            // R6: active members of the snapshotted support group may view
            // an unassigned group-queue ticket in the same company.
            if (string.IsNullOrWhiteSpace(assigneeCode)
                && supportGroupId.HasValue
                && IsActiveGroupMember(context, supportGroupId.Value, actorCode, ticketCompanyId.Value))
            {
                return true;
            }

            return false;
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
            return context.TicketApprovals.AsNoTracking()
                .Any(a => a.TicketId == ticketId
                          && a.ApproverCode == actorCode
                          && a.ApprovalStatus == "Pending");
        }
    }
}
