using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Decides which Resolved rows a future host may close. This type does not
    /// open a database, choose an actor, or run on a timer. A missing actor,
    /// a non-positive cap, or a data defect is reported and does not close.
    /// </summary>
    public static class AutoCloseRules
    {
        public const string OutcomeClosed = "Closed";

        public const string OutcomeSkipped = "Skipped";

        public const string OutcomeFailed = "Failed";

        public const string ReasonNotResolved = "NotResolved";

        public const string ReasonNoCompany = "NoCompany";

        public const string ReasonNoResolutionTime = "NoResolutionTime";

        public const string ReasonInsideWindow = "InsideWindow";

        public const string ReasonActorNotConfigured = "ActorNotConfigured";

        public const string ReasonActorTooLong = "ActorTooLong";

        public const string ReasonCapNotConfigured = "CapNotConfigured";

        public const string AuditActionType = "AutoClose";

        public const string AuditDetail =
            "Closed after 72 elapsed hours in Resolved. The close time is the resolution time plus 72 hours.";

        public static AutoCloseRunResult Evaluate(
            IList<AutoCloseCandidate> candidates,
            DateTime now,
            int take,
            string actorCode)
        {
            var result = new AutoCloseRunResult();
            if (candidates == null || candidates.Count == 0)
            {
                return result;
            }

            if (take <= 0)
            {
                result.Failed = candidates.Count;
                result.CapStoppedEarly = true;
                for (var i = 0; i < candidates.Count; i++)
                {
                    result.Rows.Add(Row(candidates[i].TicketId, OutcomeFailed, ReasonCapNotConfigured, null, null));
                }

                return result;
            }

            var actorReason = ActorReason(actorCode);
            var examined = 0;
            for (var i = 0; i < candidates.Count; i++)
            {
                if (examined >= take)
                {
                    result.CapStoppedEarly = true;
                    result.NotExamined = candidates.Count - examined;
                    break;
                }

                examined++;
                var candidate = candidates[i];
                var skip = SkipReason(candidate, now);
                if (skip != null)
                {
                    var poison = skip == ReasonNoCompany || skip == ReasonNoResolutionTime;
                    if (poison)
                    {
                        result.Failed++;
                        result.Rows.Add(Row(candidate.TicketId, OutcomeFailed, skip, null, null));
                    }
                    else
                    {
                        result.Skipped++;
                        result.Rows.Add(Row(candidate.TicketId, OutcomeSkipped, skip, null, null));
                    }

                    continue;
                }

                if (actorReason != null)
                {
                    result.Failed++;
                    result.Rows.Add(Row(candidate.TicketId, OutcomeFailed, actorReason, null, null));
                    continue;
                }

                result.Closed++;
                result.Rows.Add(Row(
                    candidate.TicketId,
                    OutcomeClosed,
                    null,
                    actorCode,
                    ReopenWindowRules.Deadline(candidate.ResolvedOn)));
            }

            return result;
        }

        public static string SkipReason(AutoCloseCandidate candidate, DateTime now)
        {
            if (candidate == null || !candidate.CompanyId.HasValue || candidate.CompanyId.Value <= 0)
            {
                return ReasonNoCompany;
            }

            if (!string.Equals(candidate.StatusName, ReopenWindowRules.ResolvedStatus, StringComparison.Ordinal))
            {
                return ReasonNotResolved;
            }

            var deadline = ReopenWindowRules.Deadline(candidate.ResolvedOn);
            if (!deadline.HasValue)
            {
                return ReasonNoResolutionTime;
            }

            if (now < deadline.Value)
            {
                return ReasonInsideWindow;
            }

            return null;
        }

        public static string ActorReason(string actorCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return ReasonActorNotConfigured;
            }

            if (actorCode.Length > 50)
            {
                return ReasonActorTooLong;
            }

            return null;
        }

        private static AutoCloseRowResult Row(
            int ticketId,
            string outcome,
            string reason,
            string actorCode,
            DateTime? closedOn)
        {
            return new AutoCloseRowResult
            {
                TicketId = ticketId,
                Outcome = outcome,
                Reason = reason,
                ActorCode = actorCode,
                ClosedOn = closedOn,
                AuditActionType = outcome == OutcomeClosed ? AuditActionType : null,
                AuditOldValue = outcome == OutcomeClosed ? ReopenWindowRules.ResolvedStatus : null,
                AuditNewValue = outcome == OutcomeClosed ? "Closed" : null,
                AuditDetail = outcome == OutcomeClosed ? AuditDetail : null
            };
        }
    }

    public sealed class AutoCloseCandidate
    {
        public int TicketId { get; set; }

        public string StatusName { get; set; }

        public int? CompanyId { get; set; }

        public DateTime? ResolvedOn { get; set; }
    }

    public sealed class AutoCloseRowResult
    {
        public int TicketId { get; set; }

        public string Outcome { get; set; }

        public string Reason { get; set; }

        public string ActorCode { get; set; }

        public DateTime? ClosedOn { get; set; }

        public string AuditActionType { get; set; }

        public string AuditOldValue { get; set; }

        public string AuditNewValue { get; set; }

        public string AuditDetail { get; set; }
    }

    public sealed class AutoCloseRunResult
    {
        public AutoCloseRunResult()
        {
            Rows = new List<AutoCloseRowResult>();
        }

        public int Closed { get; set; }

        public int Skipped { get; set; }

        public int Failed { get; set; }

        public int NotExamined { get; set; }

        public bool CapStoppedEarly { get; set; }

        public List<AutoCloseRowResult> Rows { get; set; }
    }
}
