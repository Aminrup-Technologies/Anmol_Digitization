// ========================================================================
// When: 2026-11-26 / 2026-11-29
// What: Bind/pause/stop Response+Resolution ticket SLA clocks (R7.1).
//       2026-12-03: RejectTicket calls OnTicketRejected — finalise pause then
//       stop every still-running clock with StopReason = terminal status.
//       2026-12-03: ResumeClock tenant-gates calendar via SlaCalendar.CompanyId
//       (AsNoTracking Select DTO); fail-closed for approval/status resume;
//       stop/reject paths finalise pause without foreign due calc.
//       2026-12-03: OnStatusChanged / OnApprovalCompleted validate every
//       running clock's Snapshot+Policy ownership (PolicyId match) via
//       SlaClockPolicyOwnershipRules — invalid chain aborts the transaction.
// Why:  Immutable snapshots at create; lifecycle hooks share one transaction.
//       Snapshot insert serializes with calendar admin via SlaCalendarConcurrency.
//       No System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class TicketSlaClockDto
    {
        public int Id { get; set; }

        public int TicketId { get; set; }

        public string MetricCode { get; set; }

        public DateTime ClockStart { get; set; }

        public DateTime TargetDue { get; set; }

        public DateTime? WarningDue { get; set; }

        public DateTime? PausedAt { get; set; }

        public int AccumulatedPauseMinutes { get; set; }

        public DateTime? StoppedAt { get; set; }

        public string StopReason { get; set; }

        public string BreachState { get; set; }

        public int CalendarVersionId { get; set; }

        public double? RemainingBusinessHours { get; set; }

        /// <summary>Business hours from clock start to the due instant. Display only.</summary>
        public double? WindowBusinessHours { get; set; }
    }

    public class SlaClockService
    {
        public const string StopReasonResponseEvent = "ResponseEvent";
        public const string StopReasonResolved = "Resolved";
        // Rejection stop reasons are the terminal status name (Rejected or
        // Cancelled) from RejectionStatusRules — see OnTicketRejected.

        /// <summary>
        /// Bind Response + Resolution clocks for a newly persisted ticket.
        /// Fail-closed on ambiguous policy match (no clocks). Zero match = false.
        /// Caller owns the ambient EF transaction.
        /// </summary>
        /// <returns>True when both clocks were bound.</returns>
        public bool BindClocksForNewTicket(ItsmDbContext context, Ticket ticket, DateTime createdOn)
        {
            if (context == null || ticket == null || !ticket.CompanyId.HasValue)
            {
                return false;
            }

            if (context.TicketSlaClocks.Any(c => c.TicketId == ticket.Id))
            {
                return true;
            }

            var companyId = ticket.CompanyId.Value;
            var slaBranchId = ticket.BranchId;
            if (SlaCalendarBranchAccess.IsInstalled(context))
            {
                slaBranchId = SlaBranchCalendarRules.ResolveSlaBranchId(
                    ticket.ServiceBranchId, ticket.BranchId);
            }

            var dims = new SlaTicketDimensions
            {
                CompanyId = companyId,
                BranchId = slaBranchId,
                RequestTypeId = ticket.RequestTypeId,
                PriorityId = ticket.PriorityId,
                CategoryId = ticket.CategoryId,
                SubCategoryId = ticket.SubCategoryId,
                ItemId = ticket.ItemId,
                SupportGroupId = ticket.SupportGroupId
            };

            var rows = context.SlaApplicabilities
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId && a.IsActive)
                .Where(a => a.Policy.IsActive
                    && a.Policy.EffectiveFrom <= createdOn
                    && (a.Policy.EffectiveTo == null || a.Policy.EffectiveTo >= createdOn))
                .Select(a => new SlaApplicabilityRow
                {
                    Id = a.Id,
                    PolicyId = a.PolicyId,
                    BranchId = a.BranchId,
                    RequestTypeId = a.RequestTypeId,
                    PriorityId = a.PriorityId,
                    CategoryId = a.CategoryId,
                    SubCategoryId = a.SubCategoryId,
                    ItemId = a.ItemId,
                    SupportGroupId = a.SupportGroupId,
                    IsActive = a.IsActive
                })
                .ToList();

            string ambiguity;
            var policyId = SlaPolicyRules.ResolvePolicyId(rows, dims, out ambiguity);
            if (!policyId.HasValue)
            {
                return false;
            }

            var policy = context.SlaPolicies
                .Include(p => p.Targets)
                .Include(p => p.PauseStatuses)
                .FirstOrDefault(p => p.Id == policyId.Value && p.CompanyId == companyId && p.IsActive);
            if (policy == null)
            {
                return false;
            }

            var responseHours = policy.Targets
                .Where(t => t.MetricCode == SlaMetricDefinition.Response)
                .Select(t => (int?)t.TargetHours)
                .FirstOrDefault();
            var resolutionHours = policy.Targets
                .Where(t => t.MetricCode == SlaMetricDefinition.Resolution)
                .Select(t => (int?)t.TargetHours)
                .FirstOrDefault();
            if (!responseHours.HasValue || !resolutionHours.HasValue
                || responseHours.Value <= 0 || resolutionHours.Value <= 0)
            {
                return false;
            }

            if (context.Database.CurrentTransaction == null)
            {
                // Caller must own the ambient transaction so locks participate in it.
                return false;
            }

            // F2: serialize with admin calendar mutations before choosing the version
            // that will be referenced by the immutable snapshot.
            var bindCalendarId = ChooseBindCalendarId(
                context, companyId, slaBranchId, policy.CalendarId, createdOn);
            SlaCalendarConcurrency.LockCalendarVersionRange(context, bindCalendarId);

            var calendarVersion = LoadEffectiveCalendarVersion(context, bindCalendarId, createdOn);
            if (calendarVersion == null)
            {
                return false;
            }

            var calendarDto = ToCalendarDto(calendarVersion);
            var calendarError = SlaBusinessTimeCalculator.ValidateWorkingCalendar(calendarDto);
            if (calendarError != null)
            {
                return false;
            }

            try
            {
                var snapshot = new SlaPolicySnapshot
                {
                    PolicyId = policy.Id,
                    CompanyId = companyId,
                    CalendarVersionId = calendarVersion.Id,
                    CapturedOn = createdOn,
                    PayloadJson = BuildSnapshotJson(policy, calendarVersion)
                };
                context.SlaPolicySnapshots.Add(snapshot);
                context.SaveChanges();

                AddClock(
                    context,
                    ticket.Id,
                    companyId,
                    SlaMetricDefinition.Response,
                    policy.Id,
                    snapshot.Id,
                    calendarVersion.Id,
                    createdOn,
                    responseHours.Value,
                    policy.WarningPercent,
                    calendarDto);
                AddClock(
                    context,
                    ticket.Id,
                    companyId,
                    SlaMetricDefinition.Resolution,
                    policy.Id,
                    snapshot.Id,
                    calendarVersion.Id,
                    createdOn,
                    resolutionHours.Value,
                    policy.WarningPercent,
                    calendarDto);
                context.SaveChanges();
                return true;
            }
            catch (InvalidOperationException)
            {
                // Invalid calendar / exhausted BH search — fail closed (no clocks).
                return false;
            }
        }

        public void OnStatusChanged(
            ItsmDbContext context,
            Ticket ticket,
            string previousStatusName,
            string newStatusName,
            string actorCode,
            DateTime now)
        {
            if (context == null || ticket == null || !ticket.CompanyId.HasValue)
            {
                return;
            }

            var clocks = context.TicketSlaClocks
                .Where(c => c.TicketId == ticket.Id && c.CompanyId == ticket.CompanyId.Value)
                .ToList();
            if (clocks.Count == 0)
            {
                return;
            }

            var companyId = ticket.CompanyId.Value;
            // Validates every running clock's Snapshot+Policy chain first —
            // never continues with an empty pause list for a broken binding.
            var pauseNamesByPolicyId = LoadValidatedPauseNamesByPolicy(
                context, clocks, companyId);

            foreach (var clock in clocks)
            {
                if (clock.StoppedAt.HasValue)
                {
                    continue;
                }

                List<string> configured;
                if (!pauseNamesByPolicyId.TryGetValue(clock.PolicyId, out configured))
                {
                    configured = new List<string>();
                }

                var wasPaused = SlaPolicyRules.IsPauseStatus(configured, previousStatusName);
                var nowPaused = SlaPolicyRules.IsPauseStatus(configured, newStatusName);

                if (!wasPaused && nowPaused && !clock.PausedAt.HasValue)
                {
                    clock.PausedAt = now;
                }
                else if (wasPaused && !nowPaused && clock.PausedAt.HasValue)
                {
                    RequireResumeClock(context, clock, now);
                }
            }

            if (string.Equals(newStatusName, "In Progress", StringComparison.OrdinalIgnoreCase)
                && SlaPolicyRules.IsQualifyingSupportResponse(actorCode, ticket.RequesterCode, false))
            {
                StopResponseClock(context, ticket, now);
            }

            if (string.Equals(newStatusName, "Resolved", StringComparison.OrdinalIgnoreCase))
            {
                StopResolutionClock(context, ticket, now);
            }

            new SlaMonitorService().EvaluateTicketClocks(context, ticket.Id, ticket.CompanyId.Value, now);
        }

        /// <summary>
        /// Final-approval hook: resume company-scoped clocks that were paused
        /// under a configured pause status (typically Pending Approval) when
        /// the ticket moves to <paramref name="newStatusName"/>. Does
        /// <b>not</b> stop Response or Resolution — that is intentional;
        /// <see cref="OnStatusChanged"/> must not be reused here because an
        /// In Progress transition would stop Response for a qualifying actor.
        /// Already-stopped clocks are untouched. Same EF context/transaction
        /// as ApproveTicket.
        /// </summary>
        public void OnApprovalCompleted(
            ItsmDbContext context,
            Ticket ticket,
            string previousStatusName,
            string newStatusName,
            DateTime now)
        {
            if (context == null || ticket == null || !ticket.CompanyId.HasValue)
            {
                return;
            }

            if (!SlaApprovalCompletionRules.ShouldApplyApprovalCompletion(
                anyApprovalsStillPending: false,
                previousStatusName: previousStatusName))
            {
                return;
            }

            var clocks = context.TicketSlaClocks
                .Where(c => c.TicketId == ticket.Id && c.CompanyId == ticket.CompanyId.Value)
                .ToList();
            if (clocks.Count == 0)
            {
                return;
            }

            var companyId = ticket.CompanyId.Value;
            // Same ownership gate as OnStatusChanged — invalid chain aborts
            // ApproveTicket (status/approval/audit not committed).
            var pauseNamesByPolicyId = LoadValidatedPauseNamesByPolicy(
                context, clocks, companyId);

            // Deliberately omit StopResponseClock / StopResolutionClock.
            // SlaApprovalCompletionRules.ShouldStopResponseClock() is false.
            foreach (var clock in clocks)
            {
                if (clock.StoppedAt.HasValue)
                {
                    continue;
                }

                List<string> configured;
                if (!pauseNamesByPolicyId.TryGetValue(clock.PolicyId, out configured))
                {
                    configured = new List<string>();
                }

                var wasPaused = SlaPolicyRules.IsPauseStatus(configured, previousStatusName);
                var nowPaused = SlaPolicyRules.IsPauseStatus(configured, newStatusName);

                if (SlaApprovalCompletionRules.ShouldResumePausedClock(
                    clock.StoppedAt,
                    clock.PausedAt,
                    wasPaused,
                    nowPaused))
                {
                    // Fail closed: ApproveTicket catches and rolls back.
                    RequireResumeClock(context, clock, now);
                }
            }

            new SlaMonitorService().EvaluateTicketClocks(
                context, ticket.Id, companyId, now);
        }

        /// <summary>
        /// RejectTicket hook: stop every still-running company-scoped clock at
        /// <paramref name="now"/>. Finalises an active pause via
        /// <see cref="ResumeClock"/> first so no stopped row keeps PausedAt.
        /// StopReason is the terminal status name (Rejected preferred, else
        /// Cancelled). Already-stopped clocks are not overwritten. Same EF
        /// context/transaction as the caller.
        /// </summary>
        public void OnTicketRejected(
            ItsmDbContext context,
            Ticket ticket,
            string terminalStatusName,
            DateTime now)
        {
            if (context == null || ticket == null || !ticket.CompanyId.HasValue)
            {
                return;
            }

            var stopReason = SlaRejectionClockRules.ResolveStopReason(terminalStatusName);
            if (stopReason == null)
            {
                return;
            }

            var clocks = context.TicketSlaClocks
                .Where(c => c.TicketId == ticket.Id && c.CompanyId == ticket.CompanyId.Value)
                .ToList();
            if (clocks.Count == 0)
            {
                return;
            }

            foreach (var clock in clocks)
            {
                if (!SlaRejectionClockRules.ShouldStopClock(clock.StoppedAt))
                {
                    continue;
                }

                var clockStart = clock.ClockStart;

                if (clock.PausedAt.HasValue)
                {
                    // Tenant gate applies; rejection still stops even when the
                    // calendar cannot safely adjust dues.
                    ResumeOrFinalizePauseForStop(context, clock, now);
                }

                clock.StoppedAt = now;
                clock.StopReason = stopReason;
                clock.ClockStart = clockStart;
            }

            // Stopped clocks are skipped by EvaluateClock — no new warning/breach.
            new SlaMonitorService().EvaluateTicketClocks(
                context, ticket.Id, ticket.CompanyId.Value, now);
        }

        public void OnCommentAdded(
            ItsmDbContext context,
            Ticket ticket,
            string actorCode,
            bool isInternal,
            DateTime now)
        {
            if (context == null || ticket == null || !ticket.CompanyId.HasValue)
            {
                return;
            }

            if (!SlaPolicyRules.IsQualifyingSupportResponse(actorCode, ticket.RequesterCode, isInternal))
            {
                return;
            }

            StopResponseClock(context, ticket, now);
            new SlaMonitorService().EvaluateTicketClocks(context, ticket.Id, ticket.CompanyId.Value, now);
        }

        public List<TicketSlaClockDto> GetClocksForTicket(int ticketId, int companyId)
        {
            if (ticketId <= 0 || companyId <= 0)
            {
                return new List<TicketSlaClockDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var clocks = context.TicketSlaClocks
                    .AsNoTracking()
                    .Where(c => c.TicketId == ticketId && c.CompanyId == companyId)
                    .OrderBy(c => c.MetricCode)
                    .Select(c => new TicketSlaClockDto
                    {
                        Id = c.Id,
                        TicketId = c.TicketId,
                        MetricCode = c.MetricCode,
                        ClockStart = c.ClockStart,
                        TargetDue = c.TargetDue,
                        WarningDue = c.WarningDue,
                        PausedAt = c.PausedAt,
                        AccumulatedPauseMinutes = c.AccumulatedPauseMinutes,
                        StoppedAt = c.StoppedAt,
                        StopReason = c.StopReason,
                        BreachState = c.BreachState,
                        CalendarVersionId = c.CalendarVersionId
                    })
                    .ToList();

                FillRemainingBusinessHours(context, clocks);
                return clocks;
            }
        }

        private static void FillRemainingBusinessHours(ItsmDbContext context, List<TicketSlaClockDto> clocks)
        {
            if (clocks.Count == 0)
            {
                return;
            }

            var versionIds = clocks.Select(c => c.CalendarVersionId).Distinct().ToList();
            var versions = context.SlaCalendarVersions
                .AsNoTracking()
                .Include(v => v.BusinessHours)
                .Include(v => v.Holidays)
                .Include(v => v.Calendar)
                .Where(v => versionIds.Contains(v.Id))
                .ToList();

            var now = DateTime.Now;
            foreach (var clock in clocks)
            {
                var version = versions.FirstOrDefault(v => v.Id == clock.CalendarVersionId);
                if (version == null)
                {
                    continue;
                }

                try
                {
                    var calendar = ToCalendarDto(version);
                    clock.WindowBusinessHours = SlaBusinessTimeCalculator.BusinessHoursBetween(
                        clock.ClockStart, clock.TargetDue, calendar);
                    if (clock.StoppedAt.HasValue || clock.PausedAt.HasValue)
                    {
                        continue;
                    }

                    if (now >= clock.TargetDue)
                    {
                        clock.RemainingBusinessHours = 0;
                        continue;
                    }

                    clock.RemainingBusinessHours = SlaBusinessTimeCalculator.BusinessHoursBetween(
                        now, clock.TargetDue, calendar);
                }
                catch (InvalidOperationException)
                {
                    clock.RemainingBusinessHours = null;
                }
            }
        }

        private static void StopResponseClock(ItsmDbContext context, Ticket ticket, DateTime now)
        {
            var clock = context.TicketSlaClocks.FirstOrDefault(c =>
                c.TicketId == ticket.Id
                && c.CompanyId == ticket.CompanyId.Value
                && c.MetricCode == SlaMetricDefinition.Response
                && c.StoppedAt == null);
            if (clock == null)
            {
                return;
            }

            if (clock.PausedAt.HasValue)
            {
                ResumeOrFinalizePauseForStop(context, clock, now);
            }

            clock.StoppedAt = now;
            clock.StopReason = StopReasonResponseEvent;
        }

        private static void StopResolutionClock(ItsmDbContext context, Ticket ticket, DateTime now)
        {
            var clock = context.TicketSlaClocks.FirstOrDefault(c =>
                c.TicketId == ticket.Id
                && c.CompanyId == ticket.CompanyId.Value
                && c.MetricCode == SlaMetricDefinition.Resolution
                && c.StoppedAt == null);
            if (clock == null)
            {
                return;
            }

            if (clock.PausedAt.HasValue)
            {
                ResumeOrFinalizePauseForStop(context, clock, now);
            }

            clock.StoppedAt = now;
            clock.StopReason = StopReasonResolved;
        }

        /// <summary>
        /// For every running clock: require Snapshot exists, Snapshot.CompanyId
        /// and Policy.CompanyId match the ticket company,
        /// Snapshot.PolicyId == TicketSlaClock.PolicyId, and
        /// Snapshot.CalendarVersionId == TicketSlaClock.CalendarVersionId.
        /// Throws on any invalid chain (shared by OnStatusChanged and
        /// OnApprovalCompleted). Valid policies with zero pause rows yield an
        /// empty list for that PolicyId.
        /// </summary>
        private static Dictionary<int, List<string>> LoadValidatedPauseNamesByPolicy(
            ItsmDbContext context,
            IList<TicketSlaClock> clocks,
            int companyId)
        {
            var running = clocks
                .Where(c => !c.StoppedAt.HasValue)
                .ToList();
            if (running.Count == 0)
            {
                return new Dictionary<int, List<string>>();
            }

            var snapshotIds = running.Select(c => c.SnapshotId).Distinct().ToList();
            var policyIds = running.Select(c => c.PolicyId).Distinct().ToList();

            var snapshots = context.SlaPolicySnapshots.AsNoTracking()
                .Where(s => snapshotIds.Contains(s.Id))
                .Select(s => new
                {
                    s.Id,
                    s.CompanyId,
                    s.PolicyId,
                    s.CalendarVersionId
                })
                .ToList();

            var policies = context.SlaPolicies.AsNoTracking()
                .Where(p => policyIds.Contains(p.Id))
                .Select(p => new
                {
                    p.Id,
                    p.CompanyId
                })
                .ToList();

            foreach (var clock in running)
            {
                var snap = snapshots.FirstOrDefault(s => s.Id == clock.SnapshotId);
                var policy = policies.FirstOrDefault(p => p.Id == clock.PolicyId);

                var valid = SlaClockPolicyOwnershipRules.IsValidClockPolicyChain(
                    companyId,
                    clock.PolicyId,
                    clock.CalendarVersionId,
                    snap == null ? (int?)null : snap.CompanyId,
                    snap == null ? (int?)null : snap.PolicyId,
                    snap == null ? (int?)null : snap.CalendarVersionId,
                    policy == null ? (int?)null : policy.CompanyId);

                if (SlaClockPolicyOwnershipRules.MustFailTransition(
                    clockIsStopped: false,
                    relationshipValid: valid))
                {
                    throw new InvalidOperationException(
                        SlaClockPolicyOwnershipRules.InvalidRelationshipMessage);
                }
            }

            // All running clocks valid — empty pause list is legitimate.
            // Tenant isolation: only pause rows owned by company-scoped policy.
            var pauseRows = context.SlaPolicyPauseStatuses.AsNoTracking()
                .Where(p => policyIds.Contains(p.PolicyId)
                    && p.Policy != null
                    && p.Policy.CompanyId == companyId)
                .Select(p => new { p.PolicyId, p.StatusName })
                .ToList();

            var result = new Dictionary<int, List<string>>();
            foreach (var policyId in policyIds)
            {
                result[policyId] = pauseRows
                    .Where(p => p.PolicyId == policyId)
                    .Select(p => p.StatusName)
                    .ToList();
            }

            return result;
        }

        /// <summary>
        /// Resume paths that must not leave a clock paused with stale dues
        /// (status change, approval completion). Throws when the calendar is
        /// missing or not owned by <see cref="TicketSlaClock.CompanyId"/>.
        /// </summary>
        private static void RequireResumeClock(
            ItsmDbContext context,
            TicketSlaClock clock,
            DateTime now)
        {
            var outcome = ResumeClock(context, clock, now);
            if (SlaClockResumeRules.ShouldFailApprovalTransaction(outcome)
                || outcome == SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
            {
                throw new InvalidOperationException(
                    SlaClockResumeRules.CalendarUnavailableMessage);
            }
        }

        /// <summary>
        /// Stop / rejection paths: tenant gate still applies for due dates,
        /// but the pause is finalised and the stop proceeds when the calendar
        /// is unusable (never compute dues from a cross-company calendar).
        /// </summary>
        private static void ResumeOrFinalizePauseForStop(
            ItsmDbContext context,
            TicketSlaClock clock,
            DateTime now)
        {
            var outcome = ResumeClock(context, clock, now);
            if (outcome == SlaClockResumeRules.ResumeOutcome.CalendarUnavailable)
            {
                var pausedAt = clock.PausedAt;
                var accumulated = clock.AccumulatedPauseMinutes;
                SlaClockResumeRules.FinalizePauseWithoutDueAdjustment(
                    ref pausedAt, ref accumulated, now);
                clock.PausedAt = pausedAt;
                clock.AccumulatedPauseMinutes = accumulated;
            }
        }

        /// <summary>
        /// Resume from pause: remaining = business hours still between PausedAt and
        /// the frozen TargetDue/WarningDue. Does NOT re-add the full target.
        /// Calendar version must belong to <paramref name="clock"/>.CompanyId
        /// via parent <c>SlaCalendar.CompanyId</c>. On missing/cross-company
        /// calendar: leaves PausedAt and dues unchanged and returns
        /// <see cref="SlaClockResumeRules.ResumeOutcome.CalendarUnavailable"/>.
        /// </summary>
        internal static SlaClockResumeRules.ResumeOutcome ResumeClock(
            ItsmDbContext context,
            TicketSlaClock clock,
            DateTime now)
        {
            if (!clock.PausedAt.HasValue)
            {
                return SlaClockResumeRules.ResumeOutcome.NotPaused;
            }

            var calendarDto = LoadOwnedCalendarDto(
                context, clock.CalendarVersionId, clock.CompanyId);
            if (calendarDto == null)
            {
                return SlaClockResumeRules.ResumeOutcome.CalendarUnavailable;
            }

            var pausedAt = clock.PausedAt.Value;
            var pausedMinutes = (int)Math.Max(0, (now - pausedAt).TotalMinutes);
            clock.AccumulatedPauseMinutes += pausedMinutes;

            var targetDue = clock.TargetDue;
            var warningDue = clock.WarningDue;
            SlaBusinessTimeCalculator.ResumeDueDates(
                pausedAt, now, ref targetDue, ref warningDue, calendarDto);
            clock.PausedAt = null;
            clock.TargetDue = targetDue;
            clock.WarningDue = warningDue;
            return SlaClockResumeRules.ResumeOutcome.Resumed;
        }

        /// <summary>
        /// EF6 AsNoTracking Select projection of a calendar version that is
        /// owned by <paramref name="clockCompanyId"/> through SlaCalendar.
        /// </summary>
        private static SlaCalendarVersionDto LoadOwnedCalendarDto(
            ItsmDbContext context,
            int calendarVersionId,
            int clockCompanyId)
        {
            var projected = context.SlaCalendarVersions.AsNoTracking()
                .Where(v => v.Id == calendarVersionId
                    && v.Calendar != null
                    && v.Calendar.CompanyId == clockCompanyId)
                .Select(v => new
                {
                    v.Id,
                    CalendarCompanyId = v.Calendar.CompanyId,
                    TimeZoneId = v.Calendar.TimeZoneId,
                    Hours = v.BusinessHours.Select(h => new
                    {
                        h.DayOfWeek,
                        h.OpenTime,
                        h.CloseTime
                    }),
                    Holidays = v.Holidays.Select(h => h.HolidayDate)
                })
                .FirstOrDefault();

            if (projected == null
                || !SlaClockResumeRules.AcceptsCalendarVersion(
                    calendarVersionId, projected.Id)
                || !SlaClockResumeRules.AcceptsCalendarForClock(
                    clockCompanyId, projected.CalendarCompanyId))
            {
                return null;
            }

            var tz = !string.IsNullOrWhiteSpace(projected.TimeZoneId)
                ? projected.TimeZoneId
                : "India Standard Time";

            return new SlaCalendarVersionDto
            {
                Id = projected.Id,
                TimeZoneId = tz,
                Hours = projected.Hours
                    .Select(h => new SlaHoursWindow
                    {
                        DayOfWeek = h.DayOfWeek,
                        OpenTime = h.OpenTime,
                        CloseTime = h.CloseTime
                    })
                    .ToList(),
                Holidays = projected.Holidays
                    .Select(d => d.Date)
                    .ToList()
            };
        }

        private static void AddClock(
            ItsmDbContext context,
            int ticketId,
            int companyId,
            string metricCode,
            int policyId,
            int snapshotId,
            int calendarVersionId,
            DateTime start,
            int targetHours,
            int warningPercent,
            SlaCalendarVersionDto calendarDto)
        {
            DateTime? warningDue = null;
            if (warningPercent > 0 && warningPercent < 100)
            {
                warningDue = SlaBusinessTimeCalculator.AddBusinessHours(
                    start, targetHours * (warningPercent / 100.0), calendarDto);
            }

            context.TicketSlaClocks.Add(new TicketSlaClock
            {
                TicketId = ticketId,
                CompanyId = companyId,
                MetricCode = metricCode,
                PolicyId = policyId,
                SnapshotId = snapshotId,
                CalendarVersionId = calendarVersionId,
                ClockStart = start,
                TargetDue = SlaBusinessTimeCalculator.AddBusinessHours(start, targetHours, calendarDto),
                WarningDue = warningDue,
                PausedAt = null,
                AccumulatedPauseMinutes = 0,
                StoppedAt = null,
                StopReason = null,
                BreachState = TicketSlaClock.StateOk
            });
        }

        private static int ChooseBindCalendarId(
            ItsmDbContext context,
            int companyId,
            int slaBranchId,
            int policyCalendarId,
            DateTime createdOn)
        {
            int? usableBranchCalendarId = null;
            if (SlaCalendarBranchAccess.IsInstalled(context) && slaBranchId > 0)
            {
                var branchCalendarId = SlaCalendarBranchAccess.FindActiveCalendarId(
                    context, companyId, slaBranchId);
                if (branchCalendarId.HasValue
                    && CalendarHasUsableVersion(context, branchCalendarId.Value, createdOn))
                {
                    usableBranchCalendarId = branchCalendarId;
                }
            }

            return SlaBranchCalendarRules.ResolveBindCalendarId(
                usableBranchCalendarId, policyCalendarId);
        }

        private static bool CalendarHasUsableVersion(
            ItsmDbContext context,
            int calendarId,
            DateTime createdOn)
        {
            var version = LoadEffectiveCalendarVersion(context, calendarId, createdOn);
            if (version == null)
            {
                return false;
            }

            return SlaBusinessTimeCalculator.ValidateWorkingCalendar(ToCalendarDto(version)) == null;
        }

        private static SlaCalendarVersion LoadEffectiveCalendarVersion(
            ItsmDbContext context,
            int calendarId,
            DateTime createdOn)
        {
            return context.SlaCalendarVersions
                .Include(v => v.BusinessHours)
                .Include(v => v.Holidays)
                .Include(v => v.Calendar)
                .Where(v => v.CalendarId == calendarId
                    && v.EffectiveFrom <= createdOn
                    && (v.EffectiveTo == null || v.EffectiveTo >= createdOn))
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();
        }

        private static SlaCalendarVersionDto ToCalendarDto(SlaCalendarVersion version)
        {
            var tz = version.Calendar != null && !string.IsNullOrWhiteSpace(version.Calendar.TimeZoneId)
                ? version.Calendar.TimeZoneId
                : "India Standard Time";
            return new SlaCalendarVersionDto
            {
                Id = version.Id,
                TimeZoneId = tz,
                Hours = (version.BusinessHours ?? Enumerable.Empty<SlaBusinessHours>())
                    .Select(h => new SlaHoursWindow
                    {
                        DayOfWeek = h.DayOfWeek,
                        OpenTime = h.OpenTime,
                        CloseTime = h.CloseTime
                    })
                    .ToList(),
                Holidays = (version.Holidays ?? Enumerable.Empty<SlaCalendarHoliday>())
                    .Select(h => h.HolidayDate.Date)
                    .ToList()
            };
        }

        private static string BuildSnapshotJson(SlaPolicy policy, SlaCalendarVersion version)
        {
            var sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"policyId\":").Append(policy.Id).Append(",");
            sb.Append("\"calendarVersionId\":").Append(version.Id).Append(",");
            sb.Append("\"warningPercent\":").Append(policy.WarningPercent).Append(",");
            sb.Append("\"targets\":[");
            var first = true;
            foreach (var t in policy.Targets ?? Enumerable.Empty<SlaPolicyTarget>())
            {
                if (!first) sb.Append(",");
                first = false;
                sb.Append("{\"metric\":\"").Append(Escape(t.MetricCode))
                    .Append("\",\"hours\":").Append(t.TargetHours).Append("}");
            }
            sb.Append("],\"pauseStatuses\":[");
            first = true;
            foreach (var p in policy.PauseStatuses ?? Enumerable.Empty<SlaPolicyPauseStatus>())
            {
                if (!first) sb.Append(",");
                first = false;
                sb.Append("\"").Append(Escape(p.StatusName)).Append("\"");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static string Escape(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }
    }
}
