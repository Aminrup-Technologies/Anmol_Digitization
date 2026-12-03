// ========================================================================
// When: 2026-12-02
// What: Pure final-approval lifecycle status after all pending approvals
//       clear. Assigned tickets become In Progress; unassigned (null /
//       empty / whitespace AssigneeCode) become New.
// Why: R6 leaves group-routed tickets unassigned until someone takes
//      ownership. Final approval must not invent an assignee or force
//      In Progress on an empty AssigneeCode.
// ========================================================================

namespace AnmolDristi.ITSM.BLL
{
    public static class FinalApprovalStatusRules
    {
        public const string AssignedReadyStatus = "In Progress";

        public const string UnassignedReadyStatus = "New";

        /// <summary>
        /// True when the ticket already has a person assignee. Whitespace-only
        /// codes are treated as unassigned.
        /// </summary>
        public static bool IsAssigneePopulated(string assigneeCode)
        {
            return !string.IsNullOrWhiteSpace(assigneeCode);
        }

        /// <summary>
        /// Lifecycle status name to apply when the last pending approval is
        /// cleared. Does not assign anyone and does not change SupportGroupId.
        /// </summary>
        public static string ResolvePostApprovalStatusName(string assigneeCode)
        {
            return IsAssigneePopulated(assigneeCode)
                ? AssignedReadyStatus
                : UnassignedReadyStatus;
        }

        /// <summary>
        /// Final lifecycle transition runs only when no approval rows remain
        /// Pending. Partial approval leaves status at Pending Approval.
        /// </summary>
        public static bool ShouldApplyFinalLifecycleStatus(bool anyApprovalsStillPending)
        {
            return !anyApprovalsStillPending;
        }
    }
}
