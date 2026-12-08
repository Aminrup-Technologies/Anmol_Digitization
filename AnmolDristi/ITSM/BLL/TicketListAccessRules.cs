// ========================================================================
// When: 2026-12-08
// What: Decision B — pure ticket-list tab authorization. My Queue
//       (assigned-to-me) does not require ITSM.Queue.View; All Open still
//       does. Matches TicketList.aspx.cs IsTabAuthorized.
// Why:  Assignees must discover their own tickets without gaining general
//       agent-queue access. Tests assert the same predicate the UI uses.
// When: 2026-12-08 (Gate 1 / M-3)
// What: AllowMyAssignedQueueForActor rejects a requested assignee that does
//       not match the authenticated actor code (fail closed).
// When: 2026-12-08 (Gate 1 review correction / M-3)
// What: Document that actorCode is the trust root for My Queue. The BLL does
//       not independently authenticate; the Web Forms UI must pass
//       Session["WORKMAN"]. Filter.AssigneeCode spoofing is rejected; a
//       spoofed actorCode is treated as the actor identity by design of this
//       System.Web-free BLL boundary.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Pure Decision B / M-3 tab and actor gates — no EF, no System.Web.
    /// </summary>
    public static class TicketListAccessRules
    {
        /// <summary>
        /// My Queue tab is always allowed; contents are assignee-scoped to
        /// the caller-supplied actor identity (Session WORKMAN at the UI).
        /// </summary>
        public static bool AllowMyAssignedQueueTab()
        {
            return true;
        }

        /// <summary>
        /// M-3: My Queue / GetAgentQueue may only return the supplied actor's
        /// own assignments. A blank actor or a mismatched requested assignee
        /// fails closed.
        /// </summary>
        /// <remarks>
        /// Architectural trust boundary: <paramref name="actorCode"/> is
        /// treated as the authenticated employee code. This pure BLL cannot
        /// read ASP.NET Session or HttpContext; TicketList.aspx.cs must pass
        /// Session["WORKMAN"] and must not accept a query-string or form
        /// override for the actor. Rejecting a mismatched
        /// <paramref name="requestedAssigneeCode"/> does not authenticate
        /// <paramref name="actorCode"/> itself.
        /// </remarks>
        public static bool AllowMyAssignedQueueForActor(
            string actorCode,
            string requestedAssigneeCode)
        {
            var actor = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actor == null)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(requestedAssigneeCode))
            {
                return true;
            }

            var requested = SupportGroupRules.NormalizeEmployeeCode(requestedAssigneeCode);
            return requested != null
                && string.Equals(actor, requested, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// All Open remains a general agent queue and requires ITSM.Queue.View.
        /// </summary>
        public static bool AllowAllOpenQueueTab(bool hasQueueViewPermission)
        {
            return hasQueueViewPermission;
        }
    }
}
