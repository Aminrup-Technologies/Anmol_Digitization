// ========================================================================
// When: 2026-11-30
// What: Pure resolution of the terminal ticket status used after an
//       approval rejection. Prefer Rejected; fall back to Cancelled.
// Why: Rejection is an approval decision that also ends the ticket.
//      UAT/prod may lack Rejected when the empty-only seed never ran
//      the later status rows; callers must refuse rather than invent.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public static class RejectionStatusRules
    {
        public const string PreferredStatus = "Rejected";

        public const string FallbackStatus = "Cancelled";

        public const string MissingStatusesMessage =
            "Neither Rejected nor Cancelled is an active ticket status. The rejection was not saved.";

        /// <summary>
        /// Returns the active terminal status name to apply after rejection,
        /// or null when neither preferred nor fallback is present and active.
        /// </summary>
        public static string ResolveTerminalStatusName(IEnumerable<string> activeStatusNames)
        {
            if (activeStatusNames == null)
            {
                return null;
            }

            var hasRejected = false;
            var hasCancelled = false;
            foreach (var name in activeStatusNames)
            {
                if (string.Equals(name, PreferredStatus, StringComparison.Ordinal))
                {
                    hasRejected = true;
                }
                else if (string.Equals(name, FallbackStatus, StringComparison.Ordinal))
                {
                    hasCancelled = true;
                }
            }

            if (hasRejected)
            {
                return PreferredStatus;
            }

            if (hasCancelled)
            {
                return FallbackStatus;
            }

            return null;
        }
    }
}
