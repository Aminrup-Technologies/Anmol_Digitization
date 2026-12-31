// ========================================================================
// When: 2026-12-23
// What: Pure ITSM ticket-queue lifecycle stage model — canonical flow order,
//       per-view stage applicability, separator/CSS metadata, view-option
//       formatting, and stage-selection normalization. No EF, no System.Web.
// Why:  TicketList.aspx presents lifecycle stage tabs with per-stage counts
//       in TicketWorkflow order while scoping view choice to authorized views.
//       MST_TicketStatus has no display-order column; keeping canonical flow
//       order in code avoids a schema change and appends any unknown active
//       status at the end so custom catalog rows remain reachable.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketStatusCatalogDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public bool IsTerminal { get; set; }
    }

    public class TicketStageSelection
    {
        public string StageKey { get; set; }
        public string HeadingSuffix { get; set; }
        public int? StatusId { get; set; }
        public string CssSlug { get; set; }
    }

    public class TicketStageTabItem
    {
        public string StageKey { get; set; }
        public string Label { get; set; }
        public int? StatusId { get; set; }
        public string CssSlug { get; set; }
        public bool IsApplicable { get; set; }
        public bool IsSelected { get; set; }
        public int Count { get; set; }
        public string CountDisplay { get; set; }
        public string ItemCssClass { get; set; }
        public bool HasSeparator { get; set; }
        public string SeparatorCssClass { get; set; }
        public string SeparatorText { get; set; }
        public string ToolTip { get; set; }
    }

    public class TicketQueueViewOption
    {
        public string ViewKey { get; set; }
        public string Label { get; set; }
        public int Count { get; set; }

        public string DisplayText
        {
            get { return Label + " (" + Count + ")"; }
        }
    }

    public static class TicketLifecycleStages
    {
        public const string ViewMyQueue = "MyQueue";
        public const string ViewUnassigned = "Unassigned";
        public const string ViewAllOpen = "AllOpen";
        public const string ViewMyTickets = "MyTickets";
        public const string ViewClosed = "Closed";
        public const string ViewApprovals = "Approvals";

        public const string AllStageKey = "All";
        public const string NotApplicableCountText = "\u2013";

        public const string PendingApprovalStatus = "Pending Approval";
        public const string NewStatus = "New";
        public const string InProgressStatus = "In Progress";
        public const string OnHoldStatus = "On Hold";
        public const string ResolvedStatus = "Resolved";
        public const string ClosedStatus = "Closed";
        public const string CancelledStatus = "Cancelled";
        public const string RejectedStatus = "Rejected";

        private static readonly string[] CanonicalStatusOrder = new[]
        {
            PendingApprovalStatus,
            NewStatus,
            InProgressStatus,
            OnHoldStatus,
            ResolvedStatus,
            ClosedStatus,
            CancelledStatus,
            RejectedStatus
        };

        public static string ViewDisplayName(string viewKey)
        {
            switch (viewKey)
            {
                case ViewMyQueue:
                    return "My Queue";
                case ViewUnassigned:
                    return "Unassigned";
                case ViewAllOpen:
                    return "All Open";
                case ViewMyTickets:
                    return "My Tickets";
                case ViewClosed:
                    return "Closed";
                case ViewApprovals:
                    return "Pending Approvals";
                default:
                    return "Tickets";
            }
        }

        public static List<TicketQueueViewOption> BuildAuthorizedViews(
            int myQueueCount,
            int unassignedCount,
            int allOpenCount,
            int myTicketsCount,
            int closedCount,
            int approvalsCount,
            bool canAllOpen,
            bool canApprovals)
        {
            var options = new List<TicketQueueViewOption>
            {
                new TicketQueueViewOption { ViewKey = ViewMyQueue, Label = ViewDisplayName(ViewMyQueue), Count = myQueueCount },
                new TicketQueueViewOption { ViewKey = ViewUnassigned, Label = ViewDisplayName(ViewUnassigned), Count = unassignedCount }
            };

            if (canAllOpen)
            {
                options.Add(new TicketQueueViewOption
                {
                    ViewKey = ViewAllOpen,
                    Label = ViewDisplayName(ViewAllOpen),
                    Count = allOpenCount
                });
            }

            options.Add(new TicketQueueViewOption
            {
                ViewKey = ViewMyTickets,
                Label = ViewDisplayName(ViewMyTickets),
                Count = myTicketsCount
            });

            options.Add(new TicketQueueViewOption
            {
                ViewKey = ViewClosed,
                Label = ViewDisplayName(ViewClosed),
                Count = closedCount
            });

            if (canApprovals)
            {
                options.Add(new TicketQueueViewOption
                {
                    ViewKey = ViewApprovals,
                    Label = ViewDisplayName(ViewApprovals),
                    Count = approvalsCount
                });
            }

            return options;
        }

        public static bool IsStageApplicableToView(
            string viewKey,
            string statusName,
            bool isTerminal)
        {
            if (string.IsNullOrWhiteSpace(statusName))
            {
                return false;
            }

            switch (viewKey)
            {
                case ViewMyQueue:
                case ViewUnassigned:
                case ViewAllOpen:
                    return !isTerminal;
                case ViewMyTickets:
                    return true;
                case ViewClosed:
                    return string.Equals(statusName, ClosedStatus, StringComparison.Ordinal);
                case ViewApprovals:
                    return string.Equals(statusName, PendingApprovalStatus, StringComparison.Ordinal);
                default:
                    return false;
            }
        }

        public static List<TicketStatusCatalogDto> OrderStatusCatalog(
            IEnumerable<TicketStatusCatalogDto> activeStatuses)
        {
            var ordered = new List<TicketStatusCatalogDto>();
            if (activeStatuses == null)
            {
                return ordered;
            }

            var valid = activeStatuses
                .Where(s => s != null && !string.IsNullOrWhiteSpace(s.Name))
                .ToList();

            var usedIds = new HashSet<int>();

            for (var i = 0; i < CanonicalStatusOrder.Length; i++)
            {
                var canonicalName = CanonicalStatusOrder[i];
                var match = valid
                    .OrderBy(s => s.Id)
                    .FirstOrDefault(s => string.Equals(s.Name, canonicalName, StringComparison.Ordinal));
                if (match != null && usedIds.Add(match.Id))
                {
                    ordered.Add(match);
                }
            }

            var extras = valid
                .Where(s => !usedIds.Contains(s.Id))
                .OrderBy(s => s.Id);
            foreach (var extra in extras)
            {
                if (usedIds.Add(extra.Id))
                {
                    ordered.Add(extra);
                }
            }

            return ordered;
        }

        public static TicketStageSelection ResolveSelection(
            string requestedStageKey,
            string viewKey,
            IEnumerable<TicketStatusCatalogDto> activeStatuses)
        {
            if (!string.IsNullOrWhiteSpace(requestedStageKey)
                && !string.Equals(requestedStageKey, AllStageKey, StringComparison.Ordinal)
                && activeStatuses != null)
            {
                var match = activeStatuses
                    .Where(s => s != null && !string.IsNullOrWhiteSpace(s.Name))
                    .OrderBy(s => s.Id)
                    .FirstOrDefault(s => string.Equals(s.Name, requestedStageKey, StringComparison.Ordinal));

                if (match != null && IsStageApplicableToView(viewKey, match.Name, match.IsTerminal))
                {
                    return new TicketStageSelection
                    {
                        StageKey = match.Name,
                        HeadingSuffix = match.Name,
                        StatusId = match.Id,
                        CssSlug = SlugForStatus(match.Name)
                    };
                }
            }

            return new TicketStageSelection
            {
                StageKey = AllStageKey,
                HeadingSuffix = "All stages",
                StatusId = null,
                CssSlug = "all"
            };
        }

        public static List<TicketStageTabItem> BuildStageTabs(
            IEnumerable<TicketStatusCatalogDto> activeStatuses,
            string viewKey,
            IDictionary<int, int> countsByStatusId,
            int totalCount,
            string requestedStageKey)
        {
            var ordered = OrderStatusCatalog(activeStatuses);
            var selection = ResolveSelection(requestedStageKey, viewKey, ordered);
            var safeTotal = totalCount < 0 ? 0 : totalCount;
            var allSelected = string.Equals(selection.StageKey, AllStageKey, StringComparison.Ordinal);

            var items = new List<TicketStageTabItem>
            {
                new TicketStageTabItem
                {
                    StageKey = AllStageKey,
                    Label = AllStageKey,
                    StatusId = null,
                    CssSlug = "all",
                    IsApplicable = true,
                    IsSelected = allSelected,
                    Count = safeTotal,
                    CountDisplay = safeTotal.ToString(),
                    ItemCssClass = BuildItemCssClass("all", allSelected, true),
                    HasSeparator = false,
                    SeparatorCssClass = string.Empty,
                    SeparatorText = string.Empty,
                    ToolTip = string.Empty
                }
            };

            var inExitSection = false;
            string previousName = null;

            for (var i = 0; i < ordered.Count; i++)
            {
                var status = ordered[i];
                var applicable = IsStageApplicableToView(viewKey, status.Name, status.IsTerminal);
                var selected = applicable
                    && string.Equals(selection.StageKey, status.Name, StringComparison.Ordinal);
                var slug = SlugForStatus(status.Name);

                int rawCount = 0;
                if (applicable && countsByStatusId != null)
                {
                    countsByStatusId.TryGetValue(status.Id, out rawCount);
                    if (rawCount < 0)
                    {
                        rawCount = 0;
                    }
                }

                string sepCss;
                string sepText;
                var entersExitSection = !inExitSection && IsExitOrCustomSectionStatus(status.Name);
                if (i == 0)
                {
                    sepCss = "stage-div";
                    sepText = string.Empty;
                    if (entersExitSection)
                    {
                        inExitSection = true;
                    }
                }
                else if (entersExitSection)
                {
                    inExitSection = true;
                    sepCss = "stage-div";
                    sepText = string.Empty;
                }
                else if (inExitSection)
                {
                    sepCss = "stage-sep";
                    sepText = "\u00B7";
                }
                else if (string.Equals(previousName, InProgressStatus, StringComparison.Ordinal)
                         && string.Equals(status.Name, OnHoldStatus, StringComparison.Ordinal))
                {
                    sepCss = "stage-sep";
                    sepText = "\u21C4";
                }
                else
                {
                    sepCss = "stage-sep";
                    sepText = "\u203A";
                }

                items.Add(new TicketStageTabItem
                {
                    StageKey = status.Name,
                    Label = status.Name,
                    StatusId = status.Id,
                    CssSlug = slug,
                    IsApplicable = applicable,
                    IsSelected = selected,
                    Count = rawCount,
                    CountDisplay = applicable ? rawCount.ToString() : NotApplicableCountText,
                    ItemCssClass = BuildItemCssClass(slug, selected, applicable),
                    HasSeparator = true,
                    SeparatorCssClass = sepCss,
                    SeparatorText = sepText,
                    ToolTip = applicable
                        ? string.Empty
                        : "Not part of the " + ViewDisplayName(viewKey) + " view"
                });

                previousName = status.Name;
            }

            return items;
        }

        public static Dictionary<int, int> TallyStatusIds(IEnumerable<int> statusIds)
        {
            var counts = new Dictionary<int, int>();
            if (statusIds == null)
            {
                return counts;
            }

            foreach (var id in statusIds)
            {
                int current;
                if (counts.TryGetValue(id, out current))
                {
                    counts[id] = current + 1;
                }
                else
                {
                    counts[id] = 1;
                }
            }

            return counts;
        }

        public static string SlugForStatus(string statusName)
        {
            switch (statusName)
            {
                case PendingApprovalStatus:
                    return "pending";
                case NewStatus:
                    return "new";
                case InProgressStatus:
                    return "progress";
                case OnHoldStatus:
                    return "hold";
                case ResolvedStatus:
                    return "resolved";
                case ClosedStatus:
                    return "closed";
                case CancelledStatus:
                    return "cancelled";
                case RejectedStatus:
                    return "rejected";
                default:
                    return "other";
            }
        }

        private static bool IsExitOrCustomSectionStatus(string statusName)
        {
            if (string.Equals(statusName, CancelledStatus, StringComparison.Ordinal)
                || string.Equals(statusName, RejectedStatus, StringComparison.Ordinal))
            {
                return true;
            }

            for (var i = 0; i < CanonicalStatusOrder.Length; i++)
            {
                if (string.Equals(CanonicalStatusOrder[i], statusName, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return true;
        }

        private static string BuildItemCssClass(string slug, bool isSelected, bool isApplicable)
        {
            var css = "stage-item stage-" + slug;
            if (isSelected)
            {
                css += " is-on";
            }

            if (!isApplicable)
            {
                css += " is-na";
            }

            return css;
        }
    }
}
