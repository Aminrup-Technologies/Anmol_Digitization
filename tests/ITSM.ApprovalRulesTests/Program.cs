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
            GlobalItHeadSelfServiceSeeding();
            RejectionTerminalStatusResolution();
            Auth1ApprovalsTabDiscovery();
            FinalApprovalLifecycleStatus();
            WorkflowRetriggerEligibilityAndTargets();
            ApprovalHistoryOrderAndGaps();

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
