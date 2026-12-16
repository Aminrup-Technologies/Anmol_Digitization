// ========================================================================
// When: 2026-12-16
// What: Fixed lifecycle event keys for the ITSM notification on/off matrix.
// Why:  Company and request-type switches share one catalog. Call sites and
//       the admin page must use the same strings. Auto-close is included.
// ========================================================================

using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public static class ItsmNotificationEventKeys
    {
        public const string TicketCreated = "TicketCreated";
        public const string ApprovalRequested = "ApprovalRequested";
        public const string TicketAssigned = "TicketAssigned";
        public const string TicketReassigned = "TicketReassigned";
        public const string TicketApproved = "TicketApproved";
        public const string TicketRejected = "TicketRejected";
        public const string TicketOnHold = "TicketOnHold";
        public const string TicketResolved = "TicketResolved";
        public const string TicketClosed = "TicketClosed";
        public const string TicketReopened = "TicketReopened";
        public const string TicketAutoClosed = "TicketAutoClosed";

        public static IList<ItsmNotificationEventDefinition> All()
        {
            return new List<ItsmNotificationEventDefinition>
            {
                new ItsmNotificationEventDefinition(TicketCreated, "Ticket created"),
                new ItsmNotificationEventDefinition(ApprovalRequested, "Approval requested"),
                new ItsmNotificationEventDefinition(TicketAssigned, "Ticket assigned"),
                new ItsmNotificationEventDefinition(TicketReassigned, "Ticket reassigned"),
                new ItsmNotificationEventDefinition(TicketApproved, "Ticket approved"),
                new ItsmNotificationEventDefinition(TicketRejected, "Ticket rejected"),
                new ItsmNotificationEventDefinition(TicketOnHold, "Ticket on hold (requester)"),
                new ItsmNotificationEventDefinition(TicketResolved, "Ticket resolved"),
                new ItsmNotificationEventDefinition(TicketClosed, "Ticket closed"),
                new ItsmNotificationEventDefinition(TicketReopened, "Ticket reopened"),
                new ItsmNotificationEventDefinition(TicketAutoClosed, "Ticket auto-closed")
            };
        }
    }

    public sealed class ItsmNotificationEventDefinition
    {
        public ItsmNotificationEventDefinition(string eventKey, string label)
        {
            EventKey = eventKey;
            Label = label;
        }

        public string EventKey { get; private set; }

        public string Label { get; private set; }
    }
}
