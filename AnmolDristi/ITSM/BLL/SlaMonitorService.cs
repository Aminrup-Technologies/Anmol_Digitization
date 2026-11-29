// ========================================================================
// When: 2026-11-26
// What: Idempotent Warning/Breached SLA monitor events (email deferred).
// Why:  Unique (ClockId, EventType) — insert once; safe to re-evaluate.
//       No System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class SlaMonitorEventDto
    {
        public int Id { get; set; }

        public int TicketId { get; set; }

        public int ClockId { get; set; }

        public string MetricCode { get; set; }

        public string EventType { get; set; }

        public DateTime DetectedOn { get; set; }
    }

    public class SlaMonitorService
    {
        public void EvaluateTicketClocks(ItsmDbContext context, int ticketId, int companyId, DateTime now)
        {
            if (context == null || ticketId <= 0 || companyId <= 0)
            {
                return;
            }

            var clocks = context.TicketSlaClocks
                .Where(c => c.TicketId == ticketId
                    && c.CompanyId == companyId
                    && c.StoppedAt == null
                    && c.PausedAt == null)
                .ToList();

            foreach (var clock in clocks)
            {
                EvaluateClock(context, clock, now);
            }
        }

        public int EvaluateOpenClocks(int companyId, DateTime now, int take = 200)
        {
            if (companyId <= 0)
            {
                return 0;
            }

            if (take <= 0)
            {
                take = 200;
            }

            using (var context = new ItsmDbContext())
            {
                var clocks = context.TicketSlaClocks
                    .Where(c => c.CompanyId == companyId
                        && c.StoppedAt == null
                        && c.PausedAt == null
                        && (c.BreachState == TicketSlaClock.StateOk
                            || c.BreachState == TicketSlaClock.StateWarning))
                    .OrderBy(c => c.TargetDue)
                    .Take(take)
                    .ToList();

                foreach (var clock in clocks)
                {
                    EvaluateClock(context, clock, now);
                }

                try
                {
                    return context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    // Another evaluator updated RowVersion — safe to retry later.
                    return 0;
                }
            }
        }

        /// <summary>
        /// Entry point for UI/page-load monitoring (no background scheduler yet).
        /// Evaluates open clocks for one company; returns events written count.
        /// </summary>
        public int RunMonitorPass(int companyId, DateTime? now = null)
        {
            return EvaluateOpenClocks(companyId, now ?? DateTime.Now, 200);
        }

        public List<SlaMonitorEventDto> ListEventsForTicket(int ticketId, int companyId)
        {
            if (ticketId <= 0 || companyId <= 0)
            {
                return new List<SlaMonitorEventDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.TicketSlaMonitorEvents
                    .AsNoTracking()
                    .Where(e => e.TicketId == ticketId && e.CompanyId == companyId)
                    .OrderBy(e => e.DetectedOn)
                    .Select(e => new SlaMonitorEventDto
                    {
                        Id = e.Id,
                        TicketId = e.TicketId,
                        ClockId = e.ClockId,
                        MetricCode = e.MetricCode,
                        EventType = e.EventType,
                        DetectedOn = e.DetectedOn
                    })
                    .ToList();
            }
        }

        private static void EvaluateClock(ItsmDbContext context, TicketSlaClock clock, DateTime now)
        {
            if (clock == null || clock.StoppedAt.HasValue || clock.PausedAt.HasValue)
            {
                return;
            }

            if (clock.WarningDue.HasValue
                && now >= clock.WarningDue.Value
                && clock.BreachState == TicketSlaClock.StateOk)
            {
                EnsureEvent(context, clock, TicketSlaMonitorEvent.Warning, now);
                clock.BreachState = TicketSlaClock.StateWarning;
            }

            if (now >= clock.TargetDue
                && clock.BreachState != TicketSlaClock.StateBreached)
            {
                EnsureEvent(context, clock, TicketSlaMonitorEvent.Breached, now);
                clock.BreachState = TicketSlaClock.StateBreached;
            }
        }

        private static void EnsureEvent(
            ItsmDbContext context,
            TicketSlaClock clock,
            string eventType,
            DateTime now)
        {
            var exists = context.TicketSlaMonitorEvents.Any(e =>
                e.ClockId == clock.Id && e.EventType == eventType);
            if (exists)
            {
                return;
            }

            context.TicketSlaMonitorEvents.Add(new TicketSlaMonitorEvent
            {
                TicketId = clock.TicketId,
                CompanyId = clock.CompanyId,
                ClockId = clock.Id,
                MetricCode = clock.MetricCode,
                EventType = eventType,
                DetectedOn = now
            });

            try
            {
                context.SaveChanges();
            }
            catch (DbUpdateException)
            {
                // Unique (ClockId, EventType) — concurrent evaluator already wrote the row.
                var local = context.TicketSlaMonitorEvents.Local
                    .FirstOrDefault(e => e.ClockId == clock.Id && e.EventType == eventType);
                if (local != null)
                {
                    context.Entry(local).State = EntityState.Detached;
                }
            }
        }
    }
}
