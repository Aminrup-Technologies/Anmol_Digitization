// ========================================================================
// When: 2026-12-15
// What: Closed tickets an agent worked stay visible to that agent.
//       Involvement is the current assignee, any approval row, a
//       reassignment to or from the agent, or any audit step other than
//       the create-time rows. The requester's own Created row does not
//       count; My Tickets already lists those.
// Why:  Open queues hide terminal tickets, so a closed ticket remained
//       visible only to its requester.
// ========================================================================

using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    internal static class ClosedTicketInvolvement
    {
        public const string ClosedStatusName = "Closed";

        public static IQueryable<Ticket> WhereActorInvolved(IQueryable<Ticket> tickets, string actorCode)
        {
            return tickets.Where(t =>
                t.Status.Name == ClosedStatusName
                && (t.AssigneeCode == actorCode
                    || t.Approvals.Any(a => a.ApproverCode == actorCode
                        && a.ApprovalStatus != WorkflowRetriggerRules.SupersededStatus)
                    || t.AuditLogs.Any(a =>
                        (a.ActionType == "Reassignment"
                            && (a.NewValue == actorCode || a.OldValue == actorCode))
                        || (a.ActorCode == actorCode
                            && a.ActionType != "Created"
                            && a.ActionType != "SlaNoPolicy"))));
        }

        public static bool ActorCanView(ItsmDbContext context, int ticketId, string actorCode)
        {
            if (context == null || ticketId <= 0 || string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            return WhereActorInvolved(
                context.Tickets.AsNoTracking().Where(t => t.Id == ticketId),
                actorCode).Any();
        }
    }
}
