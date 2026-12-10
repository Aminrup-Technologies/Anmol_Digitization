// ========================================================================
// When: 2026-12-03
// What: Pure final-approval SLA completion decisions used by
//       SlaClockService.OnApprovalCompleted (and tests without EF6).
// Why: Final approval leaves Pending Approval (often a configured pause)
//      for New / In Progress. Clocks that were paused must resume, but
//      approval completion must never stop the Response clock the way
//      OnStatusChanged does for a qualifying In Progress transition.
//      Resume requires a same-company calendar; otherwise the approval
//      transaction must fail closed.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Mutable clock fields exercised by approval-completion pure apply.
    /// Mirrors TicketSlaClock columns touched by OnApprovalCompleted resume.
    /// </summary>
    public sealed class ApprovalCompletionClockState
    {
        public DateTime ClockStart { get; set; }

        public DateTime TargetDue { get; set; }

        public DateTime? WarningDue { get; set; }

        public DateTime? PausedAt { get; set; }

        public int AccumulatedPauseMinutes { get; set; }

        public DateTime? StoppedAt { get; set; }

        public string StopReason { get; set; }

        public int CompanyId { get; set; }
    }

    public static class SlaApprovalCompletionRules
    {
        public const string PendingApprovalStatus = "Pending Approval";

        /// <summary>
        /// Final approval SLA hook runs only when no approvals remain Pending
        /// and the ticket was still at Pending Approval.
        /// </summary>
        public static bool ShouldApplyApprovalCompletion(
            bool anyApprovalsStillPending,
            string previousStatusName)
        {
            return FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(anyApprovalsStillPending)
                && string.Equals(
                    previousStatusName,
                    PendingApprovalStatus,
                    StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Approval completion must never stop Response (or Resolution).
        /// Qualifying support responses remain the Response-stop path.
        /// </summary>
        public static bool ShouldStopResponseClock()
        {
            return false;
        }

        public static bool ShouldStopResolutionClock()
        {
            return false;
        }

        /// <summary>
        /// Resume a still-running clock that was paused under a configured
        /// pause status when the new status is not a pause status.
        /// Already-stopped clocks are left untouched.
        /// </summary>
        public static bool ShouldResumePausedClock(
            DateTime? stoppedAt,
            DateTime? pausedAt,
            bool previousWasConfiguredPause,
            bool newIsConfiguredPause)
        {
            if (stoppedAt.HasValue || !pausedAt.HasValue)
            {
                return false;
            }

            return previousWasConfiguredPause && !newIsConfiguredPause;
        }

        /// <summary>
        /// Production-shaped resume apply (no stop). Requires a same-company
        /// calendar. On calendar failure the clock is not mutated (PausedAt
        /// retained; TargetDue/WarningDue stay frozen) and returns false so
        /// ApproveTicket can roll back. Preserves ClockStart.
        /// </summary>
        public static bool TryApplyApprovalResume(
            ApprovalCompletionClockState clock,
            DateTime resumedAt,
            bool previousWasConfiguredPause,
            bool newIsConfiguredPause,
            int? calendarCompanyId,
            SlaCalendarVersionDto calendarOrNull)
        {
            if (clock == null
                || !ShouldResumePausedClock(
                    clock.StoppedAt,
                    clock.PausedAt,
                    previousWasConfiguredPause,
                    newIsConfiguredPause))
            {
                return false;
            }

            var clockStartBefore = clock.ClockStart;
            var targetDue = clock.TargetDue;
            var warningDue = clock.WarningDue;
            var pausedAt = clock.PausedAt;
            var accumulated = clock.AccumulatedPauseMinutes;

            var outcome = SlaClockResumeRules.TryResume(
                ref targetDue,
                ref warningDue,
                ref pausedAt,
                ref accumulated,
                resumedAt,
                clock.CompanyId,
                calendarCompanyId,
                calendarOrNull);

            if (outcome != SlaClockResumeRules.ResumeOutcome.Resumed)
            {
                // CalendarUnavailable (or unexpected): leave clock untouched.
                return false;
            }

            clock.TargetDue = targetDue;
            clock.WarningDue = warningDue;
            clock.PausedAt = pausedAt;
            clock.AccumulatedPauseMinutes = accumulated;
            clock.ClockStart = clockStartBefore;
            return true;
        }

        /// <summary>
        /// Convenience overload: treats a non-null calendar as owned by
        /// <paramref name="clock"/>.CompanyId (test helper for same-company).
        /// Clocks with unset CompanyId default to tenant 1.
        /// </summary>
        public static bool TryApplyApprovalResume(
            ApprovalCompletionClockState clock,
            DateTime resumedAt,
            bool previousWasConfiguredPause,
            bool newIsConfiguredPause,
            SlaCalendarVersionDto calendarOrNull)
        {
            if (clock != null && clock.CompanyId <= 0)
            {
                clock.CompanyId = 1;
            }

            int? calendarCompanyId = calendarOrNull == null || clock == null
                ? (int?)null
                : clock.CompanyId;

            return TryApplyApprovalResume(
                clock,
                resumedAt,
                previousWasConfiguredPause,
                newIsConfiguredPause,
                calendarCompanyId,
                calendarOrNull);
        }

        /// <summary>
        /// True when approval completion attempted a resume that must abort
        /// the ambient ApproveTicket transaction.
        /// </summary>
        public static bool MustAbortApprovalOnResumeFailure(
            bool attemptedResume,
            bool resumeSucceeded)
        {
            return attemptedResume && !resumeSucceeded;
        }

        /// <summary>
        /// Final approval resumes every still-running paused clock that was
        /// under a configured pause (Response and Resolution independently).
        /// Pure multi-clock apply for regression without EF6.
        /// Pre-flights the calendar gate so a failure leaves every clock
        /// untouched (mirrors ambient-transaction rollback semantics).
        /// </summary>
        public static bool TryApplyApprovalResumeAll(
            ApprovalCompletionClockState[] clocks,
            DateTime resumedAt,
            bool previousWasConfiguredPause,
            bool newIsConfiguredPause,
            int? calendarCompanyId,
            SlaCalendarVersionDto calendarOrNull)
        {
            if (clocks == null || clocks.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < clocks.Length; i++)
            {
                if (!ShouldResumePausedClock(
                    clocks[i].StoppedAt,
                    clocks[i].PausedAt,
                    previousWasConfiguredPause,
                    newIsConfiguredPause))
                {
                    continue;
                }

                if (SlaClockResumeRules.SelectOwnedCalendar(
                        clocks[i].CompanyId,
                        calendarCompanyId,
                        calendarOrNull) == null)
                {
                    return false;
                }
            }

            for (var i = 0; i < clocks.Length; i++)
            {
                if (!ShouldResumePausedClock(
                    clocks[i].StoppedAt,
                    clocks[i].PausedAt,
                    previousWasConfiguredPause,
                    newIsConfiguredPause))
                {
                    continue;
                }

                if (!TryApplyApprovalResume(
                    clocks[i],
                    resumedAt,
                    previousWasConfiguredPause,
                    newIsConfiguredPause,
                    calendarCompanyId,
                    calendarOrNull))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// After approval resume, only running (unpaused, unstopped) clocks
        /// remain eligible for warning/breach evaluation.
        /// </summary>
        public static bool IsEligibleForMonitorWarningOrBreach(
            DateTime? stoppedAt,
            DateTime? pausedAt)
        {
            return !stoppedAt.HasValue && !pausedAt.HasValue;
        }
    }
}
