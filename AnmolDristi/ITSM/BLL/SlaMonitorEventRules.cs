// ========================================================================
// When: 2026-12-07
// What: Pure SLA monitor evaluation, dirty-tracker pre-flush ordering, and
//       duplicate-key classification rules for itsm.TicketSlaMonitorEvent.
// Why:  EnsureEvent previously caught DbUpdateException broadly, which could
//       swallow DbUpdateConcurrencyException and unrelated SQL failures inside
//       the caller's active EF6 transaction and allow ticket/audit/clock state
//       to commit without the corresponding SLA monitor event. No EF6, no
//       System.Data, no System.Web so rules are deterministically unit-tested.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public enum SlaMonitorSaveOutcome
    {
        Saved = 0,
        DuplicateIgnored = 1
    }

    public sealed class SlaMonitorSqlError
    {
        public SlaMonitorSqlError(int number, byte errorClass, string message)
        {
            Number = number;
            Class = errorClass;
            Message = message ?? string.Empty;
        }

        public int Number { get; private set; }
        public byte Class { get; private set; }
        public string Message { get; private set; }
    }

    public sealed class SlaMonitorFailedEntry
    {
        public SlaMonitorFailedEntry(object entity, bool isAdded)
        {
            Entity = entity;
            IsAdded = isAdded;
        }

        public object Entity { get; private set; }
        public bool IsAdded { get; private set; }
    }

    public interface ISlaMonitorClockTarget
    {
        int Id { get; }
        int TicketId { get; }
        int CompanyId { get; }
        string MetricCode { get; }
        DateTime? StoppedAt { get; }
        DateTime? PausedAt { get; }
        DateTime? WarningDue { get; }
        DateTime TargetDue { get; }
        string BreachState { get; set; }
    }

    public interface ISlaMonitorEventStore
    {
        bool EventExists(int clockId, string eventType);
        bool HasPendingChanges { get; }
        void FlushPendingChanges();
        SlaMonitorSaveOutcome InsertEventIfNotDuplicate(
            int clockId,
            int ticketId,
            int companyId,
            string metricCode,
            string eventType,
            DateTime detectedOn);
    }

    public static class SlaMonitorEventRules
    {
        public const string StateOk = "Ok";
        public const string StateWarning = "Warning";
        public const string StateBreached = "Breached";

        public const string EventTypeWarning = "Warning";
        public const string EventTypeBreached = "Breached";

        public const int SqlUniqueIndexViolation = 2601;
        public const int SqlUniqueConstraintViolation = 2627;
        public const int SqlStatementTerminated = 3621;

        public const int XactStateCommittable = 1;

        public const string MonitorEventObjectName = "itsm.TicketSlaMonitorEvent";
        public const string MonitorEventUniqueIndexName = "UX_TicketSlaMonitorEvent_Clock_Type";

        public static bool IsTransitionDue(
            int companyId,
            DateTime? stoppedAt,
            DateTime? pausedAt,
            DateTime? warningDue,
            DateTime targetDue,
            string breachState,
            DateTime now)
        {
            if (companyId <= 0 || stoppedAt.HasValue || pausedAt.HasValue)
            {
                return false;
            }

            if (warningDue.HasValue
                && now >= warningDue.Value
                && breachState == StateOk)
            {
                return true;
            }

            return now >= targetDue && breachState != StateBreached;
        }

        public static void EvaluateClock(
            ISlaMonitorClockTarget clock,
            DateTime now,
            ISlaMonitorEventStore store)
        {
            if (store == null)
            {
                throw new ArgumentNullException("store");
            }

            if (clock == null
                || clock.CompanyId <= 0
                || clock.StoppedAt.HasValue
                || clock.PausedAt.HasValue)
            {
                return;
            }

            if (clock.WarningDue.HasValue
                && now >= clock.WarningDue.Value
                && clock.BreachState == StateOk)
            {
                EnsureEvent(clock, EventTypeWarning, now, store);
                clock.BreachState = StateWarning;
            }

            if (now >= clock.TargetDue && clock.BreachState != StateBreached)
            {
                EnsureEvent(clock, EventTypeBreached, now, store);
                clock.BreachState = StateBreached;
            }
        }

        public static SlaMonitorSaveOutcome EnsureEvent(
            ISlaMonitorClockTarget clock,
            string eventType,
            DateTime detectedOn,
            ISlaMonitorEventStore store)
        {
            if (clock == null)
            {
                throw new ArgumentNullException("clock");
            }

            if (store == null)
            {
                throw new ArgumentNullException("store");
            }

            if (clock.CompanyId <= 0 || string.IsNullOrWhiteSpace(eventType))
            {
                return SlaMonitorSaveOutcome.DuplicateIgnored;
            }

            if (clock.Id > 0 && store.EventExists(clock.Id, eventType))
            {
                return SlaMonitorSaveOutcome.DuplicateIgnored;
            }

            // Flush any caller-staged Ticket / TicketAuditLog / TicketComment /
            // TicketApproval / TicketSlaClock edits BEFORE staging the monitor
            // event and OUTSIDE the duplicate-key catch block:
            //   1) Concurrency or SQL errors on caller edits propagate directly
            //      to the caller's rollback handler without being misclassified.
            //   2) EF6 calls AcceptAllChanges() on those flushed entities so a
            //      subsequent legitimate 2601/2627 duplicate on the monitor event
            //      does not leave prior entities dirty with stale RowVersions.
            if (store.HasPendingChanges)
            {
                store.FlushPendingChanges();
            }

            if (clock.Id <= 0)
            {
                throw new InvalidOperationException(
                    "Cannot record SLA monitor event for an unpersisted TicketSlaClock.");
            }

            return store.InsertEventIfNotDuplicate(
                clock.Id,
                clock.TicketId,
                clock.CompanyId,
                clock.MetricCode,
                eventType,
                detectedOn);
        }

        /// <summary>
        /// Returns true ONLY when the persistence failure is not an optimistic
        /// concurrency violation, EF reported at least one failed entry and every
        /// failed entry is the newly added target event, and every SQL error is
        /// either 2601/2627 against itsm.TicketSlaMonitorEvent /
        /// UX_TicketSlaMonitorEvent_Clock_Type or the companion 3621.
        /// Anything else — including missing evidence — is not a duplicate.
        /// </summary>
        public static bool IsDuplicateMonitorEventViolation(
            bool isConcurrencyException,
            bool failedEntriesAreOnlyTargetEvent,
            IList<SlaMonitorSqlError> sqlErrors)
        {
            if (isConcurrencyException || !failedEntriesAreOnlyTargetEvent)
            {
                return false;
            }

            if (sqlErrors == null || sqlErrors.Count == 0)
            {
                return false;
            }

            var sawTargetDuplicateKey = false;
            for (var i = 0; i < sqlErrors.Count; i++)
            {
                var err = sqlErrors[i];
                if (err == null)
                {
                    return false;
                }

                if (IsTargetUniqueIndexError(err.Number, err.Message))
                {
                    sawTargetDuplicateKey = true;
                    continue;
                }

                if (err.Number == SqlStatementTerminated)
                {
                    continue;
                }

                return false;
            }

            return sawTargetDuplicateKey;
        }

        /// <summary>
        /// Null or empty entries are not evidence that only the target failed.
        /// </summary>
        public static bool AreFailedEntriesOnlyTarget(
            IList<SlaMonitorFailedEntry> failedEntries,
            object targetEntity)
        {
            if (targetEntity == null || failedEntries == null || failedEntries.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < failedEntries.Count; i++)
            {
                var entry = failedEntries[i];
                if (entry == null
                    || !entry.IsAdded
                    || !object.ReferenceEquals(entry.Entity, targetEntity))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The first two quoted names in 2601 (object, index) and 2627
        /// (constraint, object) messages must be exactly the target object and
        /// index. Substring matches such as itsm.TicketSlaMonitorEventArchive or
        /// dbo.TicketSlaMonitorEvent are rejected.
        /// </summary>
        public static bool IsTargetUniqueIndexError(int sqlErrorNumber, string sqlErrorMessage)
        {
            if (sqlErrorNumber != SqlUniqueIndexViolation
                && sqlErrorNumber != SqlUniqueConstraintViolation)
            {
                return false;
            }

            var names = FirstQuotedNames(sqlErrorMessage, 2);
            if (names.Count != 2)
            {
                return false;
            }

            var objectFirst = IsName(names[0], MonitorEventObjectName)
                && IsName(names[1], MonitorEventUniqueIndexName);
            var indexFirst = IsName(names[0], MonitorEventUniqueIndexName)
                && IsName(names[1], MonitorEventObjectName);
            return objectFirst || indexFirst;
        }

        /// <summary>
        /// A recovered duplicate may be ignored only when the caller's
        /// transaction is still open on the connection and XACT_STATE() is 1.
        /// -1 (doomed) and 0 (already rolled back, e.g. by XACT_ABORT ON) must
        /// propagate so the caller rolls back instead of committing.
        /// Without an ambient transaction EF rolled back its own SaveChanges
        /// transaction and there is nothing left to commit.
        /// </summary>
        public static bool IsCommittableAfterRecoveredError(
            bool hasAmbientTransaction,
            bool ambientTransactionUsable,
            int xactState)
        {
            if (!hasAmbientTransaction)
            {
                return true;
            }

            return ambientTransactionUsable && xactState == XactStateCommittable;
        }

        private static bool IsName(string actual, string expected)
        {
            return string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> FirstQuotedNames(string message, int max)
        {
            var names = new List<string>();
            if (string.IsNullOrEmpty(message))
            {
                return names;
            }

            var position = 0;
            while (names.Count < max)
            {
                var open = message.IndexOf('\'', position);
                if (open < 0)
                {
                    break;
                }

                var close = message.IndexOf('\'', open + 1);
                if (close < 0)
                {
                    break;
                }

                names.Add(message.Substring(open + 1, close - open - 1));
                position = close + 1;
            }

            return names;
        }
    }
}
