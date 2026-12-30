// ========================================================================
// When: 2026-12-14
// What: Fixed Closure and Resolution milestone marks, plus the status
//       path. Dates come from the TAT measurement, the SLA clock, and
//       status-change audits. Future deadlines stay unmarked.
// Why:  The dial shows how much of the window is left. The marks show
//       the points that open, warn, and close that window.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class TatMilestoneAudit
    {
        public string ActionType { get; set; }

        public string OldValue { get; set; }

        public string NewValue { get; set; }

        public DateTime ActionedOn { get; set; }
    }

    public sealed class TatMilestoneMark
    {
        public TatMilestoneMark(string label, string whenText, string state)
        {
            Label = label ?? string.Empty;
            WhenText = whenText ?? string.Empty;
            State = state ?? "waiting";
        }

        public string Label { get; private set; }

        public string WhenText { get; private set; }

        public string State { get; private set; }
    }

    public static class TatMilestoneRail
    {
        public static IList<TatMilestoneMark> Closure(
            DateTime? assignedOn,
            DateTime? closedOn,
            DateTime? warningDue,
            DateTime? due,
            bool hasClock,
            bool stopped,
            bool breached,
            DateTime now)
        {
            return Closure(assignedOn, closedOn, warningDue, due, hasClock, stopped, breached, now, true);
        }

        public static IList<TatMilestoneMark> Closure(
            DateTime? assignedOn,
            DateTime? closedOn,
            DateTime? warningDue,
            DateTime? due,
            bool hasClock,
            bool stopped,
            bool breached,
            DateTime now,
            bool assignmentRequired)
        {
            return new List<TatMilestoneMark>
            {
                Life("Assigned", assignedOn, assignmentRequired ? "Not yet" : "Not required"),
                Deadline("Warning", warningDue, hasClock, stopped, breached, now, true),
                Deadline("Due", due, hasClock, stopped, breached, now, false),
                Life("Closed", closedOn, "Open")
            };
        }

        public static IList<TatMilestoneMark> Resolution(
            DateTime? processingStart,
            DateTime? resolvedOn,
            DateTime? warningDue,
            DateTime? due,
            bool hasClock,
            bool stopped,
            bool breached,
            DateTime now)
        {
            return Resolution(processingStart, resolvedOn, warningDue, due, hasClock, stopped, breached, now, true);
        }

        public static IList<TatMilestoneMark> Resolution(
            DateTime? processingStart,
            DateTime? resolvedOn,
            DateTime? warningDue,
            DateTime? due,
            bool hasClock,
            bool stopped,
            bool breached,
            DateTime now,
            bool processingRequired)
        {
            return new List<TatMilestoneMark>
            {
                Life("In Progress", processingStart, processingRequired ? "Not yet" : "Not required"),
                Deadline("Warning", warningDue, hasClock, stopped, breached, now, true),
                Deadline("Due", due, hasClock, stopped, breached, now, false),
                Life("Resolved", resolvedOn, "Open")
            };
        }

        public static IList<TatMilestoneMark> Journey(
            DateTime createdOn,
            string currentStatus,
            IEnumerable<TatMilestoneAudit> audits)
        {
            var marks = new List<TatMilestoneMark>
            {
                new TatMilestoneMark("Opened", Format(createdOn), "reached")
            };

            var changes = (audits ?? Enumerable.Empty<TatMilestoneAudit>())
                .Where(a => a != null
                    && string.Equals(a.ActionType, TicketTatRules.ActionStatusChange, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(a.NewValue))
                .OrderBy(a => a.ActionedOn)
                .ToList();

            foreach (var change in changes)
            {
                var label = change.NewValue.Trim();
                var state = "reached";
                if (string.Equals(change.OldValue, TicketTatRules.StatusResolved, StringComparison.Ordinal)
                    && string.Equals(label, TicketTatRules.StatusInProgress, StringComparison.Ordinal))
                {
                    label = "Reopened";
                }
                else if (string.Equals(label, "On Hold", StringComparison.Ordinal))
                {
                    state = "held";
                }

                marks.Add(new TatMilestoneMark(label, Format(change.ActionedOn), state));
            }

            if (marks.Count > 0 && !IsTerminal(currentStatus))
            {
                var last = marks[marks.Count - 1];
                if (last.State == "reached")
                {
                    marks[marks.Count - 1] = new TatMilestoneMark(last.Label, last.WhenText, "current");
                }
            }

            return marks;
        }

        private static TatMilestoneMark Life(string label, DateTime? at, string waitingText)
        {
            if (!at.HasValue)
            {
                return new TatMilestoneMark(label, waitingText, "waiting");
            }

            return new TatMilestoneMark(label, Format(at.Value), "reached");
        }

        private static TatMilestoneMark Deadline(
            string label,
            DateTime? at,
            bool hasClock,
            bool stopped,
            bool breached,
            DateTime now,
            bool warning)
        {
            if (!hasClock || !at.HasValue)
            {
                return new TatMilestoneMark(label, "No SLA", "waiting");
            }

            var passed = now >= at.Value;
            string state;
            if (stopped && !breached)
            {
                state = "reached";
            }
            else if (passed && warning && !breached)
            {
                state = "alert";
            }
            else if (passed)
            {
                state = "missed";
            }
            else
            {
                state = "waiting";
            }

            return new TatMilestoneMark(label, Format(at.Value), state);
        }

        private static bool IsTerminal(string status)
        {
            return string.Equals(status, "Closed", StringComparison.Ordinal)
                || string.Equals(status, "Cancelled", StringComparison.Ordinal)
                || string.Equals(status, "Rejected", StringComparison.Ordinal);
        }

        private static string Format(DateTime value)
        {
            return value.ToString("dd-MMM HH:mm");
        }
    }
}
