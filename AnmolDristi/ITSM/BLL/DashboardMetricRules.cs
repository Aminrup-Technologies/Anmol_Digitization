// ========================================================================
// When: 2026-12-29
// What: Pure dashboard metric helpers: period clamp, agent credit,
//      scorecard membership, aging buckets, reopen detection.
// Why: Unassigned tickets stay on ops tiles and out of agent scorecards.
//      Tests compile these rules without EF.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>Ticket fields the company snapshot predicates read.</summary>
    public interface IDashboardSnapshotTicket
    {
        int Id { get; }
        bool IsTerminal { get; }
        string StatusName { get; }
        string AssigneeCode { get; }
        DateTime CreatedOn { get; }
        DateTime? ResolvedOn { get; }
        DateTime? ClosedOn { get; }
    }

    /// <summary>SLA clock fields the company snapshot predicates read.</summary>
    public interface IDashboardSnapshotClock
    {
        int TicketId { get; }
        string MetricCode { get; }
        DateTime? StoppedAt { get; }
        string BreachState { get; }
    }

    /// <summary>One row behind a company snapshot card. Clock is set for SLA cards.</summary>
    public class DashboardSnapshotRow<TTicket, TClock>
    {
        public TTicket Ticket { get; set; }
        public TClock Clock { get; set; }
        public DateTime SortOn { get; set; }
    }

    /// <summary>
    /// Single source for company snapshot membership. Card counts and the
    /// drill-down list both come from Select, so they cannot drift.
    /// </summary>
    public static class DashboardSnapshotRules
    {
        public const string Open = "open";
        public const string Unassigned = "unassigned";
        public const string PendingApproval = "pending";
        public const string SlaBreached = "slabreached";
        public const string ResolvedAwaitingClose = "awaitingclose";
        public const string InProgress = "inprogress";
        public const string OnHold = "onhold";
        public const string SlaWarning = "slawarning";
        public const string ResolutionSla = "sla";
        public const string Created = "created";
        public const string Resolved = "resolved";
        public const string Closed = "closed";

        public const int PageSize = 15;

        // Same values as TicketLifecycleStages, which the pure test build omits.
        public const string StatusPendingApproval = "Pending Approval";
        public const string StatusOnHold = "On Hold";

        private static readonly Dictionary<string, string> Labels =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { Open, "Open" },
                { Unassigned, "Unassigned" },
                { PendingApproval, "Pending approval" },
                { SlaBreached, "SLA breached" },
                { ResolvedAwaitingClose, "Resolved awaiting close" },
                { InProgress, "In progress" },
                { OnHold, "On hold" },
                { SlaWarning, "SLA warning" },
                { ResolutionSla, "Resolution SLA" },
                { Created, "Created in period" },
                { Resolved, "Resolved in period" },
                { Closed, "Closed in period" }
            };

        /// <summary>Allowlisted key, or null when unknown or company ops are refused.</summary>
        public static string Resolve(string requested, bool canViewCompanyOps)
        {
            if (!canViewCompanyOps || string.IsNullOrWhiteSpace(requested))
            {
                return null;
            }

            var key = requested.Trim();
            return Labels.ContainsKey(key) ? key : null;
        }

        public static string Label(string key)
        {
            string label;
            return key != null && Labels.TryGetValue(key, out label) ? label : null;
        }

        public static bool IsOpenWorkMetric(string key)
        {
            return key == Open || key == Unassigned || key == PendingApproval
                || key == SlaBreached || key == InProgress || key == OnHold || key == SlaWarning;
        }

        /// <summary>Grid columns (DTO field names) that fit the selected card.</summary>
        public static HashSet<string> Columns(string key)
        {
            var columns = new HashSet<string>(StringComparer.Ordinal)
            {
                "TicketNumber", "Title", "StatusName", "PriorityName", "AssigneeName", "SupportGroupName", "CreatedOn"
            };
            if (IsOpenWorkMetric(key))
            {
                columns.Add("SlaState");
                columns.Add("AgingBucket");
            }

            switch (key)
            {
                case Unassigned:
                    columns.Remove("AssigneeName");
                    columns.Add("CategoryName");
                    break;
                case PendingApproval:
                case InProgress:
                case OnHold:
                    columns.Remove("StatusName");
                    columns.Add("CategoryName");
                    break;
                case ResolvedAwaitingClose:
                    columns.Remove("StatusName");
                    columns.Add("CategoryName");
                    columns.Add("ResolvedOn");
                    break;
                case Created:
                    columns.Add("CategoryName");
                    break;
                case Resolved:
                    columns.Add("ResolvedOn");
                    break;
                case Closed:
                    columns.Add("ClosedOn");
                    break;
                case ResolutionSla:
                    columns.Add("SlaState");
                    columns.Add("SlaStoppedAt");
                    break;
            }

            return columns;
        }

        public static string Heading(string key, int total, int distinctTickets)
        {
            var unit = total != distinctTickets ? " SLA timers" : (total == 1 ? " ticket" : " tickets");
            return Label(key) + " - " + total.ToString(System.Globalization.CultureInfo.InvariantCulture) + unit;
        }

        public static int PageCount(int total)
        {
            return total <= 0 ? 1 : (total + PageSize - 1) / PageSize;
        }

        public static int ClampPage(int page, int total)
        {
            return Math.Max(0, Math.Min(page, PageCount(total) - 1));
        }

        public static bool IsSlaMet(string breachState)
        {
            return !DashboardMetricRules.IsSlaBreached(breachState);
        }

        public static string SlaOutcome(string breachState)
        {
            return IsSlaMet(breachState) ? "Met" : "Breached";
        }

        /// <summary>
        /// Rows behind one card. SLA cards return one row per resolution
        /// clock, matching how those cards are counted.
        /// </summary>
        public static List<DashboardSnapshotRow<TTicket, TClock>> Select<TTicket, TClock>(
            string key,
            IList<TTicket> tickets,
            IEnumerable<TClock> clocks,
            DateTime fromInclusive,
            DateTime toExclusive)
            where TTicket : IDashboardSnapshotTicket
            where TClock : IDashboardSnapshotClock
        {
            Func<TTicket, bool> match;
            Func<TTicket, DateTime> sortOn = t => t.CreatedOn;
            switch (key)
            {
                case SlaWarning:
                case SlaBreached:
                case ResolutionSla:
                    return SelectClocks(key, tickets, clocks, fromInclusive, toExclusive);
                case Open:
                    match = t => IsOpen(t);
                    break;
                case Unassigned:
                    match = t => IsOpen(t) && !DashboardMetricRules.HasAgentCredit(t.AssigneeCode);
                    break;
                case PendingApproval:
                    match = t => IsOpen(t) && IsStatus(t, StatusPendingApproval);
                    break;
                case InProgress:
                    match = t => IsOpen(t) && IsStatus(t, TicketTatRules.StatusInProgress);
                    break;
                case OnHold:
                    match = t => IsOpen(t) && IsStatus(t, StatusOnHold);
                    break;
                case ResolvedAwaitingClose:
                    match = t => IsStatus(t, TicketTatRules.StatusResolved);
                    sortOn = t => t.ResolvedOn ?? t.CreatedOn;
                    break;
                case Created:
                    match = t => DashboardMetricRules.DateInWindow(t.CreatedOn, fromInclusive, toExclusive);
                    break;
                case Resolved:
                    match = t => DashboardMetricRules.TimestampInWindow(t.ResolvedOn, fromInclusive, toExclusive);
                    sortOn = t => t.ResolvedOn.Value;
                    break;
                case Closed:
                    match = t => DashboardMetricRules.TimestampInWindow(t.ClosedOn, fromInclusive, toExclusive);
                    sortOn = t => t.ClosedOn.Value;
                    break;
                default:
                    return new List<DashboardSnapshotRow<TTicket, TClock>>();
            }

            return tickets.Where(match)
                .Select(t => new DashboardSnapshotRow<TTicket, TClock> { Ticket = t, SortOn = sortOn(t) })
                .ToList();
        }

        private static List<DashboardSnapshotRow<TTicket, TClock>> SelectClocks<TTicket, TClock>(
            string key,
            IList<TTicket> tickets,
            IEnumerable<TClock> clocks,
            DateTime fromInclusive,
            DateTime toExclusive)
            where TTicket : IDashboardSnapshotTicket
            where TClock : IDashboardSnapshotClock
        {
            var byId = new Dictionary<int, TTicket>();
            foreach (var ticket in tickets)
            {
                if (key == ResolutionSla || IsOpen(ticket))
                {
                    byId[ticket.Id] = ticket;
                }
            }

            var rows = new List<DashboardSnapshotRow<TTicket, TClock>>();
            foreach (var clock in clocks)
            {
                TTicket ticket;
                if (!byId.TryGetValue(clock.TicketId, out ticket)
                    || !string.Equals(clock.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                bool include;
                if (key == ResolutionSla)
                {
                    include = DashboardMetricRules.TimestampInWindow(clock.StoppedAt, fromInclusive, toExclusive);
                }
                else
                {
                    include = !clock.StoppedAt.HasValue
                        && (key == SlaWarning
                            ? DashboardMetricRules.IsSlaWarning(clock.BreachState)
                            : DashboardMetricRules.IsSlaBreached(clock.BreachState));
                }

                if (include)
                {
                    rows.Add(new DashboardSnapshotRow<TTicket, TClock>
                    {
                        Ticket = ticket,
                        Clock = clock,
                        SortOn = clock.StoppedAt ?? ticket.CreatedOn
                    });
                }
            }

            return rows;
        }

        private static bool IsOpen(IDashboardSnapshotTicket ticket)
        {
            return DashboardMetricRules.IsDashboardOpenWork(ticket.IsTerminal, ticket.StatusName);
        }

        private static bool IsStatus(IDashboardSnapshotTicket ticket, string status)
        {
            return string.Equals(ticket.StatusName, status, StringComparison.Ordinal);
        }
    }

    public static class DashboardMetricRules
    {
        public const int DefaultPeriodDays = 30;

        public const int MaxPeriodDays = 366;

        public const string AgingBucket0To1 = "0-1d";

        public const string AgingBucket1To3 = "1-3d";

        public const string AgingBucket3To7 = "3-7d";

        public const string AgingBucket7Plus = "7d+";

        public const int ReviewQueueMaxRows = 150;

        public const string SlaStateWarning = "Warning";

        public const string SlaStateBreached = "Breached";

        public const string ReviewReasonUnassigned = "Unassigned";

        public const string ReviewReasonPendingApproval = "Pending approval";

        public const string ReviewReasonSlaWarning = "SLA warning";

        public const string ReviewReasonSlaBreached = "SLA breached";

        public const string ReviewReasonReopened = "Reopened";

        public const string ReviewReasonAging7Plus = "Aging 7+ days";

        public const string DisplayUnavailable = "-";

        /// <summary>
        /// Dashboard open-work definition. Ticket Queue All Open still uses
        /// !MST_TicketStatus.IsTerminal. Repository SQL records Resolved as
        /// IsTerminal = 0 so a resolved ticket can still close or reopen.
        /// Dashboard Open, Unassigned, aging, SLA on open tickets, scorecard
        /// Assigned open, and the attention queue treat Resolved, Closed,
        /// Cancelled, and Rejected as not open work. Resolved remains visible
        /// on the Resolved awaiting close tile. This method does not change
        /// MST_TicketStatus.
        /// </summary>
        public static bool IsDashboardOpenWork(bool isTerminal, string statusName)
        {
            if (isTerminal)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(statusName))
            {
                return true;
            }

            var name = statusName.Trim();
            return !string.Equals(name, TicketTatRules.StatusResolved, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, "Closed", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, "Cancelled", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, "Rejected", StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasNamedLookupLabel(string name)
        {
            return !string.IsNullOrWhiteSpace(name);
        }

        public static string DisplayAgingBucket(
            bool isTerminal,
            string statusName,
            DateTime createdOn,
            DateTime asOf)
        {
            return IsDashboardOpenWork(isTerminal, statusName)
                ? AgingBucket(createdOn, asOf)
                : DisplayUnavailable;
        }

        public static void NormalizePeriod(
            DateTime? requestedFrom,
            DateTime? requestedTo,
            DateTime today,
            out DateTime periodFrom,
            out DateTime periodToInclusive)
        {
            var to = (requestedTo ?? today).Date;
            var from = (requestedFrom ?? to.AddDays(-DefaultPeriodDays)).Date;
            if (from > to)
            {
                var swap = from;
                from = to;
                to = swap;
            }

            if ((to - from).TotalDays > MaxPeriodDays)
            {
                from = to.AddDays(-MaxPeriodDays);
            }

            periodFrom = from;
            periodToInclusive = to;
        }

        public static DateTime PeriodToExclusive(DateTime periodToInclusive)
        {
            return periodToInclusive.Date.AddDays(1);
        }

        public static bool HasAgentCredit(string assigneeCode)
        {
            if (string.IsNullOrWhiteSpace(assigneeCode))
            {
                return false;
            }

            return !string.Equals(
                assigneeCode.Trim(),
                TicketTatRules.UnassignedValue,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool TicketCreditsAgent(string assigneeCode, string agentCode)
        {
            if (!HasAgentCredit(assigneeCode) || string.IsNullOrWhiteSpace(agentCode))
            {
                return false;
            }

            return string.Equals(assigneeCode.Trim(), agentCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Scorecard people: Active same-company in the scope set who hold
        /// ITSM_Agent, or active support-group members, or AssigneeCode on a
        /// company ticket in the window. Unassigned tickets never add a person.
        /// </summary>
        public static bool IncludeOnScorecard(
            DashboardEmployeeRow employee,
            int companyId,
            bool inScope,
            bool holdsItsmAgent,
            bool activeSupportGroupMember,
            bool assigneeOnCompanyTicketInWindow)
        {
            if (employee == null || !inScope || companyId <= 0)
            {
                return false;
            }

            if (!employee.CompanyId.HasValue || employee.CompanyId.Value != companyId)
            {
                return false;
            }

            if (assigneeOnCompanyTicketInWindow)
            {
                return true;
            }

            if (!employee.IsActive)
            {
                return false;
            }

            return holdsItsmAgent || activeSupportGroupMember;
        }

        public static bool IsReopenEvent(string actionType, string oldValue, string newValue)
        {
            return string.Equals(actionType, TicketTatRules.ActionStatusChange, StringComparison.OrdinalIgnoreCase)
                && string.Equals(oldValue, TicketTatRules.StatusResolved, StringComparison.OrdinalIgnoreCase)
                && string.Equals(newValue, TicketTatRules.StatusInProgress, StringComparison.OrdinalIgnoreCase);
        }

        public static string AgingBucket(DateTime createdOn, DateTime asOf)
        {
            var ageDays = (asOf.Date - createdOn.Date).TotalDays;
            if (ageDays < 1)
            {
                return AgingBucket0To1;
            }

            if (ageDays < 3)
            {
                return AgingBucket1To3;
            }

            if (ageDays < 7)
            {
                return AgingBucket3To7;
            }

            return AgingBucket7Plus;
        }

        public static bool TimestampInWindow(DateTime? value, DateTime fromInclusive, DateTime toExclusive)
        {
            return value.HasValue && value.Value >= fromInclusive && value.Value < toExclusive;
        }

        public static bool DateInWindow(DateTime value, DateTime fromInclusive, DateTime toExclusive)
        {
            return value >= fromInclusive && value < toExclusive;
        }

        public static double? Average(IEnumerable<double> values)
        {
            if (values == null)
            {
                return null;
            }

            var list = values.ToList();
            if (list.Count == 0)
            {
                return null;
            }

            return list.Average();
        }

        public static double? CompliancePercent(int metCount, int totalCount)
        {
            if (totalCount <= 0)
            {
                return null;
            }

            return Math.Round(100.0 * metCount / totalCount, 1);
        }

        /// <summary>
        /// Share of a named volume series. Empty totals stay unavailable rather than 0%.
        /// </summary>
        public static double? SharePercent(int count, int totalCount)
        {
            if (totalCount <= 0)
            {
                return null;
            }

            return Math.Round(100.0 * count / totalCount, 1);
        }

        /// <summary>
        /// Display key for MST_UserMaster.DepartmentId. That column stores
        /// MST_Department.Department_ID, not MST_Department.Id.
        /// </summary>
        public static string DepartmentBusinessKey(int departmentId)
        {
            return departmentId.ToString();
        }

        /// <summary>
        /// Scope header label. A missing master description falls back to the
        /// stored key. This method never invents a department name.
        /// </summary>
        public static string FormatOrgScopeHeader(string prefix, string key, string description)
        {
            var label = string.IsNullOrWhiteSpace(prefix) ? "Scope" : prefix.Trim();
            if (!string.IsNullOrWhiteSpace(description))
            {
                return label + ": " + description.Trim();
            }

            if (string.IsNullOrWhiteSpace(key))
            {
                return label + " (none)";
            }

            return label + ": " + key.Trim();
        }

        public static bool TicketAssignedToScope(string assigneeCode, ICollection<string> scopeCodes)
        {
            if (!HasAgentCredit(assigneeCode) || scopeCodes == null || scopeCodes.Count == 0)
            {
                return false;
            }

            return scopeCodes.Contains(assigneeCode.Trim());
        }

        public static bool IsSlaWarning(string breachState)
        {
            return string.Equals(breachState, SlaStateWarning, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsSlaBreached(string breachState)
        {
            return string.Equals(breachState, SlaStateBreached, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Reasons a ticket belongs on the HOD / agent attention queue.
        /// Unassigned and pending approval stay company-ops reasons; the
        /// caller decides whether those tickets are visible.
        /// </summary>
        public static List<string> ReviewReasons(
            bool isOpen,
            bool unassigned,
            bool pendingApproval,
            string openResolutionBreachState,
            bool reopenedInWindow,
            DateTime createdOn,
            DateTime asOf)
        {
            var reasons = new List<string>();
            if (isOpen && unassigned)
            {
                reasons.Add(ReviewReasonUnassigned);
            }

            if (isOpen && pendingApproval)
            {
                reasons.Add(ReviewReasonPendingApproval);
            }

            if (isOpen && IsSlaBreached(openResolutionBreachState))
            {
                reasons.Add(ReviewReasonSlaBreached);
            }
            else if (isOpen && IsSlaWarning(openResolutionBreachState))
            {
                reasons.Add(ReviewReasonSlaWarning);
            }

            if (reopenedInWindow)
            {
                reasons.Add(ReviewReasonReopened);
            }

            if (isOpen && string.Equals(AgingBucket(createdOn, asOf), AgingBucket7Plus, StringComparison.Ordinal))
            {
                reasons.Add(ReviewReasonAging7Plus);
            }

            return reasons;
        }

        /// <summary>
        /// Distinct positive ids. An empty result means the filter is All.
        /// </summary>
        public static List<int> NormalizeFilterIds(IEnumerable<int> ids)
        {
            if (ids == null)
            {
                return new List<int>();
            }

            return ids.Where(id => id > 0).Distinct().ToList();
        }

        /// <summary>
        /// Empty selected ids match every ticket. Otherwise the ticket id must
        /// be one of the selected ids.
        /// </summary>
        public static bool MatchesIdFilter(int ticketId, IList<int> selectedIds)
        {
            var ids = NormalizeFilterIds(selectedIds);
            return ids.Count == 0 || ids.Contains(ticketId);
        }

        public static bool MatchesIdFilter(int? ticketId, IList<int> selectedIds)
        {
            var ids = NormalizeFilterIds(selectedIds);
            return ids.Count == 0 || (ticketId.HasValue && ids.Contains(ticketId.Value));
        }

        /// <summary>
        /// Accepts a Home branch filter only when it is one of the company's
        /// active enrolled branches (MST_Branch.Id). Anything else is refused
        /// and the filter falls back to All branches.
        /// </summary>
        public static int? ResolveBranchFilter(int? requested, ICollection<int> enrolledBranchIds, out bool refused)
        {
            var resolved = ResolveBranchFilters(
                requested.HasValue ? new[] { requested.Value } : null,
                enrolledBranchIds,
                out refused);
            return resolved.Count == 0 ? (int?)null : resolved[0];
        }

        /// <summary>
        /// Keeps only enrolled branch ids. Any refused id sets refused. If
        /// nothing valid remains, the filter falls back to All branches.
        /// </summary>
        public static List<int> ResolveBranchFilters(
            IEnumerable<int> requested,
            ICollection<int> enrolledBranchIds,
            out bool refused)
        {
            refused = false;
            var ids = NormalizeFilterIds(requested);
            if (ids.Count == 0)
            {
                return ids;
            }

            var kept = new List<int>();
            foreach (var id in ids)
            {
                if (enrolledBranchIds != null && enrolledBranchIds.Contains(id))
                {
                    kept.Add(id);
                }
                else
                {
                    refused = true;
                }
            }

            return kept;
        }

        public static string NamedOrFallback(string name, string fallback)
        {
            return string.IsNullOrWhiteSpace(name) ? fallback : name.Trim();
        }
    }
}
