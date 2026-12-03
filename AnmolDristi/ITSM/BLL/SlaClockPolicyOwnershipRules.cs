// ========================================================================
// When: 2026-12-03
// What: Pure TicketSlaClock → SlaPolicySnapshot → SlaPolicy ownership
//       validation for OnStatusChanged / OnApprovalCompleted, including
//       clock.CalendarVersionId == snapshot.CalendarVersionId.
// Why:  Filtering snapshots/policies by company then continuing with an
//       empty pause list silently ignores mis-bound clocks. Running clocks
//       with missing or cross-company / PolicyId / CalendarVersionId
//       mismatches must fail the ambient transition transaction instead.
//       A valid policy with zero pause statuses remains valid.
// ========================================================================

using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Inputs for one running clock's policy-chain check (pure-rule / tests).
    /// </summary>
    public sealed class SlaClockPolicyOwnershipInput
    {
        public int ClockPolicyId { get; set; }

        public int ClockCalendarVersionId { get; set; }

        public int SnapshotId { get; set; }

        public int? SnapshotCompanyId { get; set; }

        public int? SnapshotPolicyId { get; set; }

        public int? SnapshotCalendarVersionId { get; set; }

        public int? PolicyCompanyId { get; set; }

        public bool IsStopped { get; set; }
    }

    public static class SlaClockPolicyOwnershipRules
    {
        public const string InvalidRelationshipMessage =
            "Cannot process SLA clock: policy snapshot relationship is missing or not owned by the ticket company.";

        /// <summary>
        /// Full chain: snapshot exists + same company, snapshot.PolicyId ==
        /// clock.PolicyId, snapshot.CalendarVersionId == clock.CalendarVersionId,
        /// policy exists + same company. Delegates to
        /// <see cref="TicketTatRules.TryValidateClockBinding"/> so TAT and
        /// lifecycle share one definition.
        /// </summary>
        public static bool IsValidClockPolicyChain(
            int ticketCompanyId,
            int clockPolicyId,
            int clockCalendarVersionId,
            int? snapshotCompanyId,
            int? snapshotPolicyId,
            int? snapshotCalendarVersionId,
            int? policyCompanyId)
        {
            return TicketTatRules.TryValidateClockBinding(
                ticketCompanyId,
                clockPolicyId,
                clockCalendarVersionId,
                snapshotCompanyId,
                snapshotPolicyId,
                snapshotCalendarVersionId,
                policyCompanyId);
        }

        /// <summary>
        /// Running clocks with an invalid chain must abort the enclosing
        /// status / approval transaction. Stopped clocks are ignored.
        /// </summary>
        public static bool MustFailTransition(
            bool clockIsStopped,
            bool relationshipValid)
        {
            return !clockIsStopped && !relationshipValid;
        }

        /// <summary>
        /// True when every non-stopped clock in the set has a valid
        /// company-owned snapshot/policy/calendar-version chain. One invalid
        /// running clock rejects the entire transition.
        /// </summary>
        public static bool AcceptsAllRunningClocks(
            int ticketCompanyId,
            IEnumerable<SlaClockPolicyOwnershipInput> clocks)
        {
            if (ticketCompanyId <= 0)
            {
                return false;
            }

            foreach (var clock in clocks ?? Enumerable.Empty<SlaClockPolicyOwnershipInput>())
            {
                if (clock == null || clock.IsStopped)
                {
                    continue;
                }

                if (!IsValidClockPolicyChain(
                    ticketCompanyId,
                    clock.ClockPolicyId,
                    clock.ClockCalendarVersionId,
                    clock.SnapshotCompanyId,
                    clock.SnapshotPolicyId,
                    clock.SnapshotCalendarVersionId,
                    clock.PolicyCompanyId))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
