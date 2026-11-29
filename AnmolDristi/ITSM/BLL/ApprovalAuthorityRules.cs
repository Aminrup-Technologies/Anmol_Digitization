using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// WHO-1 option A. Holding ITSM_Manager does not approve a ticket.
    /// Approval remains TicketApprovals.ApproverCode plus CanApproveTicket.
    /// The L1 approver is the requester's ReportingManagerCode. This type
    /// does not treat the literal code "1" as an approver.
    /// </summary>
    public static class ApprovalAuthorityRules
    {
        public const string ManagerRoleKey = "ITSM_Manager";

        public static bool RoleGrantsApproval(string roleKey)
        {
            return false;
        }

        public static bool IsOwnRequest(string actorCode, string requesterCode)
        {
            return string.Equals(requesterCode, actorCode, StringComparison.OrdinalIgnoreCase);
        }
    }
}
