using System;
using System.Collections.Generic;
using System.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.DashboardTests
{
    /// <summary>
    /// Pure dashboard rule tests: access refusal, reportee cycle cut,
    /// region/dept empty-key behaviour, unassigned exclusion from scorecards,
    /// and TAT reuse on a small in-memory audit set. No EF, IIS, or database.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            AccessRefusalAndFallback();
            ReporteeCycleCutAndInactiveFlag();
            RegionAndDepartmentEmptyKey();
            UnassignedExcludedFromScorecards();
            TatReuseOnSmallAuditSet();
            PeriodClamp();
            DepartmentBusinessKeyLabel();
            ScopedAssignmentAndReviewReasons();
            CompanyOpsStayFailClosed();
            SharePercentForTabularViews();
            DashboardOpenWorkAndLookupLabels();
            SnapshotDrillDown();
            BranchFilterAndTabs();
            ExportRules();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM dashboard tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM dashboard test(s) failed.");
            return 1;
        }

        private static void AccessRefusalAndFallback()
        {
            Expect(!DashboardAccessRules.CanOpenPage(false, false, false),
                "A1 page stays closed without Dashboard.View, Queue.View, or a reportee");
            Expect(DashboardAccessRules.CanOpenPage(true, false, false),
                "A2 Dashboard.View opens the page");
            Expect(DashboardAccessRules.CanOpenPage(false, true, false),
                "A3 Queue.View opens the page");
            Expect(DashboardAccessRules.CanOpenPage(false, false, true),
                "A4 a same-company reportee opens the page");

            Expect(!DashboardAccessRules.CanUseScope(
                    DashboardAccessRules.ScopeRegion, false, false, true),
                "A5 Region is refused without Queue.View");
            Expect(string.Equals(
                    DashboardAccessRules.ResolveScope(
                        DashboardAccessRules.ScopeRegion, false, false, true),
                    DashboardAccessRules.ScopeSelf,
                    StringComparison.Ordinal),
                "A6 refused Region falls back to Self");
            Expect(!DashboardAccessRules.CanUseScope(
                    DashboardAccessRules.ScopeReportee, true, false, false),
                "A7 Reportee is refused without a reportee");
            Expect(string.Equals(
                    DashboardAccessRules.ResolveScope("Dept", false, true, false),
                    DashboardAccessRules.ScopeDepartment,
                    StringComparison.Ordinal),
                "A8 Queue.View allows Department");
            Expect(!DashboardAccessRules.CanViewCompanyOps(false),
                "A9 company ops stay hidden without Queue.View");
        }

        private static void ReporteeCycleCutAndInactiveFlag()
        {
            var employees = new List<DashboardEmployeeRow>
            {
                Emp("MGR", "Manager", "Active", 1, null, 10, 20),
                Emp("REP1", "Rep One", "Active", 1, "MGR", 10, 20),
                Emp("REP2", "Rep Two", "Inactive", 1, "REP1", 10, 20),
                Emp("CYCLE", "Cycle", "Active", 1, "CYCLE", 10, 20),
                Emp("OTHER", "Other Co", "Active", 2, "MGR", 10, 20)
            };
            employees[3].ReportingManagerCode = "REP2";
            employees.Add(Emp("LOOP", "Loop", "Active", 1, "LOOPBACK", 10, 20));
            employees.Add(Emp("LOOPBACK", "Loop Back", "Active", 1, "LOOP", 10, 20));

            var tree = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeReportee, "MGR", 1, employees);
            var codes = tree.Select(e => e.EmployeeCode).ToList();
            Expect(codes.Contains("MGR") && codes.Contains("REP1") && codes.Contains("REP2"),
                "B1 reportee tree includes the actor and descendants");
            Expect(!codes.Contains("OTHER"),
                "B2 other-company reportee is excluded");
            var inactive = tree.FirstOrDefault(e => e.EmployeeCode == "REP2");
            Expect(inactive != null && !inactive.IsActive,
                "B3 inactive reportee stays in the tree and is flagged");

            var cycleEmployees = new List<DashboardEmployeeRow>
            {
                Emp("A", "A", "Active", 1, "B", 1, 1),
                Emp("B", "B", "Active", 1, "A", 1, 1)
            };
            var cycleTree = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeReportee, "A", 1, cycleEmployees);
            Expect(cycleTree.Count == 2,
                "B4 cycle A<->B is cut and does not recurse forever (got " + cycleTree.Count + ")");
        }

        private static void RegionAndDepartmentEmptyKey()
        {
            var employees = new List<DashboardEmployeeRow>
            {
                Emp("ACT", "Actor", "Active", 1, null, null, null),
                Emp("PEER", "Peer", "Active", 1, null, 5, 9)
            };

            var region = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeRegion, "ACT", 1, employees);
            Expect(region.Count == 0,
                "C1 empty RegionId yields an empty Region scope");

            var dept = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeDepartment, "ACT", 1, employees);
            Expect(dept.Count == 0,
                "C2 empty DepartmentId yields an empty Department scope");

            employees[0].RegionId = 5;
            employees[0].DepartmentId = 9;
            var regionFilled = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeRegion, "ACT", 1, employees);
            Expect(regionFilled.Count == 2,
                "C3 same company and RegionId are included");
            var otherRegion = new List<DashboardEmployeeRow>(employees)
            {
                Emp("ELSE", "Else", "Active", 1, null, 8, 9)
            };
            var regionOnly = DashboardScopeRules.SelectScope(
                DashboardAccessRules.ScopeRegion, "ACT", 1, otherRegion);
            Expect(regionOnly.All(e => e.RegionId == 5),
                "C4 Region scope never returns another region's data");
        }

        private static void UnassignedExcludedFromScorecards()
        {
            Expect(!DashboardMetricRules.HasAgentCredit(null),
                "D1 null assignee has no agent credit");
            Expect(!DashboardMetricRules.HasAgentCredit(""),
                "D2 blank assignee has no agent credit");
            Expect(!DashboardMetricRules.HasAgentCredit("Unassigned"),
                "D3 Unassigned token has no agent credit");
            Expect(DashboardMetricRules.HasAgentCredit("AGT1"),
                "D4 named assignee has agent credit");
            Expect(!DashboardMetricRules.TicketCreditsAgent(null, "AGT1"),
                "D5 unassigned ticket is excluded from an agent row");

            var activeAgent = Emp("AGT1", "Agent", "Active", 1, null, 1, 1);
            Expect(DashboardMetricRules.IncludeOnScorecard(
                    activeAgent, 1, true, true, false, false),
                "D6 Active ITSM_Agent in scope appears");
            var inactive = Emp("OLD", "Old", "Inactive", 1, null, 1, 1);
            Expect(!DashboardMetricRules.IncludeOnScorecard(
                    inactive, 1, true, false, false, false),
                "D7 inactive person with no window assignment is excluded");
            Expect(DashboardMetricRules.IncludeOnScorecard(
                    inactive, 1, true, false, false, true),
                "D8 inactive assignee on a window ticket stays for historical work");
            Expect(!DashboardMetricRules.IncludeOnScorecard(
                    activeAgent, 1, false, true, true, true),
                "D9 out-of-scope person is excluded");
        }

        private static void TatReuseOnSmallAuditSet()
        {
            var calendar = WeekdayCalendar();
            var created = new DateTime(2026, 12, 1, 9, 0, 0);
            var inProgress = new DateTime(2026, 12, 1, 11, 0, 0);
            var resolved = new DateTime(2026, 12, 1, 16, 0, 0);
            var audits = new List<TatAuditEvent>
            {
                new TatAuditEvent
                {
                    ActionType = "StatusChange",
                    OldValue = "New",
                    NewValue = "In Progress",
                    ActionedOn = inProgress
                },
                new TatAuditEvent
                {
                    ActionType = "StatusChange",
                    OldValue = "In Progress",
                    NewValue = "Resolved",
                    ActionedOn = resolved
                }
            };

            var measurement = TicketTatRules.Measure(
                created, true, resolved, null, audits, new[] { "On Hold" }, calendar);
            Expect(
                measurement.ProcessingStart == inProgress
                && measurement.ResolvedOn == resolved
                && measurement.ResolutionBusinessHours.HasValue
                && Math.Abs(measurement.ResolutionBusinessHours.Value - 5.0) < 0.001,
                "E1 dashboard TAT reuse: In Progress to Resolved is 5.0h (got "
                    + measurement.ResolutionBusinessHours + ")");

            var missingCalendar = TicketTatRules.Measure(
                created, true, resolved, null, audits, TatPauseConfiguration.Valid(new string[0]), null);
            Expect(!missingCalendar.ResolutionBusinessHours.HasValue,
                "E2 missing calendar leaves Resolution TAT unavailable");
        }

        private static void PeriodClamp()
        {
            DateTime from;
            DateTime to;
            DashboardMetricRules.NormalizePeriod(null, null, new DateTime(2026, 12, 29), out from, out to);
            Expect(to == new DateTime(2026, 12, 29) && from == new DateTime(2026, 11, 29),
                "F1 default period is last 30 days");

            DashboardMetricRules.NormalizePeriod(
                new DateTime(2025, 1, 1), new DateTime(2026, 12, 29), new DateTime(2026, 12, 29), out from, out to);
            Expect((to - from).TotalDays <= DashboardMetricRules.MaxPeriodDays,
                "F2 period longer than 366 days is clamped");
        }

        private static void DepartmentBusinessKeyLabel()
        {
            Expect(string.Equals(
                    DashboardMetricRules.DepartmentBusinessKey(1164),
                    "1164",
                    StringComparison.Ordinal),
                "G1 DepartmentId formats as the business key, not an identity lookup");
            Expect(string.Equals(
                    DashboardMetricRules.FormatOrgScopeHeader("Department", "1164", "Information Technology"),
                    "Department: Information Technology",
                    StringComparison.Ordinal),
                "G2 a matched Department_ID description is shown");
            Expect(string.Equals(
                    DashboardMetricRules.FormatOrgScopeHeader("Department", "1164", null),
                    "Department: 1164",
                    StringComparison.Ordinal),
                "G3 a missing description falls back to the stored key and invents no name");
            Expect(string.Equals(
                    DashboardMetricRules.FormatOrgScopeHeader("Department", "1164", "  "),
                    "Department: 1164",
                    StringComparison.Ordinal),
                "G4 a blank description falls back to the stored key");
        }

        private static void ScopedAssignmentAndReviewReasons()
        {
            var scope = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "AGT1" };
            Expect(DashboardMetricRules.TicketAssignedToScope("AGT1", scope),
                "H1 assigned ticket in the scope set is included");
            Expect(!DashboardMetricRules.TicketAssignedToScope(null, scope),
                "H2 unassigned ticket stays out of scoped ops");
            Expect(!DashboardMetricRules.TicketAssignedToScope("OTHER", scope),
                "H3 another agent's ticket stays out of the current scope");

            var created = new DateTime(2026, 12, 1);
            var asOf = new DateTime(2026, 12, 20);
            var reasons = DashboardMetricRules.ReviewReasons(
                true, true, false, DashboardMetricRules.SlaStateBreached, true, created, asOf);
            Expect(reasons.Contains(DashboardMetricRules.ReviewReasonUnassigned)
                    && reasons.Contains(DashboardMetricRules.ReviewReasonSlaBreached)
                    && reasons.Contains(DashboardMetricRules.ReviewReasonReopened)
                    && reasons.Contains(DashboardMetricRules.ReviewReasonAging7Plus),
                "H4 HOD review reasons include unassigned, breach, reopen, and 7+ aging");
            var closed = DashboardMetricRules.ReviewReasons(
                false, false, false, DashboardMetricRules.SlaStateBreached, false, created, asOf);
            Expect(closed.Count == 0,
                "H5 a closed ticket with no reopen is not on the attention queue");
        }

        private static void SharePercentForTabularViews()
        {
            Expect(!DashboardMetricRules.SharePercent(0, 0).HasValue,
                "J1 an empty series has no share percent");
            Expect(DashboardMetricRules.SharePercent(52, 127).HasValue
                    && Math.Abs(DashboardMetricRules.SharePercent(52, 127).Value - 40.9) < 0.001,
                "J2 52 of 127 is 40.9 percent");
            Expect(DashboardMetricRules.SharePercent(0, 10).HasValue
                    && Math.Abs(DashboardMetricRules.SharePercent(0, 10).Value - 0.0) < 0.001,
                "J3 a zero count in a non-empty series is 0.0 percent");
        }

        private static void DashboardOpenWorkAndLookupLabels()
        {
            Expect(DashboardMetricRules.IsDashboardOpenWork(false, "New"),
                "K1 New is dashboard open work");
            Expect(DashboardMetricRules.IsDashboardOpenWork(false, "Pending Approval"),
                "K2 Pending Approval is dashboard open work");
            Expect(DashboardMetricRules.IsDashboardOpenWork(false, "In Progress"),
                "K3 In Progress is dashboard open work");
            Expect(DashboardMetricRules.IsDashboardOpenWork(false, "On Hold"),
                "K4 On Hold is dashboard open work");
            Expect(!DashboardMetricRules.IsDashboardOpenWork(false, "Resolved"),
                "K5 Resolved is not dashboard open work even when IsTerminal is false");
            Expect(!DashboardMetricRules.IsDashboardOpenWork(true, "Closed"),
                "K6 Closed is not dashboard open work");
            Expect(!DashboardMetricRules.IsDashboardOpenWork(true, "Cancelled"),
                "K7 Cancelled is not dashboard open work");
            Expect(!DashboardMetricRules.IsDashboardOpenWork(true, "Rejected"),
                "K8 Rejected is not dashboard open work");
            Expect(!DashboardMetricRules.HasNamedLookupLabel(null)
                    && !DashboardMetricRules.HasNamedLookupLabel("")
                    && !DashboardMetricRules.HasNamedLookupLabel("   "),
                "K9 a blank lookup label is rejected");
            Expect(DashboardMetricRules.HasNamedLookupLabel("Corporate East"),
                "K10 a named branch label is kept");
            Expect(string.Equals(
                    DashboardMetricRules.DisplayAgingBucket(false, "Resolved", new DateTime(2026, 12, 1), new DateTime(2026, 12, 20)),
                    DashboardMetricRules.DisplayUnavailable,
                    StringComparison.Ordinal),
                "K11 Resolved aging displays the ASCII hyphen placeholder");
            var resolvedReasons = DashboardMetricRules.ReviewReasons(
                DashboardMetricRules.IsDashboardOpenWork(false, "Resolved"),
                true, false, DashboardMetricRules.SlaStateBreached, false,
                new DateTime(2026, 12, 1), new DateTime(2026, 12, 20));
            Expect(resolvedReasons.Count == 0,
                "K12 a Resolved unassigned ticket is not an attention-queue item");
        }

        private sealed class SnapTicket : IDashboardSnapshotTicket
        {
            public int Id { get; set; }
            public bool IsTerminal { get; set; }
            public string StatusName { get; set; }
            public string AssigneeCode { get; set; }
            public DateTime CreatedOn { get; set; }
            public DateTime? ResolvedOn { get; set; }
            public DateTime? ClosedOn { get; set; }
        }

        private sealed class SnapClock : IDashboardSnapshotClock
        {
            public int TicketId { get; set; }
            public string MetricCode { get; set; }
            public DateTime? StoppedAt { get; set; }
            public string BreachState { get; set; }
        }

        private static void SnapshotDrillDown()
        {
            var keys = new[] { "open", "unassigned", "pending", "slabreached", "awaitingclose", "inprogress", "onhold", "slawarning", "sla", "created", "resolved", "closed" };
            Expect(keys.All(k => DashboardSnapshotRules.Resolve(k, true) == k),
                "L1 all twelve snapshot cards are allowlisted");
            Expect(keys.All(k => DashboardSnapshotRules.Resolve(k, DashboardAccessRules.CanViewCompanyOps(false)) == null),
                "L2 every card is refused without Queue.View");
            Expect(new[] { null, "", "all", "OPEN", "open;drop" }.All(k => DashboardSnapshotRules.Resolve(k, true) == null),
                "L3 unknown or altered metric keys are refused");

            var from = new DateTime(2026, 12, 1);
            var to = new DateTime(2026, 12, 11);
            var before = from.AddDays(-5);
            var inside = from.AddDays(2);
            var tickets = new List<SnapTicket>
            {
                new SnapTicket { Id = 1, StatusName = "New", CreatedOn = before },
                new SnapTicket { Id = 2, StatusName = "Pending Approval", AssigneeCode = "Unassigned", CreatedOn = from },
                new SnapTicket { Id = 3, StatusName = "In Progress", AssigneeCode = "A1", CreatedOn = inside },
                new SnapTicket { Id = 4, StatusName = "On Hold", AssigneeCode = "A1", CreatedOn = inside },
                new SnapTicket { Id = 5, StatusName = "Resolved", AssigneeCode = "A1", CreatedOn = before, ResolvedOn = inside },
                new SnapTicket { Id = 6, StatusName = "Closed", IsTerminal = true, AssigneeCode = "A1", CreatedOn = before, ResolvedOn = before, ClosedOn = inside },
                new SnapTicket { Id = 7, StatusName = "in progress", AssigneeCode = "A1", CreatedOn = to }
            };
            var clocks = new List<SnapClock>
            {
                new SnapClock { TicketId = 1, MetricCode = "Resolution", BreachState = "Breached" },
                new SnapClock { TicketId = 3, MetricCode = "resolution", BreachState = "warning" },
                new SnapClock { TicketId = 4, MetricCode = "Response", BreachState = "Breached" },
                new SnapClock { TicketId = 5, MetricCode = "Resolution", BreachState = "Breached" },
                new SnapClock { TicketId = 5, MetricCode = "Resolution", BreachState = "Running", StoppedAt = inside },
                new SnapClock { TicketId = 6, MetricCode = "Resolution", BreachState = "Breached", StoppedAt = inside },
                new SnapClock { TicketId = 6, MetricCode = "Resolution", BreachState = "Breached", StoppedAt = before },
                new SnapClock { TicketId = 99, MetricCode = "Resolution", BreachState = "Breached", StoppedAt = inside }
            };
            Func<string, string> ids = k => string.Join(",", DashboardSnapshotRules.Select(k, tickets, clocks, from, to).Select(r => r.Ticket.Id));
            Expect(ids("open") == "1,2,3,4,7", "L4 Open ignores the period and excludes Resolved");
            Expect(ids("unassigned") == "1,2", "L5 Unassigned matches missing and Unassigned codes");
            Expect(ids("pending") == "2" && ids("inprogress") == "3" && ids("onhold") == "4",
                "L6 status cards keep the exact status match");
            Expect(ids("awaitingclose") == "5", "L7 Resolved awaiting close");
            Expect(ids("created") == "2,3,4", "L8 Created includes the start and excludes the end bound");
            Expect(ids("resolved") == "5" && ids("closed") == "6", "L9 Resolved and Closed use their own dates");
            Expect(ids("slabreached") == "1" && ids("slawarning") == "3",
                "L10 open SLA cards use running resolution timers on open tickets");
            var sla = DashboardSnapshotRules.Select("sla", tickets, clocks, from, to);
            Expect(ids("sla") == "5,6", "L11 Resolution SLA lists timers stopped in the period on loaded tickets");
            Expect(string.Join(",", sla.Select(r => DashboardSnapshotRules.SlaOutcome(r.Clock.BreachState))) == "Met,Breached",
                "L12 Resolution SLA outcome follows the compliance rule");
            Expect(ids("nope") == "", "L13 an unknown metric selects nothing");

            clocks.Add(new SnapClock { TicketId = 1, MetricCode = "Resolution", BreachState = "Breached" });
            Expect(ids("slabreached") == "1,1", "L14 SLA rows stay one per timer, as counted");
            Expect(DashboardSnapshotRules.Heading("slabreached", 46, 46) == "SLA breached - 46 tickets"
                && DashboardSnapshotRules.Heading("onhold", 1, 1) == "On hold - 1 ticket"
                && DashboardSnapshotRules.Heading("open", 0, 0) == "Open - 0 tickets"
                && DashboardSnapshotRules.Heading("slabreached", 2, 1) == "SLA breached - 2 SLA timers",
                "L15 grid heading shows the selection and count");
            Expect(DashboardSnapshotRules.PageCount(0) == 1 && DashboardSnapshotRules.PageCount(15) == 1
                && DashboardSnapshotRules.PageCount(16) == 2, "L16 page count");
            Expect(DashboardSnapshotRules.ClampPage(-3, 40) == 0 && DashboardSnapshotRules.ClampPage(9, 40) == 2
                && DashboardSnapshotRules.ClampPage(4, 0) == 0, "L17 page index is clamped");
            Expect(DashboardSnapshotRules.Columns("sla").Contains("SlaState")
                && DashboardSnapshotRules.Columns("sla").Contains("SlaStoppedAt")
                && DashboardSnapshotRules.Columns("closed").Contains("ClosedOn")
                && !DashboardSnapshotRules.Columns("closed").Contains("AgingBucket")
                && !DashboardSnapshotRules.Columns("unassigned").Contains("AssigneeName"),
                "L18 columns fit the selected card");
        }

        private static void BranchFilterAndTabs()
        {
            var enrolled = new List<int> { 4, 6 };
            bool refused;
            Expect(DashboardMetricRules.ResolveBranchFilter(null, enrolled, out refused) == null && !refused,
                "M1 All branches needs no enrolment");
            Expect(DashboardMetricRules.ResolveBranchFilter(6, enrolled, out refused) == 6 && !refused,
                "M2 an enrolled branch is accepted");
            Expect(DashboardMetricRules.ResolveBranchFilter(1966, enrolled, out refused) == null && refused,
                "M3 a non-enrolled or legacy branch id is refused");
            Expect(DashboardMetricRules.ResolveBranchFilter(6, new List<int>(), out refused) == null && refused,
                "M4 a company with no enrolled branches refuses any branch");
            Expect(DashboardMetricRules.ResolveBranchFilter(6, null, out refused) == null && refused,
                "M5 a missing enrolment list refuses any branch");
            Expect(DashboardMetricRules.MatchesIdFilter(2, new List<int>())
                && DashboardMetricRules.MatchesIdFilter(2, new List<int> { 2, 3 })
                && !DashboardMetricRules.MatchesIdFilter(4, new List<int> { 2, 3 }),
                "M5b empty multi-filter matches all; a value must be in the selected set");
            var kept = DashboardMetricRules.ResolveBranchFilters(new[] { 6, 1966, 4 }, enrolled, out refused);
            Expect(kept.Count == 2 && kept.Contains(6) && kept.Contains(4) && refused,
                "M5c mixed enrolled branches keep the valid ids and refuse the rest");
            Expect(DashboardMetricRules.ResolveBranchFilters(new int[0], enrolled, out refused).Count == 0 && !refused,
                "M5d an empty branch list is All branches");

            var all = DashboardTabRules.AvailableTabs(true, true, true);
            Expect(string.Join(",", all) == "overview,agents,workload,insights", "M6 all four tabs in order");
            var some = DashboardTabRules.AvailableTabs(true, false, false);
            Expect(string.Join(",", some) == "overview,agents", "M7 tabs without content are hidden");
            Expect(DashboardTabRules.ResolveTab("insights", all) == "insights", "M8 the active tab survives a postback");
            Expect(DashboardTabRules.ResolveTab("insights", some) == "overview"
                && DashboardTabRules.ResolveTab("<x>", all) == "overview"
                && DashboardTabRules.ResolveTab(null, all) == "overview",
                "M9 unavailable or unknown tabs fall back to Overview");
            var none = DashboardTabRules.AvailableTabs(false, true, true);
            Expect(none.Count == 0 && DashboardTabRules.ResolveTab("overview", none) == null,
                "M10 no tabs when the page is refused");
            Expect(DashboardTabRules.Label("workload", true) == "Aging & approvals"
                && DashboardTabRules.Label("workload", false) == "Aging & counts"
                && DashboardTabRules.Label("insights", false) == "Breakdown",
                "M11 tab labels match the content available");
        }

        private static void ExportRules()
        {
            var at = new DateTime(2026, 12, 29, 16, 5, 0);
            Expect(DashboardExportRules.FileName(at) == "ITSM_Dashboard_20261229_1605.xlsx", "N1 dated export file name");
            Expect(new[] { "=1+1", "+1", "-1", "@SUM(A1)", "  =cmd", "\tx", "\rx" }.All(DashboardExportRules.IsFormulaLike)
                && !new[] { null, "", "Printer", "1-3d" }.Any(DashboardExportRules.IsFormulaLike),
                "N2 formula-like text is detected");
            Expect(DashboardExportRules.CleanText("a\u0001b\uD800c\n") == "abc\n"
                && DashboardExportRules.CleanText(new string('x', 40000)).Length == 32767,
                "N3 invalid characters are removed and length is capped");
            Expect(DashboardExportRules.SheetName("a/b[c]") == "a b c"
                && DashboardExportRules.SheetName(new string('x', 50)).Length == 31, "N4 valid sheet names");

            var page = new DashboardPageDto { ShowCompanyOps = true, ShowScopedOps = true, EffectiveScope = "Self", ActorName = "Asha", PeriodFrom = at.Date.AddDays(-30), PeriodTo = at.Date };
            page.OpsTiles.OpenCount = 87;
            page.OpsTiles.ResolutionSlaCompliancePercent = 95.2;
            page.Priorities.Add(new LookupItemDto { Id = 2, Name = "P2 - High" });
            for (var i = 0; i < 40; i++)
            {
                page.ReviewQueue.Add(new DashboardReviewTicketDto { TicketNumber = "T" + i, Reasons = "Unassigned, SLA breached", AgingBucket = "-" });
            }
            page.VolumeByDay.Add(new DashboardDayCountDto { Day = "2026-12-01", Created = 3 });
            var query = new DashboardQuery { ActorCode = "E1", HasQueueView = true, PriorityIds = new List<int> { 2 }, CategoryIds = new List<int> { 9 } };

            var sheets = DashboardExportRules.Build(page, query, at);
            Func<List<DashboardExportSheet>, string, DashboardExportSheet> get = (l, n) => l.FirstOrDefault(s => s.Name == n);
            Func<string, object> item = k => get(sheets, "Summary").Rows.First(r => (string)r[0] == k)[1];
            Expect(sheets.All(s => DashboardExportRules.SheetName(s.Name) == s.Name)
                && sheets.Select(s => s.Name.ToLowerInvariant()).Distinct().Count() == sheets.Count
                && sheets.All(s => s.Rows.All(r => r.Length == s.Headers.Count)),
                "N5 sheet names are valid and unique and rows match headers");
            Expect((string)item("Generated by") == "Asha (E1)" && (DateTime)item("Generated at") == at
                && (string)item("Priority") == "P2 - High" && (string)item("Home branch") == "All branches"
                && (string)item("Parent category") == "Unknown (9)", "N6 summary records author, time, and filters");
            Expect(DashboardExportRules.FilterLabel(new[] { 2, 3 }, new[] {
                    new LookupItemDto { Id = 2, Name = "P2 - High" },
                    new LookupItemDto { Id = 3, Name = "P3 - Medium" }
                }, "All priorities") == "P2 - High, P3 - Medium",
                "N6b several selected filter ids join their names");
            Expect(get(sheets, "Needs attention").Rows.Count == 40 && get(sheets, "Needs attention").Rows[0][10] == null
                && (int)get(sheets, "Attention reasons").Rows[0][1] == 40, "N7 every attention row is exported");
            var snap = get(sheets, "Company snapshot");
            Expect(snap.Rows[0][2] is int && (int)snap.Rows[0][2] == 87
                && Math.Abs(((DashboardExportNumber)snap.Rows.Last()[2]).Value - 0.952) < 1e-9
                && get(sheets, "Daily trend").Rows[0][0] is DateTime, "N8 numbers, percentages, and dates stay typed");
            Expect(sheets.Count(s => s.Name.StartsWith("By ")) == 9 && sheets.Count(s => s.Name.StartsWith("Scoped by ")) == 3
                && get(sheets, "Approvals") != null && get(sheets, "Aging") != null, "N9 all breakdowns are exported");
            Expect(get(sheets, "Scoped snapshot") == null && get(sheets, "Agent tickets") == null
                && !sheets.Any(s => s.Name.StartsWith("Card")), "N10 optional sheets are omitted when not shown");
            Expect((string)get(sheets, "Agent scorecard").Rows.Last()[0] == "Scope total", "N11 scorecard ends with scope totals");

            page.EffectiveScope = "Department";
            page.SelectedAgentCode = "E2";
            page.SelectedAgentTickets.Add(new DashboardAgentTicketDto { TicketNumber = "A1" });
            page.SnapshotDrill = new DashboardSnapshotDrillDto
            {
                Metric = "sla", Label = "Resolution SLA", TotalCount = 20, DistinctTicketCount = 20,
                Rows = Enumerable.Range(0, 20).Select(i => new DashboardSnapshotTicketDto { TicketNumber = "S" + i, SlaState = "Met" }).ToList()
            };
            var full = DashboardExportRules.Build(page, query, at);
            var card = get(full, "Card - Resolution SLA");
            Expect(card.Rows.Count == 20 && card.Headers.Contains("SLA outcome") && card.Rows[0].Length == card.Headers.Count
                && get(full, "Agent tickets").Rows.Count == 1 && get(full, "Scoped snapshot") != null,
                "N12 selected card, drill-down, and scoped snapshot are included");

            var limited = DashboardExportRules.Build(page, new DashboardQuery { ActorCode = "E1", HasDashboardView = true }, at);
            Expect(!limited.Any(s => s.Name == "Company snapshot" || s.Name == "Approvals" || s.Name == "Daily trend"
                    || s.Name.StartsWith("By ") || s.Name.StartsWith("Card"))
                && get(limited, "Scoped snapshot") != null
                && get(limited, "Aging").Rows.All(r => (string)r[0] == "Selected scope"),
                "N13 no company sheets without Queue.View");
            page.ShowCompanyOps = false;
            Expect(get(DashboardExportRules.Build(page, query, at), "Company snapshot") == null,
                "N14 no company sheets when the service withholds them");
            page.AccessDenied = true;
            Expect(DashboardExportRules.Build(page, query, at).Count == 0 && DashboardExportRules.Build(null, query, at).Count == 0,
                "N15 refused access exports nothing");
        }

        private static void CompanyOpsStayFailClosed()
        {
            Expect(!DashboardAccessRules.CanViewCompanyOps(false),
                "I1 Self-only users still cannot view company ops");
            Expect(DashboardAccessRules.CanViewCompanyOps(true),
                "I2 Queue.View still opens company ops");
            Expect(!DashboardAccessRules.CanUseScope(
                    DashboardAccessRules.ScopeDepartment, true, false, true),
                "I3 Department stays refused without Queue.View");
        }

        private static DashboardEmployeeRow Emp(
            string code,
            string name,
            string status,
            int companyId,
            string manager,
            int? regionId,
            int? departmentId)
        {
            return new DashboardEmployeeRow
            {
                EmployeeCode = code,
                EmployeeName = name,
                EmployeeStatus = status,
                CompanyId = companyId,
                ReportingManagerCode = manager,
                RegionId = regionId,
                DepartmentId = departmentId
            };
        }

        private static SlaCalendarVersionDto WeekdayCalendar()
        {
            var calendar = new SlaCalendarVersionDto
            {
                Id = 1,
                TimeZoneId = "India Standard Time"
            };
            for (byte day = 1; day <= 5; day++)
            {
                calendar.Hours.Add(new SlaHoursWindow
                {
                    DayOfWeek = day,
                    OpenTime = TimeSpan.FromHours(9),
                    CloseTime = TimeSpan.FromHours(18)
                });
            }

            return calendar;
        }

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + message);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL " + message);
        }
    }
}

namespace AnmolDristi.ITSM.BLL
{
    // Test stand-in for the LookupItemDto declared in TicketListService.cs.
    public class LookupItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
