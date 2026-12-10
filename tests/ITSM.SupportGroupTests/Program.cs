// What: Phase E company-wide routing tests. Agent-before-group precedence,
//       company-scoped eligibility, company default group, fail-closed outcome,
//       plus the retained membership / claim / assign / reassign rules.
// Why:  Owner-confirmed company-wide category routing (Phase E). The earlier
//       "Category group beats Parent Category individual" assertions are
//       obsolete and replaced by agent-global precedence.
// When: 2026-12-04.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.SupportGroupTests
{
    /// <summary>
    /// R6 / Phase E pure-rule tests. No database, IIS, or browser.
    /// Style mirrors tests/ITSM.AttachmentTests.
    /// </summary>
    internal static class Program
    {
        private const int Co = 1;
        private const int Cat = 100;
        private const int Sub = 200;
        private const int Item = 300;

        private static int _failures;

        private static int Main()
        {
            // Phase E routing precedence
            ItemAgentBeatsCategoryAndParentAgents();
            CategoryAgentBeatsParentAgent();
            ParentCategoryAgentBeatsAllGroupMappings();
            InactiveAgentFallsThroughToNextEligibleLevel();
            CrossCompanyAgentFallsThrough();
            AgentMappingWithWrongCompanyOrMissingAgentCompanyIgnored();
            GroupItemThenCategoryThenParentWhenNoAgents();
            InactiveOrWrongCompanyGroupIgnored();
            CategoryGroupIgnoresMismatchedParentCategoryId();
            ItemGroupIgnoredWhenTicketHasNoItem();
            CompanyDefaultUsedOnlyAfterNoCategoryGroup();
            NoDestinationFailsClosed();
            RequesterBranchNotInSignatureOrRows();
            GroupWinLeavesAssigneeNullNotTeamLeader();
            AssigneeAndSupportGroupPreservedOnGroupWin();
            ConflictValidatorsAreCompanyScopedAndItemAware();

            // Membership / validation
            SecondActiveTeamLeaderRejected();
            ActivateGroupWithoutActiveLeaderRejected();
            HrInactiveTeamLeaderCannotSatisfyActiveGroup();
            InactiveMemberCannotBeAssignmentTarget();
            DeactivateBlockedWhileUnresolvedTicketsReferenceGroup();

            // Claim / assign / reassign
            ActiveGroupMemberCanClaim();
            ActiveTeamLeaderCanClaim();
            ActiveTeamLeaderCanAssignActiveMember();
            ActiveGroupMemberCanAssignActiveMember();
            TeamLeaderAndMemberMaySelfAssignViaClaim();
            ActiveGroupMemberCanReassignAlreadyAssigned();
            ReassignHelperFalseWhenUnassigned();
            UnauthorisedEmployeeCannotClaimOrAssign();
            CrossCompanyAndCrossGroupAssignmentDenied();
            CrossCompanyAndCrossGroupReassignDenied();
            GroupOwnedTargetMembershipOnEveryPath();
            GroupLessTargetMembershipNotRequired();
            RequesterGroupMemberCanReassignOtherAgent();
            MappedNonMemberCannotClaimGroupOwned();
            PendingApprovalSelfAssignmentDenied();
            FirstAssignmentAuditTuplePreserved();
            SubsequentReassignmentDoesNotResetAssignmentStart();
            ReopenOwnershipEligibilityAndFallback();
            ActiveAgentLookupCompanyScoped();
            AssignmentDoesNotInventInProgress();
            AdminManagerRoleAloneDoesNotGrantGroupClaim();

            // G-01 / G-02 shared authorization predicates
            GroupMustBeActiveAndOwnedByTicketCompany();
            EmployeeCodesNormalizedConsistently();
            TakeOwnershipPredicate();
            ReassignPredicates();

            // Decision A / Decision B (2026-12-08)
            DecisionAAgentPathAssignmentEligibility();
            DecisionAIneligibleAgentMappingFailsClosed();
            DecisionAPhaseEPrecedenceUnchanged();
            DecisionBAssignedDiscoveryWithoutQueueView();
            DecisionBGroupLeadAuthorityUnchanged();

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM Phase E support-group tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM Phase E support-group test(s) failed.");
            return 1;
        }

        // ---------------------------------------------------------------
        // Phase E routing
        // ---------------------------------------------------------------

        private static void ItemAgentBeatsCategoryAndParentAgents()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                NoneGroups(),
                new[]
                {
                    Ind(1, Cat, null, null, "PARENT_AGENT"),
                    Ind(2, Cat, Sub, null, "CAT_AGENT"),
                    Ind(3, Cat, Sub, Item, "ITEM_AGENT")
                });

            Expect(outcome.AssigneeCode == "ITEM_AGENT", "1 Item agent beats Category and Parent agents");
            Expect(outcome.IsRoutable && outcome.SupportGroupId == null && outcome.ConfigurationError == null,
                "1 agent win is routable with no group and no error");
        }

        private static void CategoryAgentBeatsParentAgent()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                NoneGroups(),
                new[]
                {
                    Ind(1, Cat, null, null, "PARENT_AGENT"),
                    Ind(2, Cat, Sub, null, "CAT_AGENT")
                });

            Expect(outcome.AssigneeCode == "CAT_AGENT", "2 Category agent beats Parent agent");
        }

        private static void ParentCategoryAgentBeatsAllGroupMappings()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                new[]
                {
                    Map(1, Co, Cat, null, null, 501),
                    Map(2, Co, Cat, Sub, null, 502),
                    Map(3, Co, Cat, Sub, Item, 503)
                },
                new[] { Ind(1, Cat, null, null, "PARENT_AGENT") },
                companyDefaultGroupId: 900);

            Expect(outcome.AssigneeCode == "PARENT_AGENT",
                "3 Parent Category agent beats ALL group mappings (Item, Category, Parent, default)");
            Expect(outcome.SupportGroupId == null && !outcome.IsGroupQueue && outcome.IsRoutable,
                "3 agent win leaves SupportGroupId null");
        }

        private static void InactiveAgentFallsThroughToNextEligibleLevel()
        {
            var itemInactiveRow = Ind(1, Cat, Sub, Item, "ITEM_AGENT");
            itemInactiveRow.IsActive = false;
            var catStatusInactive = Ind(2, Cat, Sub, null, "CAT_AGENT");
            catStatusInactive.AgentStatus = "Inactive";

            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                NoneGroups(),
                new[]
                {
                    itemInactiveRow,
                    catStatusInactive,
                    Ind(3, Cat, null, null, "PARENT_AGENT")
                });

            Expect(outcome.AssigneeCode == "PARENT_AGENT",
                "4 inactive mapping / inactive agent falls through to next eligible agent level");

            var allIneligible = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                new[] { Map(1, Co, Cat, null, null, 501) },
                new[] { itemInactiveRow, catStatusInactive });
            Expect(allIneligible.SupportGroupId == 501 && allIneligible.AssigneeCode == null,
                "4 all agents ineligible falls through to group routing");

            var blankCode = Ind(4, Cat, null, null, "   ");
            Expect(
                SupportGroupRules.ResolveEligibleAgent(Co, Cat, Sub, null, new[] { blankCode }) == null,
                "4 blank agent code is not eligible");
        }

        private static void CrossCompanyAgentFallsThrough()
        {
            var crossAgentCompany = Ind(1, Cat, Sub, Item, "ITEM_OTHER_CO");
            crossAgentCompany.AgentCompanyId = 2;

            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                NoneGroups(),
                new[]
                {
                    crossAgentCompany,
                    Ind(2, Cat, Sub, null, "CAT_AGENT")
                });

            Expect(outcome.AssigneeCode == "CAT_AGENT",
                "5 agent whose employee company differs falls through to next level");
        }

        private static void AgentMappingWithWrongCompanyOrMissingAgentCompanyIgnored()
        {
            var wrongMappingCompany = Ind(1, Cat, Sub, null, "OTHER_MAPPING_CO");
            wrongMappingCompany.CompanyId = 2;
            var noAgentCompany = Ind(2, Cat, null, null, "UNKNOWN_CO");
            noAgentCompany.AgentCompanyId = null;

            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                new[] { Map(1, Co, Cat, null, null, 501) },
                new[] { wrongMappingCompany, noAgentCompany });

            Expect(outcome.AssigneeCode == null && outcome.SupportGroupId == 501,
                "5 wrong mapping company / unknown agent company ignored; group routing used");
        }

        private static void GroupItemThenCategoryThenParentWhenNoAgents()
        {
            var all = new[]
            {
                Map(1, Co, Cat, null, null, 501),
                Map(2, Co, Cat, Sub, null, 502),
                Map(3, Co, Cat, Sub, Item, 503)
            };

            var itemWin = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item, all, NoneIndividuals());
            Expect(itemWin.SupportGroupId == 503 && itemWin.AssigneeCode == null && itemWin.IsGroupQueue,
                "6 Item group beats Category and Parent group");

            var categoryWin = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, all, NoneIndividuals());
            Expect(categoryWin.SupportGroupId == 502, "6 Category group beats Parent group");

            var parentWin = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                new[] { Map(1, Co, Cat, null, null, 501) },
                NoneIndividuals());
            Expect(parentWin.SupportGroupId == 501 && parentWin.IsGroupQueue && parentWin.IsRoutable,
                "6 Parent group wins when Item and Category have none");

            var otherItem = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, 999, all, NoneIndividuals());
            Expect(otherItem.SupportGroupId == 502,
                "6 Item group for a different Item does not match; Category group used");
        }

        private static void InactiveOrWrongCompanyGroupIgnored()
        {
            var inactiveItem = Map(1, Co, Cat, Sub, Item, 503);
            inactiveItem.IsActive = false;
            var wrongCompanyCategory = Map(2, 2, Cat, Sub, null, 502);

            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                new[]
                {
                    inactiveItem,
                    wrongCompanyCategory,
                    Map(3, Co, Cat, null, null, 501)
                },
                NoneIndividuals());

            Expect(outcome.SupportGroupId == 501,
                "7 inactive and wrong-company group rows are ignored");

            var onlyBad = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item,
                new[] { inactiveItem, wrongCompanyCategory },
                NoneIndividuals());
            Expect(!onlyBad.IsRoutable, "7 only ineligible groups present fails closed");
        }

        private static void CategoryGroupIgnoresMismatchedParentCategoryId()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                new[]
                {
                    // SubCategory 200 belongs under parent 100 on the ticket,
                    // but mapping wrongly points at parent 999.
                    Map(1, Co, 999, Sub, null, 502),
                    Map(2, Co, Cat, null, null, 501)
                },
                NoneIndividuals());

            Expect(outcome.SupportGroupId == 501,
                "7b Category mapping with mismatched CategoryId does not win");
            Expect(outcome.IsGroupQueue, "7b falls through to matching Parent Category group");
        }

        private static void ItemGroupIgnoredWhenTicketHasNoItem()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                new[] { Map(1, Co, Cat, Sub, Item, 503) },
                NoneIndividuals());
            Expect(!outcome.IsRoutable && outcome.SupportGroupId == null,
                "7c Item-level group never matches a ticket without an Item");

            var agentOutcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                NoneGroups(),
                new[] { Ind(1, Cat, Sub, Item, "ITEM_AGENT") });
            Expect(!agentOutcome.IsRoutable && agentOutcome.AssigneeCode == null,
                "7c Item-level agent never matches a ticket without an Item");
        }

        private static void CompanyDefaultUsedOnlyAfterNoCategoryGroup()
        {
            var withCategoryGroup = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                new[] { Map(1, Co, Cat, Sub, null, 502) },
                NoneIndividuals(),
                900);
            Expect(withCategoryGroup.SupportGroupId == 502,
                "8 category group beats company default group");

            var noCategoryGroup = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                NoneGroups(),
                NoneIndividuals(),
                900);
            Expect(noCategoryGroup.SupportGroupId == 900
                && noCategoryGroup.AssigneeCode == null
                && noCategoryGroup.IsGroupQueue
                && noCategoryGroup.IsRoutable
                && noCategoryGroup.ConfigurationError == null,
                "8 company default group used when no category group matched");

            var zeroDefault = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, NoneGroups(), NoneIndividuals(), 0);
            var nullDefault = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, NoneGroups(), NoneIndividuals(), null);
            Expect(!zeroDefault.IsRoutable && !nullDefault.IsRoutable,
                "8 default group id of 0 or null is not a default");
        }

        private static void NoDestinationFailsClosed()
        {
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item, NoneGroups(), NoneIndividuals());

            Expect(!outcome.IsRoutable, "9 no destination is not routable");
            Expect(outcome.AssigneeCode == null && outcome.SupportGroupId == null,
                "9 no destination leaves assignee and group null");
            Expect(!string.IsNullOrWhiteSpace(outcome.ConfigurationError),
                "9 no destination carries a clear ConfigurationError");
            Expect(!outcome.IsGroupQueue, "9 fail-closed is not a group queue");

            var nullInputs = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, null, null);
            Expect(!nullInputs.IsRoutable && nullInputs.ConfigurationError != null,
                "9 null mapping collections fail closed");

            var badCompany = SupportGroupRules.ResolveDispatch(
                0, Cat, Sub, null,
                new[] { Map(1, 0, Cat, null, null, 501) },
                NoneIndividuals(),
                900);
            Expect(!badCompany.IsRoutable, "9 non-positive company id fails closed");

            var custom = DispatchOutcome.FailCreate("custom message");
            Expect(!custom.IsRoutable
                && custom.ConfigurationError == "custom message"
                && custom.AssigneeCode == null
                && custom.SupportGroupId == null,
                "9 FailCreate helper builds fail-closed outcome");
            Expect(!string.IsNullOrWhiteSpace(DispatchOutcome.FailCreate(null).ConfigurationError),
                "9 FailCreate supplies default message");
        }

        private static void RequesterBranchNotInSignatureOrRows()
        {
            var resolve = typeof(SupportGroupRules).GetMethod("ResolveDispatch");
            var names = resolve.GetParameters()
                .Select(p => p.Name.ToLowerInvariant())
                .ToList();
            Expect(!names.Any(n => n.Contains("branch")),
                "10 ResolveDispatch signature has no branch parameter");

            var expected = new[]
            {
                "companyid", "categoryid", "subcategoryid", "itemid",
                "groupmappings", "individualmappings", "companydefaultgroupid"
            };
            Expect(names.SequenceEqual(expected),
                "10 ResolveDispatch parameter list matches Phase E contract");

            Expect(typeof(GroupMappingRow).GetProperty("BranchId") == null
                && typeof(IndividualMappingRow).GetProperty("BranchId") == null
                && typeof(IndividualMappingRow).GetProperty("IsBranchDefault") == null,
                "10 mapping rows carry no BranchId / IsBranchDefault");

            Expect(typeof(SupportGroupRules).GetMethod("ResolveIndividual") == null,
                "10 branch-scoped ResolveIndividual removed");
        }

        private static void GroupWinLeavesAssigneeNullNotTeamLeader()
        {
            var outcome = SupportGroupRules.GroupWin(777);
            Expect(outcome.AssigneeCode == null, "11a group win assignee is null (not TL)");
            Expect(outcome.SupportGroupId == 777, "11a group win stores group id");
            Expect(outcome.IsGroupQueue, "11a group win is group queue");
            Expect(outcome.IsRoutable && outcome.ConfigurationError == null,
                "11a GroupWin sets IsRoutable and no error");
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

        private static void ConflictValidatorsAreCompanyScopedAndItemAware()
        {
            // Individual conflicts
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    true, Cat, Sub, new[] { Ind(1, Cat, Sub, null, "A") }) != null,
                "12a conflicting individual at Category level rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    false, Cat, null, new[] { Ind(2, Cat, null, null, "A") }) != null,
                "12a conflicting individual at Parent Category rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    true, Cat, Sub, new[] { Ind(3, Cat, null, null, "A") }) == null,
                "12a Parent individual does not conflict with Category shape");
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    true, Cat, Sub, new[] { Ind(4, Cat, Sub, Item, "A") }) == null,
                "12a Item individual does not conflict with Category shape");
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    false, Cat, Sub, new[] { Ind(5, Cat, Sub, Item, "A") }, Item) != null,
                "12a conflicting individual at Item level rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    false, Cat, Sub, new[] { Ind(6, Cat, Sub, null, "A") }, Item) == null,
                "12a Category individual does not conflict with Item shape");
            var inactiveInd = Ind(7, Cat, Sub, Item, "A");
            inactiveInd.IsActive = false;
            Expect(
                SupportGroupRules.ValidateNoConflictingIndividual(
                    false, Cat, Sub, new[] { inactiveInd }, Item) == null,
                "12a inactive individual never conflicts");

            // Group conflicts
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    true, Cat, Sub, new[] { Map(1, Co, Cat, Sub, null, 502) }) != null,
                "12b conflicting group at Category level rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    false, Cat, null, new[] { Map(2, Co, Cat, null, null, 501) }) != null,
                "12b conflicting group at Parent Category rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    false, Cat, Sub, new[] { Map(3, Co, Cat, Sub, Item, 503) }, Item) != null,
                "12b conflicting group at Item level rejected");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    true, Cat, Sub, new[] { Map(4, Co, Cat, Sub, Item, 503) }) == null,
                "12b Item group does not conflict with Category shape");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    false, Cat, Sub, new[] { Map(5, Co, Cat, Sub, null, 502) }, Item) == null,
                "12b Category group does not conflict with Item shape");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(
                    false, Cat, null, new[] { Map(6, Co, Cat, Sub, Item, 503) }) == null,
                "12b Item group does not conflict with Parent shape");
            Expect(
                SupportGroupRules.ValidateNoConflictingGroup(true, Cat, null, NoneGroups()) != null
                && SupportGroupRules.ValidateNoConflictingIndividual(true, Cat, null, NoneIndividuals()) != null,
                "12 Category-level validation requires SubCategoryId");
        }

        // ---------------------------------------------------------------
        // Membership / validation
        // ---------------------------------------------------------------

        private static void SecondActiveTeamLeaderRejected()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1)
            };
            var err = SupportGroupRules.ValidateOneActiveLeader(
                members, 9, "TL2", true, true);
            Expect(err != null, "13a second active Team Leader rejected");
        }

        private static void ActivateGroupWithoutActiveLeaderRejected()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "M1", false, true, "Active", 1)
            };
            var err = SupportGroupRules.ValidateActiveGroupHasLeader(members, 9, true);
            Expect(err != null, "13b activate group without active TL rejected");
        }

        private static void HrInactiveTeamLeaderCannotSatisfyActiveGroup()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Inactive", 1)
            };
            var err = SupportGroupRules.ValidateActiveGroupHasLeader(members, 9, true);
            Expect(err != null, "13c HR-inactive Team Leader cannot keep group active");
        }

        private static void InactiveMemberCannotBeAssignmentTarget()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Inactive", 1)
            };
            var ok = SupportGroupRules.IsActiveGroupMember(members, 9, "M2", 1);
            Expect(!ok, "13d inactive member cannot be assignment target");
        }

        private static void DeactivateBlockedWhileUnresolvedTicketsReferenceGroup()
        {
            var err = SupportGroupRules.ValidateDeactivateGroup(true);
            Expect(err != null, "13e deactivate blocked while unresolved tickets reference group");
            var ok = SupportGroupRules.ValidateDeactivateGroup(false);
            Expect(ok == null, "13e deactivate allowed when no unresolved tickets");
        }

        // ---------------------------------------------------------------
        // Claim / assign / reassign
        // ---------------------------------------------------------------

        private static void ActiveGroupMemberCanClaim()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, null),
                "14a active ordinary group member can claim");
            Expect(
                !SupportGroupRules.CanClaimAsTeamLeader(members, 9, "M2", 1, null),
                "14a ordinary member is not Team Leader (TL-specific predicate)");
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
                "14b active TL can claim (TL and group-member predicates)");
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
            Expect(ok, "14c active TL can assign active member");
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
                "14d ordinary Agent can assign to another active group member");
            Expect(
                SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "M2", 1, null),
                "14d ordinary Agent can assign unassigned ticket to self");
        }

        private static void TeamLeaderAndMemberMaySelfAssignViaClaim()
        {
            // R6: no automatic assignee on group win; manual Take ownership
            // (self-claim) for active TL and ordinary active members.
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null,
                new[] { Map(1, Co, Cat, Sub, null, 9) },
                NoneIndividuals());
            Expect(outcome.AssigneeCode == null && outcome.SupportGroupId == 9,
                "14e group win does not auto-assign");

            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "TL1", 1, null),
                "14e active TL may manually self-assign via claim");
            Expect(
                SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, null),
                "14e ordinary active member may manually self-assign via claim");
            Expect(
                SupportGroupRules.CanTeamLeaderAssignMember(members, 9, "TL1", "TL1", 1, null)
                && SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "M2", 1, null),
                "14e TL and member may assign the unassigned ticket to self");
        }

        private static void ActiveGroupMemberCanReassignAlreadyAssigned()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1),
                Member(9, "M3", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "M3", 1, "TL1"),
                "11 active member can reassign an already-assigned ticket to active member");
            Expect(
                SupportGroupRules.CanGroupMemberReassignMember(members, 9, "TL1", "M3", 1, "M2"),
                "11 active TL (as group member) can reassign an already-assigned ticket");
            Expect(
                SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "M2", 1, "TL1"),
                "11 active member can reassign an already-assigned ticket to self");
        }

        private static void ReassignHelperFalseWhenUnassigned()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "TL1", 1, null)
                && !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "TL1", 1, "")
                && !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "TL1", 1, "   "),
                "12 reassign helper false when ticket is unassigned");
            Expect(
                SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "TL1", 1, null),
                "12 unassigned path uses CanGroupMemberAssignMember instead");
            Expect(
                !SupportGroupRules.CanGroupMemberAssignMember(members, 9, "M2", "TL1", 1, "TL1"),
                "12 assign helper false once the ticket is assigned");
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(members, null, "M2", "TL1", 1, "TL1")
                && !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "", 1, "TL1"),
                "12 reassign helper false without group id or target");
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
                    members, 9, "OUTSIDER", "M2", 1, null)
                && !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "OUTSIDER", "M2", 1, "TL1"),
                "13 unauthorised employee cannot claim, assign or reassign");
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "M2", 1, "ALREADY")
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "TL1", 1, "ALREADY"),
                "13 already-assigned ticket blocks group claim/assign path");
        }

        private static void CrossCompanyAndCrossGroupAssignmentDenied()
        {
            var members = CrossMembers();
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "OTHERCO", 1, null)
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "OTHERCO", 1, null),
                "13 cross-company membership cannot claim or be assignment target");
            Expect(
                !SupportGroupRules.CanClaimAsGroupMember(members, 9, "G88", 1, null)
                && !SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "M2", "G88", 1, null),
                "13 cross-group member cannot claim or be assignment target");
        }

        private static void CrossCompanyAndCrossGroupReassignDenied()
        {
            var members = CrossMembers();
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "M2", "OTHERCO", 1, "TL1")
                && !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "OTHERCO", "M2", 1, "TL1"),
                "13 cross-company actor/target denied on reassign");
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "M2", "G88", 1, "TL1")
                && !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "G88", "M2", 1, "TL1"),
                "13 cross-group actor/target denied on reassign");
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "M2", "TL1", 2, "TL1"),
                "13 reassign denied when ticket company differs from membership company");
        }

        private static void GroupOwnedTargetMembershipOnEveryPath()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "A1", false, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1)
            };
            // Production ReassignTicket: SupportGroupId set ⇒ IsActiveGroupMember(target).
            Expect(
                !SupportGroupRules.IsActiveGroupMember(members, 9, "OUT", 1),
                "P1 assignee cannot assign group-owned ticket to non-member");
            Expect(
                SupportGroupRules.IsActiveGroupMember(members, 9, "M2", 1),
                "P1 assignee can assign group-owned ticket to active same-group member");
            Expect(
                SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "A1", 1, "A1"),
                "P1 peer group member reassign to member still allowed");
            Expect(
                !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "M2", "OUT", 1, "A1"),
                "P1 peer group member cannot reassign to non-member");
        }

        private static void GroupLessTargetMembershipNotRequired()
        {
            // Group-less: production skips IsActiveGroupMember when SupportGroupId is null.
            Expect(
                SupportGroupRules.AllowTakeOwnership(null, true, false),
                "P1 group-less mapped-agent claim still allowed");
        }

        private static void RequesterGroupMemberCanReassignOtherAgent()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "REQ1", false, true, "Active", 1),
                Member(9, "AGT1", false, true, "Active", 1),
                Member(9, "AGT2", false, true, "Active", 1)
            };
            Expect(
                SupportGroupRules.CanGroupMemberReassignMember(
                    members, 9, "REQ1", "AGT2", 1, "AGT1"),
                "P1 requester who is group member can reassign another agent's ticket");
        }

        private static void MappedNonMemberCannotClaimGroupOwned()
        {
            Expect(
                !SupportGroupRules.AllowTakeOwnership(9, true, false),
                "P1 mapped non-member cannot claim group-owned ticket");
            Expect(
                SupportGroupRules.AllowTakeOwnership(9, true, true),
                "P1 mapped agent who is also group member can claim");
            Expect(
                SupportGroupRules.AllowTakeOwnership(9, false, true),
                "P1 group member can claim without being mapped agent");
        }

        private static void PendingApprovalSelfAssignmentDenied()
        {
            const string pending = PendingApprovalAssignmentRules.PendingApprovalStatus;
            Expect(
                PendingApprovalAssignmentRules.DenyTakeOwnership(pending),
                "PA TakeOwnership self-claim denied while Pending Approval");
            Expect(
                !PendingApprovalAssignmentRules.DenyTakeOwnership("New"),
                "PA TakeOwnership allowed after approvals complete (New)");
            Expect(
                PendingApprovalAssignmentRules.DenySelfAssign(pending, "M2", "M2"),
                "PA ReassignTicket self-assignment denied while Pending Approval");
            Expect(
                !PendingApprovalAssignmentRules.DenySelfAssign(pending, "M2", "M3"),
                "PA peer assign while Pending Approval not blocked by self-assign rule");
            Expect(
                !PendingApprovalAssignmentRules.DenySelfAssign("New", "M2", "M2"),
                "PA self-assignment allowed after approvals complete");
        }

        private static void FirstAssignmentAuditTuplePreserved()
        {
            var createdOn = new DateTime(2026, 12, 1, 9, 0, 0);
            var claimedOn = new DateTime(2026, 12, 1, 10, 0, 0);
            var start = TicketTatRules.ResolveAssignmentStart(
                createdOn,
                false,
                new[]
                {
                    new TatAuditEvent
                    {
                        ActionType = TicketTatRules.ActionReassignment,
                        OldValue = TicketTatRules.UnassignedValue,
                        NewValue = "AGT1",
                        ActionedOn = claimedOn
                    }
                });
            Expect(
                start == claimedOn,
                "audit first assignment Unassigned→assignee sets assignment-start TAT");
        }

        private static void SubsequentReassignmentDoesNotResetAssignmentStart()
        {
            var createdOn = new DateTime(2026, 12, 1, 9, 0, 0);
            var first = new DateTime(2026, 12, 1, 10, 0, 0);
            var second = new DateTime(2026, 12, 1, 12, 0, 0);
            var start = TicketTatRules.ResolveAssignmentStart(
                createdOn,
                false,
                new[]
                {
                    new TatAuditEvent
                    {
                        ActionType = TicketTatRules.ActionReassignment,
                        OldValue = TicketTatRules.UnassignedValue,
                        NewValue = "AGT1",
                        ActionedOn = first
                    },
                    new TatAuditEvent
                    {
                        ActionType = TicketTatRules.ActionReassignment,
                        OldValue = "AGT1",
                        NewValue = "AGT2",
                        ActionedOn = second
                    }
                });
            Expect(
                start == first,
                "subsequent reassignment does not reset assignment-start TAT");
        }

        private static void ReopenOwnershipEligibilityAndFallback()
        {
            Expect(
                ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Active", 1, 1, 9, true, false),
                "P3 eligible previous assignee retained");
            Expect(
                !ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Inactive", 1, 1, 9, true, false),
                "P3 inactive assignee ineligible");
            Expect(
                !ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Active", 2, 1, 9, true, false),
                "P3 transferred-company assignee ineligible");
            Expect(
                !ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Active", 1, 1, 9, false, false),
                "P3 removed group member ineligible on group-owned ticket");
            Expect(
                ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Active", 1, 1, null, false, true),
                "P3 group-less active same-company ITSM_Agent eligible without membership");
            Expect(
                !ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    "AGT1", "Active", 1, 1, null, false, false),
                "P3 group-less reopen does not retain assignee after ITSM_Agent revoked");

            Expect(
                ReopenOwnershipRules.Resolve(true, 9, null)
                    == ReopenOwnershipRules.Outcome.RetainAssignee,
                "P3 retain when eligible");
            Expect(
                ReopenOwnershipRules.Resolve(false, 9, null)
                    == ReopenOwnershipRules.Outcome.ClearToExistingSupportGroup,
                "P3 ineligible group-owned clears to existing support group");
            Expect(
                ReopenOwnershipRules.Resolve(false, null, 55)
                    == ReopenOwnershipRules.Outcome.MoveToCompanyDefaultGroup,
                "P3 ineligible group-less moves to company default");
            Expect(
                ReopenOwnershipRules.Resolve(false, null, null)
                    == ReopenOwnershipRules.Outcome.FailClosedNoCompanyDefault,
                "P3 unavailable company-default fails closed");
            Expect(
                ReopenOwnershipRules.Resolve(false, null, 0)
                    == ReopenOwnershipRules.Outcome.FailClosedNoCompanyDefault,
                "P3 non-positive company-default id fails closed");
        }

        private static void ActiveAgentLookupCompanyScoped()
        {
            Expect(
                !ActiveAgentLookupRules.IncludeEmployee(0, 1, "Active"),
                "P2 invalid tenant returns no agents");
            Expect(
                !ActiveAgentLookupRules.IncludeEmployee(1, 2, "Active"),
                "P2 other-company employee excluded");
            Expect(
                !ActiveAgentLookupRules.IncludeEmployee(1, null, "Active"),
                "P2 null-company employee excluded");
            Expect(
                !ActiveAgentLookupRules.IncludeEmployee(1, 1, "Inactive"),
                "P2 inactive employee excluded");
            Expect(
                ActiveAgentLookupRules.IncludeEmployee(1, 1, "Active"),
                "P2 same-company active employee included");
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
                "14 assignment alone does not invent In Progress; R6 final-approval status rules unchanged");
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
                && !SupportGroupRules.CanClaimAsGroupMember(members, 9, "ITSM_Manager", 1, null)
                && !SupportGroupRules.CanGroupMemberReassignMember(members, 9, "ITSMAdmin", "TL1", 1, "TL1"),
                "15 Admin/Manager role alone does not grant group claim (permission gap documented)");
        }

        // ---------------------------------------------------------------
        // Helpers
        // ---------------------------------------------------------------

        private static List<GroupMemberRow> CrossMembers()
        {
            return new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", 1),
                Member(9, "M2", false, true, "Active", 1),
                Member(9, "OTHERCO", false, true, "Active", 2),
                Member(88, "G88", false, true, "Active", 1)
            };
        }

        private static GroupMappingRow Map(
            int id, int companyId, int categoryId, int? subCategoryId, int? itemId, int groupId)
        {
            return new GroupMappingRow
            {
                Id = id,
                CompanyId = companyId,
                CategoryId = categoryId,
                SubCategoryId = subCategoryId,
                ItemId = itemId,
                SupportGroupId = groupId,
                IsActive = true
            };
        }

        /// <summary>
        /// Eligible-by-default agent mapping in company Co (Active, same company).
        /// Tests mutate the row to make it ineligible.
        /// </summary>
        private static IndividualMappingRow Ind(
            int id, int? categoryId, int? subCategoryId, int? itemId, string agent)
        {
            return new IndividualMappingRow
            {
                Id = id,
                CompanyId = Co,
                CategoryId = categoryId,
                SubCategoryId = subCategoryId,
                ItemId = itemId,
                SupportAgentCode = agent,
                AgentCompanyId = Co,
                AgentStatus = "Active",
                IsActive = true,
                // Decision A: eligible-by-default for existing Phase E tests.
                AgentHoldsItsmAgentRole = true
            };
        }

        private static GroupMappingRow[] NoneGroups()
        {
            return new GroupMappingRow[0];
        }

        private static IndividualMappingRow[] NoneIndividuals()
        {
            return new IndividualMappingRow[0];
        }

        private static GroupMemberRow Member(
            int groupId, string code, bool isTl, bool isActive, string status, int companyId)
        {
            return MemberOfGroup(groupId, code, isTl, isActive, status, companyId, true, companyId);
        }

        private static GroupMemberRow MemberOfGroup(
            int groupId,
            string code,
            bool isTl,
            bool isActive,
            string status,
            int companyId,
            bool groupIsActive,
            int? groupCompanyId)
        {
            return new GroupMemberRow
            {
                SupportGroupId = groupId,
                EmployeeCode = code,
                IsTeamLeader = isTl,
                IsActive = isActive,
                EmployeeStatus = status,
                EmployeeCompanyId = companyId,
                GroupIsActive = groupIsActive,
                GroupCompanyId = groupCompanyId
            };
        }

        private static EmployeeAuthRow Employee(string code, string status, int? companyId)
        {
            return new EmployeeAuthRow { EmployeeCode = code, EmployeeStatus = status, CompanyId = companyId };
        }

        // ------------------------------------------------------------------
        // G-01 / G-02: the predicates TicketUpdateService.TakeOwnership and
        // ReassignTicket call (EF-backed behaviour is proven separately in
        // tests/ITSM.AuthorizationIntegrationTests).
        // ------------------------------------------------------------------

        private static void GroupMustBeActiveAndOwnedByTicketCompany()
        {
            var inactiveGroup = new List<GroupMemberRow> { MemberOfGroup(9, "M1", false, true, "Active", Co, false, Co) };
            var foreignGroup = new List<GroupMemberRow> { MemberOfGroup(9, "M1", false, true, "Active", Co, true, 2) };
            var unknownGroup = new List<GroupMemberRow> { MemberOfGroup(9, "M1", false, true, "Active", Co, true, null) };
            var tlInactiveGroup = new List<GroupMemberRow> { MemberOfGroup(9, "TL", true, true, "Active", Co, false, Co) };

            Expect(!SupportGroupRules.IsActiveGroupMember(inactiveGroup, 9, "M1", Co),
                "G-1 member of an INACTIVE group is not an active group member");
            Expect(!SupportGroupRules.IsActiveGroupMember(foreignGroup, 9, "M1", Co),
                "G-2 member of a group owned by ANOTHER company is not an active group member");
            Expect(!SupportGroupRules.IsActiveGroupMember(unknownGroup, 9, "M1", Co),
                "G-3 group with unknown company fails closed");
            Expect(!SupportGroupRules.IsActiveTeamLeader(tlInactiveGroup, 9, "TL", Co),
                "G-4 team leader of an inactive group is not an active team leader");
            Expect(!SupportGroupRules.CanClaimAsGroupMember(foreignGroup, 9, "M1", Co, null)
                    && !SupportGroupRules.CanGroupMemberAssignMember(inactiveGroup, 9, "M1", "M1", Co, null),
                "G-5 claim/assign helpers inherit the group checks");
        }

        private static void EmployeeCodesNormalizedConsistently()
        {
            var members = new List<GroupMemberRow> { Member(9, "M1", false, true, "Active", Co) };
            Expect(SupportGroupRules.IsActiveGroupMember(members, 9, "  m1 ", Co),
                "G-6 padded / different-case code matches the same member");
            Expect(SupportGroupRules.NormalizeEmployeeCode("  M1 ") == "M1"
                    && SupportGroupRules.NormalizeEmployeeCode("   ") == null
                    && SupportGroupRules.NormalizeEmployeeCode(null) == null,
                "G-7 NormalizeEmployeeCode trims and maps blank to null");
            Expect(SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Active", Co), " m1", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Active", Co), "M2", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Inactive", Co), "M1", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Active", 2), "M1", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Active", null), "M1", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(null, "M1", Co)
                    && !SupportGroupRules.IsActiveEmployeeOfCompany(Employee("M1", "Active", Co), "M1", 0),
                "G-8 IsActiveEmployeeOfCompany: same code, Active, same company; everything else fails closed");
        }

        private static void TakeOwnershipPredicate()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "M1", false, true, "Active", Co),
                Member(9, "OFF", false, false, "Active", Co)
            };
            var m1 = Employee("M1", "Active", Co);

            Expect(SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "M1", m1, false, false),
                "G-9 active member of the ticket's group may claim");
            Expect(!SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "MAP", Employee("MAP", "Active", Co), true, true),
                "G-10 mapped agent who is not a member cannot claim a group-owned ticket");
            Expect(!SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "OFF", Employee("OFF", "Active", Co), false, false),
                "G-11 inactive membership cannot claim");
            Expect(!SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "M1", Employee("M1", "Inactive", Co), false, false),
                "G-12 inactive employee cannot claim even with an active membership row");
            Expect(!SupportGroupRules.CanTakeOwnership(members, 9, Co, "X1", "M1", m1, false, false),
                "G-13 an assigned ticket cannot be claimed");
            Expect(SupportGroupRules.CanTakeOwnership(null, null, Co, null, "MAP", Employee("MAP", "Active", Co), true, true)
                    && !SupportGroupRules.CanTakeOwnership(null, null, Co, null, "MAP", Employee("MAP", "Active", Co), true, false)
                    && !SupportGroupRules.CanTakeOwnership(null, null, Co, null, "N1", Employee("N1", "Active", Co), false, true),
                "G-14 group-less: mapped ITSM Agent may claim; mapped non-agent or unmapped employee may not");
            Expect(!SupportGroupRules.CanTakeOwnership(members, 9, 0, null, "M1", m1, false, false)
                    && !SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "M1", null, false, false)
                    && !SupportGroupRules.CanTakeOwnership(members, 9, Co, null, null, m1, false, false),
                "G-15 missing company, employee row or actor code fails closed");
        }

        private static void ReassignPredicates()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "M1", false, true, "Active", Co),
                Member(9, "M2", false, true, "Active", Co),
                Member(9, "OFF", false, false, "Active", Co)
            };
            var m1 = Employee("M1", "Active", Co);

            Expect(SupportGroupRules.ResolveReassignActorPath(members, 9, Co, null, "M1", m1) == ReassignActorPath.GroupAssign
                    && SupportGroupRules.ResolveReassignActorPath(members, 9, Co, "M2", "M1", m1) == ReassignActorPath.GroupReassign
                    && SupportGroupRules.ResolveReassignActorPath(members, 9, Co, " m1 ", "M1", m1) == ReassignActorPath.CurrentAssignee,
                "G-16 actor path: group assign, group hand-off, current assignee");
            Expect(SupportGroupRules.ResolveReassignActorPath(members, 9, Co, null, "N1", Employee("N1", "Active", Co)) == ReassignActorPath.Denied
                    && SupportGroupRules.ResolveReassignActorPath(members, 9, Co, "M2", "OFF", Employee("OFF", "Active", Co)) == ReassignActorPath.Denied,
                "G-17 non-member and inactive-membership actors are denied");
            Expect(SupportGroupRules.ResolveReassignActorPath(members, 9, Co, "M1", "M1", Employee("M1", "Inactive", Co)) == ReassignActorPath.Denied
                    && SupportGroupRules.ResolveReassignActorPath(null, null, Co, "A1", "A1", Employee("A1", "Active", 2)) == ReassignActorPath.Denied
                    && SupportGroupRules.ResolveReassignActorPath(null, null, Co, "A1", "A1", null) == ReassignActorPath.Denied,
                "G-18 inactive, cross-company or unknown actor is denied even as the current assignee");
            Expect(SupportGroupRules.ResolveReassignActorPath(null, null, Co, "A1", "A1", Employee("A1", "Active", Co)) == ReassignActorPath.CurrentAssignee
                    && SupportGroupRules.ResolveReassignActorPath(null, null, Co, null, "A1", Employee("A1", "Active", Co)) == ReassignActorPath.Denied,
                "G-19 group-less: only the current assignee may reassign");

            Expect(SupportGroupRules.CheckReassignTarget(members, 9, Co, "M2", Employee("M2", "Active", Co), false) == ReassignTargetCheck.Eligible
                    && SupportGroupRules.CheckReassignTarget(null, null, Co, "AGT", Employee("AGT", "Active", Co), true) == ReassignTargetCheck.Eligible,
                "G-20 eligible target: group member (group ticket) or ITSM Agent (group-less)");
            Expect(SupportGroupRules.CheckReassignTarget(members, 9, Co, "M2", Employee("M2", "Inactive", Co), false) == ReassignTargetCheck.NotActive
                    && SupportGroupRules.CheckReassignTarget(members, 9, Co, "M2", null, false) == ReassignTargetCheck.NotActive
                    && SupportGroupRules.CheckReassignTarget(members, 9, Co, "M2", Employee("M3", "Active", Co), false) == ReassignTargetCheck.NotActive,
                "G-21 inactive, unknown or mismatched target row is NotActive");
            Expect(SupportGroupRules.CheckReassignTarget(null, null, Co, "X1", Employee("X1", "Active", 2), true) == ReassignTargetCheck.OtherCompany
                    && SupportGroupRules.CheckReassignTarget(null, null, Co, "X1", Employee("X1", "Active", null), true) == ReassignTargetCheck.OtherCompany,
                "G-22 cross-company or unknown-company target is OtherCompany");
            Expect(SupportGroupRules.CheckReassignTarget(members, 9, Co, "N1", Employee("N1", "Active", Co), false) == ReassignTargetCheck.NotGroupMember
                    && SupportGroupRules.CheckReassignTarget(members, 9, Co, "OFF", Employee("OFF", "Active", Co), false) == ReassignTargetCheck.NotGroupMember,
                "G-23 target outside the ticket's group (or inactive membership) is NotGroupMember");
            Expect(SupportGroupRules.CheckReassignTarget(null, null, Co, "N1", Employee("N1", "Active", Co), false) == ReassignTargetCheck.NotItsmAgent,
                "G-24 group-less Active non-agent target is NotItsmAgent");
        }

        private static void DecisionAAgentPathAssignmentEligibility()
        {
            Expect(ItsmAgentEligibilityRules.RoleKeyGrantsAgentAssignment(ItsmAgentEligibilityRules.AgentRoleKey)
                    && !ItsmAgentEligibilityRules.RoleKeyGrantsAgentAssignment("ITSMAdmin")
                    && !ItsmAgentEligibilityRules.RoleKeyGrantsAgentAssignment("ITSM_Manager")
                    && !ItsmAgentEligibilityRules.RoleKeyGrantsAgentAssignment(null),
                "DA-1 RoleKey ITSM_Agent grants assignment; ITSMAdmin alone and others fail closed");

            var agent = Employee("AGT1", "Active", Co);
            Expect(ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(agent, "AGT1", Co, true),
                "DA-2 active same-company ITSM_Agent can claim and receive agent-path assignments");
            Expect(!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(agent, "AGT1", Co, false),
                "DA-3 Active employee without ITSM_Agent cannot receive agent-path assignment");
            Expect(!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    Employee("ADM1", "Active", Co), "ADM1", Co, false),
                "DA-3b ITSMAdmin alone cannot claim, receive, or be selected for agent-path assignment");
            Expect(ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    Employee("BOTH", "Active", Co), "BOTH", Co, true),
                "DA-3c employee holding both roles qualifies through ITSM_Agent");
            Expect(!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    Employee("X1", "Active", 2), "X1", Co, true),
                "DA-4 cross-company employee cannot receive an assignment");
            Expect(!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    Employee("INA", "Inactive", Co), "INA", Co, true),
                "DA-5 inactive employee cannot receive an assignment");
            Expect(!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(null, "AGT1", Co, true),
                "DA-5b role presence alone is insufficient without an Active same-company employee row");
            Expect(SupportGroupRules.CheckReassignTarget(
                        null, null, Co, "ADM1", Employee("ADM1", "Active", Co), false)
                    == ReassignTargetCheck.NotItsmAgent
                    && SupportGroupRules.CanTakeOwnership(
                        null, null, Co, null, "ADM1", Employee("ADM1", "Active", Co), true, false) == false,
                "DA-5c ITSMAdmin alone rejected by claim and reassignment agent-path gates");
        }

        private static void DecisionAIneligibleAgentMappingFailsClosed()
        {
            var ineligible = Ind(1, Cat, null, null, "NONAGENT");
            ineligible.AgentHoldsItsmAgentRole = false;
            var groups = new[] { Map(10, Co, Cat, null, null, 55) };
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, groups, new[] { ineligible }, null);
            Expect(outcome.IsRoutable
                    && outcome.SupportGroupId == 55
                    && string.IsNullOrWhiteSpace(outcome.AssigneeCode),
                "DA-6 ineligible item/parent agent falls through to eligible group (fail closed on agent win)");

            var onlyBad = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, null, NoneGroups(), new[] { ineligible }, null);
            Expect(!onlyBad.IsRoutable
                    && onlyBad.ConfigurationError == SupportGroupRules.NoDestinationMessage,
                "DA-7 automatic mapping to ineligible employee fails closed when no group fallback");
        }

        private static void DecisionAPhaseEPrecedenceUnchanged()
        {
            var itemAgent = Ind(1, Cat, Sub, Item, "ITEM");
            var parentGroup = Map(20, Co, Cat, null, null, 77);
            var outcome = SupportGroupRules.ResolveDispatch(
                Co, Cat, Sub, Item, new[] { parentGroup }, new[] { itemAgent }, null);
            Expect(outcome.IsRoutable
                    && outcome.AssigneeCode == "ITEM"
                    && !outcome.SupportGroupId.HasValue,
                "DA-15 Phase E precedence: eligible Item agent still beats Parent group");
        }

        private static void DecisionBAssignedDiscoveryWithoutQueueView()
        {
            Expect(TicketListAccessRules.AllowMyAssignedQueueTab(),
                "DB-6 My Queue allows the actor's own assigned tickets without Queue.View");
            Expect(TicketListAccessRules.AllowMyAssignedQueueForActor("AGT1", null)
                    && TicketListAccessRules.AllowMyAssignedQueueForActor("AGT1", "AGT1")
                    && TicketListAccessRules.AllowMyAssignedQueueForActor("AGT1", " agt1 "),
                "DB-6b My Queue accepts blank or self assignee for the authenticated actor");
            Expect(!TicketListAccessRules.AllowMyAssignedQueueForActor("AGT1", "OTHER")
                    && !TicketListAccessRules.AllowMyAssignedQueueForActor(null, "AGT1")
                    && !TicketListAccessRules.AllowMyAssignedQueueForActor(" ", "AGT1"),
                "DB-7 My Queue cannot be used to retrieve another employee's tickets");
            Expect(!TicketListAccessRules.AllowAllOpenQueueTab(false),
                "DB-8 All Open remains protected by ITSM.Queue.View");
            Expect(TicketListAccessRules.AllowAllOpenQueueTab(true),
                "DB-8b Queue.View still opens All Open");
            // Detail authorization for assignee / requester / pending approver
            // (AttachmentAccessRules mirrors the relationship gates; company
            // isolation for detail is enforced in ItsmTicketAccess.CanViewTicket).
            Expect(AttachmentAccessRules.IsRequesterOrAssignee("AGT1", "REQ1", "AGT1"),
                "DB-9 assignee can open their own assigned ticket (relationship gate)");
            Expect(!AttachmentAccessRules.IsRequesterOrAssignee("OTHER", "REQ1", "AGT1"),
                "DB-7b other agent is not the assignee relationship");
            Expect(AttachmentAccessRules.IsRequesterOrAssignee("REQ1", "REQ1", "AGT1"),
                "DB-11 requester visibility relationship unchanged");
            Expect(AttachmentAccessRules.AllowsTicketView("APR1", "REQ1", "AGT1", true, false, Co, Co),
                "DB-11b pending approver visibility relationship unchanged");
        }

        private static void DecisionBGroupLeadAuthorityUnchanged()
        {
            var members = new List<GroupMemberRow>
            {
                Member(9, "TL1", true, true, "Active", Co),
                Member(9, "M2", false, true, "Active", Co)
            };
            Expect(SupportGroupRules.CanTakeOwnership(members, 9, Co, null, "TL1", Employee("TL1", "Active", Co), false, false),
                "DB-12 Group Lead can still claim an eligible group-routed ticket");
            Expect(!SupportGroupRules.CanTakeOwnership(null, null, Co, "AGT1", "TL1", Employee("TL1", "Active", Co), false, true),
                "DB-13 Group Lead cannot claim an agent-routed assigned ticket");
            Expect(SupportGroupRules.CanGroupMemberAssignMember(
                    members, 9, "TL1", "M2", Co, null),
                "DB-14 IR26120030-style group assignment to a member still works");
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
