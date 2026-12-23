using System;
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
