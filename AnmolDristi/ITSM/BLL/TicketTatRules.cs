// ========================================================================
// When: 2026-12-03
// What: Pure Closure TAT (Assigned → Closed) and Resolution TAT
//       (In Progress → Resolved) measurement using fixed timestamps and
//       SlaBusinessTimeCalculator. Does not mutate TicketSlaClock rows.
// Why:  Product TAT windows differ from SLA Response/Resolution clock
//       starts (create-time). No AssignedOn column exists; assignment
//       start is derived from create vs first Unassigned→assignee audit.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class TatAuditEvent
    {
        public string ActionType { get; set; }

        public string OldValue { get; set; }

        public string NewValue { get; set; }

        public DateTime ActionedOn { get; set; }
    }

    public sealed class TatPauseInterval
    {
        public DateTime PausedAt { get; set; }

        public DateTime? ResumedAt { get; set; }
    }

    public sealed class TicketTatMeasurement
    {
        public DateTime? AssignmentStart { get; set; }

        public DateTime? ClosedOn { get; set; }

        public double? ClosureBusinessHours { get; set; }

        public DateTime? ProcessingStart { get; set; }

        public DateTime? ResolvedOn { get; set; }

        public double? ResolutionBusinessHours { get; set; }
    }

    /// <summary>
    /// Pause-status load result. Distinguishes "valid policy with zero
    /// configured pauses" from "missing / cross-company / inconsistent
    /// policy references" so TAT cannot silently ignore pause periods.
    /// </summary>
    public sealed class TatPauseConfiguration
    {
        private TatPauseConfiguration(bool isConfigurationValid, List<string> pauseStatusNames)
        {
            IsConfigurationValid = isConfigurationValid;
            PauseStatusNames = pauseStatusNames ?? new List<string>();
        }

        /// <summary>
        /// False when clock→snapshot→policy is missing or tenant-inconsistent.
        /// Callers must treat Closure/Resolution hour metrics as unavailable.
        /// </summary>
        public bool IsConfigurationValid { get; private set; }

        public List<string> PauseStatusNames { get; private set; }

        /// <summary>Valid policy/snapshot chain; pause list may be empty.</summary>
        public static TatPauseConfiguration Valid(IEnumerable<string> pauseStatusNames)
        {
            return new TatPauseConfiguration(
                true,
                (pauseStatusNames ?? Enumerable.Empty<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim())
                    .ToList());
        }

        /// <summary>
        /// No TicketSlaClock row — nothing to pause-exclude; hour metrics
        /// still require a valid company-owned calendar.
        /// </summary>
        public static TatPauseConfiguration NoClockBound()
        {
            return Valid(Enumerable.Empty<string>());
        }

        /// <summary>
        /// Missing or cross-company / PolicyId-mismatched configuration.
        /// </summary>
        public static TatPauseConfiguration Invalid()
        {
            return new TatPauseConfiguration(false, new List<string>());
        }
    }

    /// <summary>
    /// Production calculation helpers for the two approved TAT windows.
    /// </summary>
    public static class TicketTatRules
    {
        public const string StatusInProgress = "In Progress";

        public const string StatusResolved = "Resolved";

        public const string ActionStatusChange = "StatusChange";

        public const string ActionReassignment = "Reassignment";

        public const string UnassignedValue = "Unassigned";

        public const string MetricResponse = "Response";

        public const string MetricResolution = "Resolution";

        /// <summary>
        /// First assignment timestamp. Create-time assignee → <paramref name="createdOn"/>.
        /// Otherwise earliest Reassignment from Unassigned. Later reassignment
        /// does not move the start. Null when never assigned.
        /// </summary>
        public static DateTime? ResolveAssignmentStart(
            DateTime createdOn,
            bool createdWithAssignee,
            IEnumerable<TatAuditEvent> audits)
        {
            var firstClaim = (audits ?? Enumerable.Empty<TatAuditEvent>())
                .Where(a => string.Equals(a.ActionType, ActionReassignment, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(a.OldValue, UnassignedValue, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(a.NewValue)
                    && !string.Equals(a.NewValue, UnassignedValue, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.ActionedOn)
                .Select(a => (DateTime?)a.ActionedOn)
                .FirstOrDefault();

            if (firstClaim.HasValue)
            {
                // Claim after create-unassigned (or after an explicit unassign path).
                // If create also had an assignee, the earlier CreatedOn still wins.
                if (createdWithAssignee && createdOn <= firstClaim.Value)
                {
                    return createdOn;
                }

                return firstClaim;
            }

            return createdWithAssignee ? (DateTime?)createdOn : null;
        }

        /// <summary>
        /// Processing start for Resolution TAT. After a reopen
        /// (Resolved → In Progress), use the latest such In Progress.
        /// Otherwise the first entry to In Progress.
        /// </summary>
        public static DateTime? ResolveProcessingStart(IEnumerable<TatAuditEvent> audits)
        {
            var statusChanges = (audits ?? Enumerable.Empty<TatAuditEvent>())
                .Where(a => string.Equals(a.ActionType, ActionStatusChange, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.ActionedOn)
                .ToList();

            DateTime? latestReopenInProgress = null;
            foreach (var change in statusChanges)
            {
                if (string.Equals(change.OldValue, StatusResolved, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(change.NewValue, StatusInProgress, StringComparison.OrdinalIgnoreCase))
                {
                    latestReopenInProgress = change.ActionedOn;
                }
            }

            if (latestReopenInProgress.HasValue)
            {
                return latestReopenInProgress;
            }

            return statusChanges
                .Where(a => string.Equals(a.NewValue, StatusInProgress, StringComparison.OrdinalIgnoreCase))
                .Select(a => (DateTime?)a.ActionedOn)
                .FirstOrDefault();
        }

        /// <summary>
        /// Current-cycle resolution end. A historical Ticket.ResolvedOn that
        /// predates the current processing start (typical after reopen, where
        /// ResolvedOn is retained) is rejected. Prefer the latest
        /// StatusChange into Resolved at/after processing start; otherwise
        /// accept ticketResolvedOn only when it is chronologically valid.
        /// </summary>
        public static DateTime? ResolveCurrentCycleResolvedOn(
            IEnumerable<TatAuditEvent> audits,
            DateTime? processingStart,
            DateTime? ticketResolvedOn)
        {
            if (!processingStart.HasValue)
            {
                return null;
            }

            DateTime? latestResolvedAfterStart = null;
            foreach (var change in (audits ?? Enumerable.Empty<TatAuditEvent>())
                .Where(a => string.Equals(a.ActionType, ActionStatusChange, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.ActionedOn))
            {
                if (string.Equals(change.NewValue, StatusResolved, StringComparison.OrdinalIgnoreCase)
                    && change.ActionedOn >= processingStart.Value)
                {
                    latestResolvedAfterStart = change.ActionedOn;
                }
            }

            if (latestResolvedAfterStart.HasValue)
            {
                return latestResolvedAfterStart;
            }

            if (ticketResolvedOn.HasValue && ticketResolvedOn.Value >= processingStart.Value)
            {
                return ticketResolvedOn;
            }

            return null;
        }

        /// <summary>
        /// Tenant gate for SLA policy / calendar ownership. Cross-company
        /// references are rejected by callers (unavailable metrics).
        /// </summary>
        public static bool AcceptsCompanyScopedReference(
            int ticketCompanyId,
            int referenceCompanyId)
        {
            return ticketCompanyId > 0 && referenceCompanyId == ticketCompanyId;
        }

        /// <summary>
        /// Fail-closed validation of TicketSlaClock.PolicyId against the
        /// company-owned snapshot and policy. Requires:
        /// snapshot present + snapshot.CompanyId == ticket company,
        /// snapshot.PolicyId == clock.PolicyId,
        /// policy present + policy.CompanyId == ticket company.
        /// </summary>
        public static bool TryValidateClockPolicyReferences(
            int ticketCompanyId,
            int clockPolicyId,
            int? snapshotCompanyId,
            int? snapshotPolicyId,
            int? policyCompanyId)
        {
            if (ticketCompanyId <= 0 || clockPolicyId <= 0)
            {
                return false;
            }

            if (!snapshotCompanyId.HasValue
                || !AcceptsCompanyScopedReference(ticketCompanyId, snapshotCompanyId.Value))
            {
                return false;
            }

            if (!snapshotPolicyId.HasValue || snapshotPolicyId.Value != clockPolicyId)
            {
                return false;
            }

            if (!policyCompanyId.HasValue
                || !AcceptsCompanyScopedReference(ticketCompanyId, policyCompanyId.Value))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// TicketSlaClock.CalendarVersionId must equal
        /// SlaPolicySnapshot.CalendarVersionId.
        /// </summary>
        public static bool TryValidateClockSnapshotCalendarConsistency(
            int clockCalendarVersionId,
            int? snapshotCalendarVersionId)
        {
            return clockCalendarVersionId > 0
                && snapshotCalendarVersionId.HasValue
                && snapshotCalendarVersionId.Value == clockCalendarVersionId;
        }

        /// <summary>
        /// Full clock binding: policy/snapshot ownership plus
        /// clock.CalendarVersionId == snapshot.CalendarVersionId.
        /// Shared by TAT and lifecycle validation.
        /// </summary>
        public static bool TryValidateClockBinding(
            int ticketCompanyId,
            int clockPolicyId,
            int clockCalendarVersionId,
            int? snapshotCompanyId,
            int? snapshotPolicyId,
            int? snapshotCalendarVersionId,
            int? policyCompanyId)
        {
            return TryValidateClockPolicyReferences(
                    ticketCompanyId,
                    clockPolicyId,
                    snapshotCompanyId,
                    snapshotPolicyId,
                    policyCompanyId)
                && TryValidateClockSnapshotCalendarConsistency(
                    clockCalendarVersionId,
                    snapshotCalendarVersionId);
        }

        /// <summary>
        /// Calendar ownership gate used by TicketTatService projections
        /// (SlaCalendar.CompanyId must equal the ticket company).
        /// </summary>
        public static bool TryValidateCalendarOwnership(
            int ticketCompanyId,
            int? calendarCompanyId)
        {
            return calendarCompanyId.HasValue
                && AcceptsCompanyScopedReference(ticketCompanyId, calendarCompanyId.Value);
        }

        /// <summary>
        /// True when Closure and Resolution hour metrics must both be
        /// unavailable (invalid pause policy/snapshot configuration).
        /// </summary>
        public static bool MakesHourMetricsUnavailable(TatPauseConfiguration pauseConfiguration)
        {
            return pauseConfiguration == null || !pauseConfiguration.IsConfigurationValid;
        }

        /// <summary>
        /// One TicketSlaClock row plus loaded ownership fields for multi-clock
        /// TAT validation (pure-rule / TicketTatService).
        /// </summary>
        public sealed class TatClockReference
        {
            public string MetricCode { get; set; }

            public int PolicyId { get; set; }

            public int SnapshotId { get; set; }

            public int CalendarVersionId { get; set; }

            public int? SnapshotCompanyId { get; set; }

            public int? SnapshotPolicyId { get; set; }

            public int? SnapshotCalendarVersionId { get; set; }

            public int? PolicyCompanyId { get; set; }

            public int? CalendarCompanyId { get; set; }
        }

        /// <summary>
        /// Result of validating the full company-scoped clock set for a ticket.
        /// </summary>
        public sealed class TatClockSetValidation
        {
            public bool HasClocks { get; set; }

            public bool IsValid { get; set; }

            public int SharedPolicyId { get; set; }

            public int SharedSnapshotId { get; set; }

            public int SharedCalendarVersionId { get; set; }
        }

        /// <summary>
        /// Validate every clock: snapshot/policy ownership + PolicyId match +
        /// clock.CalendarVersionId == snapshot.CalendarVersionId + calendar
        /// company ownership. Then require a shared PolicyId, SnapshotId and
        /// CalendarVersionId across the set (Response and Resolution must not
        /// diverge). One invalid clock fails the set — a valid peer must not
        /// mask it. Empty set is valid (no clocks bound).
        /// </summary>
        public static TatClockSetValidation ValidateTatClockSet(
            int ticketCompanyId,
            IEnumerable<TatClockReference> clocks)
        {
            var list = (clocks ?? Enumerable.Empty<TatClockReference>()).ToList();
            if (list.Count == 0)
            {
                return new TatClockSetValidation
                {
                    HasClocks = false,
                    IsValid = true
                };
            }

            if (ticketCompanyId <= 0)
            {
                return new TatClockSetValidation { HasClocks = true, IsValid = false };
            }

            foreach (var clock in list)
            {
                if (clock == null
                    || !TryValidateClockBinding(
                        ticketCompanyId,
                        clock.PolicyId,
                        clock.CalendarVersionId,
                        clock.SnapshotCompanyId,
                        clock.SnapshotPolicyId,
                        clock.SnapshotCalendarVersionId,
                        clock.PolicyCompanyId)
                    || !TryValidateCalendarOwnership(ticketCompanyId, clock.CalendarCompanyId))
                {
                    return new TatClockSetValidation { HasClocks = true, IsValid = false };
                }
            }

            var sharedPolicyId = list[0].PolicyId;
            var sharedSnapshotId = list[0].SnapshotId;
            var sharedCalendarVersionId = list[0].CalendarVersionId;
            if (list.Any(c =>
                c.PolicyId != sharedPolicyId
                || c.SnapshotId != sharedSnapshotId
                || c.CalendarVersionId != sharedCalendarVersionId
                || !c.SnapshotCalendarVersionId.HasValue
                || c.SnapshotCalendarVersionId.Value != sharedCalendarVersionId))
            {
                return new TatClockSetValidation { HasClocks = true, IsValid = false };
            }

            // Explicit Response / Resolution shared-configuration invariant.
            TatClockReference response = null;
            TatClockReference resolution = null;
            foreach (var clock in list)
            {
                if (string.Equals(clock.MetricCode, MetricResponse, StringComparison.OrdinalIgnoreCase))
                {
                    response = clock;
                }
                else if (string.Equals(clock.MetricCode, MetricResolution, StringComparison.OrdinalIgnoreCase))
                {
                    resolution = clock;
                }
            }

            if (response != null && resolution != null)
            {
                if (response.PolicyId != resolution.PolicyId
                    || response.SnapshotId != resolution.SnapshotId
                    || response.CalendarVersionId != resolution.CalendarVersionId
                    || response.SnapshotCalendarVersionId != resolution.SnapshotCalendarVersionId)
                {
                    return new TatClockSetValidation { HasClocks = true, IsValid = false };
                }
            }

            return new TatClockSetValidation
            {
                HasClocks = true,
                IsValid = true,
                SharedPolicyId = sharedPolicyId,
                SharedSnapshotId = sharedSnapshotId,
                SharedCalendarVersionId = sharedCalendarVersionId
            };
        }

        /// <summary>
        /// Build pause intervals inside [windowStart, windowEnd] from status
        /// transitions into/out of configured pause status names.
        /// Open-ended pause (still paused at end) closes at windowEnd.
        /// </summary>
        public static List<TatPauseInterval> BuildPauseIntervals(
            IEnumerable<TatAuditEvent> audits,
            IEnumerable<string> configuredPauseStatuses,
            DateTime windowStart,
            DateTime windowEnd)
        {
            var result = new List<TatPauseInterval>();
            if (windowEnd <= windowStart)
            {
                return result;
            }

            var pauseSet = new HashSet<string>(
                (configuredPauseStatuses ?? Enumerable.Empty<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim()),
                StringComparer.OrdinalIgnoreCase);

            if (pauseSet.Count == 0)
            {
                return result;
            }

            DateTime? pausedAt = null;
            foreach (var change in (audits ?? Enumerable.Empty<TatAuditEvent>())
                .Where(a => string.Equals(a.ActionType, ActionStatusChange, StringComparison.OrdinalIgnoreCase))
                .OrderBy(a => a.ActionedOn))
            {
                var enteringPause = !string.IsNullOrWhiteSpace(change.NewValue)
                    && pauseSet.Contains(change.NewValue.Trim());
                var leavingPause = pausedAt.HasValue
                    && !string.IsNullOrWhiteSpace(change.OldValue)
                    && pauseSet.Contains(change.OldValue.Trim())
                    && !enteringPause;

                if (!pausedAt.HasValue && enteringPause && change.ActionedOn < windowEnd)
                {
                    pausedAt = change.ActionedOn < windowStart ? windowStart : change.ActionedOn;
                }
                else if (leavingPause)
                {
                    var resumeAt = change.ActionedOn > windowEnd ? windowEnd : change.ActionedOn;
                    if (resumeAt > pausedAt.Value)
                    {
                        result.Add(new TatPauseInterval
                        {
                            PausedAt = pausedAt.Value,
                            ResumedAt = resumeAt
                        });
                    }

                    pausedAt = null;
                    if (enteringPause && change.ActionedOn < windowEnd)
                    {
                        pausedAt = change.ActionedOn < windowStart ? windowStart : change.ActionedOn;
                    }
                }
            }

            if (pausedAt.HasValue && windowEnd > pausedAt.Value)
            {
                result.Add(new TatPauseInterval
                {
                    PausedAt = pausedAt.Value,
                    ResumedAt = windowEnd
                });
            }

            return result;
        }

        /// <summary>
        /// Elapsed business hours on the calendar between start and end,
        /// excluding configured pause intervals. Uses production
        /// <see cref="SlaBusinessTimeCalculator.BusinessHoursBetween"/>.
        /// Missing or chronologically invalid ends yield null (never a
        /// completed zero-hour metric).
        /// </summary>
        public static double? ComputeElapsedBusinessHours(
            DateTime? start,
            DateTime? end,
            IEnumerable<TatPauseInterval> pauses,
            SlaCalendarVersionDto calendar)
        {
            if (!start.HasValue || !end.HasValue || calendar == null)
            {
                return null;
            }

            if (end.Value <= start.Value)
            {
                return null;
            }

            var segments = BuildActiveSegments(start.Value, end.Value, pauses);
            double total = 0;
            foreach (var segment in segments)
            {
                total += SlaBusinessTimeCalculator.BusinessHoursBetween(
                    segment.Item1, segment.Item2, calendar);
            }

            return total;
        }

        public static TicketTatMeasurement Measure(
            DateTime createdOn,
            bool createdWithAssignee,
            DateTime? resolvedOn,
            DateTime? closedOn,
            IEnumerable<TatAuditEvent> audits,
            IEnumerable<string> configuredPauseStatuses,
            SlaCalendarVersionDto calendar)
        {
            return Measure(
                createdOn,
                createdWithAssignee,
                resolvedOn,
                closedOn,
                audits,
                TatPauseConfiguration.Valid(configuredPauseStatuses),
                calendar);
        }

        /// <summary>
        /// Measure Closure/Resolution TAT. When
        /// <paramref name="pauseConfiguration"/> is invalid (missing or
        /// cross-company policy/snapshot), hour metrics are unavailable even
        /// if <paramref name="calendar"/> is otherwise valid — fail closed
        /// rather than silently ignoring configured pause periods.
        /// </summary>
        public static TicketTatMeasurement Measure(
            DateTime createdOn,
            bool createdWithAssignee,
            DateTime? resolvedOn,
            DateTime? closedOn,
            IEnumerable<TatAuditEvent> audits,
            TatPauseConfiguration pauseConfiguration,
            SlaCalendarVersionDto calendar)
        {
            var pauseConfig = pauseConfiguration ?? TatPauseConfiguration.Invalid();
            var effectiveCalendar = pauseConfig.IsConfigurationValid ? calendar : null;
            var pauseNames = pauseConfig.IsConfigurationValid
                ? (IEnumerable<string>)pauseConfig.PauseStatusNames
                : Enumerable.Empty<string>();

            var auditList = (audits ?? Enumerable.Empty<TatAuditEvent>()).ToList();
            var assignmentStart = ResolveAssignmentStart(createdOn, createdWithAssignee, auditList);
            var processingStart = ResolveProcessingStart(auditList);
            var cycleResolvedOn = ResolveCurrentCycleResolvedOn(
                auditList, processingStart, resolvedOn);

            var closurePauses = assignmentStart.HasValue && closedOn.HasValue
                ? BuildPauseIntervals(
                    auditList, pauseNames, assignmentStart.Value, closedOn.Value)
                : new List<TatPauseInterval>();

            var resolutionPauses = processingStart.HasValue && cycleResolvedOn.HasValue
                ? BuildPauseIntervals(
                    auditList, pauseNames, processingStart.Value, cycleResolvedOn.Value)
                : new List<TatPauseInterval>();

            return new TicketTatMeasurement
            {
                AssignmentStart = assignmentStart,
                ClosedOn = closedOn,
                ClosureBusinessHours = ComputeElapsedBusinessHours(
                    assignmentStart, closedOn, closurePauses, effectiveCalendar),
                ProcessingStart = processingStart,
                ResolvedOn = cycleResolvedOn,
                ResolutionBusinessHours = ComputeElapsedBusinessHours(
                    processingStart, cycleResolvedOn, resolutionPauses, effectiveCalendar)
            };
        }

        /// <summary>
        /// True when a stopped clock must remain untouched by TAT display logic.
        /// </summary>
        public static bool MustPreserveStoppedClock(DateTime? stoppedAt, string stopReason)
        {
            return stoppedAt.HasValue;
        }

        private static List<Tuple<DateTime, DateTime>> BuildActiveSegments(
            DateTime start,
            DateTime end,
            IEnumerable<TatPauseInterval> pauses)
        {
            var segments = new List<Tuple<DateTime, DateTime>>();
            var cursor = start;
            foreach (var pause in (pauses ?? Enumerable.Empty<TatPauseInterval>())
                .Where(p => p.ResumedAt.HasValue && p.ResumedAt.Value > p.PausedAt)
                .OrderBy(p => p.PausedAt))
            {
                var pauseStart = pause.PausedAt < start ? start : pause.PausedAt;
                var pauseEnd = pause.ResumedAt.Value > end ? end : pause.ResumedAt.Value;
                if (pauseEnd <= start || pauseStart >= end)
                {
                    continue;
                }

                if (pauseStart > cursor)
                {
                    segments.Add(Tuple.Create(cursor, pauseStart));
                }

                if (pauseEnd > cursor)
                {
                    cursor = pauseEnd;
                }
            }

            if (cursor < end)
            {
                segments.Add(Tuple.Create(cursor, end));
            }

            return segments;
        }
    }
}
