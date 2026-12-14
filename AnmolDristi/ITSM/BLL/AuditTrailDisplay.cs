using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Display text for the audit trail. The code sits beside the name, and
    /// the gap uses minutes until an hour has passed, then hours.
    /// </summary>
    public static class AuditTrailDisplay
    {
        public static string ActorLabel(string name, string code)
        {
            var actorName = (name ?? string.Empty).Trim();
            var actorCode = (code ?? string.Empty).Trim();
            if (actorName.Length == 0)
            {
                return actorCode;
            }

            if (actorCode.Length == 0
                || string.Equals(actorName, actorCode, StringComparison.OrdinalIgnoreCase))
            {
                return actorName;
            }

            return actorName + " (" + actorCode + ")";
        }

        public static string GapLabel(DateTime newer, DateTime older)
        {
            var gap = newer - older;
            if (gap < TimeSpan.Zero)
            {
                gap = gap.Negate();
            }

            var minutes = (int)Math.Floor(gap.TotalMinutes);
            if (minutes < 1)
            {
                return "under 1 min";
            }

            if (minutes < 60)
            {
                return minutes == 1 ? "1 min" : minutes + " min";
            }

            var hours = minutes / 60;
            var remain = minutes % 60;
            if (remain == 0)
            {
                return hours == 1 ? "1 hour" : hours + " hours";
            }

            return hours + " h " + remain + " min";
        }
    }
}
