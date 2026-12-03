// ========================================================================
// When: 2026-12-03
// What: Pure rejection SLA-clock stop decisions + in-memory apply used by
//       SlaClockService.OnTicketRejected (and tests without EF6).
// Why: RejectTicket must stop every still-running clock at the rejection
//      timestamp with StopReason = selected terminal status (Rejected or
//      Cancelled), finalise any active pause first, and never overwrite a
//      clock that already stopped. Cross-company calendars are never used
//      for due-date adjustment; the clock still stops at rejection time.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Mutable clock fields exercised by rejection-stop pure apply.
    /// Mirrors TicketSlaClock columns touched by OnTicketRejected.
    /// </summary>
    public sealed class RejectionClockState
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

    public static class SlaRejectionClockRules
    {
        /// <summary>
        /// StopReason equals the terminal lifecycle status already chosen by
        /// <see cref="RejectionStatusRules.ResolveTerminalStatusName"/> —
        /// Prefer Rejected; fallback Cancelled. Does not invent a third value.
        /// </summary>
        public static string ResolveStopReason(string terminalStatusName)
        {
            if (string.IsNullOrWhiteSpace(terminalStatusName))
            {
                return null;
            }

            var name = terminalStatusName.Trim();
            if (string.Equals(name, RejectionStatusRules.PreferredStatus, StringComparison.Ordinal)
                || string.Equals(name, RejectionStatusRules.FallbackStatus, StringComparison.Ordinal))
            {
                return name;
            }

            // Caller already resolved via RejectionStatusRules; accept exact name.
            return name;
        }

        /// <summary>
        /// Already-stopped clocks are left untouched.
        /// </summary>
        public static bool ShouldStopClock(DateTime? stoppedAt)
        {
            return !stoppedAt.HasValue;
        }

        public static bool MustFinalizePauseBeforeStop(DateTime? pausedAt)
        {
            return pausedAt.HasValue;
        }

        /// <summary>
        /// Production-shaped apply: skip if already stopped; finalise pause
        /// with a same-company calendar when available; otherwise wall-clock
        /// finalise without due adjustment (never use a cross-company
        /// calendar); set StoppedAt/StopReason; preserve ClockStart.
        /// Returns true when this call stopped the clock.
        /// </summary>
        public static bool TryApplyRejectionStop(
            RejectionClockState clock,
            DateTime rejectionAt,
            string terminalStatusName,
            int? calendarCompanyId,
            SlaCalendarVersionDto calendarOrNull)
        {
            if (clock == null || !ShouldStopClock(clock.StoppedAt))
            {
                return false;
            }

            var stopReason = ResolveStopReason(terminalStatusName);
            if (stopReason == null)
            {
                return false;
            }

            var clockStartBefore = clock.ClockStart;

            if (clock.PausedAt.HasValue)
            {
                var targetDue = clock.TargetDue;
                var warningDue = clock.WarningDue;
                var pausedAt = clock.PausedAt;
                var accumulated = clock.AccumulatedPauseMinutes;

                var outcome = SlaClockResumeRules.TryResume(
                    ref targetDue,
                    ref warningDue,
                    ref pausedAt,
                    ref accumulated,
                    rejectionAt,
                    clock.CompanyId,
                    calendarCompanyId,
                    calendarOrNull);

                if (outcome == SlaClockResumeRules.ResumeOutcome.Resumed)
                {
                    clock.TargetDue = targetDue;
                    clock.WarningDue = warningDue;
                    clock.PausedAt = pausedAt;
                    clock.AccumulatedPauseMinutes = accumulated;
                }
                else
                {
                    // Missing / cross-company calendar: still stop; do not
                    // compute dues from a foreign calendar.
                    SlaClockResumeRules.FinalizePauseWithoutDueAdjustment(
                        ref pausedAt, ref accumulated, rejectionAt);
                    clock.PausedAt = pausedAt;
                    clock.AccumulatedPauseMinutes = accumulated;
                }
            }

            clock.StoppedAt = rejectionAt;
            clock.StopReason = stopReason;

            // Guard: ClockStart must never move.
            clock.ClockStart = clockStartBefore;
            return true;
        }

        /// <summary>
        /// Convenience overload: treats a non-null calendar as owned by
        /// <paramref name="clock"/>.CompanyId (same-company test helper).
        /// Clocks with unset CompanyId default to tenant 1.
        /// </summary>
        public static bool TryApplyRejectionStop(
            RejectionClockState clock,
            DateTime rejectionAt,
            string terminalStatusName,
            SlaCalendarVersionDto calendarOrNull)
        {
            if (clock != null && clock.CompanyId <= 0)
            {
                clock.CompanyId = 1;
            }

            int? calendarCompanyId = calendarOrNull == null || clock == null
                ? (int?)null
                : clock.CompanyId;

            return TryApplyRejectionStop(
                clock, rejectionAt, terminalStatusName, calendarCompanyId, calendarOrNull);
        }

        /// <summary>
        /// Stopped clocks are excluded from further warning/breach evaluation.
        /// </summary>
        public static bool IsEligibleForMonitorWarningOrBreach(
            DateTime? stoppedAt,
            DateTime? pausedAt)
        {
            return !stoppedAt.HasValue && !pausedAt.HasValue;
        }
    }
}
