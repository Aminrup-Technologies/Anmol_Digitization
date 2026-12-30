// ========================================================================
// When: 2026-12-29
// What: Pure rules that turn a DashboardPageDto into export sheets.
// Why: The workbook must hold only what the page may show. Company sheets
//      need both the BLL flag and ITSM.Queue.View. No EF or Excel library.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>A numeric cell with an Excel number format.</summary>
    public class DashboardExportNumber
    {
        public double Value { get; set; }
        public string Format { get; set; }
    }

    public class DashboardExportSheet
    {
        public string Name { get; set; }
        public List<string> Headers { get; set; }
        public List<object[]> Rows { get; set; }

        public DashboardExportSheet(string name, params string[] headers)
        {
            Name = name;
            Headers = headers.ToList();
            Rows = new List<object[]>();
        }

        public void Add(params object[] cells)
        {
            Rows.Add(cells);
        }
    }

    public static class DashboardExportRules
    {
        public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public const int MaxCellLength = 32767;
        public const string PercentFormat = "0.0%";
        public const string DecimalFormat = "0.00";
        public const string DateTimeFormat = "dd-mmm-yyyy hh:mm";
        public const string DateFormat = "dd-mmm-yyyy";

        public const string SheetSummary = "Summary";
        public const string SheetCompany = "Company snapshot";
        public const string SheetScoped = "Scoped snapshot";
        public const string SheetAttention = "Needs attention";
        public const string SheetReasons = "Attention reasons";
        public const string SheetScorecard = "Agent scorecard";
        public const string SheetAgent = "Agent tickets";
        public const string SheetAging = "Aging";
        public const string SheetApprovals = "Approvals";
        public const string SheetTrend = "Daily trend";

        public static string FileName(DateTime generatedAt)
        {
            return "ITSM_Dashboard_" + generatedAt.ToString("yyyyMMdd_HHmm", CultureInfo.InvariantCulture) + ".xlsx";
        }

        /// <summary>Removes characters a worksheet cannot hold and caps the length.</summary>
        public static string CleanText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length && sb.Length < MaxCellLength; i++)
            {
                var c = value[i];
                if (char.IsHighSurrogate(c) && i + 1 < value.Length && char.IsLowSurrogate(value[i + 1]))
                {
                    if (sb.Length + 2 > MaxCellLength)
                    {
                        break;
                    }

                    sb.Append(c).Append(value[++i]);
                }
                else if (c == '\t' || c == '\n' || c == '\r'
                    || (c >= ' ' && !char.IsSurrogate(c) && c != '\uFFFE' && c != '\uFFFF'))
                {
                    sb.Append(c);
                }
            }

            return sb.ToString();
        }

        /// <summary>True when a spreadsheet could read the text as a formula.</summary>
        public static bool IsFormulaLike(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            if (value[0] == '\t' || value[0] == '\r' || value[0] == '\n')
            {
                return true;
            }

            var trimmed = value.TrimStart();
            return trimmed.Length > 0 && "=+-@\uFF1D\uFF0B\uFF0D\uFF20".IndexOf(trimmed[0]) >= 0;
        }

        public static string SheetName(string name)
        {
            var clean = new string(CleanText(name).Select(c => "[]:*?/\\".IndexOf(c) >= 0 || char.IsControl(c) ? ' ' : c).ToArray())
                .Trim().Trim('\'');
            if (clean.Length > 31)
            {
                clean = clean.Substring(0, 31).Trim();
            }

            return clean.Length == 0 ? "Sheet" : clean;
        }

        public static bool IncludeCompany(DashboardPageDto page, DashboardQuery query)
        {
            return page != null && query != null && !page.AccessDenied && page.ShowCompanyOps
                && DashboardAccessRules.CanViewCompanyOps(query.HasQueueView);
        }

        /// <summary>Same rule as the page: Self hides the scoped snapshot beside company data.</summary>
        public static bool IncludeScopedSnapshot(bool scopedVisible, bool companyVisible, string effectiveScope)
        {
            var isSelf = string.Equals(effectiveScope, DashboardAccessRules.ScopeSelf, StringComparison.OrdinalIgnoreCase);
            return scopedVisible && (!isSelf || !companyVisible);
        }

        public static string FilterLabel(int? id, IEnumerable<LookupItemDto> items, string allText)
        {
            return FilterLabel(id.HasValue ? new[] { id.Value } : null, items, allText);
        }

        public static string FilterLabel(IEnumerable<int> ids, IEnumerable<LookupItemDto> items, string allText)
        {
            var selected = DashboardMetricRules.NormalizeFilterIds(ids);
            if (selected.Count == 0)
            {
                return allText;
            }

            var lookups = items ?? Enumerable.Empty<LookupItemDto>();
            var labels = new List<string>();
            foreach (var id in selected)
            {
                var item = lookups.FirstOrDefault(i => i != null && i.Id == id);
                labels.Add(item != null && DashboardMetricRules.HasNamedLookupLabel(item.Name)
                    ? item.Name.Trim()
                    : "Unknown (" + id.ToString(CultureInfo.InvariantCulture) + ")");
            }

            return string.Join(", ", labels);
        }

        /// <summary>Returns no sheets when access was refused.</summary>
        public static List<DashboardExportSheet> Build(DashboardPageDto page, DashboardQuery query, DateTime generatedAt)
        {
            var sheets = new List<DashboardExportSheet>();
            if (page == null || query == null || page.AccessDenied || string.IsNullOrWhiteSpace(query.ActorCode))
            {
                return sheets;
            }

            var company = IncludeCompany(page, query);
            var scopedSnapshot = IncludeScopedSnapshot(page.ShowScopedOps, company, page.EffectiveScope);
            var drill = company ? page.SnapshotDrill : null;
            var hasAgent = !string.IsNullOrWhiteSpace(page.SelectedAgentCode);
            var queue = page.ReviewQueue ?? new List<DashboardReviewTicketDto>();

            var actor = query.ActorCode.Trim();
            var summary = new DashboardExportSheet(SheetSummary, "Item", "Value");
            summary.Add("Report", "ITSM Dashboard");
            summary.Add("Generated by", string.IsNullOrWhiteSpace(page.ActorName) ? actor : page.ActorName.Trim() + " (" + actor + ")");
            summary.Add("Generated at", generatedAt);
            summary.Add("Period from", page.PeriodFrom.Date);
            summary.Add("Period to", page.PeriodTo.Date);
            summary.Add("Scope", DashboardMetricRules.NamedOrFallback(page.ScopeHeader, page.EffectiveScope));
            summary.Add("Coverage", company ? "Company-wide and selected scope" : "Selected scope only");
            summary.Add("Request type", FilterLabel(query.RequestTypeIds, page.RequestTypes, "All request types"));
            summary.Add("Priority", FilterLabel(query.PriorityIds, page.Priorities, "All priorities"));
            summary.Add("Home branch", FilterLabel(query.BranchIds, page.Branches, "All branches"));
            summary.Add("Parent category", FilterLabel(query.CategoryIds, page.Categories, "All parent categories"));
            summary.Add("Support group", FilterLabel(query.SupportGroupIds, page.SupportGroups, "All support groups"));
            if (drill != null)
            {
                summary.Add("Selected card", DashboardSnapshotRules.Heading(drill.Metric, drill.TotalCount, drill.DistinctTicketCount));
            }

            if (hasAgent)
            {
                summary.Add("Selected agent", AgentLabel(page));
            }

            if (!string.IsNullOrWhiteSpace(page.EmptyOrgScopeMessage))
            {
                summary.Add("Note", page.EmptyOrgScopeMessage);
            }

            summary.Add("Needs attention rows", queue.Count);
            summary.Add("Note", "Current figures ignore the selected dates. Needs attention holds at most the "
                + DashboardMetricRules.ReviewQueueMaxRows.ToString(CultureInfo.InvariantCulture)
                + " newest tickets. A blank value means it is unavailable.");
            sheets.Add(summary);

            if (company)
            {
                sheets.Add(Snapshot(SheetCompany, page.OpsTiles, true));
            }

            if (scopedSnapshot)
            {
                sheets.Add(Snapshot(SheetScoped, page.ScopedOpsTiles, false));
            }

            var attention = new DashboardExportSheet(SheetAttention,
                "Ticket", "Title", "Why", "Status", "Priority", "Assignee", "Assignee code",
                "Parent category", "Support group", "Home branch", "Aging", "Created");
            foreach (var t in queue)
            {
                attention.Add(t.TicketNumber, t.Title, t.Reasons, t.StatusName, t.PriorityName, t.AssigneeName, t.AssigneeCode,
                    t.CategoryName, t.SupportGroupName, t.BranchName, Blank(t.AgingBucket), t.CreatedOn);
            }

            sheets.Add(attention);

            var reasons = new DashboardExportSheet(SheetReasons, "Reason", "Tickets", "Share");
            foreach (var g in queue
                .SelectMany(t => (t.Reasons ?? string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim()).Where(r => r.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase))
                .GroupBy(r => r, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            {
                reasons.Add(g.Key, g.Count(), Percent(DashboardMetricRules.SharePercent(g.Count(), queue.Count)));
            }

            sheets.Add(reasons);

            if (drill != null)
            {
                sheets.Add(Drill(drill));
            }

            sheets.Add(Scorecard(page));

            if (hasAgent)
            {
                var agent = new DashboardExportSheet(SheetAgent,
                    "Agent", "Ticket", "Title", "Status", "Priority", "Parent category", "Support group", "Home branch", "SLA", "Aging", "Created");
                foreach (var t in page.SelectedAgentTickets ?? new List<DashboardAgentTicketDto>())
                {
                    agent.Add(AgentLabel(page), t.TicketNumber, t.Title, t.StatusName, t.PriorityName, t.CategoryName,
                        t.SupportGroupName, t.BranchName, t.SlaState, Blank(t.AgingBucket), t.CreatedOn);
                }

                sheets.Add(agent);
            }

            if (company || scopedSnapshot)
            {
                var aging = new DashboardExportSheet(SheetAging, "Coverage", "Aging bucket", "Open tickets");
                if (company)
                {
                    AddAging(aging, "Company", page.Aging);
                }

                if (scopedSnapshot)
                {
                    AddAging(aging, "Selected scope", page.ScopedAging);
                }

                sheets.Add(aging);
            }

            if (company)
            {
                var a = page.Approvals ?? new DashboardApprovalWaitDto();
                var approvals = new DashboardExportSheet(SheetApprovals, "Approval metric", "Approval rows", "Average pending age (hours)");
                approvals.Add("Pending approval rows", a.PendingCount, Number(a.AveragePendingAgeHours, "0.0"));
                approvals.Add("Approved in period", a.ApprovedInPeriod, null);
                approvals.Add("Rejected in period", a.RejectedInPeriod, null);
                foreach (var level in page.ApprovalsByLevel ?? new List<DashboardApprovalLevelDto>())
                {
                    approvals.Add("Pending at level: " + level.ApprovalLevel, level.PendingCount, Number(level.AveragePendingAgeHours, "0.0"));
                }

                sheets.Add(approvals);

                var days = page.VolumeByDay ?? new List<DashboardDayCountDto>();
                var trend = new DashboardExportSheet(SheetTrend, "Day", "Created", "Resolved", "Closed");
                foreach (var d in days)
                {
                    DateTime day;
                    object key = DateTime.TryParseExact(d.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day)
                        ? (object)day : d.Day;
                    trend.Add(key, d.Created, d.Resolved, d.Closed);
                }

                trend.Add("Total", days.Sum(d => d.Created), days.Sum(d => d.Resolved), days.Sum(d => d.Closed));
                sheets.Add(trend);

                sheets.Add(Breakdown("By request type", "Request type", page.VolumeByRequestType));
                sheets.Add(Breakdown("By priority", "Priority", page.VolumeByPriority));
                sheets.Add(Breakdown("By impact", "Impact", page.VolumeByImpact));
                sheets.Add(Breakdown("By parent category", "Parent category", page.VolumeByCategory));
                sheets.Add(Breakdown("By support group", "Support group", page.VolumeBySupportGroup));
                sheets.Add(Breakdown("By category", "Category", page.VolumeBySubCategory));
                sheets.Add(Breakdown("By home branch", "Home branch", page.VolumeByBranch));
                sheets.Add(Breakdown("By service branch", "Service branch", page.VolumeByServiceBranch));
                sheets.Add(Breakdown("By status", "Status", page.VolumeByStatus));
            }

            if (page.ShowScopedOps)
            {
                sheets.Add(Breakdown("Scoped by parent category", "Parent category", page.ScopedVolumeByCategory));
                sheets.Add(Breakdown("Scoped by support group", "Support group", page.ScopedVolumeBySupportGroup));
                sheets.Add(Breakdown("Scoped by home branch", "Home branch", page.ScopedVolumeByBranch));
            }

            return sheets;
        }

        private static string AgentLabel(DashboardPageDto page)
        {
            return (page.SelectedAgentName ?? page.SelectedAgentCode) + " (" + page.SelectedAgentCode + ")";
        }

        private static string Blank(string value)
        {
            return value == DashboardMetricRules.DisplayUnavailable ? null : value;
        }

        private static object Percent(double? value)
        {
            return value.HasValue ? new DashboardExportNumber { Value = Math.Round(value.Value / 100.0, 4), Format = PercentFormat } : null;
        }

        private static object Number(double? value, string format)
        {
            return value.HasValue ? new DashboardExportNumber { Value = value.Value, Format = format } : null;
        }

        private static object Csat(double? value, int responses)
        {
            return responses > 0 ? Number(value, DecimalFormat) : null;
        }

        private static DashboardExportSheet Snapshot(string name, DashboardOpsTilesDto t, bool includeUnassigned)
        {
            t = t ?? new DashboardOpsTilesDto();
            const string now = "Current workload";
            const string period = "Period activity";
            var s = new DashboardExportSheet(name, "Group", "Metric", "Value");
            s.Add(now, "Open", t.OpenCount);
            if (includeUnassigned)
            {
                s.Add(now, "Unassigned", t.UnassignedCount);
            }

            s.Add(now, "Pending approval", t.PendingApprovalCount);
            s.Add(now, "SLA breached", t.SlaBreachedCount);
            s.Add(now, "Resolved awaiting close", t.ResolvedAwaitingCloseCount);
            s.Add(now, "In progress", t.InProgressCount);
            s.Add(now, "On hold", t.OnHoldCount);
            s.Add(now, "SLA warning", t.SlaWarningCount);
            s.Add(period, "Created in period", t.CreatedInPeriod);
            s.Add(period, "Resolved in period", t.ResolvedInPeriod);
            s.Add(period, "Closed in period", t.ClosedInPeriod);
            s.Add(period, "Resolution SLA", Percent(t.ResolutionSlaCompliancePercent));
            return s;
        }

        private static DashboardExportSheet Drill(DashboardSnapshotDrillDto drill)
        {
            var wanted = DashboardSnapshotRules.Columns(drill.Metric);
            var all = new List<Tuple<string, string, Func<DashboardSnapshotTicketDto, object>>>
            {
                Col("TicketNumber", "Ticket", t => t.TicketNumber),
                Col("Title", "Title", t => t.Title),
                Col("SlaState", drill.Metric == DashboardSnapshotRules.ResolutionSla ? "SLA outcome" : "SLA", t => Blank(t.SlaState)),
                Col("StatusName", "Status", t => t.StatusName),
                Col("PriorityName", "Priority", t => t.PriorityName),
                Col("AssigneeName", "Assignee", t => t.AssigneeName),
                Col("CategoryName", "Parent category", t => t.CategoryName),
                Col("SupportGroupName", "Support group", t => t.SupportGroupName),
                Col("AgingBucket", "Aging", t => Blank(t.AgingBucket)),
                Col("CreatedOn", "Created", t => t.CreatedOn),
                Col("ResolvedOn", "Resolved", t => t.ResolvedOn),
                Col("ClosedOn", "Closed", t => t.ClosedOn),
                Col("SlaStoppedAt", "SLA stopped", t => t.SlaStoppedAt)
            }.Where(c => wanted.Contains(c.Item1)).ToList();

            var s = new DashboardExportSheet(SheetName("Card - " + drill.Label), all.Select(c => c.Item2).ToArray());
            foreach (var row in drill.Rows ?? new List<DashboardSnapshotTicketDto>())
            {
                s.Add(all.Select(c => c.Item3(row)).ToArray());
            }

            return s;
        }

        private static Tuple<string, string, Func<DashboardSnapshotTicketDto, object>> Col(
            string field, string header, Func<DashboardSnapshotTicketDto, object> get)
        {
            return Tuple.Create(field, header, get);
        }

        private static DashboardExportSheet Scorecard(DashboardPageDto page)
        {
            var s = new DashboardExportSheet(SheetScorecard,
                "Agent", "Code", "Active", "Assigned open", "Resolved", "Closed", "Reopens", "Resolution SLA",
                "Avg resolution TAT (h)", "Avg closure TAT (h)", "CSAT", "CSAT responses", "SLA warning", "SLA breached",
                "Age 0-1 days", "Age 1-3 days", "Age 3-7 days", "Age 7+ days");
            foreach (var r in page.Scorecards ?? new List<DashboardScorecardRowDto>())
            {
                s.Add(r.EmployeeName, r.EmployeeCode, r.IsActive ? "Yes" : "No", r.AssignedOpen, r.Resolved, r.Closed, r.ReopenCount,
                    Percent(r.ResolutionSlaCompliancePercent), Number(r.AverageResolutionTatHours, DecimalFormat),
                    Number(r.AverageClosureTatHours, DecimalFormat), Csat(r.AverageCsat, r.CsatResponseCount), r.CsatResponseCount,
                    r.SlaWarningCount, r.SlaBreachedCount, r.Aging0To1, r.Aging1To3, r.Aging3To7, r.Aging7Plus);
            }

            var t = page.ScopeTotals ?? new DashboardScopeTotalsDto();
            s.Add("Scope total", null, null, t.AssignedOpen, t.Resolved, t.Closed, t.ReopenCount,
                Percent(t.ResolutionSlaCompliancePercent), Number(t.AverageResolutionTatHours, DecimalFormat),
                Number(t.AverageClosureTatHours, DecimalFormat), Csat(t.AverageCsat, t.CsatResponseCount), t.CsatResponseCount,
                t.SlaWarningCount, t.SlaBreachedCount, null, null, null, t.Aging7PlusCount);
            return s;
        }

        private static void AddAging(DashboardExportSheet s, string coverage, DashboardAgingDto a)
        {
            a = a ?? new DashboardAgingDto();
            s.Add(coverage, "0-1 day", a.Bucket0To1);
            s.Add(coverage, "1-3 days", a.Bucket1To3);
            s.Add(coverage, "3-7 days", a.Bucket3To7);
            s.Add(coverage, "7+ days", a.Bucket7Plus);
            s.Add(coverage, "Total", a.Bucket0To1 + a.Bucket1To3 + a.Bucket3To7 + a.Bucket7Plus);
        }

        private static DashboardExportSheet Breakdown(string name, string header, List<DashboardNamedCountDto> rows)
        {
            rows = rows ?? new List<DashboardNamedCountDto>();
            var s = new DashboardExportSheet(name, header, "Tickets", "Share");
            foreach (var r in rows)
            {
                s.Add(r.Name, r.Count, Percent(r.Percent));
            }

            var total = rows.Sum(r => r.Count);
            s.Add("Total", total, Percent(DashboardMetricRules.SharePercent(total, total)));
            return s;
        }
    }
}
