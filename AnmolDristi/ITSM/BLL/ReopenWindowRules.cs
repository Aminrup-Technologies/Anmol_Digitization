using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Requester reopen window. The deadline is ResolvedOn plus 72 elapsed
    /// hours on the same clock that writes ResolvedOn. At that instant, and
    /// after it, reopen is refused. No scheduler and no new column.
    /// </summary>
    public static class ReopenWindowRules
    {
        public const int WindowHours = 72;

        public const string ResolvedStatus = "Resolved";

        public const string NotFound = "Ticket not found or access denied.";

        public const string NotResolved = "A ticket can be reopened only while it is Resolved.";

        public const string NotRequester = "Only the requester can reopen a resolved ticket.";

        public const string NoResolutionTime =
            "This ticket has no resolution time, so the reopen window cannot be applied.";

        public const string WindowEnded = "The 72-hour reopen window has ended.";

        public static DateTime? Deadline(DateTime? resolvedOn)
        {
            if (!resolvedOn.HasValue)
            {
                return null;
            }

            return resolvedOn.Value.AddHours(WindowHours);
        }

        /// <summary>
        /// Null means the requester may reopen. The caller must not clear
        /// resolution text, ResolvedOn, or a resolution attachment.
        /// </summary>
        public static string ReopenRefusal(
            string actorCode,
            string requesterCode,
            int? actorCompanyId,
            int? ticketCompanyId,
            string statusName,
            DateTime? resolvedOn,
            DateTime now)
        {
            if (!actorCompanyId.HasValue
                || actorCompanyId.Value <= 0
                || !ticketCompanyId.HasValue
                || ticketCompanyId.Value <= 0
                || actorCompanyId.Value != ticketCompanyId.Value)
            {
                return NotFound;
            }

            if (!string.Equals(statusName, ResolvedStatus, StringComparison.Ordinal))
            {
                return NotResolved;
            }

            if (!TicketActionPolicy.SameCode(actorCode, requesterCode))
            {
                return NotRequester;
            }

            var deadline = Deadline(resolvedOn);
            if (!deadline.HasValue)
            {
                return NoResolutionTime;
            }

            if (now >= deadline.Value)
            {
                return WindowEnded;
            }

            return null;
        }
    }
}
