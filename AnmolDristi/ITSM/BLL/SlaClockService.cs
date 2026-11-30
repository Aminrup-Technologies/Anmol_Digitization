// ========================================================================
// When: 2026-11-26 / 2026-11-29
// What: Bind/pause/stop Response+Resolution ticket SLA clocks (R7.1).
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
    }

    public class SlaClockService
    {
        public const string StopReasonResponseEvent = "ResponseEvent";
        public const string StopReasonResolved = "Resolved";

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
            var dims = new SlaTicketDimensions
            {
                CompanyId = companyId,
                BranchId = ticket.BranchId,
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
            SlaCalendarConcurrency.LockCalendarVersionRange(context, policy.CalendarId);

            var calendarVersion = context.SlaCalendarVersions
                .Include(v => v.BusinessHours)
                .Include(v => v.Holidays)
                .Include(v => v.Calendar)
                .Where(v => v.CalendarId == policy.CalendarId
                    && v.EffectiveFrom <= createdOn
                    && (v.EffectiveTo == null || v.EffectiveTo >= createdOn))
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();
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

            var snapshotIds = clocks.Select(c => c.SnapshotId).Distinct().ToList();
            var snapshots = context.SlaPolicySnapshots
                .Where(s => snapshotIds.Contains(s.Id))
                .ToList();
            var policyIds = snapshots.Select(s => s.PolicyId).Distinct().ToList();
            var pauseNames = context.SlaPolicyPauseStatuses
                .AsNoTracking()
                .Where(p => policyIds.Contains(p.PolicyId))
                .Select(p => new { p.PolicyId, p.StatusName })
                .ToList();

            foreach (var clock in clocks)
            {
                if (clock.StoppedAt.HasValue)
                {
                    continue;
                }

                var snap = snapshots.FirstOrDefault(s => s.Id == clock.SnapshotId);
                if (snap == null)
                {
                    continue;
                }

                var configured = pauseNames
                    .Where(p => p.PolicyId == snap.PolicyId)
                    .Select(p => p.StatusName);
                var wasPaused = SlaPolicyRules.IsPauseStatus(configured, previousStatusName);
                var nowPaused = SlaPolicyRules.IsPauseStatus(configured, newStatusName);

                if (!wasPaused && nowPaused && !clock.PausedAt.HasValue)
                {
                    clock.PausedAt = now;
                }
                else if (wasPaused && !nowPaused && clock.PausedAt.HasValue)
                {
                    ResumeClock(context, clock, now);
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
            var running = clocks
                .Where(c => !c.StoppedAt.HasValue && !c.PausedAt.HasValue)
                .ToList();
            if (running.Count == 0)
            {
                return;
            }

            var versionIds = running.Select(c => c.CalendarVersionId).Distinct().ToList();
            var versions = context.SlaCalendarVersions
                .AsNoTracking()
                .Include(v => v.BusinessHours)
                .Include(v => v.Holidays)
                .Include(v => v.Calendar)
                .Where(v => versionIds.Contains(v.Id))
                .ToList();

            var now = DateTime.Now;
            foreach (var clock in running)
            {
                var version = versions.FirstOrDefault(v => v.Id == clock.CalendarVersionId);
                if (version == null)
                {
                    continue;
                }

                if (now >= clock.TargetDue)
                {
                    clock.RemainingBusinessHours = 0;
                    continue;
                }

                try
                {
                    clock.RemainingBusinessHours = SlaBusinessTimeCalculator.BusinessHoursBetween(
                        now, clock.TargetDue, ToCalendarDto(version));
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
                ResumeClock(context, clock, now);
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
                ResumeClock(context, clock, now);
            }

            clock.StoppedAt = now;
            clock.StopReason = StopReasonResolved;
        }

        /// <summary>
        /// Resume from pause: remaining = business hours still between PausedAt and
        /// the frozen TargetDue/WarningDue. Does NOT re-add the full target.
        /// </summary>
        internal static void ResumeClock(ItsmDbContext context, TicketSlaClock clock, DateTime now)
        {
            if (!clock.PausedAt.HasValue)
            {
                return;
            }

            var pausedAt = clock.PausedAt.Value;
            var pausedMinutes = (int)Math.Max(0, (now - pausedAt).TotalMinutes);
            clock.AccumulatedPauseMinutes += pausedMinutes;

            var version = context.SlaCalendarVersions
                .Include(v => v.BusinessHours)
                .Include(v => v.Holidays)
                .Include(v => v.Calendar)
                .FirstOrDefault(v => v.Id == clock.CalendarVersionId);
            if (version == null)
            {
                clock.PausedAt = null;
                return;
            }

            var calendarDto = ToCalendarDto(version);
            var targetDue = clock.TargetDue;
            var warningDue = clock.WarningDue;
            SlaBusinessTimeCalculator.ResumeDueDates(
                pausedAt, now, ref targetDue, ref warningDue, calendarDto);
            clock.PausedAt = null;
            clock.TargetDue = targetDue;
            clock.WarningDue = warningDue;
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
