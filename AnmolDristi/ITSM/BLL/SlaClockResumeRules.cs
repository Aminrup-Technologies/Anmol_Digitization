// ========================================================================
// When: 2026-12-03
// What: Pure tenant-safe SLA clock resume decisions shared by
//       SlaClockService.ResumeClock, approval completion, and rejection stop.
// Why:  Resuming from a cross-company or missing calendar must not clear
//       PausedAt while leaving stale TargetDue/WarningDue. Approval
//       transactions fail closed; rejection still stops at the reject time.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class SlaClockResumeRules
    {
        public const string CalendarUnavailableMessage =
            "Cannot resume SLA clock: calendar is missing or not owned by the ticket company.";

        public const string SnapshotUnavailableMessage =
            "Cannot resume SLA clock: policy snapshot is missing or not owned by the ticket company.";

        public enum ResumeOutcome
        {
            NotPaused = 0,
            Resumed = 1,
            CalendarUnavailable = 2
        }

        /// <summary>
        /// Calendar version is usable only when its parent SlaCalendar.CompanyId
        /// matches the clock's CompanyId.
        /// </summary>
        public static bool AcceptsCalendarForClock(
            int clockCompanyId,
            int? calendarCompanyId)
        {
            return clockCompanyId > 0
                && calendarCompanyId.HasValue
                && calendarCompanyId.Value == clockCompanyId;
        }

        /// <summary>
        /// Loaded projection must be the clock's CalendarVersionId.
        /// </summary>
        public static bool AcceptsCalendarVersion(
            int clockCalendarVersionId,
            int loadedCalendarVersionId)
        {
            return clockCalendarVersionId > 0
                && loadedCalendarVersionId == clockCalendarVersionId;
        }

        /// <summary>
        /// A still-running paused clock with no usable company-owned snapshot
        /// cannot safely leave a pause — ambient transaction must abort.
        /// </summary>
        public static bool MustAbortWhenSnapshotUnavailable(
            DateTime? stoppedAt,
            DateTime? pausedAt,
            bool snapshotAvailable)
        {
            return !stoppedAt.HasValue && pausedAt.HasValue && !snapshotAvailable;
        }

        /// <summary>
        /// Returns <paramref name="calendar"/> only when ownership matches;
        /// otherwise null (do not calculate due dates from it).
        /// </summary>
        public static SlaCalendarVersionDto SelectOwnedCalendar(
            int clockCompanyId,
            int? calendarCompanyId,
            SlaCalendarVersionDto calendar)
        {
            if (calendar == null
                || !AcceptsCalendarForClock(clockCompanyId, calendarCompanyId))
            {
                return null;
            }

            return calendar;
        }

        /// <summary>
        /// Pure resume apply. On <see cref="ResumeOutcome.CalendarUnavailable"/>
        /// the clock fields are left unchanged (PausedAt stays set;
        /// TargetDue/WarningDue stay frozen).
        /// </summary>
        public static ResumeOutcome TryResume(
            ref DateTime targetDue,
            ref DateTime? warningDue,
            ref DateTime? pausedAt,
            ref int accumulatedPauseMinutes,
            DateTime now,
            int clockCompanyId,
            int? calendarCompanyId,
            SlaCalendarVersionDto calendar)
        {
            if (!pausedAt.HasValue)
            {
                return ResumeOutcome.NotPaused;
            }

            var usable = SelectOwnedCalendar(clockCompanyId, calendarCompanyId, calendar);
            if (usable == null)
            {
                return ResumeOutcome.CalendarUnavailable;
            }

            var paused = pausedAt.Value;
            accumulatedPauseMinutes += (int)Math.Max(0, (now - paused).TotalMinutes);
            SlaBusinessTimeCalculator.ResumeDueDates(
                paused, now, ref targetDue, ref warningDue, usable);
            pausedAt = null;
            return ResumeOutcome.Resumed;
        }

        /// <summary>
        /// Wall-clock pause finalisation without due-date adjustment.
        /// Used by rejection / Response / Resolution stop when the calendar
        /// is missing or cross-company — clock must still stop, but dues
        /// must not be computed from a foreign calendar.
        /// </summary>
        public static void FinalizePauseWithoutDueAdjustment(
            ref DateTime? pausedAt,
            ref int accumulatedPauseMinutes,
            DateTime now)
        {
            if (!pausedAt.HasValue)
            {
                return;
            }

            accumulatedPauseMinutes += (int)Math.Max(
                0, (now - pausedAt.Value).TotalMinutes);
            pausedAt = null;
        }

        /// <summary>
        /// ApproveTicket / ChangeStatus must roll back when a paused clock
        /// cannot safely resume (missing or cross-company calendar).
        /// </summary>
        public static bool ShouldFailApprovalTransaction(ResumeOutcome outcome)
        {
            return outcome == ResumeOutcome.CalendarUnavailable;
        }

        /// <summary>
        /// Same fail-closed gate for non-terminal status transitions that
        /// resume via OnStatusChanged → RequireResumeClock.
        /// </summary>
        public static bool ShouldFailStatusChangeTransaction(ResumeOutcome outcome)
        {
            return outcome == ResumeOutcome.CalendarUnavailable;
        }
    }
}
