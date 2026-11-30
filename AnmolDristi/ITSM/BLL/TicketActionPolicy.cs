// ========================================================================
// When: 2026-11-25
// What: Actor rules for status changes. Assignee processes work.
//       Requester comments, cancels before work is in progress, and is the
//       only actor who closes or returns a resolution. Hold uses one class.
//       2026-11-30: Reopen (Resolved → In Progress) is offered only while
//       ReopenWindowRules allows it, matching the mutation gate.
// Why: Standard-practice register options D-2, D-5, and D-6. No new status
//      and no invented reopen day count. SLA restart is out of this build.
//      Offering reopen after the 72-hour window made Close work while
//      Reopen failed at postback — visibility now matches eligibility.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    internal static class TicketActionPolicy
    {
        public const string HoldRequester = "Requester";
        public const string HoldVendor = "Vendor";
        public const string HoldInternal = "Internal";

        public const string ReopenActionLabel = "Reopen";

        public static bool SameCode(string left, string right)
        {
            return !string.IsNullOrWhiteSpace(left)
                && !string.IsNullOrWhiteSpace(right)
                && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsHoldClass(string holdClass)
        {
            if (string.IsNullOrWhiteSpace(holdClass))
            {
                return false;
            }

            var value = holdClass.Trim();
            return value == HoldRequester || value == HoldVendor || value == HoldInternal;
        }

        public static string HoldDetail(string holdClass)
        {
            return "HoldClass: " + holdClass.Trim();
        }

        /// <summary>
        /// Dropdown label for a target status. Resolved → In Progress is shown
        /// as Reopen so requesters can find the R9 action.
        /// </summary>
        public static string ActionDisplayName(string currentStatus, string targetStatus)
        {
            if (string.Equals(currentStatus, ReopenWindowRules.ResolvedStatus, StringComparison.Ordinal)
                && string.Equals(targetStatus, "In Progress", StringComparison.Ordinal))
            {
                return ReopenActionLabel;
            }

            return targetStatus;
        }

        /// <summary>
        /// Status names this actor may move to. The list is the server rule.
        /// Page visibility is not the authority.
        /// </summary>
        public static List<string> AllowedTargetNames(
            string currentStatus,
            bool isTerminal,
            string actorCode,
            string requesterCode,
            string assigneeCode,
            int? actorCompanyId,
            int? ticketCompanyId,
            DateTime? resolvedOn,
            DateTime now)
        {
            var names = new List<string>();
            if (isTerminal || string.IsNullOrWhiteSpace(currentStatus) || string.IsNullOrWhiteSpace(actorCode))
            {
                return names;
            }

            var asRequester = SameCode(actorCode, requesterCode);
            var asAssignee = SameCode(actorCode, assigneeCode);

            if (asAssignee)
            {
                if (currentStatus == "New")
                {
                    names.Add("In Progress");
                    names.Add("On Hold");
                }
                else if (currentStatus == "In Progress")
                {
                    names.Add("Resolved");
                    names.Add("On Hold");
                    names.Add("Cancelled");
                }
                else if (currentStatus == "On Hold")
                {
                    names.Add("In Progress");
                    names.Add("Cancelled");
                }
            }

            if (asRequester)
            {
                if (currentStatus == "New" || currentStatus == "Pending Approval")
                {
                    if (!names.Contains("Cancelled"))
                    {
                        names.Add("Cancelled");
                    }
                }

                if (currentStatus == "Resolved")
                {
                    names.Add("Closed");
                    if (ReopenWindowRules.ReopenRefusal(
                            actorCode,
                            requesterCode,
                            actorCompanyId,
                            ticketCompanyId,
                            currentStatus,
                            resolvedOn,
                            now) == null)
                    {
                        names.Add("In Progress");
                    }
                }
            }

            return names;
        }
    }
}
