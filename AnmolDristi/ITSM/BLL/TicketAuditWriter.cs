using System;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Adds one audit row to the caller's context. It does not save or commit.
    /// A null return means the row was added. The caller supplies a legal detail.
    /// </summary>
    internal static class TicketAuditWriter
    {
        internal static string Add(
            ItsmDbContext context,
            Ticket ticket,
            string actionType,
            string oldValue,
            string newValue,
            string detail,
            string actorCode,
            DateTime actionedOn)
        {
            if (actionType != null && actionType.Length > 50)
            {
                return "Audit action type is too long.";
            }

            if (oldValue != null && oldValue.Length > 200)
            {
                return "Audit previous value is too long.";
            }

            if (newValue != null && newValue.Length > 200)
            {
                return "Audit new value is too long.";
            }

            if (detail != null && detail.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return "Audit detail must be 1000 characters or fewer.";
            }

            if (actorCode != null && actorCode.Length > 50)
            {
                return "Actor code is too long.";
            }

            context.TicketAuditLogs.Add(new TicketAuditLog
            {
                TicketId = ticket.Id,
                CompanyId = ticket.CompanyId.Value,
                ActionType = actionType,
                OldValue = oldValue,
                NewValue = newValue,
                Detail = detail,
                ActorCode = actorCode,
                ActionedOn = actionedOn
            });
            return null;
        }
    }
}
