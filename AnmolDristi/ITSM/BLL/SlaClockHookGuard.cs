// ========================================================================
// When: 2026-12-07 (N-1)
// What: Runs one SlaClockService lifecycle hook inside the caller's ticket
//       transaction and turns the SLA design's fail-closed
//       InvalidOperationException (invalid working calendar, unknown time
//       zone, exhausted business-hour search, unusable resume calendar,
//       broken snapshot/policy chain) into an error message.
// Why:  RejectTicket and AddComment must roll back and return a controlled
//       failure, as ChangeStatus and ApproveTicket already do. Any other
//       exception type propagates unchanged. No EF6, no System.Web.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class SlaClockHookGuard
    {
        /// <summary>
        /// Returns null when <paramref name="hook"/> completed. Otherwise
        /// returns the SLA failure message; the caller must roll back its
        /// transaction and must not commit.
        /// </summary>
        public static string Run(Action hook)
        {
            if (hook == null)
            {
                throw new ArgumentNullException("hook");
            }

            try
            {
                hook();
                return null;
            }
            catch (InvalidOperationException ex)
            {
                return string.IsNullOrWhiteSpace(ex.Message)
                    ? "SLA clock processing failed."
                    : ex.Message;
            }
        }
    }
}
