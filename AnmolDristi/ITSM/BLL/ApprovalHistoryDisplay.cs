// ========================================================================
// When: 2026-12-25
// What: Order and gap text for approval history (ticket detail rail, share
//       export, notification mail). Steps run Manager first, then IT Head;
//       within a step rows are oldest first, so a Superseded row sits just
//       above its replacement. The gap is the time between the previous
//       live approver's action and this approver's action, and stays blank
//       until both have acted. Superseded rows carry no gap.
// Why:  Ordering by CreatedOn alone put a re-routed Manager row after the
//       IT Head row, and gaps measured against Superseded or not-yet-acted
//       rows showed hundreds of hours. No EF, no System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public static class ApprovalHistoryDisplay
    {
        public static int LevelRank(string approvalLevel)
        {
            var text = approvalLevel == null ? string.Empty : approvalLevel.Trim();
            if (string.Equals(text, WorkflowRetriggerRules.ManagerLevel, StringComparison.OrdinalIgnoreCase))
            {
                return 0;
            }

            return WorkflowRetriggerRules.IsItHeadLevel(text) ? 1 : 2;
        }

        public static List<T> Order<T>(
            IEnumerable<T> rows,
            Func<T, string> approvalLevel,
            Func<T, DateTime> createdOn,
            Func<T, int> id)
        {
            return (rows ?? Enumerable.Empty<T>())
                .OrderBy(r => LevelRank(approvalLevel(r)))
                .ThenBy(createdOn)
                .ThenBy(id)
                .ToList();
        }

        /// <summary>One entry per row of <paramref name="ordered"/>; empty when no gap applies.</summary>
        public static List<string> GapTexts<T>(
            IList<T> ordered,
            Func<T, string> approvalStatus,
            Func<T, DateTime?> actionedOn)
        {
            var gaps = new List<string>();
            DateTime? previousAction = null;
            foreach (var row in ordered ?? new List<T>())
            {
                if (WorkflowRetriggerRules.IsSuperseded(approvalStatus(row)))
                {
                    gaps.Add(string.Empty);
                    continue;
                }

                var acted = actionedOn(row);
                gaps.Add(previousAction.HasValue && acted.HasValue
                    ? AuditTrailDisplay.GapLabel(acted.Value, previousAction.Value)
                    : string.Empty);
                previousAction = acted;
            }

            return gaps;
        }
    }
}
