// ========================================================================
// When: 2026-11-26 (remediated 2026-12-07)
// What: Idempotent Warning/Breached SLA monitor events (email deferred).
// Why:  Unique (ClockId, EventType) — insert once; safe to re-evaluate.
//       Pre-flushes pending caller changes outside the duplicate-key catch
//       and treats ONLY SQL 2601/2627 on UX_TicketSlaMonitorEvent_Clock_Type
//       for the newly staged TicketSlaMonitorEvent as idempotent, never
//       swallowing DbUpdateConcurrencyException or unrelated SQL failures.
//       The event insert runs with XACT_ABORT OFF on the transaction's own
//       connection (restored afterwards) and a duplicate is ignored only
//       while XACT_STATE() = 1, so a doomed or rolled-back transaction is
//       never committed. Page-load monitor passes roll back and log a
//       sanitized entry instead of failing the page.
//       No System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Text;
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

            var store = new EfSlaMonitorEventStore(context);
            foreach (var clock in clocks)
            {
                EvaluateClock(store, clock, now);
            }
        }

        /// <summary>
        /// Evaluates open clocks for one company in one transaction and returns
        /// the number of monitor events written. Any failure propagates and the
        /// transaction is rolled back when it is disposed uncommitted.
        /// </summary>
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

                if (!clocks.Any(c => SlaMonitorEventRules.IsTransitionDue(
                        c.CompanyId,
                        c.StoppedAt,
                        c.PausedAt,
                        c.WarningDue,
                        c.TargetDue,
                        c.BreachState,
                        now)))
                {
                    return 0;
                }

                using (var transaction = context.Database.BeginTransaction())
                {
                    var store = new EfSlaMonitorEventStore(context);
                    foreach (var clock in clocks)
                    {
                        EvaluateClock(store, clock, now);
                    }

                    context.SaveChanges();
                    transaction.Commit();
                    return store.EventsWritten;
                }
            }
        }

        /// <summary>
        /// Entry point for UI/page-load monitoring (no background scheduler yet).
        /// Evaluates open clocks for one company; returns events written count.
        /// A database failure rolls back the monitor transaction, is logged
        /// without exception messages, and returns 0 so the page can still load.
        /// </summary>
        public int RunMonitorPass(int companyId, DateTime? now = null)
        {
            try
            {
                return EvaluateOpenClocks(companyId, now ?? DateTime.Now, 200);
            }
            catch (DataException ex)
            {
                Trace.TraceError(BuildMonitorFailureLogEntry(companyId, ex));
                return 0;
            }
            catch (DbException ex)
            {
                Trace.TraceError(BuildMonitorFailureLogEntry(companyId, ex));
                return 0;
            }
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

        /// <summary>
        /// Exception messages are excluded: SQL and EF messages can carry key
        /// values, object names, and connection details.
        /// </summary>
        internal static string BuildMonitorFailureLogEntry(int companyId, Exception error)
        {
            var types = new StringBuilder();
            for (var current = error; current != null; current = current.InnerException)
            {
                if (types.Length > 0)
                {
                    types.Append(" > ");
                }

                types.Append(current.GetType().FullName);
            }

            var sqlNumbers = new StringBuilder();
            var sqlEx = FindSqlException(error);
            if (sqlEx != null && sqlEx.Errors != null)
            {
                foreach (SqlError sqlError in sqlEx.Errors)
                {
                    if (sqlNumbers.Length > 0)
                    {
                        sqlNumbers.Append(',');
                    }

                    sqlNumbers.Append(sqlError.Number);
                }
            }

            return "ITSM SLA monitor pass failed; the monitor transaction was rolled back."
                + " CompanyId=" + companyId
                + "; Exception=" + (types.Length == 0 ? "(none)" : types.ToString())
                + "; SqlErrors=" + (sqlNumbers.Length == 0 ? "(none)" : sqlNumbers.ToString());
        }

        private static void EvaluateClock(
            ISlaMonitorEventStore store,
            TicketSlaClock clock,
            DateTime now)
        {
            if (clock == null)
            {
                return;
            }

            SlaMonitorEventRules.EvaluateClock(
                new EfSlaMonitorClockTarget(clock),
                now,
                store);
        }

        internal static bool IsDuplicateMonitorEventViolation(
            DbUpdateException exception,
            TicketSlaMonitorEvent pendingEvent)
        {
            if (exception == null)
            {
                return false;
            }

            List<SlaMonitorFailedEntry> failedEntries = null;
            if (exception.Entries != null)
            {
                failedEntries = new List<SlaMonitorFailedEntry>();
                foreach (var entry in exception.Entries)
                {
                    failedEntries.Add(entry == null
                        ? null
                        : new SlaMonitorFailedEntry(entry.Entity, entry.State == EntityState.Added));
                }
            }

            return IsDuplicateMonitorEventViolation(exception, failedEntries, pendingEvent);
        }

        internal static bool IsDuplicateMonitorEventViolation(
            Exception exception,
            IList<SlaMonitorFailedEntry> failedEntries,
            TicketSlaMonitorEvent pendingEvent)
        {
            if (exception == null || pendingEvent == null)
            {
                return false;
            }

            var sqlEx = FindSqlException(exception);
            if (sqlEx == null || sqlEx.Errors == null)
            {
                return false;
            }

            var sqlErrors = new List<SlaMonitorSqlError>(sqlEx.Errors.Count);
            foreach (SqlError error in sqlEx.Errors)
            {
                sqlErrors.Add(error == null
                    ? null
                    : new SlaMonitorSqlError(error.Number, error.Class, error.Message));
            }

            return SlaMonitorEventRules.IsDuplicateMonitorEventViolation(
                exception is DbUpdateConcurrencyException,
                SlaMonitorEventRules.AreFailedEntriesOnlyTarget(failedEntries, pendingEvent),
                sqlErrors);
        }

        internal static SqlException FindSqlException(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                var sqlEx = current as SqlException;
                if (sqlEx != null)
                {
                    return sqlEx;
                }
            }

            return null;
        }

        /// <summary>
        /// Reads XACT_STATE() on the transaction that was current before the
        /// failed insert. When SQL Server has rolled it back, EF6 clears
        /// CurrentTransaction and the SqlTransaction loses its connection, so
        /// either condition means the transaction is not usable.
        /// </summary>
        internal static bool IsAmbientTransactionCommittable(
            ItsmDbContext context,
            DbContextTransaction transactionBeforeInsert)
        {
            if (transactionBeforeInsert == null)
            {
                return SlaMonitorEventRules.IsCommittableAfterRecoveredError(false, false, 0);
            }

            var underlying = transactionBeforeInsert.UnderlyingTransaction;
            if (!ReferenceEquals(context.Database.CurrentTransaction, transactionBeforeInsert)
                || underlying == null
                || underlying.Connection == null)
            {
                return SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, false, 0);
            }

            var xactState = context.Database
                .SqlQuery<int>("SELECT CAST(XACT_STATE() AS int)")
                .Single();
            return SlaMonitorEventRules.IsCommittableAfterRecoveredError(true, true, xactState);
        }

        /// <summary>
        /// Turns XACT_ABORT OFF for the caller's transaction session and returns
        /// true when it was ON. Parameterless so it runs as a session batch, not
        /// inside sp_executesql where SET would revert on return.
        /// </summary>
        internal static bool SuspendXactAbort(ItsmDbContext context)
        {
            if (context.Database.CurrentTransaction == null)
            {
                return false;
            }

            var wasOn = context.Database
                .SqlQuery<int>("SELECT CAST(@@OPTIONS & 16384 AS int)")
                .Single() != 0;
            if (wasOn)
            {
                context.Database.ExecuteSqlCommand(
                    TransactionalBehavior.DoNotEnsureTransaction,
                    "SET XACT_ABORT OFF");
            }

            return wasOn;
        }

        private static void RestoreXactAbort(ItsmDbContext context, bool wasOn)
        {
            if (wasOn)
            {
                context.Database.ExecuteSqlCommand(
                    TransactionalBehavior.DoNotEnsureTransaction,
                    "SET XACT_ABORT ON");
            }
        }

        private static void DetachIfTracked(
            ItsmDbContext context,
            TicketSlaMonitorEvent pendingEvent)
        {
            if (context == null || pendingEvent == null)
            {
                return;
            }

            var entry = context.Entry(pendingEvent);
            if (entry != null && entry.State != EntityState.Detached)
            {
                entry.State = EntityState.Detached;
            }
        }

        private sealed class EfSlaMonitorClockTarget : ISlaMonitorClockTarget
        {
            private readonly TicketSlaClock _clock;

            public EfSlaMonitorClockTarget(TicketSlaClock clock)
            {
                _clock = clock;
            }

            public int Id { get { return _clock.Id; } }
            public int TicketId { get { return _clock.TicketId; } }
            public int CompanyId { get { return _clock.CompanyId; } }
            public string MetricCode { get { return _clock.MetricCode; } }
            public DateTime? StoppedAt { get { return _clock.StoppedAt; } }
            public DateTime? PausedAt { get { return _clock.PausedAt; } }
            public DateTime? WarningDue { get { return _clock.WarningDue; } }
            public DateTime TargetDue { get { return _clock.TargetDue; } }

            public string BreachState
            {
                get { return _clock.BreachState; }
                set { _clock.BreachState = value; }
            }
        }

        private sealed class EfSlaMonitorEventStore : ISlaMonitorEventStore
        {
            private readonly ItsmDbContext _context;

            public EfSlaMonitorEventStore(ItsmDbContext context)
            {
                _context = context;
            }

            public int EventsWritten { get; private set; }

            public bool HasPendingChanges
            {
                get { return _context.ChangeTracker.HasChanges(); }
            }

            public bool EventExists(int clockId, string eventType)
            {
                return _context.TicketSlaMonitorEvents.Local.Any(e =>
                        e.ClockId == clockId
                        && string.Equals(e.EventType, eventType, StringComparison.OrdinalIgnoreCase))
                    || _context.TicketSlaMonitorEvents.Any(e =>
                        e.ClockId == clockId && e.EventType == eventType);
            }

            public void FlushPendingChanges()
            {
                _context.SaveChanges();
            }

            /// <summary>
            /// Failure paths leave XACT_ABORT OFF: the caller rolls back and
            /// disposes the context, and the pooled connection reset restores
            /// the login default before the connection is reused.
            /// </summary>
            public SlaMonitorSaveOutcome InsertEventIfNotDuplicate(
                int clockId,
                int ticketId,
                int companyId,
                string metricCode,
                string eventType,
                DateTime detectedOn)
            {
                var pendingEvent = new TicketSlaMonitorEvent
                {
                    TicketId = ticketId,
                    CompanyId = companyId,
                    ClockId = clockId,
                    MetricCode = metricCode,
                    EventType = eventType,
                    DetectedOn = detectedOn
                };

                var transactionBeforeInsert = _context.Database.CurrentTransaction;
                var xactAbortWasOn = SuspendXactAbort(_context);
                _context.TicketSlaMonitorEvents.Add(pendingEvent);

                try
                {
                    _context.SaveChanges();
                }
                catch (DbUpdateConcurrencyException)
                {
                    DetachIfTracked(_context, pendingEvent);
                    throw;
                }
                catch (DbUpdateException ex)
                {
                    var isDuplicate = IsDuplicateMonitorEventViolation(ex, pendingEvent);
                    DetachIfTracked(_context, pendingEvent);
                    if (!isDuplicate || !IsAmbientTransactionCommittable(_context, transactionBeforeInsert))
                    {
                        throw;
                    }

                    RestoreXactAbort(_context, xactAbortWasOn);
                    return SlaMonitorSaveOutcome.DuplicateIgnored;
                }

                RestoreXactAbort(_context, xactAbortWasOn);
                EventsWritten++;
                return SlaMonitorSaveOutcome.Saved;
            }
        }
    }
}
