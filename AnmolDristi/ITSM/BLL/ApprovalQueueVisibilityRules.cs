// ========================================================================
// When: 2026-12-01
// What: AUTH-1 Approvals-tab discovery gate only. Tab access is
//       ITSM.Approval.View OR company-scoped pending ApproverCode
//       (HasPendingApprovals). Queue isolation stays in GetApprovalQueue;
//       approve stays CanApproveTicket / ApprovalAuthorityRules (WHO-1 A).
// Why: Mapped L1 ApproverCode holders lacked ITSM.Approval.View, so the
//      Approvals tab was unreachable while CanApproveTicket was correct.
//      Prefer a code path over seeding Approval.View to managers.
// ========================================================================

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// AUTH-1 Approvals-tab discovery gate. Does not filter queue rows and
    /// does not authorize approve. Queue: <c>TicketListService.GetApprovalQueue</c>.
    /// Approve: <c>ItsmTicketAccess.CanApproveTicket</c> + WHO-1 Option A.
    /// </summary>
    public static class ApprovalQueueVisibilityRules
    {
        public const string PendingStatus = "Pending";

        /// <summary>
        /// Approvals tab / IsTabAuthorized gate. Admin retains
        /// <c>ITSM.Approval.View</c>. Mapped pending ApproverCode holders
        /// may enter when <paramref name="hasPendingMappedApprovals"/> is
        /// true (production supplies that from company-scoped
        /// <c>HasPendingApprovals</c>). Role alone is not an input.
        /// </summary>
        public static bool CanAccessApprovalsTab(
            bool hasApprovalViewPermission,
            bool hasPendingMappedApprovals)
        {
            return hasApprovalViewPermission || hasPendingMappedApprovals;
        }
    }
}
