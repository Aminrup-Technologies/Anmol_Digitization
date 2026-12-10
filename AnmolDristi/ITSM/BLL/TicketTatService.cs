// ========================================================================
// When: 2026-12-03
// What: Load audit + calendar inputs and compute Closure/Resolution TAT
//       via TicketTatRules. Read-only; does not mutate TicketSlaClock.
// Why:  Product TAT windows need assignment / In Progress starts that are
//       not Ticket.CreatedOn. Company-scoped reads only; EF6 AsNoTracking
//       Select DTO projections (no Include-then-map graphs).
//       All TicketSlaClock rows are validated together — one invalid or
//       divergent Response/Resolution binding makes hour metrics unavailable.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketTatService
    {
        /// <summary>
        /// Company-scoped TAT measurement. Returns null when ticket is missing
        /// or company does not match. Missing / cross-company calendar or
        /// invalid / inconsistent multi-clock policy-snapshot-calendar config
        /// yields unavailable hour metrics (null hours) while still returning
        /// resolved timestamps when known from audits.
        /// </summary>
        public TicketTatMeasurement MeasureForTicket(int ticketId, int companyId)
        {
            if (ticketId <= 0 || companyId <= 0)
            {
                return null;
            }

            using (var context = new ItsmDbContext())
            {
                var ticket = context.Tickets.AsNoTracking()
                    .Where(t => t.Id == ticketId && t.CompanyId == companyId)
                    .Select(t => new
                    {
                        t.CreatedOn,
                        t.AssigneeCode,
                        t.ResolvedOn,
                        t.ClosedOn
                    })
                    .FirstOrDefault();
                if (ticket == null)
                {
                    return null;
                }

                var audits = context.TicketAuditLogs.AsNoTracking()
                    .Where(a => a.TicketId == ticketId && a.CompanyId == companyId)
                    .OrderBy(a => a.ActionedOn)
                    .Select(a => new TatAuditEvent
                    {
                        ActionType = a.ActionType,
                        OldValue = a.OldValue,
                        NewValue = a.NewValue,
                        ActionedOn = a.ActionedOn
                    })
                    .ToList();

                // No AssignedOn column: create-time individual dispatch writes
                // AssigneeCode with only a Created audit. A later Unassigned→
                // assignee claim means the ticket started unassigned.
                var claimedFromUnassigned = audits.Any(a =>
                    string.Equals(a.ActionType, TicketTatRules.ActionReassignment, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(a.OldValue, TicketTatRules.UnassignedValue, StringComparison.OrdinalIgnoreCase));
                var createdWithAssignee = !claimedFromUnassigned
                    && (!string.IsNullOrWhiteSpace(ticket.AssigneeCode)
                        || audits.Any(a =>
                            string.Equals(a.ActionType, TicketTatRules.ActionReassignment, StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(a.NewValue)));

                TatPauseConfiguration pauseConfiguration;
                SlaCalendarVersionDto calendar;
                LoadValidatedPauseAndCalendar(
                    context, ticketId, companyId, out pauseConfiguration, out calendar);

                return TicketTatRules.Measure(
                    ticket.CreatedOn,
                    createdWithAssignee,
                    ticket.ResolvedOn,
                    ticket.ClosedOn,
                    audits,
                    pauseConfiguration,
                    calendar);
            }
        }

        /// <summary>
        /// Loads every company-scoped TicketSlaClock for the ticket, validates
        /// each Snapshot/Policy/Calendar ownership chain, and requires a shared
        /// PolicyId / SnapshotId / CalendarVersionId. Any failure → Invalid
        /// pause config and null calendar (both hour metrics unavailable).
        /// Zero clocks → NoClockBound + null calendar.
        /// Valid shared policy with zero pause rows → Valid(empty).
        /// </summary>
        private static void LoadValidatedPauseAndCalendar(
            ItsmDbContext context,
            int ticketId,
            int companyId,
            out TatPauseConfiguration pauseConfiguration,
            out SlaCalendarVersionDto calendar)
        {
            var clockRefs = LoadAllClockReferences(context, ticketId, companyId);
            var validation = TicketTatRules.ValidateTatClockSet(companyId, clockRefs);

            if (!validation.HasClocks)
            {
                pauseConfiguration = TatPauseConfiguration.NoClockBound();
                calendar = null;
                return;
            }

            if (!validation.IsValid)
            {
                // Do not let one valid clock mask another invalid / divergent one.
                pauseConfiguration = TatPauseConfiguration.Invalid();
                calendar = null;
                return;
            }

            // Tenant isolation: pause rows only via company-owned SlaPolicy.
            var names = context.SlaPolicyPauseStatuses.AsNoTracking()
                .Where(ps => ps.PolicyId == validation.SharedPolicyId
                    && ps.Policy != null
                    && ps.Policy.CompanyId == companyId)
                .Select(ps => ps.StatusName)
                .ToList();
            pauseConfiguration = TatPauseConfiguration.Valid(names);
            calendar = LoadOwnedCalendarVersion(
                context, validation.SharedCalendarVersionId, companyId);
            if (calendar == null)
            {
                // Shared version failed company projection — fail closed.
                pauseConfiguration = TatPauseConfiguration.Invalid();
            }
        }

        /// <summary>
        /// All company-scoped clock rows with snapshot / policy / calendar
        /// ownership fields projected (EF6 AsNoTracking Select).
        /// </summary>
        private static List<TicketTatRules.TatClockReference> LoadAllClockReferences(
            ItsmDbContext context,
            int ticketId,
            int companyId)
        {
            var clocks = context.TicketSlaClocks.AsNoTracking()
                .Where(c => c.TicketId == ticketId && c.CompanyId == companyId)
                .Select(c => new
                {
                    c.MetricCode,
                    c.PolicyId,
                    c.SnapshotId,
                    c.CalendarVersionId
                })
                .ToList();
            if (clocks.Count == 0)
            {
                return new List<TicketTatRules.TatClockReference>();
            }

            var snapshotIds = clocks.Select(c => c.SnapshotId).Distinct().ToList();
            var policyIds = clocks.Select(c => c.PolicyId).Distinct().ToList();
            var versionIds = clocks.Select(c => c.CalendarVersionId).Distinct().ToList();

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
                .Select(p => new { p.Id, p.CompanyId })
                .ToList();

            var calendars = context.SlaCalendarVersions.AsNoTracking()
                .Where(v => versionIds.Contains(v.Id))
                .Select(v => new
                {
                    v.Id,
                    CalendarCompanyId = (int?)v.Calendar.CompanyId
                })
                .ToList();

            var result = new List<TicketTatRules.TatClockReference>(clocks.Count);
            foreach (var clock in clocks)
            {
                var snap = snapshots.FirstOrDefault(s => s.Id == clock.SnapshotId);
                var policy = policies.FirstOrDefault(p => p.Id == clock.PolicyId);
                var cal = calendars.FirstOrDefault(v => v.Id == clock.CalendarVersionId);

                result.Add(new TicketTatRules.TatClockReference
                {
                    MetricCode = clock.MetricCode,
                    PolicyId = clock.PolicyId,
                    SnapshotId = clock.SnapshotId,
                    CalendarVersionId = clock.CalendarVersionId,
                    SnapshotCompanyId = snap == null ? (int?)null : snap.CompanyId,
                    SnapshotPolicyId = snap == null ? (int?)null : snap.PolicyId,
                    SnapshotCalendarVersionId = snap == null
                        ? (int?)null
                        : snap.CalendarVersionId,
                    PolicyCompanyId = policy == null ? (int?)null : policy.CompanyId,
                    CalendarCompanyId = cal == null ? (int?)null : cal.CalendarCompanyId
                });
            }

            return result;
        }

        /// <summary>
        /// Calendar DTO for a validated shared CalendarVersionId owned by the
        /// ticket company via SlaCalendar.CompanyId.
        /// </summary>
        private static SlaCalendarVersionDto LoadOwnedCalendarVersion(
            ItsmDbContext context,
            int calendarVersionId,
            int companyId)
        {
            var projected = context.SlaCalendarVersions.AsNoTracking()
                .Where(v => v.Id == calendarVersionId
                    && v.Calendar != null
                    && v.Calendar.CompanyId == companyId)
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
                || !TicketTatRules.TryValidateCalendarOwnership(
                    companyId, projected.CalendarCompanyId))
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
    }
}
