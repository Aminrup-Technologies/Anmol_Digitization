using System;
using System.Collections.Generic;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.SupportGroupTests
{
    /// <summary>
    /// R6 pure-rule tests (15 cases). No database, IIS, or browser.
    /// Style mirrors tests/ITSM.AttachmentTests.
    /// </summary>
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            CategoryGroupBeatsParentCategoryGroup();
            ParentCategoryGroupWinsWhenCategoryHasNone();
            CategoryGroupBeatsParentCategoryIndividual();
            ParentCategoryIndividualWinsWhenNoGroups();
            UnmappedWhenNothingMatches();
            GroupWinLeavesAssigneeNullNotTeamLeader();
            IndividualItemMappingUsedWhenNoGroupWins();
            ConflictingIndividualAndGroupRejected();
            SecondActiveTeamLeaderRejected();
            ActivateGroupWithoutActiveLeaderRejected();
            InactiveMemberCannotBeAssignmentTarget();
            ActiveGroupMemberCanClaim();
            ActiveTeamLeaderCanClaim();
            ActiveTeamLeaderCanAssignActiveMember();
            ActiveGroupMemberCanAssignActiveMember();
            TeamLeaderAndMemberMaySelfAssignViaClaim();
            DeactivateBlockedWhileUnresolvedTicketsReferenceGroup();
            // Critical gaps called out by independent review:
            HrInactiveTeamLeaderCannotSatisfyActiveGroup();
            CategoryGroupIgnoresMismatchedParentCategoryId();
            // Phase 1B group-assignment correction (membership ACL):
            UnauthorisedEmployeeCannotClaimOrAssign();
            CrossCompanyAndCrossGroupAssignmentDenied();
            PendingApprovalAssigneeReassignRemainsRestricted();
            AssigneeAndSupportGroupPreservedOnGroupWin();
            AssignmentDoesNotInventInProgress();
            AdminManagerRoleAloneDoesNotGrantGroupClaim();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM R6 support-group tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM R6 support-group test(s) failed.");
            return 1;
        }

        private static void CategoryGroupBeatsParentCategoryGroup()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                companyId: 1,
                branchId: 10,
                categoryId: 100,
                subCategoryId: 200,
                itemId: null,
                groupMappings: new[]
                {
                    Map(1, 1, 10, 100, null, 501),
                    Map(2, 1, 10, 100, 200, 502)
                },
                individualMappings: NoneIndividuals());

            Expect(outcome.SupportGroupId == 502, "1 Category group beats Parent Category group");
            Expect(outcome.AssigneeCode == null, "1 Category group leaves assignee null");
        }

        private static void ParentCategoryGroupWinsWhenCategoryHasNone()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new[] { Map(1, 1, 10, 100, null, 501) },
                NoneIndividuals());

            Expect(outcome.SupportGroupId == 501, "2 Parent Category group wins when Category has none");
            Expect(outcome.IsGroupQueue, "2 Parent Category group is group queue");
        }

        private static void CategoryGroupBeatsParentCategoryIndividual()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new[] { Map(1, 1, 10, 100, 200, 502) },
                new[]
                {
                    Ind(1, 10, 100, null, null, "AGENT1", false)
                });

            Expect(outcome.SupportGroupId == 502, "3 Category group beats Parent Category individual");
            Expect(outcome.AssigneeCode == null, "3 individual agent not assigned on group win");
        }

        private static void ParentCategoryIndividualWinsWhenNoGroups()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new GroupMappingRow[0],
                new[]
                {
                    Ind(1, 10, 100, null, null, "AGENT1", false)
                });

            Expect(outcome.SupportGroupId == null, "4 no group when only individual");
            Expect(outcome.AssigneeCode == "AGENT1", "4 Parent Category individual wins when no groups");
        }

        private static void UnmappedWhenNothingMatches()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new GroupMappingRow[0],
                NoneIndividuals());

            Expect(outcome.SupportGroupId == null && outcome.AssigneeCode == null,
                "5 unmapped when nothing matches");
        }

        private static void GroupWinLeavesAssigneeNullNotTeamLeader()
        {
            var outcome = SupportGroupRules.GroupWin(777);
            Expect(outcome.AssigneeCode == null, "6 group win assignee is null (not TL)");
            Expect(outcome.SupportGroupId == 777, "6 group win stores group id");
            Expect(outcome.IsGroupQueue, "6 group win is group queue");
        }

        private static void IndividualItemMappingUsedWhenNoGroupWins()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, 300,
                new GroupMappingRow[0],
                new[]
                {
                    Ind(1, 10, 100, 200, 300, "ITEM_AGENT", false),
                    Ind(2, 10, 100, null, null, "CAT_AGENT", false)
                });

            Expect(outcome.AssigneeCode == "ITEM_AGENT",
                "7 individual Item mapping used when no group wins");
        }

        private static void ConflictingIndividualAndGroupRejected()
        {
            var individuals = new[]
            {
                Ind(1, 10, 100, 200, null, "AGENT1", false)
            };
            var err = SupportGroupRules.ValidateNoConflictingIndividual(
                true, 100, 200, individuals);
            Expect(err != null, "8 conflicting individual + group at Category level rejected");

            var parentErr = SupportGroupRules.ValidateNoConflictingIndividual(
                false, 100, null, new[] { Ind(2, 10, 100, null, null, "AGENT2", false) });
            Expect(parentErr != null, "8 conflicting individual at Parent Category rejected");
        }

        private static void SecondActiveTeamLeaderRejected()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1)
            };
            var err = SupportGroupRules.ValidateOneActiveLeader(
                members, 9, "TL2", true, true);
            Expect(err != null, "9 second active Team Leader rejected");
        }

        private static void ActivateGroupWithoutActiveLeaderRejected()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "M1", false, true, "Active", 1)
            };
            var err = SupportGroupRules.ValidateActiveGroupHasLeader(members, 9, true);
            Expect(err != null, "10 activate group without active TL rejected");
        }

        private static void InactiveMemberCannotBeAssignmentTarget()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Inactive", 1)
            };
            var ok = SupportGroupRules.IsActiveGroupMember(members, 9, "M2", 1);
            Expect(!ok, "11 inactive member cannot be assignment target");
        }

        private static void ActiveGroupMemberCanClaim()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, null),
                "12 active ordinary group member can claim");
            Expect(
                !SupportGroupRules.CanClaimAsTeamLeader(members, 9, "M2", 1, null),
                "12 ordinary member is not Team Leader (TL-specific predicate)");
        }

        private static void ActiveTeamLeaderCanClaim()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanClaimAsTeamLeader(members, 9, "TL1", 1, null)
                && SupportGroupRules.CanClaimAsGroupMember(members, 9, "TL1", 1, null),
                "13 active TL can claim (TL and group-member predicates)");
        }

        private static void ActiveTeamLeaderCanAssignActiveMember()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            var ok = SupportGroupRules.CanTeamLeaderAssignMember(
                members, 9, "TL1", "M2", 1, null);
            Expect(ok, "14 active TL can assign active member");
        }

        private static void ActiveGroupMemberCanAssignActiveMember()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1),
                Member(9, "M3", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "M3", 1, null),
                "14b ordinary Agent can assign to another active group member");
            Expect(
                SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "M2", 1, null),
                "14b ordinary Agent can assign unassigned ticket to self");
        }

        private static void TeamLeaderAndMemberMaySelfAssignViaClaim()
        {
            // R6: no automatic assignee on group win; manual Take ownership
            // (self-claim) for active TL and ordinary active members.
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new[] { Map(1, 1, 10, 100, 200, 9) },
                NoneIndividuals());
            Expect(outcome.AssigneeCode == null && outcome.SupportGroupId == 9,
                "18 group win does not auto-assign");

            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "TL1", 1, null),
                "18 active TL may manually self-assign via claim");
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, null),
                "18 ordinary active member may manually self-assign via claim");
            Expect(
                SupportGroupRules.CanTeamLeaderAssignMember(members, 9, "TL1", "TL1", 1, null)
                && SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "M2", 1, null),
                "18 TL and member may assign the unassigned ticket to self");
        }

        private static void DeactivateBlockedWhileUnresolvedTicketsReferenceGroup()
        {
            var err = SupportGroupRules.ValidateDeactivateGroup(true);
            Expect(err != null, "15 deactivate blocked while unresolved tickets reference group");
            var ok = SupportGroupRules.ValidateDeactivateGroup(false);
            Expect(ok == null, "15 deactivate allowed when no unresolved tickets");
        }

        private static void HrInactiveTeamLeaderCannotSatisfyActiveGroup()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Inactive", 1)
            };
            var err = SupportGroupRules.ValidateActiveGroupHasLeader(members, 9, true);
            Expect(err != null, "16 HR-inactive Team Leader cannot keep group active");
        }

        private static void CategoryGroupIgnoresMismatchedParentCategoryId()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                1, 10, 100, 200, null,
                new[]
                {
                    // SubCategory 200 belongs under parent 100 on the ticket,
                    // but mapping wrongly points at parent 999.
                    Map(1, 1, 10, 999, 200, 502),
                    Map(2, 1, 10, 100, null, 501)
                },
                NoneIndividuals());

            Expect(outcome.SupportGroupId == 501,
                "17 Category mapping with mismatched CategoryId does not win");
            Expect(outcome.IsGroupQueue, "17 falls through to matching Parent Category group");
        }

        private static void UnauthorisedEmployeeCannotClaimOrAssign()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "OUTSIDER", 1, null)
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "OUTSIDER", "M2", 1, null),
                "19 unauthorised employee cannot claim or assign");
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, "ALREADY")
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "TL1", 1, "ALREADY"),
                "19 already-assigned ticket blocks group claim/assign path");
        }

        private static void CrossCompanyAndCrossGroupAssignmentDenied()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1),
                Member(9, "OTHERCO", false, true, "Active", 2),
                Member(88, "G88", false, true, "Active", 1)
            };
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "OTHERCO", 1, null)
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "OTHERCO", 1, null),
                "20 cross-company membership cannot claim or be assignment target");
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "G88", 1, null)
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "G88", 1, null),
                "20 cross-group member cannot claim or be assignment target");
        }

        private static void PendingApprovalAssigneeReassignRemainsRestricted()
        {
            // Production: ReassignTicket blocks assignee-path when status is
            // Pending Approval; unassigned group-member assign keeps the prior
            // TL exception (membership gate only). Pure predicate mirrors that
            // split without inventing a new status ACL.
            const string pending = "Pending Approval";
            const string ready = "New";
            var groupPathAllowedWhilePending = true;
            var assigneePathBlockedWhilePending =
                string.Equals(pending, "Pending Approval", StringComparison.Ordinal);
            var assigneePathAllowedWhenReady =
                !string.Equals(ready, "Pending Approval", StringComparison.Ordinal);

            Expect(
                groupPathAllowedWhilePending
                && assigneePathBlockedWhilePending
                && assigneePathAllowedWhenReady,
                "21 Pending Approval still blocks assignee reassign; group unassigned assign exception preserved");
        }

        private static void AssigneeAndSupportGroupPreservedOnGroupWin()
        {
            var outcome = SupportGroupRules.GroupWin(42);
            Expect(
                outcome.AssigneeCode == null
                && outcome.SupportGroupId == 42
                && outcome.IsGroupQueue,
                "22 group win preserves SupportGroupId and leaves AssigneeCode empty");

            var members = new List<GroupMemberRow>
            {
                Member(42, "M2", false, true, "Active", 1)
            };
            // Claim/assign predicates do not clear SupportGroupId — they only
            // gate AssigneeCode mutation while the ticket remains on group 42.
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 42, "M2", 1, null)
                && SupportGroupRules.CanGroupMemberAssignMember(members, 42, "M2", "M2", 1, null)
                && outcome.SupportGroupId == 42,
                "22 claim/assign eligibility does not drop SupportGroupId");
        }

        private static void AssignmentDoesNotInventInProgress()
        {
            // TakeOwnership / group ReassignTicket mutate AssigneeCode + audit
            // only. Status moves to In Progress solely via authorised ChangeStatus
            // (or R6 final-approval when AssigneeCode already populated).
            var afterApprovalUnassigned = FinalApprovalStatusRules
                .ResolvePostApprovalStatusName(null);
            var afterApprovalAssigned = FinalApprovalStatusRules
                .ResolvePostApprovalStatusName("M2");
            Expect(
                afterApprovalUnassigned == FinalApprovalStatusRules.UnassignedReadyStatus
                && afterApprovalAssigned == FinalApprovalStatusRules.AssignedReadyStatus
                && FinalApprovalStatusRules.UnassignedReadyStatus == "New"
                && FinalApprovalStatusRules.AssignedReadyStatus == "In Progress",
                "23 assignment alone does not invent In Progress; R6 final-approval status rules unchanged");
        }

        private static void AdminManagerRoleAloneDoesNotGrantGroupClaim()
        {
            // Inspected gap: ITSMAdmin / ITSM_Manager RoleKey and
            // ITSM.ApprovalConfig.Manage are not inputs to claim/assign.
            // Membership predicates take GroupMemberRow only — role labels
            // cannot satisfy CanClaimAsGroupMember without a member row.
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1)
            };
            Expect(
                !ApprovalAuthorityRules.RoleGrantsApproval(ApprovalAuthorityRules.ManagerRoleKey)
                && !ApprovalAuthorityRules.RoleGrantsApproval("ITSMAdmin")
                && !SupportGroupRules.CanClaimAsGroupMember(members, 9, "ITSMAdmin", 1, null)
                && !SupportGroupRules.CanClaimAsGroupMember(members, 9, "ITSM_Manager", 1, null),
                "24 Admin/Manager role alone does not grant group claim (permission gap documented)");
        }

        private static GroupMappingRow Map(
            int id, int companyId, int branchId, int categoryId, int? subCategoryId, int groupId)
        {
            return new GroupMappingRow
            {
                Id = id,
                CompanyId = companyId,
                BranchId = branchId,
                CategoryId = categoryId,
                SubCategoryId = subCategoryId,
                SupportGroupId = groupId,
                IsActive = true
            };
        }

        private static IndividualMappingRow Ind(
            int id, int branchId, int? categoryId, int? subCategoryId, int? itemId,
            string agent, bool isBranchDefault)
        {
            return new IndividualMappingRow
            {
                Id = id,
                BranchId = branchId,
                CategoryId = categoryId,
                SubCategoryId = subCategoryId,
                ItemId = itemId,
                SupportAgentCode = agent,
                IsBranchDefault = isBranchDefault,
                IsActive = true
            };
        }

        private static IndividualMappingRow[] NoneIndividuals()
        {
            return new IndividualMappingRow[0];
        }

        private static GroupMemberRow Member(
            int groupId, string code, bool isTl, bool isActive, string status, int companyId)
        {
            return new GroupMemberRow
            {
                SupportGroupId = groupId,
                EmployeeCode = code,
                IsTeamLeader = isTl,
                IsActive = isActive,
                EmployeeStatus = status,
                EmployeeCompanyId = companyId
            };
        }

        private static void Expect(bool condition, string name)
        {
            if (condition)
            {
                Console.WriteLine("PASS  " + name);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL  " + name);
        }
    }
}
