// ========================================================================
// When: 2026-12-05 (Phase E remediation)
// What: Pure Pending Approval self-assignment gates used by TakeOwnership
//       and ReassignTicket. Peer assign/reassign is not restricted here.
// Why:  Owner-approved self-only restriction; production and tests share
//       one predicate.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class PendingApprovalAssignmentRules
    {
        public const string PendingApprovalStatus = "Pending Approval";

        public const string SelfAssignDeniedMessage =
            "Cannot self-assign a ticket while it is Pending Approval.";

        public static bool IsPendingApproval(string statusName)
        {
            return string.Equals(
                statusName,
                PendingApprovalStatus,
                StringComparison.Ordinal);
        }

        /// <summary>
        /// TakeOwnership is always self-claim — denied while Pending Approval.
        /// </summary>
        public static bool DenyTakeOwnership(string statusName)
        {
            return IsPendingApproval(statusName);
        }

        /// <summary>
        /// ReassignTicket self-assignment only (actor == new assignee).
        /// </summary>
        public static bool DenySelfAssign(
            string statusName,
            string actorCode,
            string newAssigneeCode)
        {
            return IsPendingApproval(statusName)
                && TicketActionPolicy.SameCode(actorCode, newAssigneeCode);
        }
    }
}
