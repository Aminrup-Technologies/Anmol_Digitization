// When: 2026-12-07
// What: EF6 + SQL Server integration tests for SlaMonitorService against a
//       disposable LocalDB database: the production duplicate classifier and
//       SqlException extraction, XACT_ABORT / XACT_STATE handling, real
//       TicketUpdateService.AddComment transactions, EvaluateOpenClocks, and
//       TicketListService.GetOpenQueue failure containment.
// Why:  These behaviours depend on SQL Server and EF6 transaction semantics
//       that pure-rule tests cannot observe. Exit 2 = BLOCKED (no LocalDB).
// Style mirrors other ITSM console test projects under tests/.

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Infrastructure.Interception;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using AnmolDristi.ITSM.BLL;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.SlaMonitorIntegrationTests
{
    internal static class Program
    {
        private const string Warning = TicketSlaMonitorEvent.Warning;
        private const string Breached = TicketSlaMonitorEvent.Breached;
        private const string Resolution = SlaMetricDefinition.Resolution;
        private const string Response = SlaMetricDefinition.Response;
        private const string MonitorFailurePrefix = "ITSM SLA monitor pass failed";

        private static readonly CommandHook Hook = new CommandHook();
        private static readonly TransactionProbe Probe = new TransactionProbe();
        private static readonly TraceCapture Capture = new TraceCapture();
        private static int _passes;
        private static int _failures;
        private static SqlException _targetSqlException;

        private static int Main()
        {
            var blocked = LocalDb.GuardFailure() ?? LocalDb.ProbeLocalDb();
            if (blocked != null)
            {
                Console.WriteLine("BLOCKED " + blocked);
                return 2;
            }

            LocalDb.DropDatabase();
            try
            {
                var enforced = LocalDb.CreateSchema();
                Expect(
                    enforced.Count == 4,
                    "IT-0 disposable LocalDB schema created from the EF6 model with repo unique indexes; enforced FKs: "
                        + string.Join(", ", enforced));
                LocalDb.SeedLookups();
                LocalDb.CreateNotificationQueue();
                DbInterception.Add(Hook);
                DbInterception.Add(Probe);
                Trace.Listeners.Add(Capture);

                Run("H2-1", ClassifierRealTargetDuplicate);
                Run("H2-4b", ClassifierRealUnrelatedEntityEntry);
                Run("H2-3", ClassifierEmptyAndNullEntries);
                Run("H2-5", ClassifierNestedAndMissingSqlException);
                Run("H2-6", ClassifierCompanionAndMixedErrors);
                Run("H2-7", ClassifierSimilarNonTargetNames);
                Run("H1-1", XactAbortSuspendOnTransactionSession);
                Run("H1-2", XactAbortControlAndGuard);
                Run("H1-4", PooledConnectionResetRestoresDefault);
                Run("C-1", AddCommentCommitsTicketAuditClockAndEvent);
                Run("C-2", AddCommentDuplicateRaceDefaultSession);
                Run("C-3", AddCommentDuplicateRaceXactAbortOnSessions);
                Run("C-4", AddCommentDoomedTransactionNeverCommits);
                Run("C-5", AddCommentNonDuplicateFailureRollsBack);
                Run("C-6", AddCommentConcurrencyRollsBack);
                Run("C-7", AddCommentRepeatedEvaluationNoDuplicate);
                Run("R-1", RejectTicketSuccessUnchanged);
                Run("R-2", RejectTicketNormalFailurePropagatesOriginal);
                Run("R-3", RejectTicketInvalidatedTransactionPropagatesOriginal);
                Run("D-1", OpenClocksNoDueTransition);
                Run("D-2", OpenClocksDueAndRepeated);
                Run("D-4", OpenClocksDuplicateRace);
                Run("D-5", OpenClocksConcurrencyRollsBack);
                Run("D-6", OpenClocksNonDuplicateRollsBack);
                Run("D-7", OpenClocksDuplicateRaceXactAbortOn);
                Run("D-8", OpenClocksDoomedTransactionPropagates);
                Run("E-1", QueueLoadsWithMonitor);
                Run("E-2", QueueLoadsWhenMonitorFails);
                Run("E-3", QueueQueryFailureNotConcealed);
            }
            catch (Exception ex)
            {
                Expect(false, "IT-SETUP threw " + ex.GetType().FullName + ": " + ex.Message);
            }
            finally
            {
                Trace.Listeners.Remove(Capture);
                DbInterception.Remove(Probe);
                DbInterception.Remove(Hook);
                LocalDb.DropDatabase();
            }

            Console.WriteLine(_passes + " passed, " + _failures + " failed.");
            if (_failures == 0)
            {
                Console.WriteLine("All ITSM SLA monitor integration tests passed.");
                return 0;
            }

            return 1;
        }

        // ------------------------------------------------------------------
        // H-2 / M-1: production classifier and SqlException extraction
        // ------------------------------------------------------------------

        private static void ClassifierRealTargetDuplicate()
        {
            var f = SeedCommentFixture("IT-H21");
            LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);

            using (var context = new ItsmDbContext())
            {
                var pending = NewEvent(f, f.ResolutionClockId, Resolution, Warning);
                context.TicketSlaMonitorEvents.Add(pending);
                var ex = CaptureUpdate(context);

                var entries = ex == null ? new List<DbEntityEntry>() : ex.Entries.ToList();
                _targetSqlException = SlaMonitorService.FindSqlException(ex);
                Expect(
                    ex != null
                    && !(ex is DbUpdateConcurrencyException)
                    && entries.Count == 1
                    && object.ReferenceEquals(entries[0].Entity, pending)
                    && entries[0].State == EntityState.Added
                    && _targetSqlException != null
                    && _targetSqlException.Number == 2601
                    && SlaMonitorService.IsDuplicateMonitorEventViolation(ex, pending),
                    "H2-1 REAL EF6 2601 on itsm.TicketSlaMonitorEvent/UX_TicketSlaMonitorEvent_Clock_Type with the Added target entry is a duplicate");

                var otherInstance = NewEvent(f, f.ResolutionClockId, Resolution, Warning);
                Expect(
                    ex != null && !SlaMonitorService.IsDuplicateMonitorEventViolation(ex, otherInstance),
                    "H2-4 REAL same failure with a different (unrelated) event instance as the target is rejected");

                Expect(
                    ex != null
                    && ex.InnerException is UpdateException
                    && object.ReferenceEquals(ex.InnerException.InnerException, _targetSqlException),
                    "H2-5a REAL EF6 nesting DbUpdateException > UpdateException > SqlException is extracted");
            }
        }

        private static void ClassifierRealUnrelatedEntityEntry()
        {
            var f = SeedCommentFixture("IT-H24");
            using (var context = new ItsmDbContext())
            {
                var duplicateClock = new TicketSlaClock
                {
                    TicketId = f.TicketId,
                    CompanyId = LocalDb.CompanyId,
                    MetricCode = Resolution,
                    PolicyId = 1,
                    SnapshotId = 1,
                    CalendarVersionId = 1,
                    ClockStart = DateTime.Now,
                    TargetDue = DateTime.Now.AddHours(1),
                    AccumulatedPauseMinutes = 0,
                    BreachState = TicketSlaClock.StateOk
                };
                context.TicketSlaClocks.Add(duplicateClock);
                var pending = NewEvent(f, f.ResponseClockId, Response, Breached);
                context.TicketSlaMonitorEvents.Add(pending);
                var ex = CaptureUpdate(context);
                var sqlEx = SlaMonitorService.FindSqlException(ex);

                Expect(
                    ex != null
                    && sqlEx != null
                    && sqlEx.Number == 2601
                    && ex.Entries.Any(e => object.ReferenceEquals(e.Entity, duplicateClock))
                    && !SlaMonitorService.IsDuplicateMonitorEventViolation(ex, pending),
                    "H2-4b REAL 2601 on UX_TicketSlaClock_Ticket_Metric with a TicketSlaClock entry is rejected");
            }
        }

        private static void ClassifierEmptyAndNullEntries()
        {
            RequireTargetSqlException();
            var pending = new TicketSlaMonitorEvent();
            var targetOnly = new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(pending, true) };
            var noEntries = new DbUpdateException("save failed", _targetSqlException);

            Expect(
                !noEntries.Entries.Any()
                && !SlaMonitorService.IsDuplicateMonitorEventViolation(noEntries, pending),
                "H2-3 empty DbUpdateException.Entries with a real target SqlException is rejected");

            Expect(
                !SlaMonitorService.IsDuplicateMonitorEventViolation(noEntries, null, pending)
                && SlaMonitorService.IsDuplicateMonitorEventViolation(noEntries, targetOnly, pending),
                "H2-2 null entries rejected; the same exception with only the Added target entry is accepted");

            Expect(
                !SlaMonitorService.IsDuplicateMonitorEventViolation(
                    new DbUpdateConcurrencyException("conflict", _targetSqlException), targetOnly, pending)
                && !SlaMonitorService.IsDuplicateMonitorEventViolation(
                    noEntries, new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(pending, false) }, pending)
                && !SlaMonitorService.IsDuplicateMonitorEventViolation((DbUpdateException)null, pending),
                "H2-8 DbUpdateConcurrencyException, non-Added target entry, and null exception are rejected");
        }

        private static void ClassifierNestedAndMissingSqlException()
        {
            RequireTargetSqlException();
            var pending = new TicketSlaMonitorEvent();
            var targetOnly = new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(pending, true) };
            var deep = new DbUpdateException(
                "outer",
                new UpdateException("middle", new InvalidOperationException("wrapper", _targetSqlException)));
            var missing = new DbUpdateException(
                "outer",
                new UpdateException("middle", new InvalidOperationException("no SQL error")));

            Expect(
                object.ReferenceEquals(SlaMonitorService.FindSqlException(deep), _targetSqlException)
                && SlaMonitorService.IsDuplicateMonitorEventViolation(deep, targetOnly, pending),
                "H2-5b SqlException three levels deep is extracted and classified");

            Expect(
                SlaMonitorService.FindSqlException(missing) == null
                && SlaMonitorService.FindSqlException(null) == null
                && !SlaMonitorService.IsDuplicateMonitorEventViolation(missing, targetOnly, pending),
                "H2-5c missing SqlException is rejected even with the target entry");
        }

        private static void ClassifierCompanionAndMixedErrors()
        {
            var f = SeedCommentFixture("IT-H26");
            LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);
            var pending = new TicketSlaMonitorEvent();
            var targetOnly = new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(pending, true) };

            var mixed = RunExpectingSqlException(
                "SET XACT_ABORT OFF; "
                + "INSERT itsm.TicketSlaMonitorEvent (TicketId, CompanyId, ClockId, MetricCode, EventType, DetectedOn) "
                + "VALUES (" + f.TicketId + ", 10, " + f.ResolutionClockId + ", 'Resolution', 'Warning', GETDATE()); "
                + "INSERT itsm.TicketSlaMonitorEvent (TicketId, CompanyId, ClockId, MetricCode, EventType, DetectedOn) "
                + "VALUES (" + f.TicketId + ", 10, -1, 'Resolution', 'Breached', GETDATE());");
            var numbers = mixed == null
                ? new List<int>()
                : mixed.Errors.Cast<SqlError>().Select(e => e.Number).ToList();
            Expect(
                numbers.Contains(2601)
                && numbers.Contains(547)
                && !SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", mixed), targetOnly, pending),
                "H2-6a REAL one SqlException carrying target 2601 plus FK 547 propagates (errors " + string.Join(",", numbers) + ")");

            var only3621 = BuildSqlException(new SqlErrorSpec(3621, 0, "The statement has been terminated."));
            var target2627 = FormatSysMessage(2627, "UNIQUE KEY", "UX_TicketSlaMonitorEvent_Clock_Type", "itsm.TicketSlaMonitorEvent", "(1, Warning)");
            var fk547 = FormatSysMessage(547, "INSERT", "FOREIGN KEY", "FK_itsm.TicketSlaMonitorEvent_itsm.TicketSlaClock_ClockId",
                "AnmolDristi_ItsmSlaMonitorIT", "itsm.TicketSlaClock", ", column '", "Id", "'");
            var dup2627 = BuildSqlException(
                new SqlErrorSpec(2627, 14, target2627),
                new SqlErrorSpec(3621, 0, "The statement has been terminated."));
            var dup2627Mixed = BuildSqlException(
                new SqlErrorSpec(2627, 14, target2627),
                new SqlErrorSpec(3621, 0, "The statement has been terminated."),
                new SqlErrorSpec(547, 16, fk547));

            Expect(
                !SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", only3621), targetOnly, pending),
                "H2-6b 3621-only SqlException (constructed) propagates");
            Expect(
                SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", dup2627), targetOnly, pending)
                && !SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", dup2627Mixed), targetOnly, pending),
                "H2-6c 2627 (sys.messages text) + 3621 on the target is a duplicate; 2627 + 547 propagates");
        }

        private static void ClassifierSimilarNonTargetNames()
        {
            var pending = new TicketSlaMonitorEvent();
            var targetOnly = new List<SlaMonitorFailedEntry> { new SlaMonitorFailedEntry(pending, true) };
            LocalDb.Exec(
                "CREATE TABLE itsm.TicketSlaMonitorEventArchive (ClockId int NOT NULL, EventType nvarchar(20) NOT NULL); "
                + "CREATE UNIQUE INDEX UX_TicketSlaMonitorEvent_Clock_Type ON itsm.TicketSlaMonitorEventArchive (ClockId, EventType); "
                + "CREATE TABLE dbo.TicketSlaMonitorEvent (ClockId int NOT NULL, EventType nvarchar(20) NOT NULL); "
                + "CREATE UNIQUE INDEX UX_TicketSlaMonitorEvent_Clock_Type ON dbo.TicketSlaMonitorEvent (ClockId, EventType); "
                + "CREATE UNIQUE INDEX UX_TicketSlaMonitorEvent_Clock_Type_v2 ON itsm.TicketSlaMonitorEventArchive (EventType, ClockId);");
            try
            {
                var archive = RunExpectingSqlException(
                    "INSERT itsm.TicketSlaMonitorEventArchive VALUES (1, 'Warning'); INSERT itsm.TicketSlaMonitorEventArchive VALUES (1, 'Warning');");
                var otherSchema = RunExpectingSqlException(
                    "INSERT dbo.TicketSlaMonitorEvent VALUES (1, 'Warning'); INSERT dbo.TicketSlaMonitorEvent VALUES (1, 'Warning');");

                Expect(
                    archive != null && archive.Number == 2601
                    && otherSchema != null && otherSchema.Number == 2601
                    && !SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", archive), targetOnly, pending)
                    && !SlaMonitorService.IsDuplicateMonitorEventViolation(new DbUpdateException("x", otherSchema), targetOnly, pending),
                    "H2-7 REAL 2601 on itsm.TicketSlaMonitorEventArchive and dbo.TicketSlaMonitorEvent with the same index name is rejected");
            }
            finally
            {
                LocalDb.Exec("DROP TABLE itsm.TicketSlaMonitorEventArchive; DROP TABLE dbo.TicketSlaMonitorEvent;");
            }
        }

        // ------------------------------------------------------------------
        // H-1: XACT_ABORT on the EF6 transaction's own connection
        // ------------------------------------------------------------------

        private static void XactAbortSuspendOnTransactionSession()
        {
            using (var context = new ItsmDbContext())
            {
                Expect(!SlaMonitorService.SuspendXactAbort(context),
                    "H1-1a without an ambient transaction no XACT_ABORT change is made");

                context.Database.Connection.Open();
                context.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, "SET XACT_ABORT ON");
                using (var transaction = context.Database.BeginTransaction())
                {
                    var spidBefore = context.Database.SqlQuery<short>("SELECT @@SPID").Single();
                    var wasOn = SlaMonitorService.SuspendXactAbort(context);
                    var bit = context.Database.SqlQuery<int>("SELECT CAST(@@OPTIONS & 16384 AS int)").Single();
                    var spidAfter = context.Database.SqlQuery<short>("SELECT @@SPID").Single();
                    var state = context.Database.SqlQuery<int>("SELECT CAST(XACT_STATE() AS int)").Single();
                    transaction.Rollback();

                    Expect(wasOn && bit == 0 && spidBefore == spidAfter && state == 1,
                        "H1-1b XACT_ABORT ON is detected and turned OFF on the same session inside the open EF6 transaction");
                }
            }
        }

        private static void XactAbortControlAndGuard()
        {
            var f = SeedCommentFixture("IT-H12");
            LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);
            var dupSql =
                "INSERT itsm.TicketSlaMonitorEvent (TicketId, CompanyId, ClockId, MetricCode, EventType, DetectedOn) "
                + "VALUES (" + f.TicketId + ", 10, " + f.ResolutionClockId + ", 'Resolution', 'Warning', GETDATE())";

            bool committableOn;
            bool currentClearedByEf;
            int trancountOn;
            using (var context = new ItsmDbContext())
            {
                context.Database.Connection.Open();
                context.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, "SET XACT_ABORT ON");
                using (var transaction = context.Database.BeginTransaction())
                {
                    ExecuteExpectingSqlException(context, dupSql);
                    currentClearedByEf = context.Database.CurrentTransaction == null;
                    committableOn = SlaMonitorService.IsAmbientTransactionCommittable(context, transaction);
                    trancountOn = context.Database.SqlQuery<int>("SELECT @@TRANCOUNT").Single();
                }
            }

            Expect(!committableOn && currentClearedByEf && trancountOn == 0,
                "H1-2a CONTROL XACT_ABORT ON: a duplicate key rolls back the whole transaction (@@TRANCOUNT=0, EF6 clears"
                + " CurrentTransaction) and the guard reports the pre-insert transaction not committable");

            bool committableOff;
            int stateOff;
            using (var context = new ItsmDbContext())
            {
                context.Database.Connection.Open();
                context.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, "SET XACT_ABORT OFF");
                using (var transaction = context.Database.BeginTransaction())
                {
                    ExecuteExpectingSqlException(context, dupSql);
                    committableOff = SlaMonitorService.IsAmbientTransactionCommittable(context, transaction);
                    stateOff = context.Database.SqlQuery<int>("SELECT CAST(XACT_STATE() AS int)").Single();
                    transaction.Rollback();
                }
            }

            Expect(committableOff && stateOff == 1,
                "H1-2b XACT_ABORT OFF: after the duplicate the transaction is still active and XACT_STATE() = 1");
        }

        private static void PooledConnectionResetRestoresDefault()
        {
            short spid1;
            short spid2;
            int bitAfterReuse;
            using (var connection = LocalDb.Open())
            {
                spid1 = ScalarShort(connection, "SELECT @@SPID");
                ScalarShort(connection, "SET XACT_ABORT OFF; SET XACT_ABORT ON; SELECT CAST(0 AS smallint)");
            }

            using (var connection = LocalDb.Open())
            {
                spid2 = ScalarShort(connection, "SELECT @@SPID");
                bitAfterReuse = ScalarShort(connection, "SELECT CAST(@@OPTIONS & 16384 AS smallint)");
            }

            Expect(spid1 == spid2 && bitAfterReuse == 0,
                "H1-4 a session-level XACT_ABORT change does not survive pooled connection reuse (same SPID " + spid1 + ")");
        }

        // ------------------------------------------------------------------
        // H-1 end-to-end through the real TicketUpdateService.AddComment
        // ------------------------------------------------------------------

        private static void AddCommentCommitsTicketAuditClockAndEvent()
        {
            var f = SeedCommentFixture("IT-C1");
            var result = Comment(f);

            Expect(
                result.Success
                && CountComments(f) == 1
                && CountAudits(f) == 1
                && CountEvents(f) == 1
                && EventTypes(f).SequenceEqual(new[] { Warning })
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateWarning
                && IsStopped(f.ResponseClockId)
                && Probe.Commits == 1
                && Probe.XactStateAtCommit == 1,
                "C-1 AddComment commits comment, audit, Response stop, Resolution Warning and one Warning event atomically");
        }

        private static void AddCommentDuplicateRaceDefaultSession()
        {
            var f = SeedCommentFixture("IT-C2");
            var racerId = 0;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd => racerId = LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);

            var result = Comment(f);

            Expect(
                Hook.Fired
                && result.Success
                && CountEvents(f) == 1
                && SingleEventId(f) == racerId
                && CountComments(f) == 1
                && CountAudits(f) == 1
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateWarning
                && IsStopped(f.ResponseClockId)
                && Probe.XactStateAtCommit == 1
                && Probe.XactAbortAtCommit == 0,
                "C-2 duplicate race: concurrent event wins, AddComment still commits comment/audit/clocks, XACT_STATE()=1 at commit");
        }

        private static void AddCommentDuplicateRaceXactAbortOnSessions()
        {
            var f = SeedCommentFixture("IT-C3");
            var racerId = 0;
            var bitBeforeInsert = -1;
            var bitDuringInsert = -1;
            Hook.XactAbortOnAtSessionStart = true;
            Hook.Match = IsEventExistsQuery;
            Hook.OnMatch = first =>
            {
                bitBeforeInsert = CommandHook.ScalarOnCommandSession(first, "SELECT CAST(@@OPTIONS & 16384 AS int)");
                Hook.Match = IsEventInsert;
                Hook.OnMatch = cmd =>
                {
                    bitDuringInsert = CommandHook.ScalarOnCommandSession(cmd, "SELECT CAST(@@OPTIONS & 16384 AS int)");
                    racerId = LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);
                };
            };

            var result = Comment(f);

            Expect(
                bitBeforeInsert == 16384
                && bitDuringInsert == 0
                && result.Success
                && SingleEventId(f) == racerId
                && CountComments(f) == 1
                && CountAudits(f) == 1
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateWarning
                && Probe.XactStateAtCommit == 1
                && Probe.XactAbortAtCommit == 16384,
                "C-3 sessions start XACT_ABORT ON: insert runs with it OFF, duplicate is recovered, ON is restored, XACT_STATE()=1 at commit");
        }

        private static void AddCommentDoomedTransactionNeverCommits()
        {
            var f = SeedCommentFixture("IT-C4");
            var racerId = 0;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd =>
            {
                racerId = LocalDb.InsertEventFromOtherSession(f.ResolutionClockId, f.TicketId, Resolution, Warning);
                CommandHook.RunOnCommandSession(cmd, "SET XACT_ABORT ON");
            };

            Exception thrown = null;
            TicketUpdateResult result = null;
            try
            {
                result = Comment(f);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            var originalSql = thrown == null ? null : SlaMonitorService.FindSqlException(thrown);
            Expect(
                thrown is DbUpdateException
                && !(thrown is DbUpdateConcurrencyException)
                && originalSql != null
                && originalSql.Number == 2601
                && result == null
                && RollbackFailureEntries().Count == 1
                && Probe.Commits == 0
                && SingleEventId(f) == racerId
                && CountComments(f) == 0
                && CountAudits(f) == 0
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateOk
                && !IsStopped(f.ResponseClockId),
                "C-4 duplicate after SQL Server rolled back the transaction (XACT_ABORT forced ON) is not swallowed; nothing commits"
                    + " (surfaced as " + DescribeOutcome(thrown, result) + ")");
        }

        private static void AddCommentNonDuplicateFailureRollsBack()
        {
            var f = SeedCommentFixture("IT-C5");
            LocalDb.AddEventTypeFault(Warning);

            Exception thrown = null;
            try
            {
                Comment(f);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            Expect(
                thrown is DbUpdateException
                && !(thrown is DbUpdateConcurrencyException)
                && Probe.Rollbacks == 1
                && RollbackFailureEntries().Count == 0
                && Probe.Commits == 0
                && CountEvents(f) == 0
                && CountComments(f) == 0
                && CountAudits(f) == 0
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateOk
                && !IsStopped(f.ResponseClockId),
                "C-5 non-duplicate (CHECK 547) event failure propagates from AddComment, is rolled back explicitly once, and rolls back comment/audit/clocks");
        }

        private static void AddCommentConcurrencyRollsBack()
        {
            var f = SeedCommentFixture("IT-C6");
            Hook.Match = IsEventExistsQuery;
            Hook.OnMatch = cmd => LocalDb.Exec("UPDATE itsm.Tickets SET Title = Title WHERE Id = " + f.TicketId);

            var result = Comment(f);

            Expect(
                Hook.Fired
                && !result.Success
                && result.Error == TicketUpdateService.ConcurrencyMessage
                && Probe.Commits == 0
                && CountEvents(f) == 0
                && CountComments(f) == 0
                && CountAudits(f) == 0
                && BreachState(f.ResolutionClockId) == TicketSlaClock.StateOk
                && !IsStopped(f.ResponseClockId),
                "C-6 concurrent Ticket RowVersion change surfaces as concurrency failure from the pre-flush and nothing commits");
        }

        private static void AddCommentRepeatedEvaluationNoDuplicate()
        {
            var f = SeedCommentFixture("IT-C7");
            var first = Comment(f);
            var second = Comment(f);

            Expect(
                first.Success
                && second.Success
                && CountComments(f) == 2
                && CountAudits(f) == 2
                && CountEvents(f) == 1,
                "C-7 a second AddComment re-evaluates the clocks without writing a second Warning event");
        }

        // ------------------------------------------------------------------
        // Rollback must never replace the exception being handled
        // (TicketUpdateService.RollbackPreservingOriginal), exercised through
        // RejectTicket because it queues a notification just before commit.
        // ------------------------------------------------------------------

        private static void RejectTicketSuccessUnchanged()
        {
            var ticketId = LocalDb.SeedPendingApprovalTicket("IT-R1");

            var result = Reject(ticketId);
            Expect(
                result.Success
                && LocalDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + ticketId) == 3
                && LocalDb.Text("SELECT ApprovalStatus FROM itsm.TicketApprovals WHERE TicketId = " + ticketId) == "Rejected"
                && LocalDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId) == 1
                && LocalDb.Scalar("SELECT COUNT(*) FROM dbo.NotificationQueue WHERE FormSubmissionId = " + ticketId) == 1
                && Probe.Commits == 1
                && Probe.Rollbacks == 0
                && RollbackFailureEntries().Count == 0,
                "R-1 RejectTicket success is unchanged: status, approval, audit and notification commit once with no rollback");
        }

        private static void RejectTicketNormalFailurePropagatesOriginal()
        {
            var ticketId = LocalDb.SeedPendingApprovalTicket("IT-R2");
            LocalDb.AddNotificationFault();

            Exception thrown = null;
            TicketUpdateResult result = null;
            try
            {
                result = Reject(ticketId);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            var originalSql = thrown == null ? null : SlaMonitorService.FindSqlException(thrown);
            Expect(
                result == null
                && originalSql != null
                && originalSql.Number == 547
                && !(thrown is EntityException)
                && Probe.Rollbacks == 1
                && RollbackFailureEntries().Count == 0
                && Probe.Commits == 0
                && RejectLeftNothingBehind(ticketId),
                "R-2 normal failure (CHECK 547 on the notification insert): the original SqlException propagates after one explicit rollback;"
                    + " nothing commits and no notification is queued");
        }

        private static void RejectTicketInvalidatedTransactionPropagatesOriginal()
        {
            var ticketId = LocalDb.SeedPendingApprovalTicket("IT-R3");
            LocalDb.AddNotificationFault();
            Hook.Match = command =>
                (command.CommandText ?? string.Empty).TrimStart().StartsWith("INSERT INTO dbo.NotificationQueue", StringComparison.Ordinal);
            Hook.OnMatch = command => CommandHook.RunOnCommandSession(command, "SET XACT_ABORT ON");

            Exception thrown = null;
            TicketUpdateResult result = null;
            try
            {
                result = Reject(ticketId);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            var originalSql = thrown == null ? null : SlaMonitorService.FindSqlException(thrown);
            var diagnostics = RollbackFailureEntries();
            var diagnostic = diagnostics.Count == 1 ? diagnostics[0] : string.Empty;
            Expect(
                Hook.Fired
                && result == null
                && originalSql != null
                && originalSql.Number == 547
                && !(thrown is EntityException)
                && diagnostics.Count == 1
                && !ContainsAny(diagnostic, "CK_IT_RejectNotification", "NotificationQueue", "constraint", "example.invalid", "Data Source")
                && Probe.Commits == 0
                && RejectLeftNothingBehind(ticketId),
                "R-3 SQL-invalidated transaction (XACT_ABORT ON): the failed Rollback does not replace the original SqlException;"
                    + " nothing commits, no notification is queued, one sanitized diagnostic [" + diagnostic + "]");
        }

        private static TicketUpdateResult Reject(int ticketId)
        {
            return new TicketUpdateService().RejectTicket(
                ticketId,
                LocalDb.ApproverCode,
                "Not approved.",
                TicketRowVersion(ticketId));
        }

        private static bool RejectLeftNothingBehind(int ticketId)
        {
            return LocalDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + ticketId) == 2
                && LocalDb.Text("SELECT ApprovalStatus FROM itsm.TicketApprovals WHERE TicketId = " + ticketId) == "Pending"
                && LocalDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId) == 0
                && LocalDb.Scalar("SELECT COUNT(*) FROM dbo.NotificationQueue") == 0;
        }

        private static List<string> RollbackFailureEntries()
        {
            return Capture.Lines.Where(l => l.Contains("ITSM ticket transaction rollback failed")).ToList();
        }

        // ------------------------------------------------------------------
        // M-5: EvaluateOpenClocks executable behaviour
        // ------------------------------------------------------------------

        private static void OpenClocksNoDueTransition()
        {
            var ticketId = LocalDb.SeedTicket("IT-D1");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(1), DateTime.Now.AddHours(3));
            var rowVersion = ClockRowVersion(clockId);

            var written = new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);

            Expect(
                written == 0
                && Hook.WriteCommands == 0
                && Hook.TransactionalCommands == 0
                && Probe.Commits == 0
                && CountEvents(ticketId) == 0
                && ClockRowVersion(clockId).SequenceEqual(rowVersion),
                "D-1 no due transition: no writes, no transaction, clock RowVersion unchanged");
        }

        private static void OpenClocksDueAndRepeated()
        {
            var ticketId = LocalDb.SeedTicket("IT-D2");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            var service = new SlaMonitorService();

            var first = service.EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);
            Expect(
                first == 1
                && CountEvents(ticketId) == 1
                && BreachState(clockId) == TicketSlaClock.StateWarning
                && Probe.Commits == 1,
                "D-2 due Warning transition persists one event and BreachState in one committed transaction");

            Hook.Reset();
            Probe.Reset();
            var second = service.EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);
            Expect(
                second == 0
                && Hook.WriteCommands == 0
                && Probe.Commits == 0
                && CountEvents(ticketId) == 1,
                "D-3 repeated evaluation writes no duplicate event and opens no transaction");
        }

        private static void OpenClocksDuplicateRace()
        {
            var ticketId = LocalDb.SeedTicket("IT-D4");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            var racerId = 0;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd => racerId = LocalDb.InsertEventFromOtherSession(clockId, ticketId, Resolution, Warning);

            var written = new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);

            Expect(
                Hook.Fired
                && written == 0
                && SingleEventId(ticketId) == racerId
                && BreachState(clockId) == TicketSlaClock.StateWarning
                && Probe.Commits == 1
                && Probe.XactStateAtCommit == 1,
                "D-4 duplicate race: idempotent (0 written), concurrent event kept, Warning committed with XACT_STATE()=1");
        }

        private static void OpenClocksConcurrencyRollsBack()
        {
            var ticketId = LocalDb.SeedTicket("IT-D5");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd => LocalDb.Exec(
                "UPDATE itsm.TicketSlaClock SET AccumulatedPauseMinutes = AccumulatedPauseMinutes WHERE Id = " + clockId);

            Exception thrown = null;
            try
            {
                new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            Expect(
                thrown is DbUpdateConcurrencyException
                && Probe.Commits == 0
                && CountEvents(ticketId) == 0
                && BreachState(clockId) == TicketSlaClock.StateOk,
                "D-5 concurrent clock RowVersion change: DbUpdateConcurrencyException propagates and the inserted event is rolled back");
        }

        private static void OpenClocksNonDuplicateRollsBack()
        {
            var ticketId = LocalDb.SeedTicket("IT-D6");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-3), DateTime.Now.AddHours(-2));
            LocalDb.AddEventTypeFault(Breached);

            Exception thrown = null;
            var warningInserted = false;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd => warningInserted = true;
            try
            {
                new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            Expect(
                warningInserted
                && thrown is DbUpdateException
                && !(thrown is DbUpdateConcurrencyException)
                && Probe.Commits == 0
                && CountEvents(ticketId) == 0
                && BreachState(clockId) == TicketSlaClock.StateOk,
                "D-6 Warning written then Breached fails (CHECK 547): exception propagates, Warning event and BreachState rolled back");
        }

        private static void OpenClocksDuplicateRaceXactAbortOn()
        {
            var ticketId = LocalDb.SeedTicket("IT-D7");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            var racerId = 0;
            Hook.XactAbortOnAtSessionStart = true;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd => racerId = LocalDb.InsertEventFromOtherSession(clockId, ticketId, Resolution, Warning);

            var written = new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);

            Expect(
                written == 0
                && SingleEventId(ticketId) == racerId
                && BreachState(clockId) == TicketSlaClock.StateWarning
                && Probe.XactStateAtCommit == 1
                && Probe.XactAbortAtCommit == 16384,
                "D-7 sessions start XACT_ABORT ON: duplicate race recovered, ON restored, XACT_STATE()=1 at commit");
        }

        private static void OpenClocksDoomedTransactionPropagates()
        {
            var ticketId = LocalDb.SeedTicket("IT-D8");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            var racerId = 0;
            Hook.Match = IsEventInsert;
            Hook.OnMatch = cmd =>
            {
                racerId = LocalDb.InsertEventFromOtherSession(clockId, ticketId, Resolution, Warning);
                CommandHook.RunOnCommandSession(cmd, "SET XACT_ABORT ON");
            };

            Exception thrown = null;
            try
            {
                new SlaMonitorService().EvaluateOpenClocks(LocalDb.CompanyId, DateTime.Now);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            Expect(
                thrown is DbUpdateException
                && !(thrown is DbUpdateConcurrencyException)
                && Probe.Commits == 0
                && SingleEventId(ticketId) == racerId
                && BreachState(clockId) == TicketSlaClock.StateOk,
                "D-8 duplicate after SQL Server rolled back the transaction (XACT_ABORT forced ON): the duplicate is not"
                + " swallowed, the DbUpdateException propagates, and BreachState is not written outside the transaction");
        }

        // ------------------------------------------------------------------
        // M-3: queue availability when the monitor pass fails
        // ------------------------------------------------------------------

        private static void QueueLoadsWithMonitor()
        {
            var ticketId = LocalDb.SeedTicket("IT-E1");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));

            var rows = new TicketListService().GetOpenQueue(LocalDb.AgentCode, null);

            Expect(
                rows.Count == 1
                && rows[0].Id == ticketId
                && rows[0].SlaResolutionState == TicketSlaClock.StateWarning
                && CountEvents(ticketId) == 1
                && BreachState(clockId) == TicketSlaClock.StateWarning
                && MonitorFailureEntries().Count == 0,
                "E-1 GetOpenQueue runs the monitor pass (event written) and returns the ticket");
        }

        private static void QueueLoadsWhenMonitorFails()
        {
            var ticketId = LocalDb.SeedTicket("IT-E2");
            var clockId = LocalDb.SeedClock(ticketId, Resolution, DateTime.Now.AddHours(-1), DateTime.Now.AddHours(3));
            LocalDb.AddEventTypeFault(Warning);

            var rows = new TicketListService().GetOpenQueue(LocalDb.AgentCode, null);
            var entries = MonitorFailureEntries();
            var entry = entries.Count == 1 ? entries[0] : string.Empty;

            Expect(
                rows.Count == 1
                && rows[0].Id == ticketId
                && rows[0].SlaResolutionState == TicketSlaClock.StateOk
                && CountEvents(ticketId) == 0
                && BreachState(clockId) == TicketSlaClock.StateOk
                && Probe.Commits == 0,
                "E-2 monitor event failure: monitor transaction rolled back and GetOpenQueue still returns the ticket");

            Expect(
                entries.Count == 1
                && entry.Contains("CompanyId=" + LocalDb.CompanyId)
                && entry.Contains("System.Data.Entity.Infrastructure.DbUpdateException")
                && entry.Contains("SqlErrors=547")
                && !ContainsAny(entry, "CK_IT_RejectEventType", "conflicted", "CHECK constraint", "Data Source",
                    "MSSQLLocalDB", LocalDb.RequiredCatalog, "Integrated Security", "statement has been terminated"),
                "E-2b one sanitized trace error: company, exception types, SQL error numbers; no SQL message, object names or connection data ["
                    + entry + "]");
        }

        private static void QueueQueryFailureNotConcealed()
        {
            LocalDb.SeedTicket("IT-E3");
            LocalDb.Exec("EXEC sp_rename 'itsm.MST_Priority', 'MST_Priority_Hidden'");
            Exception thrown = null;
            try
            {
                new TicketListService().GetOpenQueue(LocalDb.AgentCode, null);
            }
            catch (Exception ex)
            {
                thrown = ex;
            }
            finally
            {
                LocalDb.Exec("EXEC sp_rename 'itsm.MST_Priority_Hidden', 'MST_Priority'");
            }

            Expect(
                thrown is EntityCommandExecutionException,
                "E-3 a failure in the ticket query itself still propagates from GetOpenQueue ("
                    + (thrown == null ? "no exception" : thrown.GetType().Name) + ")");
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private sealed class Fixture
        {
            public int TicketId { get; set; }
            public int ResponseClockId { get; set; }
            public int ResolutionClockId { get; set; }
        }

        private static Fixture SeedCommentFixture(string ticketNumber)
        {
            var now = DateTime.Now;
            var f = new Fixture();
            f.TicketId = LocalDb.SeedTicket(ticketNumber);
            f.ResponseClockId = LocalDb.SeedClock(f.TicketId, Response, null, now.AddHours(2));
            f.ResolutionClockId = LocalDb.SeedClock(f.TicketId, Resolution, now.AddHours(-1), now.AddHours(4));
            return f;
        }

        private static TicketUpdateResult Comment(Fixture f)
        {
            return new TicketUpdateService().AddComment(
                f.TicketId,
                "Checked the printer queue.",
                LocalDb.AgentCode,
                false,
                TicketRowVersion(f.TicketId));
        }

        private static TicketSlaMonitorEvent NewEvent(Fixture f, int clockId, string metric, string eventType)
        {
            return new TicketSlaMonitorEvent
            {
                TicketId = f.TicketId,
                CompanyId = LocalDb.CompanyId,
                ClockId = clockId,
                MetricCode = metric,
                EventType = eventType,
                DetectedOn = DateTime.Now
            };
        }

        private static bool IsEventInsert(System.Data.Common.DbCommand command)
        {
            var text = (command.CommandText ?? string.Empty).TrimStart();
            return text.StartsWith("INSERT [itsm].[TicketSlaMonitorEvent]", StringComparison.Ordinal);
        }

        private static bool IsEventExistsQuery(System.Data.Common.DbCommand command)
        {
            var text = (command.CommandText ?? string.Empty).TrimStart();
            return text.StartsWith("SELECT", StringComparison.Ordinal)
                && text.Contains("FROM [itsm].[TicketSlaMonitorEvent]");
        }

        private static DbUpdateException CaptureUpdate(ItsmDbContext context)
        {
            try
            {
                context.SaveChanges();
                return null;
            }
            catch (DbUpdateException ex)
            {
                return ex;
            }
        }

        private static SqlException RunExpectingSqlException(string sql)
        {
            try
            {
                LocalDb.Exec(sql);
                return null;
            }
            catch (SqlException ex)
            {
                return ex;
            }
        }

        private static string DescribeOutcome(Exception thrown, TicketUpdateResult result)
        {
            if (thrown == null)
            {
                return "result " + (result == null ? "null" : result.Error);
            }

            var chain = new List<string>();
            for (var current = thrown; current != null; current = current.InnerException)
            {
                chain.Add(current.GetType().Name);
            }

            return string.Join(" > ", chain) + " from " + (thrown.TargetSite == null ? "?" : thrown.TargetSite.Name)
                + ": " + thrown.Message;
        }

        private static void ExecuteExpectingSqlException(ItsmDbContext context, string sql)
        {
            try
            {
                context.Database.ExecuteSqlCommand(TransactionalBehavior.DoNotEnsureTransaction, sql);
            }
            catch (SqlException)
            {
                return;
            }

            throw new InvalidOperationException("Expected a duplicate-key SqlException.");
        }

        private static void RequireTargetSqlException()
        {
            if (_targetSqlException == null)
            {
                throw new InvalidOperationException("H2-1 did not capture a real target SqlException.");
            }
        }

        private static string FormatSysMessage(int number, params string[] values)
        {
            var template = LocalDb.Text(
                "SELECT text FROM sys.messages WHERE message_id = @n AND language_id = 1033",
                new SqlParameter("@n", number));
            var result = template;
            foreach (var value in values)
            {
                var index = result.IndexOf('%');
                var end = index;
                while (end < result.Length && !char.IsLetter(result[end]))
                {
                    end++;
                }

                while (end < result.Length && char.IsLetter(result[end]))
                {
                    end++;
                }

                result = result.Substring(0, index) + value + result.Substring(end);
            }

            return result;
        }

        private sealed class SqlErrorSpec
        {
            public SqlErrorSpec(int number, byte errorClass, string message)
            {
                Number = number;
                Class = errorClass;
                Message = message;
            }

            public int Number { get; private set; }
            public byte Class { get; private set; }
            public string Message { get; private set; }
        }

        /// <summary>
        /// SqlException has no public constructor; only for error combinations
        /// SQL Server cannot be made to raise on demand (3621 alone, 2627 on the
        /// target index which this schema defines as a unique index).
        /// </summary>
        private static SqlException BuildSqlException(params SqlErrorSpec[] specs)
        {
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var collection = (SqlErrorCollection)typeof(SqlErrorCollection)
                .GetConstructor(flags, null, Type.EmptyTypes, null)
                .Invoke(null);
            var add = typeof(SqlErrorCollection).GetMethod("Add", flags);
            var errorCtor = typeof(SqlError).GetConstructors(flags)
                .OrderByDescending(c => c.GetParameters().Length)
                .First();

            foreach (var spec in specs)
            {
                var args = errorCtor.GetParameters().Select(p =>
                {
                    switch (p.Name)
                    {
                        case "infoNumber": return (object)spec.Number;
                        case "errorState": return (object)(byte)1;
                        case "errorClass": return (object)spec.Class;
                        case "server": return (object)"localdb";
                        case "errorMessage": return (object)spec.Message;
                        case "procedure": return (object)string.Empty;
                        case "lineNumber": return (object)1;
                        case "win32ErrorCode": return (object)(uint)0;
                        default: return null;
                    }
                }).ToArray();
                add.Invoke(collection, new[] { errorCtor.Invoke(args) });
            }

            var create = typeof(SqlException).GetMethod(
                "CreateException",
                BindingFlags.NonPublic | BindingFlags.Static,
                null,
                new[] { typeof(SqlErrorCollection), typeof(string) },
                null);
            return (SqlException)create.Invoke(null, new object[] { collection, "13.0.1601" });
        }

        private static short ScalarShort(SqlConnection connection, string sql)
        {
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = sql;
                return Convert.ToInt16(cmd.ExecuteScalar());
            }
        }

        private static byte[] TicketRowVersion(int ticketId)
        {
            using (var connection = LocalDb.Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT RowVersion FROM itsm.Tickets WHERE Id = " + ticketId;
                return (byte[])cmd.ExecuteScalar();
            }
        }

        private static byte[] ClockRowVersion(int clockId)
        {
            using (var connection = LocalDb.Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT RowVersion FROM itsm.TicketSlaClock WHERE Id = " + clockId;
                return (byte[])cmd.ExecuteScalar();
            }
        }

        private static int CountEvents(Fixture f)
        {
            return CountEvents(f.TicketId);
        }

        private static int CountEvents(int ticketId)
        {
            return LocalDb.Scalar("SELECT COUNT(*) FROM itsm.TicketSlaMonitorEvent WHERE TicketId = " + ticketId);
        }

        private static int SingleEventId(Fixture f)
        {
            return SingleEventId(f.TicketId);
        }

        private static int SingleEventId(int ticketId)
        {
            return CountEvents(ticketId) == 1
                ? LocalDb.Scalar("SELECT Id FROM itsm.TicketSlaMonitorEvent WHERE TicketId = " + ticketId)
                : -1;
        }

        private static List<string> EventTypes(Fixture f)
        {
            var types = new List<string>();
            using (var connection = LocalDb.Open())
            using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "SELECT EventType FROM itsm.TicketSlaMonitorEvent WHERE TicketId = " + f.TicketId + " ORDER BY Id";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        types.Add(reader.GetString(0));
                    }
                }
            }

            return types;
        }

        private static int CountComments(Fixture f)
        {
            return LocalDb.Scalar("SELECT COUNT(*) FROM itsm.TicketComments WHERE TicketId = " + f.TicketId);
        }

        private static int CountAudits(Fixture f)
        {
            return LocalDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + f.TicketId);
        }

        private static string BreachState(int clockId)
        {
            return LocalDb.Text("SELECT BreachState FROM itsm.TicketSlaClock WHERE Id = " + clockId);
        }

        private static bool IsStopped(int clockId)
        {
            return LocalDb.Scalar("SELECT CASE WHEN StoppedAt IS NULL THEN 0 ELSE 1 END FROM itsm.TicketSlaClock WHERE Id = " + clockId) == 1;
        }

        private static List<string> MonitorFailureEntries()
        {
            return Capture.Lines.Where(l => l.Contains(MonitorFailurePrefix)).ToList();
        }

        private static bool ContainsAny(string text, params string[] tokens)
        {
            return tokens.Any(t => text.IndexOf(t, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void Run(string id, Action test)
        {
            Hook.Reset();
            Probe.Reset();
            Capture.Clear();
            LocalDb.RemoveEventTypeFault();
            LocalDb.RemoveNotificationFault();
            LocalDb.ResetData();
            try
            {
                test();
            }
            catch (Exception ex)
            {
                Expect(false, id + " threw " + ex.GetType().FullName + ": " + ex.Message);
            }
        }

        private static void Expect(bool condition, string name)
        {
            if (condition)
            {
                _passes++;
                Console.WriteLine("PASS " + name);
            }
            else
            {
                _failures++;
                Console.WriteLine("FAIL " + name);
            }
        }

        private sealed class TraceCapture : TraceListener
        {
            private readonly List<string> _lines = new List<string>();

            public List<string> Lines
            {
                get { return _lines; }
            }

            public void Clear()
            {
                _lines.Clear();
            }

            public override void Write(string message)
            {
            }

            public override void WriteLine(string message)
            {
                _lines.Add(message ?? string.Empty);
            }
        }
    }
}
