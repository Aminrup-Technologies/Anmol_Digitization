using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AnmolDristi.ITSM.BLL;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.TicketClosureTests
{
    /// <summary>
    /// When: 2026-12-10
    /// What: LocalDB integration coverage for TicketClosureService + AutoCloseRules
    ///       boundary cases that require a real EF6 transaction.
    /// Why:  Batch 2 must prove race, tenant, audit rollback, and host recovery
    ///       without touching UAT/LIVE.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            var guard = LocalDb.GuardFailure();
            if (guard != null)
            {
                Console.Error.WriteLine(guard);
                return 2;
            }

            var probe = LocalDb.ProbeLocalDb();
            if (probe != null)
            {
                Console.Error.WriteLine(probe);
                return 2;
            }

            LocalDb.DropDatabase();
            LocalDb.CreateSchema();
            LocalDb.SeedLookups();

            var actor = TicketClosureService.DefaultActorCode;
            var resolvedOn = new DateTime(2026, 12, 1, 10, 0, 0);
            var before = resolvedOn.AddHours(71).AddMinutes(59);
            var boundary = resolvedOn.AddHours(72);
            var after = resolvedOn.AddHours(72).AddMinutes(1);

            try
            {
                PureRuleBoundaries(resolvedOn, before, boundary, after, actor);
                ServiceBeforeBoundary(resolvedOn, before, actor);
                ServiceAtBoundary(resolvedOn, boundary, actor);
                ServiceAfterBoundary(resolvedOn, after, actor);
                ServiceReopened(resolvedOn, after, actor);
                ServiceAlreadyClosed(resolvedOn, after, actor);
                ServiceWrongTenant(resolvedOn, after, actor);
                ServiceCompanyFilterReassert(resolvedOn, after, actor);
                ServiceConcurrent(resolvedOn, after, actor);
                ServiceAuditFailureRollback(resolvedOn, after, actor);
                ServiceRetryAfterInterruption(resolvedOn, after, actor);
                ServiceMultipleEligible(resolvedOn, after, actor);
                ServiceHostRecoveryAfterFailure(resolvedOn, after, actor);
                HostDrainAndExitCodes(resolvedOn, after, actor);
            }
            finally
            {
                LocalDb.RemoveAutoCloseAuditFault();
                LocalDb.ActivateClosedStatus();
                LocalDb.DropDatabase();
            }

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM ticket-closure tests passed.");
                return 0;
            }

            Console.WriteLine(_failures.ToString(CultureInfo.InvariantCulture)
                + " ITSM ticket-closure test(s) failed.");
            return 1;
        }

        private static TicketClosureService Service()
        {
            return new TicketClosureService(() => new ItsmDbContext());
        }

        private static void PureRuleBoundaries(
            DateTime resolvedOn,
            DateTime before,
            DateTime boundary,
            DateTime after,
            string actor)
        {
            var candidate = new AutoCloseCandidate
            {
                TicketId = 1,
                StatusName = "Resolved",
                CompanyId = LocalDb.CompanyId,
                ResolvedOn = resolvedOn
            };

            Expect(
                AutoCloseRules.SkipReason(candidate, before) == AutoCloseRules.ReasonInsideWindow,
                "pure: before the 72-hour boundary stays inside the window");
            Expect(
                AutoCloseRules.SkipReason(candidate, boundary) == null,
                "pure: exactly at the boundary is eligible");
            Expect(
                AutoCloseRules.SkipReason(candidate, after) == null,
                "pure: after the boundary is eligible");
            Expect(
                AutoCloseRules.Evaluate(
                    new List<AutoCloseCandidate> { candidate }, boundary, 10, actor).Closed == 1,
                "pure: Evaluate closes at the boundary with ClosedOn = deadline");
        }

        private static void ServiceBeforeBoundary(DateTime resolvedOn, DateTime before, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000001", resolvedOn, LocalDb.CompanyId);
            var batch = Service().CloseExpired(before, 10, actor, LocalDb.CompanyId);
            var snap = LocalDb.ReadTicket(id);
            Expect(batch.Closed == 0 && snap.StatusId == 2 && snap.ClosedOn == null,
                "service: before the boundary does not close");
        }

        private static void ServiceAtBoundary(DateTime resolvedOn, DateTime boundary, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000002", resolvedOn, LocalDb.CompanyId);
            var batch = Service().CloseExpired(boundary, 10, actor, LocalDb.CompanyId);
            var snap = LocalDb.ReadTicket(id);
            Expect(
                batch.Closed == 1
                && snap.StatusId == 3
                && snap.ClosedOn == boundary
                && snap.ModifiedByCode == actor
                && LocalDb.CountAudits(id, AutoCloseRules.AuditActionType) == 1,
                "service: exactly at the boundary closes with deadline ClosedOn and one AutoClose audit");
        }

        private static void ServiceAfterBoundary(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000003", resolvedOn, LocalDb.CompanyId);
            var deadline = ReopenWindowRules.Deadline(resolvedOn).Value;
            var batch = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
            var snap = LocalDb.ReadTicket(id);
            Expect(
                batch.Closed == 1 && snap.StatusId == 3 && snap.ClosedOn == deadline,
                "service: after the boundary closes with ClosedOn pinned to the deadline");
        }

        private static void ServiceReopened(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000004", resolvedOn, LocalDb.CompanyId);
            LocalDb.SetStatus(id, 1);
            var batch = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
            var snap = LocalDb.ReadTicket(id);
            Expect(
                batch.Closed == 0 && snap.StatusId == 1 && LocalDb.CountAudits(id, AutoCloseRules.AuditActionType) == 0,
                "service: reopened (In Progress) ticket is not auto-closed");
        }

        private static void ServiceAlreadyClosed(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000005", resolvedOn, LocalDb.CompanyId);
            LocalDb.SetClosedOn(id, after);
            var batch = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
            Expect(
                batch.Closed == 0 && LocalDb.CountAudits(id, AutoCloseRules.AuditActionType) == 0,
                "service: already closed ticket is not selected again");
        }

        private static void ServiceWrongTenant(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var home = LocalDb.SeedResolvedTicket("CL00000006", resolvedOn, LocalDb.CompanyId);
            var other = LocalDb.SeedResolvedTicket("CL00000007", resolvedOn, LocalDb.OtherCompanyId);
            var batch = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
            Expect(
                batch.Closed == 1
                && LocalDb.ReadTicket(home).StatusId == 3
                && LocalDb.ReadTicket(other).StatusId == 2,
                "service: company filter closes only the scoped tenant");
        }

        /// <summary>
        /// F5: apply path re-asserts companyId even if a caller passes another
        /// tenant's ticket id with a mismatched filter.
        /// </summary>
        private static void ServiceCompanyFilterReassert(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var other = LocalDb.SeedResolvedTicket("CL00000017", resolvedOn, LocalDb.OtherCompanyId);
            var applied = Service().TryCloseOne(other, after, actor, LocalDb.CompanyId);
            var snap = LocalDb.ReadTicket(other);
            Expect(
                applied.Outcome == AutoCloseRules.OutcomeSkipped
                && applied.Reason == TicketClosureService.ReasonCompanyFilterMismatch
                && snap.StatusId == 2
                && snap.ClosedOn == null
                && LocalDb.CountAudits(other, AutoCloseRules.AuditActionType) == 0,
                "service: mismatched company filter cannot update or audit another tenant");
        }

        private static void ServiceConcurrent(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000008", resolvedOn, LocalDb.CompanyId);
            TicketClosureBatchResult a = null;
            TicketClosureBatchResult b = null;
            Parallel.Invoke(
                () => { a = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId); },
                () => { b = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId); });

            var closedTotal = (a == null ? 0 : a.Closed) + (b == null ? 0 : b.Closed);
            var snap = LocalDb.ReadTicket(id);
            Expect(
                closedTotal == 1
                && snap.StatusId == 3
                && LocalDb.CountAudits(id, AutoCloseRules.AuditActionType) == 1,
                "service: concurrent runs close the ticket exactly once");
        }

        private static void ServiceAuditFailureRollback(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000009", resolvedOn, LocalDb.CompanyId);
            LocalDb.AddAutoCloseAuditFault();
            try
            {
                var batch = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
                var snap = LocalDb.ReadTicket(id);
                Expect(
                    batch.Closed == 0
                    && batch.Failed == 1
                    && batch.Rows[0].Reason == TicketClosureService.ReasonDbUpdateFailed
                    && snap.StatusId == 2
                    && snap.ClosedOn == null
                    && LocalDb.CountAudits(id, AutoCloseRules.AuditActionType) == 0,
                    "service: audit/constraint failure rolls back status and audit");
            }
            finally
            {
                LocalDb.RemoveAutoCloseAuditFault();
            }
        }

        private static void ServiceRetryAfterInterruption(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var id = LocalDb.SeedResolvedTicket("CL00000010", resolvedOn, LocalDb.CompanyId);
            LocalDb.AddAutoCloseAuditFault();
            try
            {
                var failed = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
                Expect(failed.Failed == 1 && LocalDb.ReadTicket(id).StatusId == 2,
                    "service: interrupted/failed run leaves the ticket Resolved");
            }
            finally
            {
                LocalDb.RemoveAutoCloseAuditFault();
            }

            var retry = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
            Expect(
                retry.Closed == 1 && LocalDb.ReadTicket(id).StatusId == 3,
                "service: retry after interruption closes the remaining Resolved ticket");
        }

        private static void ServiceMultipleEligible(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            // Stagger ResolvedOn but keep the run clock past the latest deadline.
            var latestResolved = resolvedOn.AddMinutes(2);
            var afterLatest = latestResolved.AddHours(ReopenWindowRules.WindowHours).AddMinutes(1);
            var a = LocalDb.SeedResolvedTicket("CL00000011", resolvedOn, LocalDb.CompanyId);
            var b = LocalDb.SeedResolvedTicket("CL00000012", resolvedOn.AddMinutes(1), LocalDb.CompanyId);
            var c = LocalDb.SeedResolvedTicket("CL00000013", latestResolved, LocalDb.CompanyId);
            var batch = Service().CloseExpired(afterLatest, 10, actor, LocalDb.CompanyId);
            var sa = LocalDb.ReadTicket(a);
            var sb = LocalDb.ReadTicket(b);
            var sc = LocalDb.ReadTicket(c);

            Expect(
                batch.Closed == 3
                && sa.StatusId == 3
                && sb.StatusId == 3
                && sc.StatusId == 3,
                "service: multiple eligible tickets close in one run");
        }

        private static void ServiceHostRecoveryAfterFailure(DateTime resolvedOn, DateTime after, string actor)
        {
            LocalDb.ResetData();
            var first = LocalDb.SeedResolvedTicket("CL00000014", resolvedOn, LocalDb.CompanyId);
            var second = LocalDb.SeedResolvedTicket("CL00000015", resolvedOn.AddMinutes(1), LocalDb.CompanyId);
            var afterLatest = resolvedOn.AddMinutes(1).AddHours(ReopenWindowRules.WindowHours).AddMinutes(1);

            // Cap=1 simulates a host that stops early / crashes after one success.
            var partial = Service().CloseExpired(afterLatest, 1, actor, LocalDb.CompanyId);
            Expect(
                partial.Closed == 1
                && partial.CapStoppedEarly
                && partial.NotExamined >= 1
                && (LocalDb.ReadTicket(first).StatusId == 3 || LocalDb.ReadTicket(second).StatusId == 3),
                "host: first scheduled tick closes one and reports cap-stopped work remaining");

            var recovery = Service().CloseExpired(afterLatest, 10, actor, LocalDb.CompanyId);
            Expect(
                recovery.Closed == 1
                && LocalDb.ReadTicket(first).StatusId == 3
                && LocalDb.ReadTicket(second).StatusId == 3
                && LocalDb.CountAudits(first, AutoCloseRules.AuditActionType)
                    + LocalDb.CountAudits(second, AutoCloseRules.AuditActionType) == 2,
                "host: next tick recovers and closes the remaining eligible ticket");

            LocalDb.ResetData();
            var missingClosed = LocalDb.SeedResolvedTicket("CL00000016", resolvedOn, LocalDb.CompanyId);
            LocalDb.DeactivateClosedStatus();
            try
            {
                var poison = Service().CloseExpired(after, 10, actor, LocalDb.CompanyId);
                Expect(
                    poison.Failed == 1
                    && poison.Rows.Any(r => r.Reason == TicketClosureService.ReasonClosedStatusMissing)
                    && LocalDb.ReadTicket(missingClosed).StatusId == 2,
                    "host: missing Closed status fails the row without leaving a half-written close");
            }
            finally
            {
                LocalDb.ActivateClosedStatus();
            }
        }

        /// <summary>
        /// F2/F8: drain continues across CapStoppedEarly; max rounds bound the
        /// loop; failures stop drain; exit codes distinguish backlog remaining.
        /// </summary>
        private static void HostDrainAndExitCodes(DateTime resolvedOn, DateTime after, string actor)
        {
            // Pure exit-code mapping (no DB).
            var drained = new TicketClosureBatchResult { Failed = 0, CapStoppedEarly = false };
            var backlog = new TicketClosureBatchResult { Failed = 0, CapStoppedEarly = true };
            var failed = new TicketClosureBatchResult { Failed = 1, CapStoppedEarly = true };
            Expect(
                TicketClosureService.ResolveScheduledExitCode(drained) == TicketClosureService.HostExitOk
                && TicketClosureService.ResolveScheduledExitCode(backlog)
                    == TicketClosureService.HostExitBacklogRemaining
                && TicketClosureService.ResolveScheduledExitCode(failed)
                    == TicketClosureService.HostExitBatchFailures,
                "host: exit codes distinguish success, backlog remaining, and failures");

            Expect(
                TicketClosureService.ShouldContinueDrain(true, backlog, 1, 50)
                && !TicketClosureService.ShouldContinueDrain(true, drained, 1, 50)
                && !TicketClosureService.ShouldContinueDrain(true, failed, 1, 50)
                && !TicketClosureService.ShouldContinueDrain(true, backlog, 50, 50)
                && !TicketClosureService.ShouldContinueDrain(false, backlog, 1, 50),
                "host: drain continues on CapStoppedEarly, stops on drain-complete/fail/max/disabled");

            // Backlog exceeding one batch: take=1 with three due rows; drain loop
            // using ShouldContinueDrain empties all three within MaxDrainRounds.
            LocalDb.ResetData();
            var afterLatest = resolvedOn.AddMinutes(2).AddHours(ReopenWindowRules.WindowHours).AddMinutes(1);
            LocalDb.SeedResolvedTicket("CL00000018", resolvedOn, LocalDb.CompanyId);
            LocalDb.SeedResolvedTicket("CL00000019", resolvedOn.AddMinutes(1), LocalDb.CompanyId);
            LocalDb.SeedResolvedTicket("CL00000020", resolvedOn.AddMinutes(2), LocalDb.CompanyId);

            var service = Service();
            TicketClosureBatchResult last = null;
            var rounds = 0;
            const int maxRounds = 10;
            do
            {
                rounds++;
                last = service.CloseExpired(afterLatest, 1, actor, LocalDb.CompanyId);
            }
            while (TicketClosureService.ShouldContinueDrain(true, last, rounds, maxRounds));

            Expect(
                rounds >= 3
                && last != null
                && last.Failed == 0
                && !last.CapStoppedEarly
                && TicketClosureService.ResolveScheduledExitCode(last) == TicketClosureService.HostExitOk
                && LocalDb.Scalar("SELECT COUNT(1) FROM itsm.Tickets WHERE StatusId = 3 AND CompanyId = "
                    + LocalDb.CompanyId) == 3,
                "host: drain empties a backlog larger than one batch");

            // Max-round termination leaves work and reports backlog exit code.
            LocalDb.ResetData();
            LocalDb.SeedResolvedTicket("CL00000021", resolvedOn, LocalDb.CompanyId);
            LocalDb.SeedResolvedTicket("CL00000022", resolvedOn.AddMinutes(1), LocalDb.CompanyId);
            LocalDb.SeedResolvedTicket("CL00000023", resolvedOn.AddMinutes(2), LocalDb.CompanyId);
            last = null;
            rounds = 0;
            const int tightMax = 1;
            do
            {
                rounds++;
                last = service.CloseExpired(afterLatest, 1, actor, LocalDb.CompanyId);
            }
            while (TicketClosureService.ShouldContinueDrain(true, last, rounds, tightMax));

            Expect(
                rounds == 1
                && last != null
                && last.CapStoppedEarly
                && TicketClosureService.ResolveScheduledExitCode(last)
                    == TicketClosureService.HostExitBacklogRemaining
                && LocalDb.Scalar("SELECT COUNT(1) FROM itsm.Tickets WHERE StatusId = 2 AND CompanyId = "
                    + LocalDb.CompanyId) == 2,
                "host: MaxDrainRounds stops drain with backlog remaining (exit 4)");

            // Failure handling: poison Closed status stops further drain rounds.
            LocalDb.ResetData();
            LocalDb.SeedResolvedTicket("CL00000024", resolvedOn, LocalDb.CompanyId);
            LocalDb.SeedResolvedTicket("CL00000025", resolvedOn.AddMinutes(1), LocalDb.CompanyId);
            LocalDb.DeactivateClosedStatus();
            try
            {
                last = null;
                rounds = 0;
                do
                {
                    rounds++;
                    last = service.CloseExpired(afterLatest, 1, actor, LocalDb.CompanyId);
                }
                while (TicketClosureService.ShouldContinueDrain(true, last, rounds, 10));

                Expect(
                    rounds == 1
                    && last != null
                    && last.Failed >= 1
                    && !TicketClosureService.ShouldContinueDrain(true, last, rounds, 10)
                    && TicketClosureService.ResolveScheduledExitCode(last)
                        == TicketClosureService.HostExitBatchFailures,
                    "host: drain stops on ticket failure without looping");
            }
            finally
            {
                LocalDb.ActivateClosedStatus();
            }
        }

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + message);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL " + message);
        }
    }
}
