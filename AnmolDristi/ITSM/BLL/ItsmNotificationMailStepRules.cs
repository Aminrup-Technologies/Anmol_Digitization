// ========================================================================
// When: 2026-12-16
// What: Map queued ITSM subjects to lifecycle email steps and summarise
//       delivery status for Ticket Detail.
// Why:  NotificationQueue has no EventKey column. Subject prefixes stay the
//       stable link to the matrix events. Ticket Detail keeps mail-log cards
//       and groups them in matrix catalog order.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public static class ItsmNotificationMailStepRules
    {
        public const string OtherEventKey = "Other";
        public const string OtherLabel = "Other notice";

        public static string ResolveEventKey(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                return OtherEventKey;
            }

            var text = subject.Trim();
            if (Starts(text, "ITSM Ticket Created:"))
            {
                return ItsmNotificationEventKeys.TicketCreated;
            }

            if (Starts(text, "ITSM Approval Requested:"))
            {
                return ItsmNotificationEventKeys.ApprovalRequested;
            }

            if (Starts(text, "ITSM Ticket Assigned:"))
            {
                return ItsmNotificationEventKeys.TicketAssigned;
            }

            if (Starts(text, "ITSM Ticket Reassigned:"))
            {
                return ItsmNotificationEventKeys.TicketReassigned;
            }

            if (Starts(text, "ITSM Ticket Approved:"))
            {
                return ItsmNotificationEventKeys.TicketApproved;
            }

            if (Starts(text, "ITSM Ticket Rejected:"))
            {
                return ItsmNotificationEventKeys.TicketRejected;
            }

            if (Starts(text, "ITSM Ticket On Hold:"))
            {
                return ItsmNotificationEventKeys.TicketOnHold;
            }

            if (Starts(text, "ITSM Ticket Resolved:"))
            {
                return ItsmNotificationEventKeys.TicketResolved;
            }

            if (Starts(text, "ITSM Ticket Closed:"))
            {
                return ItsmNotificationEventKeys.TicketClosed;
            }

            if (Starts(text, "ITSM Ticket Reopened:"))
            {
                return ItsmNotificationEventKeys.TicketReopened;
            }

            if (Starts(text, "ITSM Ticket Auto-Closed:"))
            {
                return ItsmNotificationEventKeys.TicketAutoClosed;
            }

            return OtherEventKey;
        }

        public static string ResolveLabel(string eventKey)
        {
            if (string.Equals(eventKey, OtherEventKey, StringComparison.OrdinalIgnoreCase))
            {
                return OtherLabel;
            }

            var catalog = ItsmNotificationEventKeys.All();
            for (var i = 0; i < catalog.Count; i++)
            {
                if (string.Equals(catalog[i].EventKey, eventKey, StringComparison.OrdinalIgnoreCase))
                {
                    return catalog[i].Label;
                }
            }

            return OtherLabel;
        }

        /// <summary>
        /// Failed wins, then Pending, then Sent. Blank becomes Pending.
        /// </summary>
        public static string SummariseStatus(IList<string> statuses)
        {
            if (statuses == null || statuses.Count == 0)
            {
                return "Pending";
            }

            var hasPending = false;
            var hasSent = false;
            for (var i = 0; i < statuses.Count; i++)
            {
                var status = statuses[i] == null ? string.Empty : statuses[i].Trim();
                if (string.Equals(status, "Failed", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(status, "Error", StringComparison.OrdinalIgnoreCase))
                {
                    return "Failed";
                }

                if (string.IsNullOrWhiteSpace(status)
                    || string.Equals(status, "Pending", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(status, "Queued", StringComparison.OrdinalIgnoreCase))
                {
                    hasPending = true;
                }
                else if (string.Equals(status, "Sent", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(status, "Delivered", StringComparison.OrdinalIgnoreCase))
                {
                    hasSent = true;
                }
                else
                {
                    hasPending = true;
                }
            }

            if (hasPending)
            {
                return "Pending";
            }

            if (hasSent)
            {
                return "Sent";
            }

            return "Pending";
        }

        private static bool Starts(string text, string prefix)
        {
            return text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }
    }
}
