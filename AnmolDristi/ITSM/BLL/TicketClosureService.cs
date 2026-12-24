using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Diagnostics;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// When: 2026-12-10 (R9 Batch 2)
    /// What: Closes Resolved tickets whose reopen window has ended, one
    ///       transaction per ticket, with AutoClose audit in the same commit.
    /// Why:  phase-1-schema §5.5 and the R9 plan name TicketClosureService;
    ///       AutoCloseRules alone cannot write. No System.Web; a console or
    ///       SQL Agent host calls CloseExpired. Global.asax is not the host.
    /// </summary>
    public sealed class TicketClosureService
    {
        /// <summary>
        /// Skip reason when another session changed the row between the
        /// candidate read and SaveChanges (RowVersion conflict).
        /// </summary>
        public const string ReasonConcurrentUpdate = "ConcurrentUpdate";

        /// <summary>
        /// Fail reason when itsm.MST_TicketStatus has no active Closed row.
        /// </summary>
        public const string ReasonClosedStatusMissing = "ClosedStatusMissing";

        /// <summary>
        /// Fail reason when TicketAuditWriter rejected the AutoClose row.
        /// </summary>
        public const string ReasonAuditRejected = "AuditRejected";

        /// <summary>
        /// Fail reason when SlaClockService refused the Closed transition.
        /// </summary>
        public const string ReasonSlaClockRejected = "SlaClockRejected";

        /// <summary>
        /// Fail reason when SaveChanges rejected the row (constraint, audit fault).
        /// The batch continues; the next run may see the same ticket.
        /// </summary>
        public const string ReasonDbUpdateFailed = "DbUpdateFailed";

        /// <summary>
        /// When: 2026-12-10 (F5 correction)
        /// What: Skip/fail when the optional company filter does not match the
        ///       ticket's authoritative CompanyId on the apply path.
        /// </summary>
        public const string ReasonCompanyFilterMismatch = "CompanyFilterMismatch";

        /// <summary>
        /// Provisional ACTOR-1 default until the owner confirms the sentinel.
        /// At most 50 characters; not a TicketActionPolicy bypass.
        /// </summary>
        public const string DefaultActorCode = "ITSM_AUTO_CLOSE";

        /// <summary>
        /// Provisional SCHED-1 per-run cap. Not copied from the SLA monitor's 200
        /// as a volume claim; operators may override via the host.
        /// </summary>
        public const int DefaultTake = 100;

        /// <summary>
        /// Permission for the manual "72 Hours Closure" run on the ticket list.
        /// Granted to RoleKey ITSMAdmin by
        /// Database/Deployments/ITSM_ClosureManage_Permission_20261223.sql.
        /// </summary>
        public const string ManualRunPermission = "ITSM.Closure.Manage";

        /// <summary>Upper bound on drain rounds for one manual run.</summary>
        public const int ManualRunMaxRounds = 20;

        /// <summary>Host exit: completed with no failures and no remaining due rows in this take window.</summary>
        public const int HostExitOk = 0;

        /// <summary>Host exit: configuration or argument error.</summary>
        public const int HostExitConfig = 1;

        /// <summary>Host exit: one or more ticket rows failed in the batch.</summary>
        public const int HostExitBatchFailures = 2;

        /// <summary>Host exit: unhandled exception.</summary>
        public const int HostExitUnhandled = 3;

        /// <summary>
        /// Host exit: run finished without ticket failures but CapStoppedEarly
        /// means due Resolved rows remain. Task Scheduler must treat this as
        /// incomplete backlog, not a fully drained success.
        /// </summary>
        public const int HostExitBacklogRemaining = 4;

        private readonly Func<ItsmDbContext> _contextFactory;

        public TicketClosureService()
            : this(() => new ItsmDbContext())
        {
        }

        /// <summary>
        /// When: 2026-12-10
        /// What: Allows tests to supply a LocalDB-bound context factory.
        /// Why:  Production always uses the DbConn name constructor; tests must
        ///       not open LIVE/UAT by accident.
        /// </summary>
        public TicketClosureService(Func<ItsmDbContext> contextFactory)
        {
            if (contextFactory == null)
            {
                throw new ArgumentNullException("contextFactory");
            }

            _contextFactory = contextFactory;
        }

        /// <summary>
        /// When: 2026-12-10
        /// What: Selects up to <paramref name="take"/> due Resolved rows and
        ///       attempts one close transaction per AutoCloseRules "Closed"
        ///       decision. <paramref name="now"/> is supplied by the host
        ///       (finding R9-6). Optional <paramref name="companyId"/> narrows
        ///       the scan; each write still uses the ticket's own CompanyId.
        /// </summary>
        public TicketClosureBatchResult CloseExpired(
            DateTime now,
            int take,
            string actorCode,
            int? companyId)
        {
            var batch = new TicketClosureBatchResult
            {
                Now = now,
                Take = take,
                ActorCode = actorCode,
                CompanyIdFilter = companyId
            };

            var actorReason = AutoCloseRules.ActorReason(actorCode);
            if (actorReason != null)
            {
                batch.Failed = 1;
                batch.Rows.Add(new AutoCloseRowResult
                {
                    TicketId = 0,
                    Outcome = AutoCloseRules.OutcomeFailed,
                    Reason = actorReason
                });
                return batch;
            }

            if (take <= 0)
            {
                batch.Failed = 1;
                batch.CapStoppedEarly = true;
                batch.Rows.Add(new AutoCloseRowResult
                {
                    TicketId = 0,
                    Outcome = AutoCloseRules.OutcomeFailed,
                    Reason = AutoCloseRules.ReasonCapNotConfigured
                });
                return batch;
            }

            List<AutoCloseCandidate> candidates;
            using (var context = _contextFactory())
            {
                candidates = LoadCandidates(context, now, take, companyId);
            }

            batch.CandidatesLoaded = candidates.Count;
            var decision = AutoCloseRules.Evaluate(candidates, now, take, actorCode);
            batch.CapStoppedEarly = decision.CapStoppedEarly;
            batch.NotExamined = decision.NotExamined;

            for (var i = 0; i < decision.Rows.Count; i++)
            {
                var row = decision.Rows[i];
                if (row.Outcome != AutoCloseRules.OutcomeClosed)
                {
                    AppendDecisionRow(batch, row);
                    continue;
                }

                var applied = TryCloseOne(row.TicketId, now, actorCode, companyId);
                AppendDecisionRow(batch, applied);
            }

            return batch;
        }

        /// <summary>
        /// Manual run from the ticket list: the same CloseExpired batches as the
        /// scheduled host, drained until no due row remains, a row fails, or
        /// <paramref name="maxRounds"/> is reached. Scoped to one company.
        /// </summary>
        public TicketClosureBatchResult CloseExpiredForCompany(
            DateTime now,
            string actorCode,
            int companyId,
            int take,
            int maxRounds)
        {
            var total = new TicketClosureBatchResult
            {
                Now = now,
                Take = take,
                ActorCode = actorCode,
                CompanyIdFilter = companyId
            };

            if (companyId <= 0)
            {
                total.Failed = 1;
                total.Rows.Add(FailRow(0, AutoCloseRules.ReasonNoCompany));
                return total;
            }

            var rounds = 0;
            TicketClosureBatchResult last;
            do
            {
                last = CloseExpired(now, take, actorCode, companyId);
                rounds++;
                total.CandidatesLoaded += last.CandidatesLoaded;
                total.Closed += last.Closed;
                total.Skipped += last.Skipped;
                total.Failed += last.Failed;
                total.Rows.AddRange(last.Rows);
            }
            while (ShouldContinueDrain(true, last, rounds, maxRounds));

            total.NotExamined = last.NotExamined;
            total.CapStoppedEarly = last.CapStoppedEarly;
            return total;
        }

        /// <summary>
        /// Closes one ticket whose 72-hour window has ended, with the same
        /// re-validation, audit, SLA stop and requester notice as CloseExpired.
        /// Called when the ticket detail page opens so an overdue Resolved
        /// ticket is closed before it is shown. A ticket that is not due is
        /// returned as Skipped and is not changed.
        /// </summary>
        public AutoCloseRowResult CloseIfDue(int ticketId, DateTime now, string actorCode)
        {
            var actorReason = AutoCloseRules.ActorReason(actorCode);
            if (actorReason != null)
            {
                return FailRow(ticketId, actorReason);
            }

            return TryCloseOne(ticketId, now, actorCode, null);
        }

        /// <summary>
        /// When: 2026-12-10 (F2 / F8 correction)
        /// What: Drain-loop continue rule for the console host.
        /// Why:  CapStoppedEarly means more eligible work remains; stopping on
        ///       that flag alone prevented --drain from emptying a backlog.
        ///       MaxDrainRounds keeps the process bounded. Failed rows stop
        ///       further drain rounds so operators see the fault.
        /// </summary>
        public static bool ShouldContinueDrain(
            bool drainEnabled,
            TicketClosureBatchResult last,
            int roundsCompleted,
            int maxDrainRounds)
        {
            if (!drainEnabled || last == null)
            {
                return false;
            }

            if (last.Failed > 0)
            {
                return false;
            }

            if (roundsCompleted >= maxDrainRounds)
            {
                return false;
            }

            return last.CapStoppedEarly;
        }

        /// <summary>
        /// When: 2026-12-10 (F8 correction)
        /// What: Maps a finished batch to the host process exit code.
        /// Why:  Task Scheduler Last Run Result must distinguish drained
        ///       success, ticket failures, and incomplete backlog.
        /// </summary>
        public static int ResolveScheduledExitCode(TicketClosureBatchResult last)
        {
            if (last == null)
            {
                return HostExitUnhandled;
            }

            if (last.Failed > 0)
            {
                return HostExitBatchFailures;
            }

            if (last.CapStoppedEarly)
            {
                return HostExitBacklogRemaining;
            }

            return HostExitOk;
        }

        /// <summary>
        /// When: 2026-12-10
        /// What: AsNoTracking projection of due Resolved tickets.
        /// Why:  Standard ITSM read path; deadline uses ResolvedOn (shipped
        ///       LATE-1 expression) because AutoCloseDue is not in this schema.
        /// </summary>
        private static List<AutoCloseCandidate> LoadCandidates(
            ItsmDbContext context,
            DateTime now,
            int take,
            int? companyId)
        {
            var cutoff = now.AddHours(-ReopenWindowRules.WindowHours);

            var query = context.Tickets.AsNoTracking()
                .Where(t => t.CompanyId.HasValue
                    && t.CompanyId.Value > 0
                    && t.ResolvedOn.HasValue
                    && t.ResolvedOn.Value <= cutoff
                    && t.Status.Name == ReopenWindowRules.ResolvedStatus);

            if (companyId.HasValue)
            {
                var scoped = companyId.Value;
                query = query.Where(t => t.CompanyId == scoped);
            }

            // Fetch take+1 so AutoCloseRules can set CapStoppedEarly / NotExamined
            // when more due rows remain (SCHED-1 drain signal). Evaluate still
            // only decides closes for the first `take` rows.
            return query
                .OrderBy(t => t.ResolvedOn)
                .ThenBy(t => t.Id)
                .Take(take + 1)
                .Select(t => new AutoCloseCandidate
                {
                    TicketId = t.Id,
                    StatusName = t.Status.Name,
                    CompanyId = t.CompanyId,
                    ResolvedOn = t.ResolvedOn
                })
                .ToList();
        }

        /// <summary>
        /// When: 2026-12-10
        /// What: One ticket, one transaction: re-validate, status Closed,
        ///       ClosedOn = deadline, AutoClose audit, SLA OnStatusChanged.
        /// Why:  Snapshot eligibility is not enough; reopen must win cleanly
        ///       when it commits first (R9-3).
        /// When: 2026-12-10 (F5 correction)
        /// What: Optional <paramref name="companyIdFilter"/> is re-asserted on
        ///       the tracked load so a scoped run cannot mutate another tenant.
        /// </summary>
        internal AutoCloseRowResult TryCloseOne(
            int ticketId,
            DateTime now,
            string actorCode,
            int? companyIdFilter)
        {
            using (var context = _contextFactory())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    // Null/invalid company still excluded. When a filter is
                    // supplied, equality to that tenant is required (F5).
                    Ticket ticket;
                    if (companyIdFilter.HasValue)
                    {
                        var scoped = companyIdFilter.Value;
                        ticket = context.Tickets.FirstOrDefault(t =>
                            t.Id == ticketId
                            && t.CompanyId.HasValue
                            && t.CompanyId.Value > 0
                            && t.CompanyId.Value == scoped);
                        if (ticket == null)
                        {
                            RollbackPreservingOriginal(transaction);
                            // Distinguish "no company" from wrong-tenant filter.
                            var any = context.Tickets.AsNoTracking()
                                .FirstOrDefault(t => t.Id == ticketId);
                            if (any != null
                                && any.CompanyId.HasValue
                                && any.CompanyId.Value > 0
                                && any.CompanyId.Value != scoped)
                            {
                                return SkipRow(ticketId, ReasonCompanyFilterMismatch);
                            }

                            return FailRow(ticketId, AutoCloseRules.ReasonNoCompany);
                        }
                    }
                    else
                    {
                        ticket = context.Tickets.FirstOrDefault(t =>
                            t.Id == ticketId
                            && t.CompanyId.HasValue
                            && t.CompanyId.Value > 0);
                        if (ticket == null || !ticket.CompanyId.HasValue)
                        {
                            RollbackPreservingOriginal(transaction);
                            return FailRow(ticketId, AutoCloseRules.ReasonNoCompany);
                        }
                    }

                    var currentStatus = context.TicketStatuses
                        .AsNoTracking()
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    var statusName = currentStatus == null ? null : currentStatus.Name;
                    var skip = AutoCloseRules.SkipReason(
                        new AutoCloseCandidate
                        {
                            TicketId = ticket.Id,
                            StatusName = statusName,
                            CompanyId = ticket.CompanyId,
                            ResolvedOn = ticket.ResolvedOn
                        },
                        now);
                    if (skip != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        var poison = skip == AutoCloseRules.ReasonNoCompany
                            || skip == AutoCloseRules.ReasonNoResolutionTime;
                        return poison
                            ? FailRow(ticketId, skip)
                            : SkipRow(ticketId, skip);
                    }

                    var closedStatus = context.TicketStatuses
                        .AsNoTracking()
                        .FirstOrDefault(s => s.Name == "Closed" && s.IsActive);
                    if (closedStatus == null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return FailRow(ticketId, ReasonClosedStatusMissing);
                    }

                    var deadline = ReopenWindowRules.Deadline(ticket.ResolvedOn).Value;
                    ticket.StatusId = closedStatus.Id;
                    ticket.ClosedOn = deadline;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    // Audit shape is fixed by AutoCloseRules (Resolved → Closed).
                    // Add only attaches the entity; SaveChanges is below.
                    var auditError = TicketAuditWriter.Add(
                        context,
                        ticket,
                        AutoCloseRules.AuditActionType,
                        ReopenWindowRules.ResolvedStatus,
                        "Closed",
                        AutoCloseRules.AuditDetail,
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return FailRow(ticketId, ReasonAuditRejected);
                    }

                    try
                    {
                        new SlaClockService().OnStatusChanged(
                            context,
                            ticket,
                            ReopenWindowRules.ResolvedStatus,
                            "Closed",
                            actorCode,
                            now);
                    }
                    catch (InvalidOperationException)
                    {
                        RollbackPreservingOriginal(transaction);
                        return FailRow(ticketId, ReasonSlaClockRejected);
                    }

                    ItsmNotification.EnqueueForEmployee(
                        context,
                        ticket.Id,
                        ticket.RequesterCode,
                        "ITSM Ticket Auto-Closed: " + ticket.TicketNumber,
                        "This ticket was closed automatically after the reopen window ended.",
                        ItsmNotificationAudience.Requester,
                        ItsmNotificationEventKeys.TicketAutoClosed);

                    context.SaveChanges();
                    transaction.Commit();

                    return new AutoCloseRowResult
                    {
                        TicketId = ticketId,
                        Outcome = AutoCloseRules.OutcomeClosed,
                        ActorCode = actorCode,
                        ClosedOn = deadline,
                        AuditActionType = AutoCloseRules.AuditActionType,
                        AuditOldValue = ReopenWindowRules.ResolvedStatus,
                        AuditNewValue = "Closed",
                        AuditDetail = AutoCloseRules.AuditDetail
                    };
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return SkipRow(ticketId, ReasonConcurrentUpdate);
                }
                catch (DbUpdateException)
                {
                    // Poison row (for example an audit CHECK fault): record and
                    // continue the batch. Do not auto-close by skipping checks.
                    RollbackPreservingOriginal(transaction);
                    return FailRow(ticketId, ReasonDbUpdateFailed);
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        private static void AppendDecisionRow(TicketClosureBatchResult batch, AutoCloseRowResult row)
        {
            batch.Rows.Add(row);
            if (row.Outcome == AutoCloseRules.OutcomeClosed)
            {
                batch.Closed++;
            }
            else if (row.Outcome == AutoCloseRules.OutcomeSkipped)
            {
                batch.Skipped++;
            }
            else
            {
                batch.Failed++;
            }
        }

        private static AutoCloseRowResult SkipRow(int ticketId, string reason)
        {
            return new AutoCloseRowResult
            {
                TicketId = ticketId,
                Outcome = AutoCloseRules.OutcomeSkipped,
                Reason = reason
            };
        }

        private static AutoCloseRowResult FailRow(int ticketId, string reason)
        {
            return new AutoCloseRowResult
            {
                TicketId = ticketId,
                Outcome = AutoCloseRules.OutcomeFailed,
                Reason = reason
            };
        }

        /// <summary>
        /// Same pattern as TicketUpdateService: absorb only EntityException on
        /// Rollback when SQL Server already aborted the transaction.
        /// </summary>
        private static void RollbackPreservingOriginal(DbContextTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (EntityException ex)
            {
                Trace.TraceWarning(
                    "ITSM auto-close transaction rollback failed ("
                    + (ex.InnerException == null ? ex.GetType().Name : ex.InnerException.GetType().Name)
                    + "); the transaction is disposed without commit.");
            }
        }
    }

    /// <summary>
    /// When: 2026-12-10
    /// What: Run record for one CloseExpired invocation (SCHED-1 / RUNREC-1 shape).
    /// </summary>
    public sealed class TicketClosureBatchResult
    {
        public TicketClosureBatchResult()
        {
            Rows = new List<AutoCloseRowResult>();
        }

        public DateTime Now { get; set; }

        public int Take { get; set; }

        public string ActorCode { get; set; }

        public int? CompanyIdFilter { get; set; }

        public int CandidatesLoaded { get; set; }

        public int Closed { get; set; }

        public int Skipped { get; set; }

        public int Failed { get; set; }

        public int NotExamined { get; set; }

        public bool CapStoppedEarly { get; set; }

        public List<AutoCloseRowResult> Rows { get; set; }
    }
}
