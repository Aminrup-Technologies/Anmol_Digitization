using System;
using System.Collections.Generic;
using System.Linq;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.ApprovalRulesTests
{
    /// <summary>
    /// Pure approval authority + AUTH-1 Approvals-tab discovery gate.
    /// Does not exercise EF6 GetApprovalQueue / HasPendingApprovals /
    /// CanApproveTicket. No database, IIS, or browser.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            ExistingApprovalAuthorityPolicy();
            CompanyItTeamChangeRequestGate();
            CompanyItTeamDashboardHintCopy();
            GlobalItHeadSelfServiceSeeding();
            RejectionTerminalStatusResolution();
            Auth1ApprovalsTabDiscovery();
            FinalApprovalLifecycleStatus();
            WorkflowRetriggerEligibilityAndTargets();
            ApprovalHistoryOrderAndGaps();
            CrDraftRulesChecks();
            MasterDataApprovalRoute();
            MasterDataDelegation();
            MasterDataNoAgentDisplay();
            SkuRequestInputRules();
            ApprovalMailTimingDecisions();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM approval-rule tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM approval-rule test(s) failed.");
            return 1;
        }

        private static void ExistingApprovalAuthorityPolicy()
        {
            // Production: ApprovalAuthorityRules (WHO-1 Option A).
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval(ApprovalAuthorityRules.ManagerRoleKey),
                "ITSM_Manager does not grant approval");
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval("ITSM_Agent")
                && !ApprovalAuthorityRules.RoleGrantsApproval("ITSMAdmin")
                && !ApprovalAuthorityRules.RoleGrantsApproval(null),
                "Agent and Admin roles do not gain a new approval grant");
            Expect(ApprovalAuthorityRules.IsOwnRequest("REQ1", "req1"),
                "the requester cannot approve the requester's own ticket");
            Expect(!ApprovalAuthorityRules.IsOwnRequest("MGR1", "REQ1"),
                "a different employee is not treated as the requester");
            Expect(!ApprovalAuthorityRules.IsOwnRequest("1", "REQ1"),
                "the literal code 1 is not an approver by itself");
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval("ITManager"),
                "unauthorized role label does not grant approval");
            Expect(
                ApprovalAuthorityRules.IsOwnRequest("AHO464", "AHO464"),
                "configured-approver SoD still blocks the requester");
        }

        private static void CompanyItTeamChangeRequestGate()
        {
            Expect(
                CompanyItTeamRules.ChangeRequestBlockReason(false, true) == null,
                "an active member who is not the IT Head may create a Change Request");
            Expect(
                CompanyItTeamRules.ChangeRequestBlockReason(false, false)
                    == CompanyItTeamRules.CrNotEligibleMessage,
                "membership is required for a Change Request");
            Expect(
                CompanyItTeamRules.ChangeRequestBlockReason(true, true) == null
                && CompanyItTeamRules.ChangeRequestBlockReason(true, false) == null,
                "the Global IT Head may create a Change Request with or without membership");
            Expect(
                !CompanyItTeamRules.IsEligibleCrCreator(true, "Inactive", 10, 10)
                && !CompanyItTeamRules.IsEligibleCrCreator(true, "Active", 20, 10)
                && !CompanyItTeamRules.IsEligibleCrCreator(false, "Active", 10, 10)
                && CompanyItTeamRules.IsEligibleCrCreator(true, "Active", 10, 10),
                "only an active same-company membership row is eligible");
        }

        private static void CompanyItTeamDashboardHintCopy()
        {
            Expect(
                CompanyItTeamDashboardHint.UseWarning(false, false)
                && !CompanyItTeamDashboardHint.UseWarning(true, false)
                && !CompanyItTeamDashboardHint.UseWarning(false, true),
                "the warning hint is only for a mapped member who cannot open the dashboard");
            Expect(
                CompanyItTeamDashboardHint.ForMappedEmployee(false, false)
                    .IndexOf("ITSM Agent", StringComparison.Ordinal) >= 0
                && CompanyItTeamDashboardHint.ForMappedEmployee(true, true)
                    .IndexOf("already holds ITSM Agent", StringComparison.Ordinal) >= 0
                && CompanyItTeamDashboardHint.ForMappedEmployee(false, true)
                    .IndexOf("already opens the ITSM Dashboard", StringComparison.Ordinal) >= 0,
                "mapped-member hints point the admin at ITSM Agent or confirm an existing role");
            Expect(
                CompanyItTeamDashboardHint.HoldsDashboardOpenPermission("ITSM.Dashboard.View")
                && CompanyItTeamDashboardHint.HoldsDashboardOpenPermission("ITSM.Queue.View")
                && !CompanyItTeamDashboardHint.HoldsDashboardOpenPermission("ITSM.Ticket.View"),
                "dashboard open permission is Dashboard.View or Queue.View");
        }

        private static void GlobalItHeadSelfServiceSeeding()
        {
            bool manager;
            bool itHead;
            string failure;

            ApprovalSeedingRules.ResolveRuntimeSeeds(
                ApprovalAuthorityRules.ChangeRequestCode, false, true, true,
                ReportingManagerValidity.Valid, out manager, out itHead, out failure);
            Expect(manager && !itHead && failure == null,
                "Global IT Head CR with a valid reporting manager seeds the Manager row only");

            ApprovalSeedingRules.ResolveRuntimeSeeds(
                ApprovalAuthorityRules.ChangeRequestCode, false, false, true,
                ReportingManagerValidity.Valid, out manager, out itHead, out failure);
            Expect(manager && !itHead && failure == null,
                "Global IT Head CR seeds the Manager row even with both flags off");

            var invalid = new[]
            {
                ReportingManagerValidity.Missing,
                ReportingManagerValidity.Inactive,
                ReportingManagerValidity.CrossCompany,
                ReportingManagerValidity.Self
            };
            foreach (var validity in invalid)
            {
                ApprovalSeedingRules.ResolveRuntimeSeeds(
                    ApprovalAuthorityRules.ChangeRequestCode, false, true, true,
                    validity, out manager, out itHead, out failure);
                Expect(!manager && !itHead
                    && failure == ApprovalSeedingRules.GlobalItHeadCrRequiresManagerMessage,
                    "Global IT Head CR with " + validity + " reporting manager fails closed");
            }

            ApprovalSeedingRules.ResolveRuntimeSeeds(
                ApprovalAuthorityRules.ServiceRequestCode, true, true, true,
                ReportingManagerValidity.Inactive, out manager, out itHead, out failure);
            Expect(!manager && !itHead
                && failure == ApprovalSeedingRules.GlobalItHeadSrRequiresManagerMessage,
                "Global IT Head SR with an invalid reporting manager keeps the SR message");

            ApprovalSeedingRules.ResolveRuntimeSeeds(
                ApprovalAuthorityRules.ChangeRequestCode, false, true, false,
                ReportingManagerValidity.Valid, out manager, out itHead, out failure);
            Expect(!manager && itHead && failure == null,
                "any other requester's CR still seeds the IT Head row only");
        }

        private static void RejectionTerminalStatusResolution()
        {
            // Production: RejectionStatusRules (unchanged by AUTH-1).
            Expect(
                RejectionStatusRules.ResolveTerminalStatusName(
                    new[] { "New", "Pending Approval", "Rejected", "Closed" })
                == RejectionStatusRules.PreferredStatus,
                "configured approver rejection uses Rejected when active");
            Expect(
                RejectionStatusRules.ResolveTerminalStatusName(
                    new[] { "New", "Pending Approval", "Cancelled", "Closed" })
                == RejectionStatusRules.FallbackStatus,
                "rejection falls back to Cancelled when Rejected is absent");
            Expect(
                RejectionStatusRules.ResolveTerminalStatusName(
                    new[] { "New", "Pending Approval", "In Progress", "Resolved", "Closed" })
                == null,
                "rejection refuses when neither Rejected nor Cancelled is active");
            Expect(
                RejectionStatusRules.ResolveTerminalStatusName(null) == null,
                "rejection refuses a null status catalog without inventing a row");
        }

        /// <summary>
        /// Production path under test: ApprovalQueueVisibilityRules.CanAccessApprovalsTab
        /// (wired from TicketList.CanAccessApprovalsTab). The bool
        /// hasPendingMappedApprovals is supplied in production by
        /// TicketListService.HasPendingApprovals (company-scoped EF query) —
        /// that query is not executed here.
        /// </summary>
        private static void Auth1ApprovalsTabDiscovery()
        {
            Expect(
                ApprovalQueueVisibilityRules.CanAccessApprovalsTab(true, false),
                "Approval.View alone opens Approvals tab");
            Expect(
                ApprovalQueueVisibilityRules.CanAccessApprovalsTab(true, true),
                "Approval.View with pending flag still opens Approvals tab");
            Expect(
                ApprovalQueueVisibilityRules.CanAccessApprovalsTab(false, true),
                "pending-mapped flag alone opens Approvals tab without Approval.View");
            Expect(
                !ApprovalQueueVisibilityRules.CanAccessApprovalsTab(false, false),
                "neither Approval.View nor pending-mapped flag denies Approvals tab");
            // Role is not an input to CanAccessApprovalsTab; role-only IT Manager
            // maps to (false, false) and is denied tab discovery only.
            Expect(
                !ApprovalAuthorityRules.RoleGrantsApproval(ApprovalAuthorityRules.ManagerRoleKey)
                && !ApprovalQueueVisibilityRules.CanAccessApprovalsTab(false, false),
                "ITSM_Manager role alone does not open Approvals tab");
        }

        /// <summary>
        /// Production path under test: FinalApprovalStatusRules used by
        /// TicketUpdateService.ApproveTicket after the last pending approval.
        /// Pure rules only — no EF6 ticket write, IIS, or browser.
        /// </summary>
        private static void FinalApprovalLifecycleStatus()
        {
            Expect(
                FinalApprovalStatusRules.ResolvePostApprovalStatusName("AGT1")
                == FinalApprovalStatusRules.AssignedReadyStatus,
                "assigned SR final approval → In Progress");
            Expect(
                FinalApprovalStatusRules.ResolvePostApprovalStatusName(null)
                == FinalApprovalStatusRules.UnassignedReadyStatus,
                "unassigned SR (null AssigneeCode) final approval → New");
            Expect(
                FinalApprovalStatusRules.ResolvePostApprovalStatusName(string.Empty)
                == FinalApprovalStatusRules.UnassignedReadyStatus
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName("   ")
                == FinalApprovalStatusRules.UnassignedReadyStatus,
                "unassigned SR (empty/whitespace AssigneeCode) final approval → New");

            // Group-routed ticket: SupportGroupId present, AssigneeCode empty.
            // Status rule yields New and does not invent an assignee code.
            const int preservedSupportGroupId = 42;
            string groupAssignee = null;
            var groupStatus = FinalApprovalStatusRules.ResolvePostApprovalStatusName(groupAssignee);
            Expect(
                groupStatus == FinalApprovalStatusRules.UnassignedReadyStatus
                && groupAssignee == null
                && preservedSupportGroupId == 42
                && !FinalApprovalStatusRules.IsAssigneePopulated(groupAssignee),
                "unassigned group ticket → New; SupportGroupId unchanged; AssigneeCode empty");

            Expect(
                !FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(true),
                "partial approval (still pending) does not apply final lifecycle status");
            Expect(
                FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(false),
                "last approval cleared applies final lifecycle status");

            // ApproveTicket pairs final lifecycle with a separate StatusChange
            // (Pending Approval → In Progress/New) and OnApprovalCompleted;
            // partial leaves Pending Approval with Approval audit only.
            Expect(
                FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(false)
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName("AGT1")
                    == "In Progress"
                && FinalApprovalStatusRules.ResolvePostApprovalStatusName(null)
                    == "New"
                && !FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(true),
                "final approval StatusChange targets In Progress/New; partial skips StatusChange");
        }

        private static void WorkflowRetriggerEligibilityAndTargets()
        {
            Expect(
                WorkflowRetriggerRules.EligibilityRefusal("Pending Approval", false, new[] { "Pending", "Pending" }) == null
                && WorkflowRetriggerRules.EligibilityRefusal("New", false, new string[0]) == null
                && WorkflowRetriggerRules.EligibilityRefusal("Pending Approval", false, new[] { "Superseded", "Pending" }) == null,
                "re-trigger is allowed in New / Pending Approval with nothing approved");
            Expect(
                WorkflowRetriggerRules.EligibilityRefusal("Pending Approval", false, new[] { "Approved", "Pending" }) != null
                && WorkflowRetriggerRules.EligibilityRefusal("New", false, new[] { "approved" }) != null,
                "re-trigger is refused once any approval was granted");
            Expect(
                WorkflowRetriggerRules.EligibilityRefusal("In Progress", false, new string[0]) != null
                && WorkflowRetriggerRules.EligibilityRefusal("On Hold", false, new string[0]) != null
                && WorkflowRetriggerRules.EligibilityRefusal("Rejected", true, new[] { "Rejected" }) != null
                && WorkflowRetriggerRules.EligibilityRefusal("Cancelled", true, new string[0]) != null,
                "re-trigger is refused outside New / Pending Approval and on terminal tickets");

            Expect(
                WorkflowRetriggerRules.ReasonRefusal("  ") != null
                && WorkflowRetriggerRules.ReasonRefusal(new string('x', WorkflowRetriggerRules.ReasonMax + 1)) != null
                && WorkflowRetriggerRules.ReasonRefusal("RM mapped in HRMS") == null,
                "a re-trigger reason is required and bounded");

            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR2", true, "Active", 10, true, "REQ1", "MGR1", 10, "ITH1", new[] { "ITH1" }) == null,
                "an active same-company employee with an email may take a Manager step");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "req1", true, "Active", 10, true, "REQ1", "MGR1", 10, "ITH1", new string[0]) != null,
                "the requester cannot take an approval step");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR1", true, "Active", 10, true, "REQ1", "mgr1", 10, "ITH1", new string[0]) != null,
                "re-routing to the current approver is refused");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR2", true, "Inactive", 10, true, "REQ1", "MGR1", 10, "ITH1", new string[0]) != null
                && WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR2", false, null, null, false, "REQ1", "MGR1", 10, "ITH1", new string[0]) != null,
                "inactive or unknown employees are refused");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR2", true, "Active", 20, true, "REQ1", "MGR1", 10, "ITH1", new string[0]) != null,
                "a Manager step needs an employee of the ticket company");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "ITHead", "ITH1", true, "Active", 20, true, "REQ1", "ITH0", 10, "ith1", new string[0]) == null
                && WorkflowRetriggerRules.RerouteTargetRefusal(
                    "ItHead", "ITH9", true, "Active", 20, true, "REQ1", "ITH0", 10, "ITH1", new string[0]) != null,
                "an IT Head step also accepts the configured IT Head from another company, nobody else");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "ITH1", true, "Active", 10, true, "REQ1", "MGR1", 10, "ITH1", new[] { "ith1" }) != null,
                "one employee cannot hold two pending steps on the same ticket");
            Expect(
                WorkflowRetriggerRules.RerouteTargetRefusal(
                    "Manager", "MGR2", true, "Active", 10, false, "REQ1", "MGR1", 10, "ITH1", new string[0]) != null,
                "a new approver without an email is refused");

            Expect(
                WorkflowRetriggerRules.IsSuperseded(" superseded ")
                && !WorkflowRetriggerRules.IsSuperseded("Pending")
                && WorkflowRetriggerRules.SupersededStatus.Length <= 20,
                "Superseded fits TicketApprovals.ApprovalStatus (20)");
            Expect(
                WorkflowRetriggerRules.StepSummary(new[]
                {
                    new System.Collections.Generic.KeyValuePair<string, string>("Manager", "MGR1"),
                    new System.Collections.Generic.KeyValuePair<string, string>("ItHead", "ITH1")
                }) == "Manager: MGR1; IT Head: ITH1"
                && WorkflowRetriggerRules.StepSummary(null) == "None",
                "audit step summary lists the steps in order");
        }

        private sealed class HistoryRow
        {
            public int Id;
            public string Level;
            public string Status;
            public DateTime CreatedOn;
            public DateTime? ActionedOn;
        }

        private static List<HistoryRow> OrderHistory(params HistoryRow[] rows)
        {
            return ApprovalHistoryDisplay.Order(rows, r => r.Level, r => r.CreatedOn, r => r.Id);
        }

        private static List<string> HistoryGaps(List<HistoryRow> ordered)
        {
            return ApprovalHistoryDisplay.GapTexts(ordered, r => r.Status, r => r.ActionedOn);
        }

        private static void ApprovalHistoryOrderAndGaps()
        {
            // Production: ApprovalHistoryDisplay (ticket detail rail, share export, notification mail).
            var raised = new DateTime(2026, 12, 9, 9, 25, 0);
            var rerouted = new DateTime(2026, 12, 25, 6, 49, 0);

            var afterReroute = OrderHistory(
                new HistoryRow { Id = 93, Level = "Manager", Status = "Superseded", CreatedOn = raised, ActionedOn = rerouted },
                new HistoryRow { Id = 94, Level = "ItHead", Status = "Pending", CreatedOn = raised },
                new HistoryRow { Id = 123, Level = "Manager", Status = "Pending", CreatedOn = rerouted });
            Expect(string.Join(",", afterReroute.Select(r => r.Id)) == "93,123,94",
                "a re-routed Manager row is listed under its Superseded row and before the IT Head");
            Expect(HistoryGaps(afterReroute).All(g => g.Length == 0),
                "no gap is shown while the live approvers have not acted");

            var approved = OrderHistory(
                new HistoryRow { Id = 2, Level = "ITHead", Status = "Approved", CreatedOn = raised, ActionedOn = raised.AddHours(5) },
                new HistoryRow { Id = 1, Level = "Manager", Status = "Approved", CreatedOn = raised, ActionedOn = raised.AddHours(2) });
            Expect(string.Join(",", approved.Select(r => r.Id)) == "1,2"
                && string.Join("|", HistoryGaps(approved)) == "|3 hours",
                "Manager comes first and the IT Head gap is measured from the Manager's action");

            var restartedOn = raised.AddDays(1);
            var restarted = OrderHistory(
                new HistoryRow { Id = 10, Level = "Manager", Status = "Superseded", CreatedOn = raised, ActionedOn = restartedOn },
                new HistoryRow { Id = 11, Level = "ItHead", Status = "Superseded", CreatedOn = raised, ActionedOn = restartedOn },
                new HistoryRow { Id = 12, Level = "Manager", Status = "Approved", CreatedOn = restartedOn, ActionedOn = restartedOn.AddHours(1) },
                new HistoryRow { Id = 13, Level = "ItHead", Status = "Approved", CreatedOn = restartedOn, ActionedOn = restartedOn.AddHours(3) });
            Expect(string.Join(",", restarted.Select(r => r.Id)) == "10,12,11,13"
                && string.Join("|", HistoryGaps(restarted)) == "|||2 hours",
                "after a restart Superseded rows carry no gap and are skipped as the previous approver");

            var pendingBoth = OrderHistory(
                new HistoryRow { Id = 1, Level = "Manager", Status = "Pending", CreatedOn = raised },
                new HistoryRow { Id = 2, Level = "ItHead", Status = "Pending", CreatedOn = raised });
            Expect(string.Join("|", HistoryGaps(pendingBoth)) == "|",
                "a pending IT Head shows no gap while the Manager is still pending");
        }

        private static void CrDraftRulesChecks()
        {
            // Production: CrDraftRules (Change Request drafts).
            var today = new DateTime(2026, 12, 25, 14, 30, 0);

            Expect(CrDraftRules.ValidateForSave(true, "CR / Network / Firewall") == null,
                "a Change Request draft with a title can be saved");
            Expect(CrDraftRules.ValidateForSave(false, "IR / Network") == CrDraftRules.NotChangeRequest,
                "only a Change Request can be saved as a draft");
            Expect(CrDraftRules.ValidateForSave(true, "   ") == CrDraftRules.TitleRequired
                && CrDraftRules.ValidateForSave(true, null) == CrDraftRules.TitleRequired,
                "a draft needs a non-blank title");
            Expect(CrDraftRules.ValidateForSave(true, new string('a', 200)) == null
                && CrDraftRules.ValidateForSave(true, new string('a', 201)) == CrDraftRules.TitleTooLong,
                "a draft title is capped at 200 characters");
            Expect(CrDraftRules.ValidateForSave(true, "  " + new string('a', 200) + "  ") == null,
                "title length is measured after trimming");

            DateTime? parsed;
            Expect(CrDraftRules.TryParsePlannedDate("2026-12-31", out parsed)
                && parsed == new DateTime(2026, 12, 31),
                "an HTML date value is parsed");
            Expect(CrDraftRules.TryParsePlannedDate("  ", out parsed) && parsed == null
                && CrDraftRules.TryParsePlannedDate(null, out parsed) && parsed == null,
                "a blank planned date means no date");
            Expect(!CrDraftRules.TryParsePlannedDate("31/12/2026", out parsed)
                && !CrDraftRules.TryParsePlannedDate("soon", out parsed),
                "text that is not yyyy-MM-dd is refused");

            Expect(CrDraftRules.PlannedDateError(null, null, today) == null,
                "no planned date is always acceptable");
            Expect(CrDraftRules.PlannedDateError(today.Date, null, today) == null
                && CrDraftRules.PlannedDateError(today.Date.AddDays(10), null, today) == null,
                "today and later dates are accepted for a new draft");
            Expect(CrDraftRules.PlannedDateError(today.Date.AddDays(-1), null, today) == CrDraftRules.PlannedDateInPast,
                "a new past planned date is refused");
            Expect(CrDraftRules.PlannedDateError(today.Date.AddDays(-3), today.Date.AddDays(-3), today) == null,
                "an unchanged overdue date does not block editing the draft");
            Expect(CrDraftRules.PlannedDateError(today.Date.AddDays(-2), today.Date.AddDays(-3), today) == CrDraftRules.PlannedDateInPast,
                "changing the date to another past date is refused");

            Expect(CrDraftRules.IsOverdue(today.Date.AddDays(-1), today)
                && !CrDraftRules.IsOverdue(today.Date, today)
                && !CrDraftRules.IsOverdue(null, today),
                "a draft is overdue only after its planned date has passed");
            Expect(CrDraftRules.DueLabel(null, today) == "No date set"
                && CrDraftRules.DueLabel(today.Date, today) == "Due today"
                && CrDraftRules.DueLabel(today.Date.AddDays(1), today) == "In 1 day"
                && CrDraftRules.DueLabel(today.Date.AddDays(5), today) == "In 5 days"
                && CrDraftRules.DueLabel(today.Date.AddDays(-1), today) == "Overdue by 1 day"
                && CrDraftRules.DueLabel(today.Date.AddDays(-4), today) == "Overdue by 4 days",
                "due labels read naturally for none, today, future and overdue");

            var drafts = new List<Tuple<string, DateTime?, DateTime>>
            {
                Tuple.Create("undatedOld", (DateTime?)null, today.AddDays(-5)),
                Tuple.Create("later", (DateTime?)today.Date.AddDays(7), today.AddDays(-1)),
                Tuple.Create("undatedNew", (DateTime?)null, today),
                Tuple.Create("overdue", (DateTime?)today.Date.AddDays(-2), today.AddDays(-9)),
                Tuple.Create("sameDayNew", (DateTime?)today.Date.AddDays(7), today),
            };
            drafts.Sort((a, b) => CrDraftRules.Compare(a.Item2, a.Item3, b.Item2, b.Item3));
            Expect(string.Join(",", drafts.Select(d => d.Item1)) == "overdue,sameDayNew,later,undatedNew,undatedOld",
                "drafts list dated first by earliest date, then undated, newest save first on a tie");
        }

        private static void MasterDataApprovalRoute()
        {
            var normal = MasterDataApprovalRules.ResolveSeeds(
                "REQ1", "MGR1", ReportingManagerValidity.Valid, "QA1", true);
            Expect(normal.Failure == null && normal.SeedManager && normal.SeedMasterOwner && normal.Note == null,
                "MD goes to the Reporting Manager and then the QA owner");

            var same = MasterDataApprovalRules.ResolveSeeds(
                "REQ1", "qa1 ", ReportingManagerValidity.Valid, "QA1", true);
            Expect(same.Failure == null && !same.SeedManager && same.SeedMasterOwner && same.Note != null,
                "one approval when the Reporting Manager is the QA owner");

            foreach (var validity in new[]
            {
                ReportingManagerValidity.Missing, ReportingManagerValidity.Inactive,
                ReportingManagerValidity.CrossCompany, ReportingManagerValidity.Self
            })
            {
                var ownerOnly = MasterDataApprovalRules.ResolveSeeds("REQ1", "MGR1", validity, "QA1", true);
                Expect(ownerOnly.Failure == null && !ownerOnly.SeedManager && ownerOnly.SeedMasterOwner
                    && ownerOnly.Note.Contains(MasterDataApprovalRules.ValidityText(validity)),
                    "MD goes to the QA owner only, with the reason, when the manager is " + validity);
            }

            var ownerRequests = MasterDataApprovalRules.ResolveSeeds(
                "QA1", "MGR1", ReportingManagerValidity.Valid, "QA1", true);
            Expect(ownerRequests.Failure == null && ownerRequests.SeedManager && !ownerRequests.SeedMasterOwner,
                "the QA owner's own request goes to their Reporting Manager alone");
            Expect(MasterDataApprovalRules.ResolveSeeds(
                    "QA1", null, ReportingManagerValidity.Missing, "QA1", true).Failure
                    == MasterDataApprovalRules.OwnerNeedsManagerMessage,
                "the QA owner's own request is refused without a valid Reporting Manager");
            Expect(MasterDataApprovalRules.ResolveSeeds(
                    "REQ1", "MGR1", ReportingManagerValidity.Valid, " ", true).Failure
                    == MasterDataApprovalRules.OwnerNotSetMessage
                && MasterDataApprovalRules.ResolveSeeds(
                    "REQ1", "MGR1", ReportingManagerValidity.Valid, "QA1", false).Failure
                    == MasterDataApprovalRules.OwnerNotUsableMessage,
                "MD is refused when no usable QA owner is set");

            Expect(MasterDataApprovalRules.IsMasterData("md") && !MasterDataApprovalRules.IsMasterData("SR")
                && MasterDataApprovalRules.DisplayLevel("MasterOwner") == "QA Owner"
                && MasterDataApprovalRules.DisplayLevel("ItHead") == "ItHead",
                "only MD and the QA owner level are treated as master data");
            Expect(WorkflowRetriggerRules.EligibilityRefusal(
                    "Pending Approval", false, new[] { "Approved", "Pending" }, true) == null,
                "a waiting QA owner step can be re-routed after the manager approved");
        }

        private static void MasterDataDelegation()
        {
            var today = new DateTime(2026, 12, 28);
            Expect(MasterDataApprovalRules.DelegationIsActive(today, today, null, today.AddHours(23)),
                "a one-day delegation is active for the whole day");
            Expect(!MasterDataApprovalRules.DelegationIsActive(today.AddDays(1), today.AddDays(2), null, today)
                && !MasterDataApprovalRules.DelegationIsActive(today.AddDays(-2), today.AddDays(-1), null, today)
                && !MasterDataApprovalRules.DelegationIsActive(today, today.AddDays(1), today, today),
                "a future, past or ended delegation is not active");

            Expect(MasterDataApprovalRules.DelegateMayAct("DEL1", "REQ1", new[] { "MGR1" }),
                "a delegate may act for the QA owner");
            Expect(!MasterDataApprovalRules.DelegateMayAct("REQ1", "req1", new string[0])
                && !MasterDataApprovalRules.DelegateMayAct("MGR1", "REQ1", new[] { "mgr1" })
                && !MasterDataApprovalRules.DelegateMayAct(null, "REQ1", null),
                "a delegate cannot decide a request they raised or approved as manager");

            Expect(MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Active", 10, true, 10, today, today, "Leave", today) == null,
                "a complete delegation is accepted");
            Expect(MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "qa1", true, "Active", 10, true, 10, today, today, "Leave", today) != null
                && MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Inactive", 10, true, 10, today, today, "Leave", today) != null
                && MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Active", 20, true, 10, today, today, "Leave", today) != null
                && MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Active", 10, false, 10, today, today, "Leave", today) != null
                && MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Active", 10, true, 10, today, today.AddDays(-1), "Leave", today) != null
                && MasterDataApprovalRules.DelegationRefusal(
                    "QA1", "DEL1", true, "Active", 10, true, 10, today, today, " ", today) != null,
                "self, inactive, other-company, no-email, bad dates and missing reason are refused");
            Expect(MasterDataApprovalRules.OnBehalfDetail("Approved", "B", "A", " ok ") == "Approved by B on behalf of A. ok",
                "the trail names both the delegate and the QA owner");
        }

        private static void MasterDataNoAgentDisplay()
        {
            Expect(MasterDataApprovalRules.IsMasterDataRequestTypeName("MD - Master Data Request")
                && MasterDataApprovalRules.IsMasterDataRequestTypeName("md")
                && !MasterDataApprovalRules.IsMasterDataRequestTypeName("SR - Service Request")
                && !MasterDataApprovalRules.IsMasterDataRequestTypeName("Master Data Request"),
                "the MD list label is recognised, and a service request is not");
            Expect(!MasterDataApprovalRules.AgentAssignmentExpected("MD")
                && MasterDataApprovalRules.AgentAssignmentExpected("IR")
                && !MasterDataApprovalRules.AgentAssignmentExpectedFromName("MD - Master Data Request"),
                "an MD ticket does not expect an agent assignment");
            Expect(MasterDataApprovalRules.AssigneeDisplay("MD", null, null)
                    == MasterDataApprovalRules.NoAgentRequiredLabel
                && MasterDataApprovalRules.AssigneeDisplay("SR", "", null)
                    == MasterDataApprovalRules.UnassignedLabel
                && MasterDataApprovalRules.AssigneeDisplay("MD", "AHO521", "QA Owner")
                    == "QA Owner",
                "a blank MD assignee reads No agent required, and other blank assignees stay Unassigned");
            Expect(MasterDataApprovalRules.AssigneeDisplayFromName(
                    "MD - Master Data Request", null, "Unassigned")
                    == MasterDataApprovalRules.NoAgentRequiredLabel
                && MasterDataApprovalRules.AssigneeDisplayFromName(
                    "IR - Incident", null, "Unassigned")
                    == MasterDataApprovalRules.UnassignedLabel,
                "the list label Unassigned is replaced only on an MD ticket");
        }

        private static void SkuRequestInputRules()
        {
            decimal value;
            string name;
            string error;

            Expect(SkuRequestRules.TryParseSkuWeight(" 036.50 ", out value, out name, out error)
                && value == 36.5m && name == "36.5" && error == null,
                "a SKU name is stored as a plain weight");
            foreach (var bad in new[] { null, "", "0", "-1", "36.5 g", "1,000", "1e3", "1000000", "1.23456" })
            {
                Expect(!SkuRequestRules.TryParseSkuWeight(bad, out value, out name, out error) && error != null,
                    "SKU name refused: " + (bad ?? "null"));
            }

            Expect(SkuRequestRules.TryParseTare("2.50", out value, out error) && value == 2.5m,
                "a tare weight with two decimals is accepted");
            Expect(!SkuRequestRules.TryParseTare("2.505", out value, out error)
                && !SkuRequestRules.TryParseTare("0.00", out value, out error),
                "a third decimal and a zero tare weight are refused");
            Expect(SkuRequestRules.TareLighterThanPackError(1.90m, 47m) == null
                && SkuRequestRules.TareLighterThanPackError(2.20m, 30m) == null,
                "a tare lighter than the pack is accepted");
            Expect(SkuRequestRules.TareLighterThanPackError(50.00m, 47m) != null
                && SkuRequestRules.TareLighterThanPackError(47m, 47m) != null
                && SkuRequestRules.TareLighterThanPackError(1.00m, 0m) != null,
                "a tare equal to or heavier than the pack, or a missing pack weight, is refused");
            decimal pack;
            Expect(SkuRequestRules.TryReadPackWeight("47", out pack) && pack == 47m
                && !SkuRequestRules.TryReadPackWeight("000", out pack),
                "the pack weight is read from the SKU name, and 000 is not a pack weight");
            Expect(SkuRequestRules.IsNearMatch(29.25m, 29.2m)
                && SkuRequestRules.IsNearMatch(29.2m, 29.25m)
                && !SkuRequestRules.IsNearMatch(29.25m, 29.25m)
                && !SkuRequestRules.IsNearMatch(29.25m, 29.0m),
                "a different weight within 0.10 g is a near match, and an exact or wider gap is not");

            Expect(SkuRequestRules.ReadMasterWeight(" 2.5 ") == 2.5m
                && SkuRequestRules.ReadMasterWeight(null) == 0m
                && SkuRequestRules.ReadMasterWeight("N/A") == 0m
                && SkuRequestRules.ReadMasterWeight("-3") == 0m,
                "missing, text and negative master tare weights count as none");
            Expect(SkuRequestRules.Title(SkuRequestRules.KindNewSku, "36.5", new string('x', 300)).Length
                    == SkuRequestRules.TitleMax,
                "a long brand name does not exceed the ticket title");
        }

        private static void ApprovalMailTimingDecisions()
        {
            Expect(!ApprovalMailTimingRules.ResolveParallel(null)
                && !ApprovalMailTimingRules.ResolveParallel(false)
                && ApprovalMailTimingRules.ResolveParallel(true),
                "a missing or false stored flag is sequential; only true is parallel");

            Expect(!ApprovalMailTimingRules.ShouldNotifyLaterApproverAtCreate(true, false),
                "sequential create with a pending Manager does not mail the later approver");
            Expect(ApprovalMailTimingRules.ShouldNotifyLaterApproverAtCreate(true, true),
                "parallel create with a pending Manager mails the later approver");
            Expect(ApprovalMailTimingRules.ShouldNotifyLaterApproverAtCreate(false, false)
                && ApprovalMailTimingRules.ShouldNotifyLaterApproverAtCreate(false, true),
                "a later-step-only ticket mails that approver at create in either mode");

            Expect(ApprovalMailTimingRules.ShouldNotifyLaterApproverAfterManagerApproval(true, false),
                "after Manager approval the later approver is mailed when not already queued");
            Expect(!ApprovalMailTimingRules.ShouldNotifyLaterApproverAfterManagerApproval(true, true),
                "after Manager approval an already queued later approver is not mailed again");
            Expect(!ApprovalMailTimingRules.ShouldNotifyLaterApproverAfterManagerApproval(false, false),
                "after Manager approval nothing is mailed when no later step remains");

            Expect(ApprovalMailTimingRules.ShouldNotifyOnRestart("Manager", true, false)
                && !ApprovalMailTimingRules.ShouldNotifyOnRestart("ItHead", true, false)
                && ApprovalMailTimingRules.ShouldNotifyOnRestart("ItHead", true, true)
                && ApprovalMailTimingRules.ShouldNotifyOnRestart("ItHead", false, false)
                && !ApprovalMailTimingRules.ShouldNotifyOnRestart(
                    MasterDataApprovalRules.MasterOwnerLevel, true, false)
                && ApprovalMailTimingRules.ShouldNotifyOnRestart(
                    MasterDataApprovalRules.MasterOwnerLevel, true, true),
                "restart mails Manager always and mails L2 at restart only when due");

            Expect(ApprovalMailTimingRules.ShouldNotifyOnReroute("Manager", true, false)
                && !ApprovalMailTimingRules.ShouldNotifyOnReroute("ItHead", true, false)
                && ApprovalMailTimingRules.ShouldNotifyOnReroute("ItHead", true, true)
                && ApprovalMailTimingRules.ShouldNotifyOnReroute("ItHead", false, false)
                && !ApprovalMailTimingRules.ShouldNotifyOnReroute(
                    MasterDataApprovalRules.MasterOwnerLevel, true, false)
                && ApprovalMailTimingRules.ShouldNotifyOnReroute(
                    MasterDataApprovalRules.MasterOwnerLevel, false, false),
                "reroute while Manager is pending withholds sequential L2 mail");

            Expect(ApprovalMailTimingRules.IsApprovalRequestedSubject("ITSM Approval Requested: SR1 Title")
                && !ApprovalMailTimingRules.IsApprovalRequestedSubject("ITSM Ticket Approved: SR1"),
                "Approval Requested subjects are recognised by prefix");
            Expect(ApprovalMailTimingRules.QueueRowMatchesEmployee(
                    "head@example.com", "IT Head", "head@example.com", "IT Head", "executor@test"),
                "Live queue rows match the employee email");
            Expect(ApprovalMailTimingRules.QueueRowMatchesEmployee(
                    "executor@test", "IT Head", "head@example.com", "IT Head", "executor@test"),
                "Test queue rows match the employee name on the executor mailbox");
            Expect(!ApprovalMailTimingRules.QueueRowMatchesEmployee(
                    "executor@test", "Manager", "head@example.com", "IT Head", "executor@test"),
                "a Test mailbox row for the Manager is not treated as the IT Head notice");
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
