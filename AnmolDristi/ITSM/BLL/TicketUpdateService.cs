// ========================================================================
// When: 2026-08-21
// What: Process mutations use CanProcessTicket; Approve/Reject use
//       CanApproveTicket; NULL CompanyId blocks mutation; audit copies
//       ticket.CompanyId.Value; RowVersion on all mutation paths.
//       2026-11-25: Assignee processes. Requester cancels early and confirms
//       or returns a resolution. Hold class, reopen reason, reassignment
//       reason, and the resolution summary are refused when they will not
//       fit the audit row. State and audit commit together.
//       2026-12-02: Final approval status via FinalApprovalStatusRules —
//       populated AssigneeCode → In Progress; blank → New. No auto-assign.
//       2026-12-03: RejectTicket calls OnTicketRejected — finalise pause
//       then stop every still-running SLA clock in the same transaction.
//       2026-12-03: Unassigned group claim/assign for active group members
//       (not TL-only). AssigneeCode + audit only; status unchanged.
//       2026-12-04 (Phase E): TakeOwnership mapped-agent check is company
//       scoped (no branch). ReassignTicket lets an active group member
//       reassign an ALREADY-assigned group ticket to another active member
//       of the same group, with a mandatory reason; status unchanged.
//       2026-12-05: Group-owned reassign/claim require target/claimant group
//       membership on every path; GetActiveAgents company-scoped at caller;
//       reopen eligibility + company-default fallback; Pending Approval
//       blocks self-claim/self-assign only.
//       2026-12-07 (N-1): RejectTicket / AddComment run their SLA hook via
//       SlaClockHookGuard; an SLA InvalidOperationException rolls back and
//       returns Fail, matching ChangeStatus / ApproveTicket.
//       2026-12-07: Explicit rollbacks go through RollbackPreservingOriginal so a
//       provider failure of Rollback (transaction already ended by SQL Server)
//       cannot replace the exception being handled.
//       2026-12-07 (G-01/G-02): TakeOwnership and ReassignTicket normalize the
//       actor and target codes and decide with SupportGroupRules
//       (CanTakeOwnership, ResolveReassignActorPath, CheckReassignTarget) over
//       EF-loaded rows. The actor must be an active employee of the ticket
//       company on both paths; groups must be active and same-company.
//       2026-12-21 (branch routing layer): TakeOwnership's mapped-agent check
//       routes with the ticket's request type and service branch. ReassignTicket
//       moves ServiceBranchId to the target's home branch when it is another
//       enrolled branch (O-6, O-11), with a ServiceBranchChange audit row in
//       the same transaction; TakeOwnership never moves it (O-9).
// Why: Pending/historical approvers must not gain processing rights.
//      A state change without its audit row must not commit.
//      R6 group queues must not land in In Progress with no assignee.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Core;
using System.Data.Entity.Infrastructure;
using System.Diagnostics;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketUpdateResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }

        public static TicketUpdateResult Ok()
        {
            return new TicketUpdateResult { Success = true };
        }

        public static TicketUpdateResult Fail(string error)
        {
            return new TicketUpdateResult { Success = false, Error = error };
        }
    }

    /// <summary>
    /// Ticket mutations + TicketAuditLog in one transaction.
    /// Authoritative tenant is Ticket.CompanyId (immutable snapshot).
    /// </summary>
    public class TicketUpdateService
    {
        private const int ApprovalCommentMax = 500;

        /// <summary>Audit ActionType for a service branch move on reassignment.</summary>
        public const string ServiceBranchChangeAction = "ServiceBranchChange";
        public const string ConcurrencyMessage =
            "This ticket was modified by another agent. Please refresh and re-apply your changes.";

        public TicketUpdateResult ChangeStatus(
            int ticketId,
            int targetStatusId,
            string actorCode,
            string resolutionText,
            byte[] rowVersion,
            string holdClass)
        {
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    ticket = RequireRecordedTenant(ticket, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var targetStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == targetStatusId && s.IsActive);
                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (targetStatus == null || currentStatus == null)
                    {
                        return TicketUpdateResult.Fail("Invalid ticket status.");
                    }

                    if (currentStatus.IsTerminal)
                    {
                        return TicketUpdateResult.Fail(
                            "Cannot modify a ticket in terminal status: " + currentStatus.Name);
                    }

                    var now = DateTime.Now;
                    var allowed = TicketActionPolicy.AllowedTargetNames(
                        currentStatus.Name,
                        currentStatus.IsTerminal,
                        actorCode,
                        ticket.RequesterCode,
                        ticket.AssigneeCode,
                        ticket.CompanyId,
                        ticket.CompanyId,
                        ticket.ResolvedOn,
                        now);
                    if (!allowed.Contains(targetStatus.Name))
                    {
                        return TicketUpdateResult.Fail(
                            "Invalid transition from '" + currentStatus.Name
                            + "' to '" + targetStatus.Name + "'.");
                    }

                    string detail = null;
                    var text = resolutionText == null ? string.Empty : resolutionText.Trim();

                    if (targetStatus.Name == "Resolved")
                    {
                        var summaryError = ResolutionSummaryRules.Validate(text);
                        if (summaryError != null)
                        {
                            return TicketUpdateResult.Fail(summaryError);
                        }

                        var previous = ticket.ResolutionText == null
                            ? string.Empty
                            : ticket.ResolutionText.Trim();
                        if (previous.Length > ResolutionAttachmentRules.AuditDetailMax)
                        {
                            return TicketUpdateResult.Fail(
                                "The previous resolution is longer than the audit detail can store. It was not replaced.");
                        }

                        if (previous.Length > 0)
                        {
                            var previousError = AddAudit(
                                context, ticket, "Resolution", null, "Superseded", previous, actorCode, now);
                            if (previousError != null)
                            {
                                return TicketUpdateResult.Fail(previousError);
                            }
                        }

                        ticket.ResolutionText = text;
                        ticket.ResolvedOn = now;
                        detail = text;
                    }
                    else if (targetStatus.Name == "On Hold")
                    {
                        if (!TicketActionPolicy.IsHoldClass(holdClass))
                        {
                            return TicketUpdateResult.Fail(
                                "On Hold requires a reason class of Requester, Vendor, or Internal.");
                        }

                        detail = TicketActionPolicy.HoldDetail(holdClass);
                    }
                    else if (targetStatus.Name == "Cancelled")
                    {
                        if (text.Length == 0)
                        {
                            return TicketUpdateResult.Fail("A reason is required to cancel a ticket.");
                        }

                        if (text.Length > ResolutionAttachmentRules.AuditDetailMax)
                        {
                            return TicketUpdateResult.Fail(
                                "Cancellation reason must be 1000 characters or fewer.");
                        }

                        if (currentStatus.Name == "Pending Approval")
                        {
                            var granted = context.TicketApprovals.Any(a =>
                                a.TicketId == ticket.Id && a.ApprovalStatus == "Approved");
                            if (granted)
                            {
                                return TicketUpdateResult.Fail(
                                    "The ticket cannot be cancelled after an approval has been granted.");
                            }

                            var pendingRows = context.TicketApprovals
                                .Where(a => a.TicketId == ticket.Id && a.ApprovalStatus == "Pending")
                                .ToList();
                            for (var i = 0; i < pendingRows.Count; i++)
                            {
                                pendingRows[i].ApprovalStatus = "Rejected";
                                pendingRows[i].ActionedOn = now;
                                pendingRows[i].Comments = "Closed because the requester cancelled the ticket.";
                            }
                        }

                        detail = text;
                    }
                    else if (targetStatus.Name == "In Progress" && currentStatus.Name == "Resolved")
                    {
                        if (text.Length == 0)
                        {
                            return TicketUpdateResult.Fail(
                                "A reason is required to return a resolved ticket to processing.");
                        }

                        if (text.Length > ResolutionAttachmentRules.AuditDetailMax)
                        {
                            return TicketUpdateResult.Fail(
                                "Reopen reason must be 1000 characters or fewer.");
                        }

                        var windowError = ReopenWindowRules.ReopenRefusal(
                            actorCode,
                            ticket.RequesterCode,
                            ticket.CompanyId,
                            ticket.CompanyId,
                            currentStatus.Name,
                            ticket.ResolvedOn,
                            now);
                        if (windowError != null)
                        {
                            return TicketUpdateResult.Fail(windowError);
                        }

                        // ResolutionText, ResolvedOn, and any resolution file stay.
                        detail = text;

                        var ownershipError = ApplyReopenOwnership(
                            context, ticket, actorCode, now);
                        if (ownershipError != null)
                        {
                            return TicketUpdateResult.Fail(ownershipError);
                        }
                    }
                    else if (targetStatus.Name == "Closed")
                    {
                        ticket.ClosedOn = now;
                    }

                    var oldStatusName = currentStatus.Name;
                    ticket.StatusId = targetStatus.Id;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context, ticket, "StatusChange", oldStatusName, targetStatus.Name, detail, actorCode, now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    // Non-terminal pause→active resume uses RequireResumeClock.
                    // Missing / cross-company calendar must fail this transaction
                    // rather than leave stale TargetDue/WarningDue.
                    try
                    {
                        new SlaClockService().OnStatusChanged(
                            context,
                            ticket,
                            currentStatus.Name,
                            targetStatus.Name,
                            actorCode,
                            now);
                    }
                    catch (InvalidOperationException ex)
                    {
                        RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail(ex.Message);
                    }

                    NotifyStatus(context, ticket, currentStatus.Name, targetStatus.Name, holdClass);
                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult TakeOwnership(int ticketId, string actorCode, byte[] rowVersion)
        {
            actorCode = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actorCode == null)
            {
                return TicketUpdateResult.Fail("Ticket not found or access denied.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    ticket = RequireRecordedTenant(ticket, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.IsTerminal)
                    {
                        return TicketUpdateResult.Fail("Cannot take a ticket in terminal status.");
                    }

                    if (PendingApprovalAssignmentRules.DenyTakeOwnership(currentStatus.Name))
                    {
                        return TicketUpdateResult.Fail(
                            PendingApprovalAssignmentRules.SelfAssignDeniedMessage);
                    }

                    var takeRequestTypeCode = context.RequestTypes.AsNoTracking()
                        .Where(r => r.Id == ticket.RequestTypeId)
                        .Select(r => r.Code)
                        .FirstOrDefault();
                    if (!MasterDataApprovalRules.AgentAssignmentExpected(takeRequestTypeCode))
                    {
                        return TicketUpdateResult.Fail(MasterDataApprovalRules.AgentWorkDeniedMessage);
                    }

                    var workingGroupId = HodTeamLeaderHandoffAccess.ResolveWorkingGroupId(
                        context,
                        ticket.SupportGroupId,
                        ticket.AssigneeCode,
                        ticket.CompanyId.Value);
                    var claimingFromTeamLeader = !string.IsNullOrWhiteSpace(ticket.AssigneeCode);
                    if (claimingFromTeamLeader && !workingGroupId.HasValue)
                    {
                        return TicketUpdateResult.Fail("This ticket already has an assignee.");
                    }

                    var actor = ItsmTicketAccess.LoadEmployee(context, actorCode);
                    if (!SupportGroupRules.IsActiveEmployeeOfCompany(actor, actorCode, ticket.CompanyId.Value))
                    {
                        return TicketUpdateResult.Fail("Only an active employee can take a ticket.");
                    }

                    // Phase E (2026-12-04): company-scoped mapped-agent check;
                    // ticket.CompanyId is recorded (RequireRecordedTenant above).
                    // 2026-12-21: routes with the ticket's request type and
                    // service branch. Take Ownership never moves the service
                    // branch (O-9).
                    var mappedAgent = DispatchService.IsMappedAgent(
                        context,
                        ticket.CompanyId.Value,
                        ticket.RequestTypeId,
                        ticket.ServiceBranchId,
                        ticket.CategoryId,
                        ticket.SubCategoryId,
                        ticket.ItemId,
                        actorCode);
                    // Group-owned: claimant must be an active member of an active
                    // group of the ticket company; mapped agent alone is not enough.
                    // Group-less: mapped-agent claim path unchanged.
                    var members = workingGroupId.HasValue
                        ? ItsmTicketAccess.LoadGroupMemberRows(
                            context, workingGroupId.Value, actorCode, ticket.AssigneeCode)
                        : new List<GroupMemberRow>();
                    // Gate 1 (2026-12-08): group-less claim requires ITSM_Agent
                    // via centralized eligibility; group-owned claim is membership-only.
                    var actorHoldsAgentRole = !workingGroupId.HasValue
                        && ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                            context, actorCode, ticket.CompanyId.Value);
                    var canClaimUnassigned = SupportGroupRules.CanTakeOwnership(
                        members,
                        workingGroupId,
                        ticket.CompanyId.Value,
                        ticket.AssigneeCode,
                        actorCode,
                        actor,
                        mappedAgent,
                        actorHoldsAgentRole);
                    var canClaimFromLeader = claimingFromTeamLeader
                        && workingGroupId.HasValue
                        && HodTeamLeaderHandoffRules.CanTakeOwnershipFromTeamLeader(
                            members,
                            workingGroupId.Value,
                            ticket.CompanyId.Value,
                            ticket.AssigneeCode,
                            actorCode,
                            actor);
                    if (!canClaimUnassigned && !canClaimFromLeader)
                    {
                        return TicketUpdateResult.Fail(
                            claimingFromTeamLeader
                                ? "This ticket already has an assignee."
                                : "Ticket not found or access denied.");
                    }

                    var now = DateTime.Now;
                    var previousAssignee = ticket.AssigneeCode;
                    ticket.AssigneeCode = actor.EmployeeCode.Trim();
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context,
                        ticket,
                        "Reassignment",
                        string.IsNullOrWhiteSpace(previousAssignee) ? "Unassigned" : previousAssignee,
                        ticket.AssigneeCode,
                        "Accepted",
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    auditError = PersistWorkingGroup(
                        context, ticket, workingGroupId, actorCode, now, "Accepted");
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    ItsmNotification.EnqueueForEmployee(
                        context,
                        ticket.Id,
                        ticket.AssigneeCode,
                        "ITSM Ticket Assigned: " + ticket.TicketNumber,
                        "You took this ticket. It is now yours to work.",
                        ItsmNotificationAudience.Executor,
                        ItsmNotificationEventKeys.TicketAssigned);
                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult ReassignTicket(
            int ticketId,
            string newAssigneeCode,
            string actorCode,
            byte[] rowVersion,
            string reason)
        {
            newAssigneeCode = SupportGroupRules.NormalizeEmployeeCode(newAssigneeCode);
            if (newAssigneeCode == null)
            {
                return TicketUpdateResult.Fail("Select an active employee to reassign to.");
            }

            actorCode = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actorCode == null)
            {
                return TicketUpdateResult.Fail("Ticket not found or access denied.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    ticket = RequireRecordedTenant(ticket, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var reassignRequestTypeCode = context.RequestTypes.AsNoTracking()
                        .Where(r => r.Id == ticket.RequestTypeId)
                        .Select(r => r.Code)
                        .FirstOrDefault();
                    if (!MasterDataApprovalRules.AgentAssignmentExpected(reassignRequestTypeCode))
                    {
                        return TicketUpdateResult.Fail(MasterDataApprovalRules.AgentWorkDeniedMessage);
                    }

                    // What: The actor must be an active employee of the ticket
                    //       company. Then: an active member of the ticket's active,
                    //       same-company group may assign an unassigned group ticket
                    //       (R6) or hand off an assigned one (Phase E, mandatory
                    //       reason); the current assignee keeps the individual path.
                    //       No Admin/Manager role grant.
                    // Why:  G-02 — the decision is SupportGroupRules over EF-loaded
                    //       rows, the same predicates the tests exercise.
                    var workingGroupId = HodTeamLeaderHandoffAccess.ResolveWorkingGroupId(
                        context,
                        ticket.SupportGroupId,
                        ticket.AssigneeCode,
                        ticket.CompanyId.Value);
                    var members = workingGroupId.HasValue
                        ? ItsmTicketAccess.LoadGroupMemberRows(
                            context, workingGroupId.Value, actorCode, newAssigneeCode)
                        : new List<GroupMemberRow>();
                    var actorPath = SupportGroupRules.ResolveReassignActorPath(
                        members,
                        workingGroupId,
                        ticket.CompanyId.Value,
                        ticket.AssigneeCode,
                        actorCode,
                        ItsmTicketAccess.LoadEmployee(context, actorCode));
                    var hodHandoffGroupId = 0;
                    var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(
                        context, ticket.CompanyId.Value);
                    var hodHandoff = defaultGroupId.HasValue
                        && HodTeamLeaderHandoffRules.IsHodHandoffTarget(
                            HodTeamLeaderHandoffAccess.IsCompanyDefaultGroup(
                                context, workingGroupId, ticket.CompanyId.Value),
                            HodTeamLeaderHandoffAccess.IsCompanyDefaultMember(
                                context, actorCode, ticket.CompanyId.Value),
                            newAssigneeCode,
                            HodTeamLeaderHandoffAccess.LoadLedGroups(
                                context, newAssigneeCode, ticket.CompanyId.Value),
                            ticket.CompanyId.Value,
                            defaultGroupId.Value,
                            out hodHandoffGroupId);
                    if (actorPath == ReassignActorPath.Denied && !hodHandoff)
                    {
                        return TicketUpdateResult.Fail("Ticket not found or access denied.");
                    }

                    if (actorPath == ReassignActorPath.Denied && hodHandoff)
                    {
                        actorPath = string.IsNullOrWhiteSpace(ticket.AssigneeCode)
                            ? ReassignActorPath.GroupAssign
                            : ReassignActorPath.GroupReassign;
                    }

                    var isGroupMemberAssign = actorPath == ReassignActorPath.GroupAssign;

                    var reassignReason = reason == null ? string.Empty : reason.Trim();
                    if (isGroupMemberAssign)
                    {
                        // Unassigned group assign keeps the default reason.
                        if (reassignReason.Length == 0)
                        {
                            reassignReason = "GroupAssign";
                        }
                    }
                    else if (reassignReason.Length == 0)
                    {
                        // Individual reassign and already-assigned group reassign
                        // both require an explicit reason.
                        return TicketUpdateResult.Fail("Reassignment requires a reason.");
                    }

                    if (reassignReason.Length > ResolutionAttachmentRules.AuditDetailMax)
                    {
                        return TicketUpdateResult.Fail("Reassignment reason must be 1000 characters or fewer.");
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    // Assignee reassign remains blocked on Pending Approval.
                    // Unassigned group-member assign to another member keeps the
                    // prior exception; self-assignment while Pending Approval is denied.
                    if (currentStatus == null || currentStatus.IsTerminal
                        || (!isGroupMemberAssign && currentStatus.Name == "Pending Approval"))
                    {
                        return TicketUpdateResult.Fail("Cannot reassign this ticket.");
                    }

                    if (PendingApprovalAssignmentRules.DenySelfAssign(
                            currentStatus.Name, actorCode, newAssigneeCode))
                    {
                        return TicketUpdateResult.Fail(
                            PendingApprovalAssignmentRules.SelfAssignDeniedMessage);
                    }

                    // P-1 / Gate 1 (2026-12-08): active target of the ticket
                    // company; when SupportGroupId is set, an active member of
                    // that group; when group-less, centralized ITSM_Agent
                    // eligibility (not ITSMAdmin alone).
                    var target = ItsmTicketAccess.LoadEmployee(context, newAssigneeCode);
                    var targetHoldsAgentRole = false;
                    if (!workingGroupId.HasValue)
                    {
                        // L-2: do not invent true — role lookup only; Active +
                        // company are enforced inside CheckReassignTarget via
                        // ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee.
                        targetHoldsAgentRole = ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                            context, newAssigneeCode, ticket.CompanyId.Value);
                    }

                    ReassignTargetCheck targetCheck;
                    if (hodHandoff)
                    {
                        if (target == null
                            || !string.Equals(
                                SupportGroupRules.NormalizeEmployeeCode(target.EmployeeCode),
                                newAssigneeCode,
                                StringComparison.OrdinalIgnoreCase)
                            || !string.Equals(
                                target.EmployeeStatus,
                                "Active",
                                StringComparison.OrdinalIgnoreCase))
                        {
                            targetCheck = ReassignTargetCheck.NotActive;
                        }
                        else if (!SupportGroupRules.IsActiveEmployeeOfCompany(
                            target, newAssigneeCode, ticket.CompanyId.Value))
                        {
                            targetCheck = ReassignTargetCheck.OtherCompany;
                        }
                        else
                        {
                            targetCheck = ReassignTargetCheck.Eligible;
                        }
                    }
                    else
                    {
                        targetCheck = SupportGroupRules.CheckReassignTarget(
                            members,
                            workingGroupId,
                            ticket.CompanyId.Value,
                            newAssigneeCode,
                            target,
                            targetHoldsAgentRole);
                    }
                    if (targetCheck == ReassignTargetCheck.NotActive)
                    {
                        return TicketUpdateResult.Fail("Target assignee is not an active user.");
                    }

                    if (targetCheck == ReassignTargetCheck.OtherCompany)
                    {
                        return TicketUpdateResult.Fail("Ticket not found or access denied.");
                    }

                    if (targetCheck == ReassignTargetCheck.NotItsmAgent)
                    {
                        return TicketUpdateResult.Fail(
                            ItsmAgentEligibilityRules.TargetMustBeItsmAgentMessage);
                    }

                    if (targetCheck != ReassignTargetCheck.Eligible)
                    {
                        return TicketUpdateResult.Fail(
                            "Target must be an active member of the support group.");
                    }

                    if (TicketActionPolicy.SameCode(ticket.AssigneeCode, newAssigneeCode))
                    {
                        return TicketUpdateResult.Fail("The ticket is already assigned to that employee.");
                    }

                    // O-6 / O-11: a reassignment to an agent based in another
                    // enrolled branch moves the service branch; same, unknown or
                    // unenrolled home branch, or a ticket without one, keeps it.
                    var branchMove = new ServiceBranchReassignDecision
                    {
                        OldServiceBranchId = ticket.ServiceBranchId,
                        NewServiceBranchId = ticket.ServiceBranchId
                    };
                    if (ticket.ServiceBranchId.HasValue)
                    {
                        branchMove = ServiceBranchRules.OnReassign(
                            ticket.ServiceBranchId,
                            ServiceBranchData.ResolveHomeBranchId(context, target.EmployeeCode),
                            ServiceBranchData.LoadEnrolledBranchIds(context, ticket.CompanyId.Value));
                    }

                    var now = DateTime.Now;
                    var oldAssigneeCode = ticket.AssigneeCode;
                    ticket.AssigneeCode = target.EmployeeCode.Trim();
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context,
                        ticket,
                        "Reassignment",
                        string.IsNullOrWhiteSpace(oldAssigneeCode) ? "Unassigned" : oldAssigneeCode,
                        ticket.AssigneeCode,
                        reassignReason,
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    if (branchMove.Changes)
                    {
                        ticket.ServiceBranchId = branchMove.NewServiceBranchId;
                        auditError = AddAudit(
                            context,
                            ticket,
                            ServiceBranchChangeAction,
                            ServiceBranchData.BranchText(context, branchMove.OldServiceBranchId),
                            ServiceBranchData.BranchText(context, branchMove.NewServiceBranchId),
                            reassignReason,
                            actorCode,
                            now);
                        if (auditError != null)
                        {
                            return TicketUpdateResult.Fail(auditError);
                        }
                    }

                    var groupAfterReassign = hodHandoff
                        ? (int?)hodHandoffGroupId
                        : workingGroupId;
                    auditError = PersistWorkingGroup(
                        context, ticket, groupAfterReassign, actorCode, now, reassignReason);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    ItsmNotification.EnqueueForEmployee(
                        context,
                        ticket.Id,
                        ticket.AssigneeCode,
                        "ITSM Ticket Reassigned: " + ticket.TicketNumber,
                        "This ticket has been assigned to you.",
                        ItsmNotificationAudience.Executor,
                        reassignReason,
                        ItsmNotificationEventKeys.TicketReassigned);
                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult OverridePriority(
            int ticketId,
            int newPriorityId,
            string actorCode,
            string reason,
            byte[] rowVersion)
        {
            var overrideReason = reason == null ? string.Empty : reason.Trim();
            if (overrideReason.Length == 0)
            {
                return TicketUpdateResult.Fail(
                    "Priority override requires a documented ITGC justification.");
            }

            if (overrideReason.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return TicketUpdateResult.Fail(
                    "Priority override reason must be 1000 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadForProcess(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var newPriority = context.Priorities.AsNoTracking()
                        .FirstOrDefault(p => p.Id == newPriorityId && p.IsActive);
                    if (newPriority == null)
                    {
                        return TicketUpdateResult.Fail("Invalid priority ID.");
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.IsTerminal || currentStatus.Name == "Pending Approval")
                    {
                        return TicketUpdateResult.Fail("Cannot override priority on this ticket.");
                    }

                    var oldPriorityName = context.Priorities.AsNoTracking()
                        .Where(p => p.Id == ticket.PriorityId)
                        .Select(p => p.Name)
                        .FirstOrDefault() ?? ticket.PriorityId.ToString();

                    var now = DateTime.Now;
                    ticket.PriorityId = newPriorityId;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context, ticket, "PriorityOverride", oldPriorityName, newPriority.Name, overrideReason, actorCode, now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        /// <summary>
        /// Assignee updates Impact and/or Urgency. Priority is recalculated
        /// from the Impact × Urgency matrix. Each change writes its own audit
        /// row; a priority shift writes PriorityChange.
        /// </summary>
        public TicketUpdateResult UpdateImpactUrgency(
            int ticketId,
            int newImpactId,
            int newUrgencyId,
            string actorCode,
            string reason,
            byte[] rowVersion)
        {
            var note = reason == null ? string.Empty : reason.Trim();
            if (note.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return TicketUpdateResult.Fail(
                    "Impact/Urgency reason must be 1000 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadForProcess(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.IsTerminal || currentStatus.Name == "Pending Approval")
                    {
                        return TicketUpdateResult.Fail("Cannot change Impact or Urgency on this ticket.");
                    }

                    var newImpact = context.Impacts.AsNoTracking()
                        .FirstOrDefault(i => i.Id == newImpactId && i.IsActive);
                    if (newImpact == null)
                    {
                        return TicketUpdateResult.Fail("Select a valid Impact.");
                    }

                    var newUrgency = context.Urgencies.AsNoTracking()
                        .FirstOrDefault(u => u.Id == newUrgencyId && u.IsActive);
                    if (newUrgency == null)
                    {
                        return TicketUpdateResult.Fail("Select a valid Urgency.");
                    }

                    var impactChanged = ticket.ImpactId != newImpactId;
                    var urgencyChanged = ticket.UrgencyId != newUrgencyId;
                    if (!impactChanged && !urgencyChanged)
                    {
                        return TicketUpdateResult.Fail("Impact and Urgency are already set to these values.");
                    }

                    var oldImpactName = context.Impacts.AsNoTracking()
                        .Where(i => i.Id == ticket.ImpactId)
                        .Select(i => i.Name)
                        .FirstOrDefault() ?? ticket.ImpactId.ToString();
                    var oldUrgencyName = context.Urgencies.AsNoTracking()
                        .Where(u => u.Id == ticket.UrgencyId)
                        .Select(u => u.Name)
                        .FirstOrDefault() ?? ticket.UrgencyId.ToString();
                    var oldPriorityId = ticket.PriorityId;
                    var oldPriorityName = context.Priorities.AsNoTracking()
                        .Where(p => p.Id == oldPriorityId)
                        .Select(p => p.Name)
                        .FirstOrDefault() ?? oldPriorityId.ToString();

                    var newPriorityId = new PriorityCalculationService()
                        .CalculatePriorityId(newImpactId, newUrgencyId);
                    if (newPriorityId <= 0)
                    {
                        return TicketUpdateResult.Fail("Priority could not be calculated from Impact and Urgency.");
                    }

                    var newPriorityName = context.Priorities.AsNoTracking()
                        .Where(p => p.Id == newPriorityId)
                        .Select(p => p.Name)
                        .FirstOrDefault() ?? newPriorityId.ToString();

                    var now = DateTime.Now;
                    ticket.ImpactId = newImpactId;
                    ticket.UrgencyId = newUrgencyId;
                    ticket.PriorityId = newPriorityId;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var detail = note.Length == 0 ? null : note;
                    if (impactChanged)
                    {
                        var auditError = AddAudit(
                            context,
                            ticket,
                            "ImpactChange",
                            oldImpactName,
                            newImpact.Name,
                            detail,
                            actorCode,
                            now);
                        if (auditError != null)
                        {
                            return TicketUpdateResult.Fail(auditError);
                        }
                    }

                    if (urgencyChanged)
                    {
                        var auditError = AddAudit(
                            context,
                            ticket,
                            "UrgencyChange",
                            oldUrgencyName,
                            newUrgency.Name,
                            detail,
                            actorCode,
                            now);
                        if (auditError != null)
                        {
                            return TicketUpdateResult.Fail(auditError);
                        }
                    }

                    if (oldPriorityId != newPriorityId)
                    {
                        var priorityDetail = note.Length == 0
                            ? "Recalculated from Impact × Urgency."
                            : note;
                        var auditError = AddAudit(
                            context,
                            ticket,
                            "PriorityChange",
                            oldPriorityName,
                            newPriorityName,
                            priorityDetail,
                            actorCode,
                            now);
                        if (auditError != null)
                        {
                            return TicketUpdateResult.Fail(auditError);
                        }
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        /// <summary>
        /// Assignee updates Parent Category → Category → optional Sub-Category.
        /// Reason is mandatory and stored on the CategoryChange audit row.
        /// Assignee and support group are left unchanged.
        /// </summary>
        public TicketUpdateResult UpdateCategory(
            int ticketId,
            int newCategoryId,
            int newSubCategoryId,
            int? newItemId,
            string actorCode,
            string reason,
            byte[] rowVersion)
        {
            var note = reason == null ? string.Empty : reason.Trim();
            if (note.Length == 0)
            {
                return TicketUpdateResult.Fail("A reason is required when changing the category.");
            }

            if (note.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return TicketUpdateResult.Fail(
                    "Category change reason must be 1000 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadForProcess(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.IsTerminal || currentStatus.Name == "Pending Approval")
                    {
                        return TicketUpdateResult.Fail("Cannot change the category on this ticket.");
                    }

                    var validation = new TicketMasterDataService().ValidateHierarchy(
                        newCategoryId,
                        newSubCategoryId,
                        newItemId,
                        ticket.RequestTypeId);
                    if (!validation.IsValid)
                    {
                        return TicketUpdateResult.Fail(
                            validation.Error ?? "The selected category path is not valid.");
                    }

                    var samePath = ticket.CategoryId == newCategoryId
                        && ticket.SubCategoryId == newSubCategoryId
                        && Nullable.Equals(ticket.ItemId, newItemId);
                    if (samePath)
                    {
                        return TicketUpdateResult.Fail("The category path is already set to these values.");
                    }

                    var oldPath = FormatCategoryPath(
                        context,
                        ticket.CategoryId,
                        ticket.SubCategoryId,
                        ticket.ItemId);
                    var newPath = FormatCategoryPath(
                        context,
                        newCategoryId,
                        newSubCategoryId,
                        newItemId);

                    var now = DateTime.Now;
                    ticket.CategoryId = newCategoryId;
                    ticket.SubCategoryId = newSubCategoryId;
                    ticket.ItemId = newItemId;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context,
                        ticket,
                        "CategoryChange",
                        ClipAuditValue(oldPath),
                        ClipAuditValue(newPath),
                        note,
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        private static string FormatCategoryPath(
            ItsmDbContext context,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            var parent = context.Categories.AsNoTracking()
                .Where(c => c.Id == categoryId)
                .Select(c => c.Name)
                .FirstOrDefault() ?? categoryId.ToString();
            var category = context.SubCategories.AsNoTracking()
                .Where(s => s.Id == subCategoryId)
                .Select(s => s.Name)
                .FirstOrDefault() ?? subCategoryId.ToString();
            var path = parent + " > " + category;
            if (itemId.HasValue)
            {
                var item = context.Items.AsNoTracking()
                    .Where(i => i.Id == itemId.Value)
                    .Select(i => i.Name)
                    .FirstOrDefault() ?? itemId.Value.ToString();
                path = path + " > " + item;
            }

            return path;
        }

        private static string ClipAuditValue(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return value;
            }

            return value.Length <= 200 ? value : value.Substring(0, 197) + "...";
        }

        public TicketUpdateResult ApproveTicket(
            int ticketId,
            string approverCode,
            string comments,
            byte[] rowVersion)
        {
            if (comments != null && comments.Length > ApprovalCommentMax)
            {
                return TicketUpdateResult.Fail("Approval comments must be 500 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadForApprove(context, ticketId, approverCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    if (TicketActionPolicy.SameCode(ticket.RequesterCode, approverCode))
                    {
                        return TicketUpdateResult.Fail(
                            "Separation of Duties violation: requester cannot approve their own ticket.");
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.Name != "Pending Approval")
                    {
                        return TicketUpdateResult.Fail("Ticket is not awaiting approval.");
                    }

                    // 2026-12-28: the approver's own row, or the QA owner's row
                    // while a delegation to this employee runs.
                    var actionable = MasterDataApprovalAccess.FindActionable(
                        context, ticketId, ticket.CompanyId, approverCode);
                    if (actionable == null)
                    {
                        return TicketUpdateResult.Fail(
                            "No pending approval found for this approver on this ticket.");
                    }

                    var approval = actionable.Row;
                    if (string.Equals(approval.ApprovalLevel, "ITHead", StringComparison.OrdinalIgnoreCase)
                        && context.TicketApprovals.Any(a =>
                            a.TicketId == ticketId
                            && a.ApprovalLevel == "Manager"
                            && a.ApprovalStatus == "Pending"))
                    {
                        return TicketUpdateResult.Fail(
                            "Manager approval must be completed before IT Head can approve.");
                    }

                    if (MasterDataApprovalRules.IsMasterOwnerLevel(approval.ApprovalLevel)
                        && context.TicketApprovals.Any(a =>
                            a.TicketId == ticketId
                            && a.ApprovalLevel == "Manager"
                            && a.ApprovalStatus == "Pending"))
                    {
                        return TicketUpdateResult.Fail(
                            "Manager approval must be completed before the QA owner can approve.");
                    }

                    var requestTypeCode = context.RequestTypes.AsNoTracking()
                        .Where(r => r.Id == ticket.RequestTypeId)
                        .Select(r => r.Code)
                        .FirstOrDefault();
                    var isMasterData = MasterDataApprovalRules.IsMasterData(requestTypeCode);
                    var skuRequest = isMasterData ? SkuRequestService.Find(context, ticketId) : null;
                    if (isMasterData && skuRequest == null)
                    {
                        return TicketUpdateResult.Fail(
                            "The SKU request details of this ticket were not found. The approval was not saved.");
                    }

                    var now = DateTime.Now;
                    approval.ApprovalStatus = "Approved";
                    approval.ActionedOn = now;
                    approval.Comments = comments;

                    var stillPending = context.TicketApprovals.Any(a =>
                        a.TicketId == ticketId
                        && a.Id != approval.Id
                        && a.ApprovalStatus == "Pending");

                    string appliedStatusName = null;
                    string masterChange = null;
                    var previousStatusName = currentStatus.Name;

                    // Final approval only: assigned → In Progress; unassigned → New.
                    // Do not auto-assign. Leave SupportGroupId and AssigneeCode as-is.
                    // Partial approval leaves status at Pending Approval (no StatusChange).
                    if (FinalApprovalStatusRules.ShouldApplyFinalLifecycleStatus(stillPending))
                    {
                        // Master Data: the change is made here, so nothing is left
                        // to work on and the ticket is Resolved.
                        var targetStatusName = isMasterData
                            ? "Resolved"
                            : FinalApprovalStatusRules
                                .ResolvePostApprovalStatusName(ticket.AssigneeCode);
                        var targetStatus = context.TicketStatuses
                            .FirstOrDefault(s => s.Name == targetStatusName && s.IsActive);
                        if (targetStatus == null)
                        {
                            return TicketUpdateResult.Fail(
                                targetStatusName
                                + " is not an active status. The approval was not saved.");
                        }

                        ticket.StatusId = targetStatus.Id;
                        appliedStatusName = targetStatus.Name;
                    }

                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = approverCode;

                    if (isMasterData && appliedStatusName != null)
                    {
                        skuRequest.FinalAction = SkuRequestRules.FinalApproved;
                        skuRequest.FinalActionByCode = approverCode;
                        skuRequest.OnBehalfOfCode = actionable.OnBehalfOfCode;
                        skuRequest.FinalActionOn = now;

                        // Saved first: the procedure reads the approval rows. From
                        // here on every failure must roll back.
                        context.SaveChanges();
                        var applyError = SkuRequestService.Apply(
                            context, skuRequest, approverCode, out masterChange);
                        if (applyError != null)
                        {
                            RollbackPreservingOriginal(transaction);
                            return TicketUpdateResult.Fail(applyError);
                        }

                        ticket.ResolutionText = masterChange;
                        ticket.ResolvedOn = now;
                    }

                    var auditError = AddAudit(
                        context,
                        ticket,
                        "Approval",
                        "Pending",
                        stillPending ? "Approved (partial)" : "Approved",
                        ApprovalDetail(context, "Approved", approverCode, actionable.OnBehalfOfCode, comments),
                        approverCode,
                        now);
                    if (auditError == null && masterChange != null)
                    {
                        auditError = AddAudit(
                            context,
                            ticket,
                            SkuRequestRules.AppliedAuditAction,
                            skuRequest.OldTareWeight.HasValue
                                ? SkuRequestRules.Grams(skuRequest.OldTareWeight)
                                : null,
                            SkuRequestRules.Grams(skuRequest.NewTareWeight),
                            masterChange,
                            approverCode,
                            now);
                    }

                    if (auditError != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail(auditError);
                    }

                    if (stillPending)
                    {
                        // Later approvers are mailed when their turn comes,
                        // unless parallel mail already queued that notice.
                        ApprovalMailTimingService.NotifyLaterApproversIfNotQueued(context, ticket);
                    }

                    if (appliedStatusName != null)
                    {
                        // Separate StatusChange so TAT pause reconstruction sees
                        // Pending Approval → New/In Progress. Same transaction.
                        var statusAuditError = AddAudit(
                            context,
                            ticket,
                            "StatusChange",
                            previousStatusName,
                            appliedStatusName,
                            masterChange ?? comments,
                            approverCode,
                            now);
                        if (statusAuditError != null)
                        {
                            RollbackPreservingOriginal(transaction);
                            return TicketUpdateResult.Fail(statusAuditError);
                        }

                        // Dedicated resume path — not OnStatusChanged (would stop
                        // Response on In Progress for a qualifying approver).
                        // Missing / cross-company calendar → roll back the
                        // approval/status/audit writes rather than leave a
                        // paused clock with stale dues.
                        try
                        {
                            var sla = new SlaClockService();
                            if (isMasterData)
                            {
                                // The approval is also the response and the
                                // resolution. OnStatusChanged stops Response on In
                                // Progress and Resolution on Resolved.
                                sla.OnStatusChanged(
                                    context, ticket, previousStatusName, "In Progress", approverCode, now);
                                sla.OnStatusChanged(
                                    context, ticket, "In Progress", appliedStatusName, approverCode, now);
                            }
                            else
                            {
                                sla.OnApprovalCompleted(
                                    context,
                                    ticket,
                                    previousStatusName,
                                    appliedStatusName,
                                    now);
                            }
                        }
                        catch (InvalidOperationException ex)
                        {
                            RollbackPreservingOriginal(transaction);
                            return TicketUpdateResult.Fail(ex.Message);
                        }

                        if (isMasterData)
                        {
                            NotifyStatus(context, ticket, previousStatusName, appliedStatusName, null);
                            return Commit(context, transaction);
                        }

                        ItsmNotification.EnqueueForEmployee(
                            context,
                            ticket.Id,
                            ticket.RequesterCode,
                            "ITSM Ticket Approved: " + ticket.TicketNumber,
                            "Your ticket was approved. It can now be picked up for work.",
                            ItsmNotificationAudience.Requester,
                            ItsmNotificationEventKeys.TicketApproved);
                        if (!TicketActionPolicy.SameCode(ticket.RequesterCode, ticket.AssigneeCode))
                        {
                            ItsmNotification.EnqueueForEmployee(
                                context,
                                ticket.Id,
                                ticket.AssigneeCode,
                                "ITSM Ticket Approved: " + ticket.TicketNumber,
                                "This ticket was approved and is ready for you to work.",
                                ItsmNotificationAudience.Executor,
                                ItsmNotificationEventKeys.TicketApproved);
                        }
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult RejectTicket(
            int ticketId,
            string approverCode,
            string reason,
            byte[] rowVersion)
        {
            var rejectionReason = reason == null ? string.Empty : reason.Trim();
            if (rejectionReason.Length == 0)
            {
                return TicketUpdateResult.Fail(
                    "Rejection reason is mandatory and cannot be empty or whitespace.");
            }

            if (rejectionReason.Length > ApprovalCommentMax)
            {
                return TicketUpdateResult.Fail("Rejection reason must be 500 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadForApprove(context, ticketId, approverCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    if (TicketActionPolicy.SameCode(ticket.RequesterCode, approverCode))
                    {
                        return TicketUpdateResult.Fail(
                            "Separation of Duties violation: requester cannot reject their own ticket.");
                    }

                    var currentStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Id == ticket.StatusId);
                    if (currentStatus == null || currentStatus.Name != "Pending Approval")
                    {
                        return TicketUpdateResult.Fail("Ticket is not awaiting approval.");
                    }

                    var actionable = MasterDataApprovalAccess.FindActionable(
                        context, ticketId, ticket.CompanyId, approverCode);
                    if (actionable == null)
                    {
                        return TicketUpdateResult.Fail(
                            "No pending approval found for this approver on this ticket.");
                    }

                    var approval = actionable.Row;

                    // Resolve the terminal lifecycle status before mutating
                    // approval rows so a missing Rejected/Cancelled catalog
                    // entry cannot leave a partial in-memory change set.
                    var activeStatusNames = context.TicketStatuses
                        .AsNoTracking()
                        .Where(s => s.IsActive)
                        .Select(s => s.Name)
                        .ToList();
                    var terminalStatusName = RejectionStatusRules.ResolveTerminalStatusName(
                        activeStatusNames);
                    if (terminalStatusName == null)
                    {
                        return TicketUpdateResult.Fail(
                            RejectionStatusRules.MissingStatusesMessage);
                    }

                    var rejectedStatus = context.TicketStatuses
                        .FirstOrDefault(s => s.Name == terminalStatusName && s.IsActive);
                    if (rejectedStatus == null)
                    {
                        return TicketUpdateResult.Fail(
                            RejectionStatusRules.MissingStatusesMessage);
                    }

                    var now = DateTime.Now;
                    approval.ApprovalStatus = "Rejected";
                    approval.ActionedOn = now;
                    approval.Comments = rejectionReason;

                    var remainingPending = context.TicketApprovals
                        .Where(a => a.TicketId == ticketId
                                    && a.Id != approval.Id
                                    && a.ApprovalStatus == "Pending")
                        .ToList();
                    for (var i = 0; i < remainingPending.Count; i++)
                    {
                        remainingPending[i].ApprovalStatus = "Rejected";
                        remainingPending[i].ActionedOn = now;
                        remainingPending[i].Comments =
                            "Closed because the ticket was rejected at another approval level.";
                    }

                    var skuRequest = SkuRequestService.Find(context, ticketId);
                    if (skuRequest != null)
                    {
                        skuRequest.FinalAction = SkuRequestRules.FinalRejected;
                        skuRequest.FinalActionByCode = approverCode;
                        skuRequest.OnBehalfOfCode = actionable.OnBehalfOfCode;
                        skuRequest.FinalActionOn = now;
                    }

                    ticket.StatusId = rejectedStatus.Id;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = approverCode;

                    var auditError = AddAudit(
                        context,
                        ticket,
                        "Rejection",
                        "Pending Approval",
                        rejectedStatus.Name,
                        ApprovalDetail(context, "Rejected", approverCode, actionable.OnBehalfOfCode, rejectionReason),
                        approverCode,
                        now);
                    if (auditError != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail(auditError);
                    }

                    // R7: stop every still-running SLA clock at rejection time
                    // (finalise pause first). Same transaction as approval rows,
                    // status, and audit. StopReason = terminal status name.
                    // EvaluateTicketClocks may already have flushed those rows
                    // inside this transaction, so an SLA failure must roll back.
                    var slaError = SlaClockHookGuard.Run(() =>
                        new SlaClockService().OnTicketRejected(
                            context,
                            ticket,
                            rejectedStatus.Name,
                            now));
                    if (slaError != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail(slaError);
                    }

                    ItsmNotification.EnqueueForEmployee(
                        context,
                        ticket.Id,
                        ticket.RequesterCode,
                        "ITSM Ticket Rejected: " + ticket.TicketNumber,
                        "Your ticket was rejected. The reason is below.",
                        ItsmNotificationAudience.Requester,
                        rejectionReason,
                        ItsmNotificationEventKeys.TicketRejected);
                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        public TicketUpdateResult AddComment(
            int ticketId,
            string commentText,
            string actorCode,
            bool isInternal,
            byte[] rowVersion)
        {
            var text = commentText == null ? string.Empty : commentText.Trim();
            if (text.Length == 0)
            {
                return TicketUpdateResult.Fail("Comment text is required.");
            }

            var detail = (isInternal ? "[Internal] " : string.Empty) + text;
            if (detail.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return TicketUpdateResult.Fail(
                    isInternal
                        ? "An internal note must be 989 characters or fewer so the audit copy is complete."
                        : "A comment must be 1000 characters or fewer so the audit copy is complete.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    ticket = RequireRecordedTenant(ticket, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    if (!ItsmTicketAccess.CanComment(actorCode, ticket.RequesterCode, ticket.AssigneeCode))
                    {
                        loadError = "Ticket not found or access denied.";
                        return TicketUpdateResult.Fail(loadError);
                    }

                    if (isInternal && !ItsmTicketAccess.CanProcessTicket(actorCode, ticket.AssigneeCode))
                    {
                        return TicketUpdateResult.Fail(
                            "Requesters cannot add internal notes on their own tickets.");
                    }

                    var now = DateTime.Now;
                    context.TicketComments.Add(new TicketComment
                    {
                        TicketId = ticketId,
                        CommentText = text,
                        CreatedByCode = actorCode,
                        CreatedOn = now,
                        IsInternal = isInternal
                    });
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(context, ticket, "Comment", null, null, detail, actorCode, now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    // EvaluateTicketClocks may already have flushed the comment,
                    // ticket, and audit rows inside this transaction, so an SLA
                    // failure must roll back.
                    var slaError = SlaClockHookGuard.Run(() =>
                        new SlaClockService().OnCommentAdded(
                            context, ticket, actorCode, isInternal, now));
                    if (slaError != null)
                    {
                        RollbackPreservingOriginal(transaction);
                        return TicketUpdateResult.Fail(slaError);
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        /// <summary>
        /// Appends a follow-up resolution note while the ticket is Resolved.
        /// Assignee only. The note is stored as a ResolutionNote audit row;
        /// ResolutionText, ResolvedOn and the reopen window are unchanged.
        /// </summary>
        public TicketUpdateResult AddResolutionNote(
            int ticketId,
            string noteText,
            string actorCode,
            byte[] rowVersion)
        {
            var validation = ResolutionAttachmentRules.ValidateNote(noteText);
            if (validation != null)
            {
                return TicketUpdateResult.Fail(validation);
            }

            var text = ResolutionAttachmentRules.NormalizeNote(noteText);
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                try
                {
                    string loadError;
                    var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    ticket = RequireRecordedTenant(ticket, out loadError);
                    if (ticket == null)
                    {
                        return TicketUpdateResult.Fail(loadError);
                    }

                    var statusName = context.TicketStatuses.AsNoTracking()
                        .Where(s => s.Id == ticket.StatusId)
                        .Select(s => s.Name)
                        .FirstOrDefault();
                    var actorError = ResolutionAttachmentRules.AuthorizeNote(
                        actorCode,
                        ticket.AssigneeCode,
                        statusName);
                    if (actorError != null)
                    {
                        return TicketUpdateResult.Fail(actorError);
                    }

                    var now = DateTime.Now;
                    ticket.ModifiedOn = now;
                    ticket.ModifiedByCode = actorCode;

                    var auditError = AddAudit(
                        context,
                        ticket,
                        ResolutionAttachmentRules.NoteAuditActionType,
                        null,
                        null,
                        text,
                        actorCode,
                        now);
                    if (auditError != null)
                    {
                        return TicketUpdateResult.Fail(auditError);
                    }

                    return Commit(context, transaction);
                }
                catch (DbUpdateConcurrencyException)
                {
                    RollbackPreservingOriginal(transaction);
                    return ConcurrencyFail();
                }
                catch (Exception)
                {
                    RollbackPreservingOriginal(transaction);
                    throw;
                }
            }
        }

        private static void NotifyStatus(
            ItsmDbContext context,
            Ticket ticket,
            string fromStatus,
            string toStatus,
            string holdClass)
        {
            if (toStatus == "On Hold" && TicketActionPolicy.IsHoldClass(holdClass))
            {
                var holdKind = holdClass.Trim();
                var holdLead = holdKind == TicketActionPolicy.HoldRequester
                    ? "This ticket is on hold and waiting for you."
                    : holdKind == TicketActionPolicy.HoldVendor
                        ? "This ticket is on hold while we wait on a vendor."
                        : "This ticket is on hold for internal work.";
                ItsmNotification.EnqueueForEmployee(
                    context,
                    ticket.Id,
                    ticket.RequesterCode,
                    "ITSM Ticket On Hold: " + ticket.TicketNumber,
                    holdLead,
                    ItsmNotificationAudience.Requester,
                    ItsmNotificationEventKeys.TicketOnHold);
            }
            else if (toStatus == "Resolved")
            {
                ItsmNotification.EnqueueForEmployee(
                    context,
                    ticket.Id,
                    ticket.RequesterCode,
                    "ITSM Ticket Resolved: " + ticket.TicketNumber,
                    "Your ticket is resolved. Close it if the work is done, or send it back.",
                    ItsmNotificationAudience.Requester,
                    ItsmNotificationEventKeys.TicketResolved);
            }
            else if (toStatus == "Closed")
            {
                ItsmNotification.EnqueueForEmployee(
                    context,
                    ticket.Id,
                    ticket.AssigneeCode,
                    "ITSM Ticket Closed: " + ticket.TicketNumber,
                    "The requester closed this ticket.",
                    ItsmNotificationAudience.Executor,
                    ItsmNotificationEventKeys.TicketClosed);
            }
            else if (toStatus == "In Progress" && fromStatus == "Resolved")
            {
                if (!string.IsNullOrWhiteSpace(ticket.AssigneeCode))
                {
                    ItsmNotification.EnqueueForEmployee(
                        context,
                        ticket.Id,
                        ticket.AssigneeCode,
                        "ITSM Ticket Reopened: " + ticket.TicketNumber,
                        "This ticket was sent back and needs more work.",
                        ItsmNotificationAudience.Executor,
                        ItsmNotificationEventKeys.TicketReopened);
                }
            }
        }

        /// <summary>
        /// Reopen ownership: retain eligible assignee, clear to existing group
        /// queue, or move group-less tickets to the company-default group.
        /// Adds Reassignment audit when assignee is cleared. Returns error to
        /// fail closed (no status commit) when default group is unavailable.
        /// </summary>
        private static string ApplyReopenOwnership(
            ItsmDbContext context,
            Ticket ticket,
            string actorCode,
            DateTime now)
        {
            if (string.IsNullOrWhiteSpace(ticket.AssigneeCode))
            {
                return null;
            }

            var priorAssignee = ticket.AssigneeCode.Trim();
            var employee = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == priorAssignee)
                .Select(u => new { u.EmployeeStatus, u.CompanyId })
                .FirstOrDefault();

            var isGroupMember = false;
            if (ticket.SupportGroupId.HasValue)
            {
                isGroupMember = ItsmTicketAccess.IsActiveGroupMember(
                    context,
                    ticket.SupportGroupId.Value,
                    priorAssignee,
                    ticket.CompanyId.Value);
            }

            // Gate 1 / M-1: group-less retain requires ITSM_Agent; group-owned
            // retain stays membership-based (holdsItsmAgentRole ignored).
            var holdsItsmAgentRole = !ticket.SupportGroupId.HasValue
                && ItsmTicketAccess.HoldsItsmAgentAssignmentRole(
                    context, priorAssignee, ticket.CompanyId.Value);
            var eligible = employee != null
                && ReopenOwnershipRules.IsPreviousAssigneeEligible(
                    priorAssignee,
                    employee.EmployeeStatus,
                    employee.CompanyId,
                    ticket.CompanyId.Value,
                    ticket.SupportGroupId,
                    isGroupMember,
                    holdsItsmAgentRole);

            int? companyDefaultGroupId = null;
            if (!eligible && !ticket.SupportGroupId.HasValue)
            {
                companyDefaultGroupId = DispatchService.LoadCompanyDefaultGroupId(
                    context, ticket.CompanyId.Value);
            }

            var decision = ReopenOwnershipRules.Decide(
                priorAssignee,
                eligible,
                ticket.SupportGroupId,
                companyDefaultGroupId);

            if (decision.Error != null)
            {
                return decision.Error;
            }

            if (!decision.WritesReassignmentAudit)
            {
                return null;
            }

            ticket.SupportGroupId = decision.SupportGroupId;
            ticket.AssigneeCode = decision.AssigneeCode;
            return AddAudit(
                context,
                ticket,
                decision.AuditActionType,
                decision.AuditOldValue,
                decision.AuditNewValue,
                decision.AuditDetail,
                actorCode,
                now);
        }

        private static Ticket LoadForProcess(
            ItsmDbContext context,
            int ticketId,
            string actorCode,
            byte[] rowVersion,
            out string error)
        {
            var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out error);
            if (ticket == null)
            {
                return null;
            }

            if (!ItsmTicketAccess.CanProcessTicket(actorCode, ticket.AssigneeCode))
            {
                error = "Ticket not found or access denied.";
                return null;
            }

            return RequireRecordedTenant(ticket, out error);
        }

        private static Ticket LoadForApprove(
            ItsmDbContext context,
            int ticketId,
            string actorCode,
            byte[] rowVersion,
            out string error)
        {
            var ticket = LoadMutableTicket(context, ticketId, actorCode, rowVersion, out error);
            if (ticket == null)
            {
                return null;
            }

            if (!ItsmTicketAccess.CanApproveTicket(context, ticket.Id, actorCode, ticket.RequesterCode))
            {
                error = "Ticket not found or access denied.";
                return null;
            }

            return RequireRecordedTenant(ticket, out error);
        }

        internal static Ticket LoadMutableTicket(
            ItsmDbContext context,
            int ticketId,
            string actorCode,
            byte[] rowVersion,
            out string error)
        {
            if (rowVersion == null || rowVersion.Length == 0)
            {
                error = ConcurrencyMessage;
                return null;
            }

            var actorCompanyId = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == actorCode)
                .Select(u => u.CompanyId)
                .FirstOrDefault();
            if (!actorCompanyId.HasValue || actorCompanyId.Value <= 0)
            {
                error = "Ticket not found or access denied.";
                return null;
            }

            var ticket = context.Tickets.FirstOrDefault(t =>
                t.Id == ticketId && t.CompanyId == actorCompanyId.Value);
            if (ticket == null)
            {
                error = "Ticket not found or access denied.";
                return null;
            }

            context.Entry(ticket).Property(x => x.RowVersion).OriginalValue = rowVersion;
            error = null;
            return ticket;
        }

        /// <summary>
        /// Writes the working support group when a HOD handoff or an
        /// in-flight Team Leader ticket moves off the company default.
        /// </summary>
        private static string PersistWorkingGroup(
            ItsmDbContext context,
            Ticket ticket,
            int? workingGroupId,
            string actorCode,
            DateTime actionedOn,
            string reason)
        {
            if (ticket == null
                || !workingGroupId.HasValue
                || ticket.SupportGroupId == workingGroupId)
            {
                return null;
            }

            var oldName = HodTeamLeaderHandoffAccess.GroupName(context, ticket.SupportGroupId);
            ticket.SupportGroupId = workingGroupId;
            return AddAudit(
                context,
                ticket,
                "SupportGroupChange",
                oldName,
                HodTeamLeaderHandoffAccess.GroupName(context, workingGroupId),
                reason,
                actorCode,
                actionedOn);
        }

        internal static Ticket RequireRecordedTenant(Ticket ticket, out string error)
        {
            if (!ticket.CompanyId.HasValue)
            {
                error = "This ticket has no recorded tenant (CompanyId). "
                    + "Mutations are blocked until tenant ownership is remediated.";
                return null;
            }

            error = null;
            return ticket;
        }

        /// <summary>
        /// Returns an error instead of cutting the row. A null return means the
        /// audit entity was added to the same context as the ticket change.
        /// </summary>
        private static string AddAudit(
            ItsmDbContext context,
            Ticket ticket,
            string actionType,
            string oldValue,
            string newValue,
            string detail,
            string actorCode,
            DateTime actionedOn)
        {
            return TicketAuditWriter.Add(
                context,
                ticket,
                actionType,
                oldValue,
                newValue,
                detail,
                actorCode,
                actionedOn);
        }

        /// <summary>The comment, or who acted for whom followed by the comment.</summary>
        private static string ApprovalDetail(
            ItsmDbContext context, string verb, string actorCode, string onBehalfOfCode, string comments)
        {
            return onBehalfOfCode == null
                ? comments
                : MasterDataApprovalRules.OnBehalfDetail(
                    verb,
                    MasterDataApprovalAccess.PersonText(context, actorCode),
                    MasterDataApprovalAccess.PersonText(context, onBehalfOfCode),
                    comments);
        }

        private static TicketUpdateResult Commit(
            ItsmDbContext context,
            DbContextTransaction transaction)
        {
            context.SaveChanges();
            transaction.Commit();
            return TicketUpdateResult.Ok();
        }

        /// <summary>
        /// Explicit rollback inside a catch block. SQL Server may already have
        /// ended the transaction (for example XACT_ABORT after a constraint
        /// error), and EF6 then reports the failed Rollback as an
        /// EntityException that would replace the exception being handled.
        /// Only that provider failure is absorbed: nothing has committed and the
        /// enclosing using block still disposes the transaction. Only the
        /// exception type is logged, never its message.
        /// </summary>
        internal static void RollbackPreservingOriginal(DbContextTransaction transaction)
        {
            try
            {
                transaction.Rollback();
            }
            catch (EntityException ex)
            {
                Trace.TraceWarning(
                    "ITSM ticket transaction rollback failed ("
                    + (ex.InnerException == null ? ex.GetType().Name : ex.InnerException.GetType().Name)
                    + "); the transaction is disposed without commit.");
            }
        }

        internal static TicketUpdateResult ConcurrencyFail()
        {
            return TicketUpdateResult.Fail(ConcurrencyMessage);
        }
    }
}
