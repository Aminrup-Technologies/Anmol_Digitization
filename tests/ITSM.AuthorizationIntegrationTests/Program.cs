// When: 2026-12-07
// What: G-01 / G-02 EF6 service-level authorization tests. Each case calls the
//       real TicketUpdateService.TakeOwnership or ReassignTicket against a
//       disposable LocalDB database and checks the result, the ticket row
//       (assignee, status, RowVersion), the audit log and the notification
//       queue.
// Why:  The claim and reassignment denials were never executed through the
//       production EF6 path; pure-rule tests cannot show that the service
//       loads the right rows and calls the shared predicates.
//       Exit 2 = BLOCKED (no LocalDB).
// Style mirrors other ITSM console test projects under tests/.

using System;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.AuthorizationIntegrationTests
{
    internal static class Program
    {
        private const string AccessDenied = "Ticket not found or access denied.";
        private const string InactiveClaimant = "Only an active employee can take a ticket.";
        private const string TargetNotActive = "Target assignee is not an active user.";
        private const string TargetNotMember = "Target must be an active member of the support group.";
        private const string TargetNotItsmAgent = "Target must be an eligible ITSM Agent.";

        private static int _passes;
        private static int _failures;
        private static int _ticketSeq;

        private static int Main()
        {
            var blocked = AuthDb.GuardFailure() ?? AuthDb.ProbeLocalDb();
            if (blocked != null)
            {
                Console.WriteLine("BLOCKED " + blocked);
                return 2;
            }

            AuthDb.DropDatabase();
            try
            {
                AuthDb.CreateSchema();
                AuthDb.Seed();

                // G-01 claim (TakeOwnership)
                Run(ClaimByActiveGroupMember);
                Run(ClaimNormalizesActorCode);
                Run(ClaimByNonMemberDenied);
                Run(ClaimByMappedAgentOnGroupTicketDenied);
                Run(ClaimOnInactiveGroupDenied);
                Run(ClaimOnCrossCompanyGroupDenied);
                Run(ClaimByInactiveMembershipOrEmployeeDenied);
                Run(ClaimByOtherCompanyOrBlankActorDenied);
                Run(ClaimGroupLessKeepsMappedAgentPath);
                Run(ClaimPendingApprovalDenied);

                // G-02 reassignment (ReassignTicket)
                Run(ReassignEligibleActorToEligibleTarget);
                Run(ReassignHandOffAssignedGroupTicket);
                Run(ReassignNormalizesTargetCode);
                Run(ReassignByIneligibleActorDenied);
                Run(ReassignByInactiveOrOtherCompanyActorDenied);
                Run(ReassignToInactiveTargetDenied);
                Run(ReassignToCrossCompanyTargetDenied);
                Run(ReassignToTargetOutsideGroupDenied);
                Run(ReassignGroupLessKeepsAssigneePath);
                Run(ReassignPendingApprovalRules);

                // Gate 1 FreeBuff — ITSM_Agent-only agent path + My Queue / picker
                Run(Gate1AdminAloneDeniedOnAgentPath);
                Run(Gate1BothRolesQualifiesThroughAgent);
                Run(Gate1GetActiveAgentsReturnsOnlyItsmAgents);
                Run(Gate1GetAgentQueueActorScoped);
                Run(Gate1CompanyScopedRoleLookup);
                Run(Gate1GetAgentQueueActorCodeTrustBoundary);
                Run(Gate1ReopenClearsRevokedItsmAgent);
            }
            catch (Exception ex)
            {
                Expect(false, "AUTH-SETUP threw " + ex.GetType().FullName + ": " + ex.Message);
            }
            finally
            {
                AuthDb.DropDatabase();
            }

            Console.WriteLine(_passes + " passed, " + _failures + " failed.");
            if (_failures == 0)
            {
                Console.WriteLine("All ITSM authorization integration tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM authorization integration test(s) failed.");
            return 1;
        }

        // ------------------------------------------------------------------
        // G-01: TakeOwnership
        // ------------------------------------------------------------------

        private static void ClaimByActiveGroupMember()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            var result = Claim(ticketId, AuthDb.Member1);

            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member1
                && Status(ticketId) == AuthDb.StatusNew
                && SingleAudit(ticketId, "Unassigned", AuthDb.Member1, "Accepted", AuthDb.Member1)
                && Notifications(ticketId, AuthDb.Member1) == 1
                && Notifications() == 1,
                "A-1 active member of the ticket's active same-company group claims: assignee, one audit, one notification");
        }

        private static void ClaimNormalizesActorCode()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            var result = Claim(ticketId, "  ag_m2 ");

            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member2
                && SingleAudit(ticketId, "Unassigned", AuthDb.Member2, "Accepted", "ag_m2"),
                "A-2 padded lower-case actor code is normalized; assignee stored as the canonical employee code");
        }

        private static void ClaimByNonMemberDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.NonMember), AccessDenied,
                "A-3 same-company active NON-member claim is rejected");
        }

        private static void ClaimByMappedAgentOnGroupTicketDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.MappedAgent), AccessDenied,
                "A-4 mapped agent who is not a member cannot claim a group-owned ticket");
        }

        private static void ClaimOnInactiveGroupDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupInactive, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.InactiveGroupMember), AccessDenied,
                "A-5 active member of an INACTIVE group cannot claim");
        }

        private static void ClaimOnCrossCompanyGroupDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupOfB, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.ForeignGroupMember), AccessDenied,
                "A-6 company-A employee in a group owned by company B cannot claim a company-A ticket");
        }

        private static void ClaimByInactiveMembershipOrEmployeeDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.InactiveMembership), AccessDenied,
                "A-7a inactive membership cannot claim");
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.InactiveEmployee), InactiveClaimant,
                "A-7b inactive employee with an active membership row cannot claim");
        }

        private static void ClaimByOtherCompanyOrBlankActorDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.OtherCompanyEmployee), AccessDenied,
                "A-8a company-B employee (listed in the company-A group) cannot claim a company-A ticket");
            ExpectDenied(ticketId, () => Claim(ticketId, "   "), AccessDenied,
                "A-8b blank actor code fails closed");
            ExpectDenied(ticketId, () => Claim(ticketId, "NO_SUCH_EMP"), AccessDenied,
                "A-8c unknown actor code fails closed");
        }

        private static void ClaimGroupLessKeepsMappedAgentPath()
        {
            var denied = Ticket(AuthDb.StatusNew, null, null);
            ExpectDenied(denied, () => Claim(denied, AuthDb.NonMember), AccessDenied,
                "A-9a group-less ticket: an unmapped employee cannot claim");

            var ticketId = Ticket(AuthDb.StatusNew, null, null);
            var result = Claim(ticketId, AuthDb.MappedAgent);
            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.MappedAgent
                && SingleAudit(ticketId, "Unassigned", AuthDb.MappedAgent, "Accepted", AuthDb.MappedAgent)
                && Notifications(ticketId, AuthDb.MappedAgent) == 1,
                "A-9b group-less ticket: the mapped agent still claims (behaviour preserved)");
        }

        private static void ClaimPendingApprovalDenied()
        {
            var ticketId = Ticket(AuthDb.StatusPendingApproval, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Claim(ticketId, AuthDb.Member1),
                PendingApprovalAssignmentRules.SelfAssignDeniedMessage,
                "A-10 Pending Approval: an eligible member still cannot claim (self-assign)");
        }

        // ------------------------------------------------------------------
        // G-02: ReassignTicket
        // ------------------------------------------------------------------

        private static void ReassignEligibleActorToEligibleTarget()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            var result = Reassign(ticketId, AuthDb.Member2, AuthDb.Member1, null);

            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member2
                && Status(ticketId) == AuthDb.StatusNew
                && SingleAudit(ticketId, "Unassigned", AuthDb.Member2, "GroupAssign", AuthDb.Member1)
                && Notifications(ticketId, AuthDb.Member2) == 1
                && Notifications() == 1,
                "B-1 active group member assigns an unassigned group ticket to an active member: one audit, one notification");
        }

        private static void ReassignHandOffAssignedGroupTicket()
        {
            var ticketId = Ticket(AuthDb.StatusInProgress, AuthDb.GroupA, AuthDb.Member2);
            var result = Reassign(ticketId, AuthDb.Member3, AuthDb.Member1, "Shift hand-off");

            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member3
                && SingleAudit(ticketId, AuthDb.Member2, AuthDb.Member3, "Shift hand-off", AuthDb.Member1)
                && Notifications(ticketId, AuthDb.Member3) == 1,
                "B-2 non-assignee active member hands off an assigned group ticket with a reason");
        }

        private static void ReassignNormalizesTargetCode()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            var result = Reassign(ticketId, " ag_m3  ", " AG_M1 ", null);

            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member3
                && SingleAudit(ticketId, "Unassigned", AuthDb.Member3, "GroupAssign", AuthDb.Member1),
                "B-3 padded / lower-case actor and target codes are normalized; canonical target code stored");
        }

        private static void ReassignByIneligibleActorDenied()
        {
            var unassigned = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(unassigned, () => Reassign(unassigned, AuthDb.Member2, AuthDb.NonMember, null), AccessDenied,
                "B-4a same-company NON-member cannot assign a group ticket");
            ExpectDenied(unassigned, () => Reassign(unassigned, AuthDb.Member2, AuthDb.InactiveMembership, null), AccessDenied,
                "B-4b inactive membership cannot assign a group ticket");
            ExpectDenied(unassigned, () => Reassign(unassigned, AuthDb.Member2, AuthDb.MappedAgent, null), AccessDenied,
                "B-4c mapped agent (non-member) cannot assign a group ticket");

            var assigned = Ticket(AuthDb.StatusInProgress, AuthDb.GroupA, AuthDb.Member2);
            ExpectDenied(assigned, () => Reassign(assigned, AuthDb.Member3, AuthDb.NonMember, "Taking over"), AccessDenied,
                "B-4d NON-member cannot hand off an assigned group ticket");

            var inactiveGroup = Ticket(AuthDb.StatusNew, AuthDb.GroupInactive, null);
            ExpectDenied(inactiveGroup, () => Reassign(inactiveGroup, AuthDb.InactiveGroupMember, AuthDb.InactiveGroupMember, null), AccessDenied,
                "B-4e member of an INACTIVE group cannot assign its ticket");

            var foreignGroup = Ticket(AuthDb.StatusNew, AuthDb.GroupOfB, null);
            ExpectDenied(foreignGroup, () => Reassign(foreignGroup, AuthDb.ForeignGroupMember, AuthDb.ForeignGroupMember, null), AccessDenied,
                "B-4f member of a group owned by ANOTHER company cannot assign the ticket");
        }

        private static void ReassignByInactiveOrOtherCompanyActorDenied()
        {
            var inactiveAssignee = Ticket(AuthDb.StatusInProgress, null, AuthDb.InactiveEmployee);
            ExpectDenied(inactiveAssignee, () => Reassign(inactiveAssignee, AuthDb.NonMember, AuthDb.InactiveEmployee, "Leaving"), AccessDenied,
                "B-5a INACTIVE current assignee can no longer reassign (actor eligibility)");

            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.Member2, AuthDb.OtherCompanyEmployee, null), AccessDenied,
                "B-5b company-B actor (listed in the company-A group) cannot assign a company-A ticket");
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.Member2, "  ", null), AccessDenied,
                "B-5c blank actor code fails closed");
        }

        private static void ReassignToInactiveTargetDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.InactiveEmployee, AuthDb.Member1, null), TargetNotActive,
                "B-6a INACTIVE employee (with an active membership row) is rejected as target");
            ExpectDenied(ticketId, () => Reassign(ticketId, "NO_SUCH_EMP", AuthDb.Member1, null), TargetNotActive,
                "B-6b unknown target code is rejected");
        }

        private static void ReassignToCrossCompanyTargetDenied()
        {
            var groupTicket = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(groupTicket, () => Reassign(groupTicket, AuthDb.OtherCompanyEmployee, AuthDb.Member1, null), AccessDenied,
                "B-7a company-B employee is rejected as target even with a company-A group membership row");

            var groupLess = Ticket(AuthDb.StatusInProgress, null, AuthDb.NonMember);
            ExpectDenied(groupLess, () => Reassign(groupLess, AuthDb.OtherCompanyEmployee, AuthDb.NonMember, "Escalate"), AccessDenied,
                "B-7b group-less ticket: company-B target is rejected");
        }

        private static void ReassignToTargetOutsideGroupDenied()
        {
            var ticketId = Ticket(AuthDb.StatusNew, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.NonMember, AuthDb.Member1, null), TargetNotMember,
                "B-8a same-company active NON-member target is rejected");
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.InactiveMembership, AuthDb.Member1, null), TargetNotMember,
                "B-8b target with an inactive membership is rejected");
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.InactiveGroupMember, AuthDb.Member1, null), TargetNotMember,
                "B-8c member of a different (inactive) group is rejected");

            var foreignGroup = Ticket(AuthDb.StatusInProgress, AuthDb.GroupOfB, AuthDb.Member1);
            ExpectDenied(foreignGroup, () => Reassign(foreignGroup, AuthDb.ForeignGroupMember, AuthDb.Member1, "Hand back"), TargetNotMember,
                "B-8d ticket on a group owned by ANOTHER company: that group's member is not an eligible target");
        }

        private static void ReassignGroupLessKeepsAssigneePath()
        {
            // Decision A (2026-12-08): group-less assignee path keeps actor
            // rules; target must be an established ITSM Agent (MappedAgent /
            // Member* seeded with RoleKey ITSM_Agent).
            var ticketId = Ticket(AuthDb.StatusInProgress, null, AuthDb.MappedAgent);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.Member1, AuthDb.MappedAgent, null),
                "Reassignment requires a reason.",
                "B-9a group-less ticket: the assignee still needs a reason");
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.Member1, AuthDb.NonMember, "Not mine"), AccessDenied,
                "B-9b group-less ticket: a non-assignee cannot reassign");

            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.NonMember, AuthDb.MappedAgent, "Wrong queue"),
                TargetNotItsmAgent,
                "B-9c group-less ticket: Active non-agent target is rejected (Decision A)");

            var result = Reassign(ticketId, AuthDb.Member1, AuthDb.MappedAgent, "Hand to peer agent");
            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member1
                && SingleAudit(ticketId, AuthDb.MappedAgent, AuthDb.Member1, "Hand to peer agent", AuthDb.MappedAgent)
                && Notifications(ticketId, AuthDb.Member1) == 1,
                "B-9d group-less ticket: the assignee reassigns to an eligible ITSM Agent");
        }

        private static void ReassignPendingApprovalRules()
        {
            var ticketId = Ticket(AuthDb.StatusPendingApproval, AuthDb.GroupA, null);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.Member1, AuthDb.Member1, null),
                PendingApprovalAssignmentRules.SelfAssignDeniedMessage,
                "B-10a Pending Approval: self-assignment through ReassignTicket is still rejected");
            ExpectDenied(ticketId, () => Reassign(ticketId, " ag_m1 ", AuthDb.Member1, null),
                PendingApprovalAssignmentRules.SelfAssignDeniedMessage,
                "B-10b Pending Approval: a padded / lower-case self code is still recognised as self");

            var assigned = Ticket(AuthDb.StatusPendingApproval, AuthDb.GroupA, AuthDb.Member2);
            ExpectDenied(assigned, () => Reassign(assigned, AuthDb.Member3, AuthDb.Member2, "Away"),
                "Cannot reassign this ticket.",
                "B-10c Pending Approval: an assigned ticket still cannot be reassigned");

            var result = Reassign(ticketId, AuthDb.Member2, AuthDb.Member1, null);
            Expect(
                result.Success
                && Assignee(ticketId) == AuthDb.Member2
                && Status(ticketId) == AuthDb.StatusPendingApproval
                && SingleAudit(ticketId, "Unassigned", AuthDb.Member2, "GroupAssign", AuthDb.Member1),
                "B-10d Pending Approval: peer assignment of an unassigned group ticket is still allowed");
        }

        // ------------------------------------------------------------------
        // Gate 1 FreeBuff
        // ------------------------------------------------------------------

        private static void Gate1AdminAloneDeniedOnAgentPath()
        {
            var ticketId = Ticket(AuthDb.StatusInProgress, null, AuthDb.MappedAgent);
            ExpectDenied(ticketId, () => Reassign(ticketId, AuthDb.AdminOnly, AuthDb.MappedAgent, "Admin alone"),
                TargetNotItsmAgent,
                "G1-1 ITSMAdmin alone cannot be selected for agent-path reassignment");

            var unassigned = Ticket(AuthDb.StatusNew, null, null);
            ExpectDenied(unassigned, () => Claim(unassigned, AuthDb.AdminOnly), AccessDenied,
                "G1-2 ITSMAdmin alone cannot claim a group-less ticket");
        }

        private static void Gate1BothRolesQualifiesThroughAgent()
        {
            var ticketId = Ticket(AuthDb.StatusInProgress, null, AuthDb.MappedAgent);
            var result = Reassign(ticketId, AuthDb.BothRoles, AuthDb.MappedAgent, "Both roles via Agent");
            Expect(
                result.Success && Assignee(ticketId) == AuthDb.BothRoles,
                "G1-3 employee holding both roles qualifies through ITSM_Agent");
        }

        private static void Gate1GetActiveAgentsReturnsOnlyItsmAgents()
        {
            var agents = new TicketListService().GetActiveAgents(AuthDb.MappedAgent);
            var codes = new System.Collections.Generic.HashSet<string>(
                System.Linq.Enumerable.Select(agents, a => a.EmployeeCode),
                System.StringComparer.OrdinalIgnoreCase);

            Expect(
                codes.Contains(AuthDb.MappedAgent)
                && codes.Contains(AuthDb.BothRoles)
                && codes.Contains(AuthDb.Member1)
                && !codes.Contains(AuthDb.AdminOnly)
                && !codes.Contains(AuthDb.NonMember)
                && !codes.Contains(AuthDb.OtherCompanyEmployee)
                && !codes.Contains(AuthDb.InactiveEmployee),
                "G1-4 GetActiveAgents returns only eligible same-company ITSM Agents");
        }

        private static void Gate1GetAgentQueueActorScoped()
        {
            var ownTicket = Ticket(AuthDb.StatusInProgress, null, AuthDb.MappedAgent);
            var otherTicket = Ticket(AuthDb.StatusInProgress, null, AuthDb.Member1);

            var own = new TicketListService().GetAgentQueue(
                AuthDb.MappedAgent,
                new TicketListFilter());
            var spoof = new TicketListService().GetAgentQueue(
                AuthDb.MappedAgent,
                new TicketListFilter { AssigneeCode = AuthDb.Member1 });

            var ownIds = new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(own, t => t.Id));
            var spoofIds = new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(spoof, t => t.Id));

            Expect(
                ownIds.Contains(ownTicket) && !ownIds.Contains(otherTicket),
                "G1-5 My Queue returns the actor's own assigned tickets without Queue.View");
            // Fail closed on a mismatched AssigneeCode — do not return the
            // other employee's tickets and do not silently rewrite the filter.
            Expect(
                spoofIds.Count == 0,
                "G1-6 My Queue cannot be used to retrieve another employee's tickets");
        }

        private static void Gate1CompanyScopedRoleLookup()
        {
            // Constraint: EmployeeCode is the MST_UserMaster PK — duplicate
            // same-code rows across companies are not representable. Test the
            // company predicate with distinct records instead.
            Expect(
                !string.IsNullOrWhiteSpace(AuthDb.EmployeeCodeIsPrimaryKeyConstraint),
                "G1-7a documented: " + AuthDb.EmployeeCodeIsPrimaryKeyConstraint);

            using (var context = new AnmolDristi.ITSM.DAL.ItsmDbContext())
            {
                Expect(
                    ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                        context, AuthDb.MappedAgent, AuthDb.CompanyA)
                    && !ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                        context, AuthDb.MappedAgent, AuthDb.CompanyB),
                    "G1-7b ITSM_Agent on company-A row does not satisfy company-B lookup");

                Expect(
                    ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                        context, AuthDb.OtherCompanyEmployee, AuthDb.CompanyB)
                    && !ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                        context, AuthDb.OtherCompanyEmployee, AuthDb.CompanyA),
                    "G1-7c other-company agent role does not satisfy ticket-company lookup");

                Expect(
                    !ItsmTicketAccess.IsEligibleAgentPathAssignee(
                        context, AuthDb.OtherCompanyEmployee, AuthDb.CompanyA),
                    "G1-7d other-company ITSM_Agent cannot qualify for ticket-company agent path");
            }
        }

        private static void Gate1GetAgentQueueActorCodeTrustBoundary()
        {
            // Architectural limitation (documented on GetAgentQueue): BLL trusts
            // caller-supplied actorCode as Session WORKMAN. Spoofing actorCode
            // scopes the queue to that code — this is not independent BLL auth.
            var mappedTicket = Ticket(AuthDb.StatusInProgress, null, AuthDb.MappedAgent);
            var memberTicket = Ticket(AuthDb.StatusInProgress, null, AuthDb.Member1);

            var asMapped = new TicketListService().GetAgentQueue(
                AuthDb.MappedAgent, new TicketListFilter());
            var asMember = new TicketListService().GetAgentQueue(
                AuthDb.Member1, new TicketListFilter());

            var mappedIds = new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(asMapped, t => t.Id));
            var memberIds = new System.Collections.Generic.HashSet<int>(
                System.Linq.Enumerable.Select(asMember, t => t.Id));

            Expect(
                mappedIds.Contains(mappedTicket) && !mappedIds.Contains(memberTicket)
                && memberIds.Contains(memberTicket) && !memberIds.Contains(mappedTicket),
                "G1-8 actorCode spoof scopes My Queue to the supplied code "
                + "(BLL trusts Session-derived identity; no independent authentication)");
        }

        private static void Gate1ReopenClearsRevokedItsmAgent()
        {
            _ticketSeq++;
            var ticketId = AuthDb.SeedResolvedGroupLessTicket(
                "AUTH-RO-" + _ticketSeq, AuthDb.MappedAgent);

            try
            {
                AuthDb.RevokeItsmAgentRole(AuthDb.MappedAgent);
                using (var context = new AnmolDristi.ITSM.DAL.ItsmDbContext())
                {
                    Expect(
                        !ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                            context, AuthDb.MappedAgent, AuthDb.CompanyA),
                        "G1-9a MappedAgent ITSM_Agent role revoked before reopen");
                }

                var beforeAssignee = Assignee(ticketId);
                var result = new TicketUpdateService().ChangeStatus(
                    ticketId,
                    AuthDb.StatusInProgress,
                    AuthDb.Requester,
                    "Requester reopen after agent role revoked",
                    AuthDb.RowVersion(ticketId),
                    null);

                var afterAssignee = Assignee(ticketId);
                var supportGroup = AuthDb.Scalar(
                    "SELECT ISNULL(SupportGroupId, 0) FROM itsm.Tickets WHERE Id = " + ticketId);
                var status = Status(ticketId);
                var clearAudit = AuthDb.Scalar(
                    "SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId
                    + " AND ActionType = 'Reassignment' AND OldValue = @o AND NewValue = @n "
                    + "AND Detail LIKE @d AND ActorCode = @a",
                    new System.Data.SqlClient.SqlParameter("@o", AuthDb.MappedAgent),
                    new System.Data.SqlClient.SqlParameter("@n", "Unassigned"),
                    new System.Data.SqlClient.SqlParameter(
                        "@d", "%" + ReopenOwnershipRules.ReassignmentDetailClearIneligible + "%"),
                    new System.Data.SqlClient.SqlParameter("@a", AuthDb.Requester));
                var statusAudit = AuthDb.Scalar(
                    "SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId
                    + " AND ActionType = 'StatusChange' AND OldValue = N'Resolved' "
                    + "AND NewValue = N'In Progress' AND ActorCode = @a",
                    new System.Data.SqlClient.SqlParameter("@a", AuthDb.Requester));

                Expect(
                    beforeAssignee == AuthDb.MappedAgent
                    && result.Success
                    && status == AuthDb.StatusInProgress
                    && afterAssignee == null
                    && supportGroup == AuthDb.GroupDefaultA
                    && clearAudit == 1
                    && statusAudit == 1,
                    "G1-9b reopen after ITSM_Agent revoke clears assignee to company default "
                    + "with Reassignment + StatusChange audits");
            }
            finally
            {
                AuthDb.EnsureItsmAgentRole(AuthDb.MappedAgent);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static TicketUpdateResult Claim(int ticketId, string actorCode)
        {
            return new TicketUpdateService().TakeOwnership(ticketId, actorCode, AuthDb.RowVersion(ticketId));
        }

        private static TicketUpdateResult Reassign(int ticketId, string targetCode, string actorCode, string reason)
        {
            return new TicketUpdateService().ReassignTicket(
                ticketId, targetCode, actorCode, AuthDb.RowVersion(ticketId), reason);
        }

        private static int Ticket(int statusId, int? supportGroupId, string assigneeCode)
        {
            _ticketSeq++;
            return AuthDb.SeedTicket("AUTH-" + _ticketSeq, statusId, supportGroupId, assigneeCode);
        }

        /// <summary>
        /// The call fails with the expected message and leaves the ticket row
        /// (assignee, status, RowVersion), the audit log and the notification
        /// queue exactly as they were.
        /// </summary>
        private static void ExpectDenied(int ticketId, Func<TicketUpdateResult> call, string expectedError, string name)
        {
            var before = Snapshot(ticketId);
            TicketUpdateResult result = null;
            Exception thrown = null;
            try
            {
                result = call();
            }
            catch (Exception ex)
            {
                thrown = ex;
            }

            var after = Snapshot(ticketId);
            var ok = thrown == null
                && result != null
                && !result.Success
                && result.Error == expectedError
                && after == before;
            Expect(ok, name + (ok ? string.Empty
                : " [error=" + (thrown != null ? thrown.GetType().Name + ": " + thrown.Message : result.Error)
                    + "; before=" + before + "; after=" + after + "]"));
        }

        private static string Snapshot(int ticketId)
        {
            return "assignee=" + (Assignee(ticketId) ?? "(null)")
                + ";status=" + Status(ticketId)
                + ";rv=" + BitConverter.ToString(AuthDb.RowVersion(ticketId))
                + ";audits=" + AuthDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId)
                + ";notifications=" + Notifications();
        }

        private static string Assignee(int ticketId)
        {
            return AuthDb.Text("SELECT AssigneeCode FROM itsm.Tickets WHERE Id = " + ticketId);
        }

        private static int Status(int ticketId)
        {
            return AuthDb.Scalar("SELECT StatusId FROM itsm.Tickets WHERE Id = " + ticketId);
        }

        private static bool SingleAudit(int ticketId, string oldValue, string newValue, string detail, string actorCode)
        {
            return AuthDb.Scalar("SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId) == 1
                && AuthDb.Scalar(
                    "SELECT COUNT(*) FROM itsm.TicketAuditLog WHERE TicketId = " + ticketId
                    + " AND ActionType = 'Reassignment' AND OldValue = @o AND NewValue = @n AND Detail = @d AND ActorCode = @a",
                    new System.Data.SqlClient.SqlParameter("@o", oldValue),
                    new System.Data.SqlClient.SqlParameter("@n", newValue),
                    new System.Data.SqlClient.SqlParameter("@d", detail),
                    new System.Data.SqlClient.SqlParameter("@a", actorCode)) == 1;
        }

        private static int Notifications()
        {
            return AuthDb.Scalar("SELECT COUNT(*) FROM dbo.NotificationQueue");
        }

        private static int Notifications(int ticketId, string recipientCode)
        {
            return AuthDb.Scalar(
                "SELECT COUNT(*) FROM dbo.NotificationQueue WHERE FormSubmissionId = " + ticketId + " AND RecipientEmail = @e",
                new System.Data.SqlClient.SqlParameter("@e", AuthDb.EmailOf(recipientCode)));
        }

        private static void Run(Action test)
        {
            AuthDb.ResetData();
            try
            {
                test();
            }
            catch (Exception ex)
            {
                Expect(false, test.Method.Name + " threw " + ex.GetType().FullName + ": " + ex.Message);
            }
        }

        private static void Expect(bool condition, string name)
        {
            if (condition)
            {
                _passes++;
                Console.WriteLine("PASS " + name);
            }
            else
            {
                _failures++;
                Console.WriteLine("FAIL " + name);
            }
        }
    }
}
