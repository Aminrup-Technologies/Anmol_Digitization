// ========================================================================
// When: 2026-12-31
// What: Queue filters accept several Request Type, Priority, and Branch
//       ids. An empty list means All. Single-id fields stay for older callers.
// Why: Ticket Queue filter lists need Select All and Clear All.
// ========================================================================
// When: 2026-12-31
// What: GetBranches(companyId) returns only active enrolled company
//       branches (itsm.MST_CompanyBranch.IsActive), the same set Company
//       Branches shows as Enrolled. A missing company returns an empty list.
// Why: Ticket Queue Branch filter must not list branches that are not
//      enrolled and activated for the actor's company.
// ========================================================================
// When: 2026-12-04
// What: Phase E — GetMappedUnassignedQueue is company-scoped (agent mappings
//       joined to MST_UserMaster eligibility); SupportMapping.BranchId and
//       ticket.BranchId are no longer used to resolve the mapped agent.
// Why: Owner-confirmed company-wide routing; branch is retired from routing.
// ========================================================================
// When: 2026-11-25
// What: Apply the approved R4 queue order consistently and add a stable
//       ticket-ID tie-breaker after priority and creation timestamp.
// Why: Equal-priority/equal-time tickets must not jump between pages or
//      queue views. Sort in the query before materializing the result.
// ========================================================================
// When: 2026-08-21
// What: Queue reads stay AsNoTracking projections and require the actor's
//       MST_UserMaster.CompanyId. Open is company-scoped. A missing company
//       returns no rows.
// Why: Ticket.CompanyId is the tenant. D-1 does not authorize a shared
//      cross-company Open queue.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketListItemDto
    {
        public int Id { get; set; }
        public string TicketNumber { get; set; }
        public string Title { get; set; }
        public string RequestTypeCode { get; set; }
        public string RequestTypeName { get; set; }
        public int StatusId { get; set; }
        public string StatusName { get; set; }
        public string PriorityName { get; set; }
        public string RequesterName { get; set; }
        public string AssigneeName { get; set; }
        public string CategoryName { get; set; }
        public string BranchName { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ResolvedOn { get; set; }
        public int PrioritySortOrder { get; set; }
        public string RequesterCode { get; set; }
        public string AssigneeCode { get; set; }
        public int BranchId { get; set; }

        /// <summary>Tickets.ServiceBranchId (routing input); null = none.</summary>
        public int? ServiceBranchId { get; set; }
        public int RequestTypeId { get; set; }
        public int CategoryId { get; set; }
        public int SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public int? SupportGroupId { get; set; }
        public int? CompanyId { get; set; }
        /// <summary>R7 Resolution clock due (null when unbound).</summary>
        public DateTime? SlaResolutionDue { get; set; }
        public string SlaResolutionState { get; set; }
    }

    public class TicketListFilter
    {
        public int? StatusId { get; set; }
        public int? RequestTypeId { get; set; }
        public List<int> RequestTypeIds { get; set; }
        public int? BranchId { get; set; }
        public List<int> BranchIds { get; set; }
        public string AssigneeCode { get; set; }
        public string SearchText { get; set; }
        public int? PriorityId { get; set; }
        public List<int> PriorityIds { get; set; }
        public bool OpenOnly { get; set; }
        public bool UnassignedOnly { get; set; }

        /// <summary>
        /// Set only by GetInvolvedClosedTickets. Not a UI field.
        /// </summary>
        public string InvolvedActorCode { get; set; }
    }

    public class TicketListTabCounts
    {
        public int MyQueue { get; set; }
        public int Unassigned { get; set; }
        public int AllOpen { get; set; }
        public int MyTickets { get; set; }
        public int Closed { get; set; }
        public int Approvals { get; set; }
    }

    public class LookupItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    public class AgentLookupDto
    {
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
    }

    /// <summary>
    /// Every queue is limited to Ticket.CompanyId for the actor's current
    /// MST_UserMaster.CompanyId. A missing company returns no rows.
    /// </summary>
    public class TicketListService
    {
        /// <summary>
        /// Decision B / Gate 1 M-3: assigned-to-me queue for one actor.
        /// <paramref name="actorCode"/> is the trust-root identity for this
        /// System.Web-free BLL: production UI must pass Session["WORKMAN"]
        /// (see TicketList.aspx.cs). A mismatched filter.AssigneeCode fails
        /// closed to an empty list; a matching or blank filter is overwritten
        /// to <paramref name="actorCode"/>. Does not require ITSM.Queue.View
        /// and does not grant general queue access.
        /// </summary>
        /// <remarks>
        /// Limitation: this method cannot independently authenticate
        /// <paramref name="actorCode"/>. Any caller that supplies another
        /// employee's code as actorCode receives that employee's assigned
        /// open tickets (company-scoped). Independent BLL authentication is
        /// not claimed.
        /// </remarks>
        public List<TicketListItemDto> GetAgentQueue(string actorCode, TicketListFilter filter)
        {
            actorCode = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actorCode == null)
            {
                return new List<TicketListItemDto>();
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            if (filter == null)
            {
                filter = new TicketListFilter();
            }

            // M-3: never trust a caller-supplied AssigneeCode override.
            if (!TicketListAccessRules.AllowMyAssignedQueueForActor(
                    actorCode, filter.AssigneeCode))
            {
                return new List<TicketListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var query = BuildAgentQueueQuery(context, actorCode, filter, companyId);
                return AttachResolutionClocks(
                    context,
                    companyId,
                    SortQueue(query).ToList());
            }
        }

        public List<TicketListItemDto> GetOpenQueue(string actorCode, TicketListFilter filter)
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                // Opportunistic monitor pass when the open queue is loaded.
                new SlaMonitorService().RunMonitorPass(companyId);
                var query = BuildOpenQueueQuery(context, filter, companyId);
                return AttachResolutionClocks(
                    context,
                    companyId,
                    SortQueue(query).ToList());
            }
        }

        /// <summary>
        /// Closed tickets this actor worked: current assignee, approver,
        /// reassignment to or from the actor, or a later audit step.
        /// Company-scoped. Does not list a ticket the actor only requested.
        /// </summary>
        public List<TicketListItemDto> GetInvolvedClosedTickets(string actorCode, TicketListFilter filter)
        {
            actorCode = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actorCode == null)
            {
                return new List<TicketListItemDto>();
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var query = BuildClosedQueueQuery(context, actorCode, filter, companyId);
                return AttachResolutionClocks(
                    context,
                    companyId,
                    SortQueue(query).ToList());
            }
        }

        public List<TicketListItemDto> GetMyTickets(string requesterCode, TicketListFilter filter)
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(requesterCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var query = BuildMyTicketsQuery(context, requesterCode, filter, companyId);
                return AttachResolutionClocks(
                    context,
                    companyId,
                    SortQueue(query).ToList());
            }
        }

        /// <summary>
        /// Counts for the visible tabs. Each count uses the same predicate
        /// as its list. All Open is a count only and does not run the SLA
        /// monitor. Unassigned still resolves the mapped agent in memory.
        /// </summary>
        public TicketListTabCounts CountVisibleTabs(
            string actorCode,
            TicketListFilter filter,
            bool includeAllOpen,
            bool includeApprovals,
            bool includeUnassigned)
        {
            var counts = new TicketListTabCounts();
            actorCode = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (actorCode == null)
            {
                return counts;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return counts;
            }

            using (var context = new ItsmDbContext())
            {
                var baseUiFilter = CopyUiFilter(filter);
                if (TicketListAccessRules.AllowMyAssignedQueueForActor(actorCode, baseUiFilter.AssigneeCode))
                {
                    counts.MyQueue = BuildAgentQueueQuery(context, actorCode, baseUiFilter, companyId).Count();
                }

                if (includeAllOpen)
                {
                    counts.AllOpen = BuildOpenQueueQuery(context, baseUiFilter, companyId).Count();
                }

                counts.MyTickets = BuildMyTicketsQuery(context, actorCode, baseUiFilter, companyId).Count();
                counts.Closed = BuildClosedQueueQuery(context, actorCode, baseUiFilter, companyId).Count();

                if (includeApprovals)
                {
                    counts.Approvals = BuildApprovalQueueQuery(context, actorCode, baseUiFilter, companyId)
                        .Select(t => t.Id)
                        .Distinct()
                        .Count();
                }
            }

            var mapped = includeUnassigned
                ? GetMappedUnassignedQueue(actorCode, CopyUiFilter(filter))
                : null;
            var group = includeUnassigned
                ? GetGroupUnassignedQueue(actorCode, CopyUiFilter(filter))
                : null;
            var seen = new HashSet<int>();
            foreach (var source in new[] { mapped, group })
            {
                if (source == null)
                {
                    continue;
                }

                for (var i = 0; i < source.Count; i++)
                {
                    if (source[i] != null)
                    {
                        seen.Add(source[i].Id);
                    }
                }
            }

            counts.Unassigned = seen.Count;
            return counts;
        }

        /// <summary>
        /// Per-status counts for one SQL-backed view using the same predicate
        /// as its list, ignoring any StatusId filter so every lifecycle stage
        /// displays its count while one stage is selected.
        /// </summary>
        public Dictionary<int, int> GetViewStatusCounts(
            string actorCode,
            string viewKey,
            TicketListFilter filter)
        {
            var result = new Dictionary<int, int>();
            var normalizedActor = SupportGroupRules.NormalizeEmployeeCode(actorCode);
            if (normalizedActor == null)
            {
                return result;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(normalizedActor);
            if (companyId <= 0)
            {
                return result;
            }

            var baseFilter = CopyUiFilter(filter);
            baseFilter.StatusId = null;

            using (var context = new ItsmDbContext())
            {
                IQueryable<TicketListItemDto> query;
                switch (viewKey)
                {
                    case TicketLifecycleStages.ViewMyQueue:
                        if (!TicketListAccessRules.AllowMyAssignedQueueForActor(normalizedActor, baseFilter.AssigneeCode))
                        {
                            return result;
                        }

                        query = BuildAgentQueueQuery(context, normalizedActor, baseFilter, companyId);
                        break;
                    case TicketLifecycleStages.ViewAllOpen:
                        query = BuildOpenQueueQuery(context, baseFilter, companyId);
                        break;
                    case TicketLifecycleStages.ViewMyTickets:
                        query = BuildMyTicketsQuery(context, actorCode, baseFilter, companyId);
                        break;
                    case TicketLifecycleStages.ViewClosed:
                        query = BuildClosedQueueQuery(context, normalizedActor, baseFilter, companyId);
                        break;
                    case TicketLifecycleStages.ViewApprovals:
                        var approvalGroups = BuildApprovalQueueQuery(context, normalizedActor, baseFilter, companyId)
                            .Select(t => new { t.Id, t.StatusId })
                            .Distinct()
                            .GroupBy(t => t.StatusId)
                            .Select(g => new { StatusId = g.Key, Count = g.Count() })
                            .ToList();
                        for (var i = 0; i < approvalGroups.Count; i++)
                        {
                            result[approvalGroups[i].StatusId] = approvalGroups[i].Count;
                        }

                        return result;
                    default:
                        return result;
                }

                var grouped = query
                    .GroupBy(t => t.StatusId)
                    .Select(g => new { StatusId = g.Key, Count = g.Count() })
                    .ToList();
                for (var i = 0; i < grouped.Count; i++)
                {
                    result[grouped[i].StatusId] = grouped[i].Count;
                }
            }

            return result;
        }

        private static IQueryable<TicketListItemDto> BuildAgentQueueQuery(
            ItsmDbContext context,
            string normalizedActor,
            TicketListFilter filter,
            int companyId)
        {
            var scoped = CopyUiFilter(filter);
            scoped.AssigneeCode = normalizedActor;
            scoped.OpenOnly = true;
            return BuildQueueQuery(context, scoped, companyId);
        }

        private static IQueryable<TicketListItemDto> BuildOpenQueueQuery(
            ItsmDbContext context,
            TicketListFilter filter,
            int companyId)
        {
            var scoped = CopyUiFilter(filter);
            if (filter != null)
            {
                scoped.AssigneeCode = filter.AssigneeCode;
                scoped.UnassignedOnly = filter.UnassignedOnly;
            }

            scoped.OpenOnly = true;
            return BuildQueueQuery(context, scoped, companyId);
        }

        private static IQueryable<TicketListItemDto> BuildClosedQueueQuery(
            ItsmDbContext context,
            string normalizedActor,
            TicketListFilter filter,
            int companyId)
        {
            var scoped = CopyUiFilter(filter);
            scoped.InvolvedActorCode = normalizedActor;
            return BuildQueueQuery(context, scoped, companyId);
        }

        private static IQueryable<TicketListItemDto> BuildMyTicketsQuery(
            ItsmDbContext context,
            string requesterCode,
            TicketListFilter filter,
            int companyId)
        {
            return BuildQueueQuery(context, filter, companyId)
                .Where(t => t.RequesterCode == requesterCode);
        }

        private static IQueryable<TicketListItemDto> BuildApprovalQueueQuery(
            ItsmDbContext context,
            string approverCode,
            TicketListFilter filter,
            int companyId)
        {
            TicketListFilter approvalFilter = null;
            if (filter != null
                && (filter.RequestTypeId.HasValue
                    || (filter.RequestTypeIds != null && filter.RequestTypeIds.Count > 0)))
            {
                approvalFilter = new TicketListFilter
                {
                    RequestTypeId = filter.RequestTypeId,
                    RequestTypeIds = filter.RequestTypeIds
                };
            }

            // 2026-12-28: also QA owner rows delegated to this employee today.
            return MasterDataApprovalAccess.PendingRowsFor(context, approverCode, companyId)
                .AsNoTracking()
                .Join(
                    BuildQueueQuery(context, approvalFilter, companyId),
                    approval => approval.TicketId,
                    ticket => ticket.Id,
                    (approval, ticket) => ticket)
                .Distinct();
        }

        private static TicketListFilter CopyUiFilter(TicketListFilter filter)
        {
            var copy = new TicketListFilter();
            if (filter == null)
            {
                return copy;
            }

            copy.StatusId = filter.StatusId;
            copy.RequestTypeId = filter.RequestTypeId;
            copy.RequestTypeIds = filter.RequestTypeIds;
            copy.BranchId = filter.BranchId;
            copy.BranchIds = filter.BranchIds;
            copy.PriorityId = filter.PriorityId;
            copy.PriorityIds = filter.PriorityIds;
            copy.SearchText = filter.SearchText;
            return copy;
        }

        /// <summary>
        /// AUTH-1: true when the actor has at least one Pending
        /// TicketApprovals row on a ticket in their company. Used with
        /// ITSM.Approval.View to open the Approvals tab without a role grant.
        /// Does not authorize approve — CanApproveTicket still checks the row.
        /// Company filter is an explicit Tickets join (same as GetApprovalQueue),
        /// not a navigation null-check that could widen or client-eval.
        /// </summary>
        public bool HasPendingApprovals(string approverCode)
        {
            if (string.IsNullOrWhiteSpace(approverCode))
            {
                return false;
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(approverCode);
            if (companyId <= 0)
            {
                return false;
            }

            using (var context = new ItsmDbContext())
            {
                return MasterDataApprovalAccess.PendingRowsFor(context, approverCode, companyId)
                    .AsNoTracking()
                    .Join(
                        context.Tickets.AsNoTracking()
                            .Where(t => t.CompanyId == companyId),
                        approval => approval.TicketId,
                        ticket => ticket.Id,
                        (approval, ticket) => approval.Id)
                    .Any();
            }
        }

        public List<TicketListItemDto> GetApprovalQueue(string approverCode)
        {
            return GetApprovalQueue(approverCode, null);
        }

        public List<TicketListItemDto> GetApprovalQueue(string approverCode, TicketListFilter filter)
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(approverCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                // Own ApproverCode + Pending only; company via BuildQueueQuery.
                // Admin Approval.View opens the tab but does not widen this set.
                // Branch, status, priority, and search stay off this tab.
                // Request type is the one queue filter applied here.
                var query = BuildApprovalQueueQuery(context, approverCode, filter, companyId);
                return PresentQueue(SortQueue(query).ToList());
            }
        }

        /// <summary>
        /// Unassigned open tickets whose company-wide dispatch cascade names this
        /// employee as the eligible agent (Phase E: no branch). The lowest active
        /// mapping Id wins at each step. Other agents on a duplicate row, and
        /// inactive or cross-company agents, are not given the ticket.
        /// </summary>
        public List<TicketListItemDto> GetMappedUnassignedQueue(string actorCode, TicketListFilter filter)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return new List<TicketListItemDto>();
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            if (filter == null)
            {
                filter = new TicketListFilter();
            }

            filter.OpenOnly = true;
            filter.UnassignedOnly = true;
            filter.AssigneeCode = null;

            using (var context = new ItsmDbContext())
            {
                // When: 2026-12-04 (Phase E)
                // What: Company-scoped mapped queue. Load the actor company's
                //       active mappings joined to MST_UserMaster (agent status and
                //       company), then resolve per ticket with the company-wide
                //       eligible-agent cascade. No SupportMapping.BranchId filter
                //       and no ticket.BranchId in resolution.
                // Why:  Branch is retired from routing; an inactive or
                //       cross-company agent must not see tickets as "mine".
                // When: 2026-12-21 (branch routing layer)
                // What: Resolution routes each ticket with its request type and
                //       service branch over the company's agent and group
                //       mappings and routing policy, loaded once.
                // Why:  The queue must name the agent routing would assign; a
                //       branch-scoped mapping only counts for its branch.
                var mappings = DispatchService.LoadCompanyIndividuals(context, companyId);
                if (!mappings.Any(m => string.Equals(
                        m.SupportAgentCode, actorCode, StringComparison.OrdinalIgnoreCase)))
                {
                    return new List<TicketListItemDto>();
                }

                var groups = DispatchService.LoadCompanyGroups(context, companyId);
                var routing = DispatchService.LoadRoutingConfiguration(context, companyId);
                var candidates = BuildQueueQuery(context, filter, companyId).ToList();

                return PresentQueue(candidates
                    .Where(row =>
                    {
                        if (!MasterDataApprovalRules.AgentAssignmentExpected(row.RequestTypeCode))
                        {
                            return false;
                        }

                        var resolved = DispatchService.ResolveMappedAgentFromRows(
                            mappings,
                            groups,
                            routing,
                            companyId,
                            row.RequestTypeId,
                            row.ServiceBranchId,
                            row.CategoryId,
                            row.SubCategoryId,
                            row.ItemId);
                        return !string.IsNullOrWhiteSpace(resolved)
                            && string.Equals(resolved.Trim(), actorCode.Trim(), StringComparison.OrdinalIgnoreCase);
                    })
                    .OrderBy(t => t.PrioritySortOrder)
                    .ThenByDescending(t => t.CreatedOn)
                    .ThenByDescending(t => t.Id)
                    .ToList());
            }
        }

        /// <summary>
        /// R6 unclaimed group queue: open tickets with blank assignee whose
        /// SupportGroupId lists the actor as an active member in the ticket company.
        /// Also lists open tickets held by that member's Team Leader after a
        /// HOD handoff, including in-flight tickets still stored on the
        /// company default group.
        /// </summary>
        public List<TicketListItemDto> GetGroupUnassignedQueue(string actorCode, TicketListFilter filter)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return new List<TicketListItemDto>();
            }

            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<TicketListItemDto>();
            }

            if (filter == null)
            {
                filter = new TicketListFilter();
            }

            filter.OpenOnly = true;

            using (var context = new ItsmDbContext())
            {
                // Keep membership + ticket filters on IQueryable so EF6 emits
                // EXISTS / join SQL before materialization (AsNoTracking + Select).
                var membershipQuery = context.SupportGroupMembers
                    .AsNoTracking()
                    .Where(m => m.IsActive
                        && m.EmployeeCode == actorCode
                        && m.Employee != null
                        && m.Employee.EmployeeStatus == "Active"
                        && m.Employee.CompanyId != null
                        && m.SupportGroup != null
                        && m.SupportGroup.IsActive
                        && m.SupportGroup.CompanyId == m.Employee.CompanyId.Value)
                    .Select(m => new
                    {
                        m.SupportGroupId,
                        CompanyId = m.Employee.CompanyId.Value
                    });

                var teamLeaderCodes = HodTeamLeaderHandoffAccess.LoadTeamLeaderCodesForActorGroups(
                    context, actorCode, companyId);
                var defaultGroupId = DispatchService.LoadCompanyDefaultGroupId(context, companyId);
                var queue = BuildQueueQuery(context, filter, companyId)
                    .Where(t => t.SupportGroupId != null
                        && t.CompanyId != null
                        && t.RequestTypeCode != MasterDataApprovalRules.RequestTypeCode
                        && (
                            ((t.AssigneeCode == null || t.AssigneeCode == "")
                                && membershipQuery.Any(m =>
                                    m.SupportGroupId == t.SupportGroupId.Value
                                    && m.CompanyId == t.CompanyId.Value))
                            || (t.AssigneeCode != null
                                && t.AssigneeCode != ""
                                && teamLeaderCodes.Contains(t.AssigneeCode)
                                && (membershipQuery.Any(m =>
                                        m.SupportGroupId == t.SupportGroupId.Value
                                        && m.CompanyId == t.CompanyId.Value)
                                    || (defaultGroupId.HasValue
                                        && t.SupportGroupId == defaultGroupId.Value)))));

                return PresentQueue(SortQueue(queue).ToList());
            }
        }

        /// <summary>
        /// Reassign picker. Group tickets list that group's active members.
        /// A company-default (IT HOD) ticket also lists Team Leaders who
        /// have team members, so HOD can hand the ticket to that team.
        /// </summary>
        public List<AgentLookupDto> GetReassignTargets(
            int workingGroupId,
            int ticketCompanyId,
            string actorCode,
            int? storedSupportGroupId)
        {
            var members = GetGroupActiveMembers(workingGroupId, ticketCompanyId);
            if (ticketCompanyId <= 0)
            {
                return members;
            }

            using (var context = new ItsmDbContext())
            {
                var storedIsDefault = HodTeamLeaderHandoffAccess.IsCompanyDefaultGroup(
                    context, storedSupportGroupId, ticketCompanyId);
                var workingIsDefault = HodTeamLeaderHandoffAccess.IsCompanyDefaultGroup(
                    context, workingGroupId, ticketCompanyId);
                if (!storedIsDefault
                    || !workingIsDefault
                    || !HodTeamLeaderHandoffAccess.IsCompanyDefaultMember(
                        context, actorCode, ticketCompanyId))
                {
                    return members;
                }

                var seen = new HashSet<string>(
                    members.Select(m => m.EmployeeCode),
                    StringComparer.OrdinalIgnoreCase);
                foreach (var leader in HodTeamLeaderHandoffAccess.ListHandoffTeamLeaders(
                    context, ticketCompanyId))
                {
                    if (leader == null
                        || string.IsNullOrWhiteSpace(leader.EmployeeCode)
                        || !seen.Add(leader.EmployeeCode))
                    {
                        continue;
                    }

                    members.Add(leader);
                }
            }

            return members
                .OrderBy(m => m.EmployeeName)
                .ToList();
        }

        /// <summary>
        /// Active members of the ticket's support group (same company).
        /// </summary>
        public List<AgentLookupDto> GetGroupActiveMembers(int supportGroupId, int ticketCompanyId)
        {
            if (supportGroupId <= 0 || ticketCompanyId <= 0)
            {
                return new List<AgentLookupDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.SupportGroupMembers
                    .AsNoTracking()
                    .Where(m => m.SupportGroupId == supportGroupId
                        && m.IsActive
                        && m.Employee != null
                        && m.Employee.EmployeeStatus == "Active"
                        && m.Employee.CompanyId == ticketCompanyId
                        && m.SupportGroup != null
                        && m.SupportGroup.IsActive
                        && m.SupportGroup.CompanyId == ticketCompanyId)
                    .OrderBy(m => m.Employee.EmployeeName)
                    .Select(m => new AgentLookupDto
                    {
                        EmployeeCode = m.EmployeeCode,
                        EmployeeName = m.Employee.EmployeeName
                    })
                    .ToList();
            }
        }

        public List<LookupItemDto> GetActiveStatuses()
        {
            using (var context = new ItsmDbContext())
            {
                return context.TicketStatuses
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Id)
                    .Select(s => new LookupItemDto { Id = s.Id, Name = s.Name })
                    .ToList();
            }
        }

        public List<TicketStatusCatalogDto> GetActiveStatusCatalog()
        {
            using (var context = new ItsmDbContext())
            {
                return context.TicketStatuses
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Id)
                    .Select(s => new TicketStatusCatalogDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        IsTerminal = s.IsTerminal
                    })
                    .ToList();
            }
        }

        public List<LookupItemDto> GetActivePriorities()
        {
            using (var context = new ItsmDbContext())
            {
                return context.Priorities
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Id)
                    .Select(s => new LookupItemDto { Id = s.Id, Name = s.Name })
                    .ToList();
            }
        }

        public List<LookupItemDto> GetActiveRequestTypes()
        {
            using (var context = new ItsmDbContext())
            {
                return context.RequestTypes
                    .AsNoTracking()
                    .Where(t => t.IsActive)
                    .OrderBy(t => t.Id)
                    .Select(t => new LookupItemDto
                    {
                        Id = t.Id,
                        Name = t.Code + " - " + t.Name
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// Active enrolled branches of the company, by name. Same rule
        /// Company Branches uses for Enrolled. Id is MST_Branch.Id, which
        /// Tickets.BranchId stores. companyId &lt;= 0 returns an empty list.
        /// </summary>
        public List<LookupItemDto> GetBranches(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<LookupItemDto>();
            }

            return new ServiceBranchLookupService()
                .ListEnrolled(companyId)
                .Select(b => new LookupItemDto
                {
                    Id = b.BranchId,
                    Name = b.Name
                })
                .ToList();
        }

        /// <summary>
        /// Gate 1 (2026-12-08): Active ITSM Agents (RoleKey ITSM_Agent only)
        /// in the authenticated actor's company. Used by the agent-path
        /// reassignment picker. Company is resolved from
        /// <paramref name="actorCode"/> via ItsmTenantContext — never from UI.
        /// Missing tenant or no agent-role holders returns an empty list.
        /// Group-routed pickers use <see cref="GetGroupActiveMembers"/> instead.
        /// </summary>
        public List<AgentLookupDto> GetActiveAgents(string actorCode)
        {
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return new List<AgentLookupDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var agentCodes = ItsmTicketAccess.LoadItsmAgentEmployeeCodes(context, companyId);
                if (agentCodes.Count == 0)
                {
                    return new List<AgentLookupDto>();
                }

                // Tenant-narrow in SQL; Active/company/agent-role inclusion is
                // applied in memory (EF6 cannot translate the shared helpers).
                return context.UserMasters
                    .AsNoTracking()
                    .Where(u => u.CompanyId == companyId)
                    .AsEnumerable()
                    .Where(u => ActiveAgentLookupRules.IncludeEmployee(
                        companyId, u.CompanyId, u.EmployeeStatus)
                        && agentCodes.Contains(u.EmployeeCode))
                    .OrderBy(u => u.EmployeeName)
                    .Select(u => new AgentLookupDto
                    {
                        EmployeeCode = u.EmployeeCode,
                        EmployeeName = u.EmployeeName
                    })
                    .ToList();
            }
        }

        private static IQueryable<TicketListItemDto> BuildQueueQuery(
            ItsmDbContext context,
            TicketListFilter filter,
            int actorCompanyId)
        {
            IQueryable<Ticket> query = context.Tickets.AsNoTracking()
                .Where(t => t.CompanyId == actorCompanyId);

            if (filter != null)
            {
                if (filter.OpenOnly)
                {
                    query = query.Where(t => !t.Status.IsTerminal);
                }

                if (!string.IsNullOrWhiteSpace(filter.InvolvedActorCode))
                {
                    query = ClosedTicketInvolvement.WhereActorInvolved(query, filter.InvolvedActorCode);
                }

                if (filter.StatusId.HasValue)
                {
                    query = query.Where(t => t.StatusId == filter.StatusId.Value);
                }

                var requestTypeIds = NormalizeFilterIds(filter.RequestTypeIds);
                if (requestTypeIds.Count > 0)
                {
                    query = query.Where(t => requestTypeIds.Contains(t.RequestTypeId));
                }
                else if (filter.RequestTypeId.HasValue)
                {
                    query = query.Where(t => t.RequestTypeId == filter.RequestTypeId.Value);
                }

                if (filter.BranchId.HasValue)
                {
                    query = query.Where(t => t.BranchId == filter.BranchId.Value);
                }

                var branchIds = NormalizeFilterIds(filter.BranchIds);
                if (branchIds.Count > 0)
                {
                    query = query.Where(t => branchIds.Contains(t.BranchId));
                }

                if (!string.IsNullOrWhiteSpace(filter.AssigneeCode))
                {
                    query = query.Where(t => t.AssigneeCode == filter.AssigneeCode);
                }

                if (filter.UnassignedOnly)
                {
                    query = query.Where(t => t.AssigneeCode == null || t.AssigneeCode == "");
                }

                var priorityIds = NormalizeFilterIds(filter.PriorityIds);
                if (priorityIds.Count > 0)
                {
                    query = query.Where(t => priorityIds.Contains(t.PriorityId));
                }
                else if (filter.PriorityId.HasValue)
                {
                    query = query.Where(t => t.PriorityId == filter.PriorityId.Value);
                }

                if (!string.IsNullOrWhiteSpace(filter.SearchText))
                {
                    var search = filter.SearchText.Trim().ToLower();
                    query = query.Where(t =>
                        t.Title.ToLower().Contains(search)
                        || t.TicketNumber.ToLower().Contains(search)
                        || (t.Description != null && t.Description.ToLower().Contains(search)));
                }
            }

            return query.Select(t => new TicketListItemDto
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                Title = t.Title,
                RequestTypeCode = t.RequestType.Code,
                RequestTypeName = t.RequestType.Code + " - " + t.RequestType.Name,
                StatusId = t.StatusId,
                StatusName = t.Status.Name,
                PriorityName = t.Priority.Name,
                RequesterName = t.Requester.EmployeeName,
                AssigneeName = t.Assignee != null ? t.Assignee.EmployeeName : "Unassigned",
                CategoryName = t.Category.Name,
                BranchName = t.Branch.Branch_Description,
                CreatedOn = t.CreatedOn,
                ResolvedOn = t.ResolvedOn,
                PrioritySortOrder = t.Priority.SlaResolutionHours,
                RequesterCode = t.RequesterCode,
                AssigneeCode = t.AssigneeCode,
                BranchId = t.BranchId,
                ServiceBranchId = t.ServiceBranchId,
                RequestTypeId = t.RequestTypeId,
                CategoryId = t.CategoryId,
                SubCategoryId = t.SubCategoryId,
                ItemId = t.ItemId,
                SupportGroupId = t.SupportGroupId,
                CompanyId = t.CompanyId
            });
        }

        private static IQueryable<TicketListItemDto> SortQueue(IQueryable<TicketListItemDto> query)
        {
            return query
                .OrderBy(t => t.PrioritySortOrder)
                .ThenByDescending(t => t.CreatedOn)
                .ThenByDescending(t => t.Id);
        }

        private static List<TicketListItemDto> AttachResolutionClocks(
            ItsmDbContext context,
            int companyId,
            List<TicketListItemDto> rows)
        {
            if (rows == null || rows.Count == 0 || companyId <= 0)
            {
                return PresentQueue(rows);
            }

            var ids = rows.Select(r => r.Id).ToList();
            var clocks = context.TicketSlaClocks
                .AsNoTracking()
                .Where(c => c.CompanyId == companyId
                    && ids.Contains(c.TicketId)
                    && c.MetricCode == "Resolution")
                .Select(c => new
                {
                    c.TicketId,
                    c.TargetDue,
                    c.BreachState,
                    c.StoppedAt,
                    c.PausedAt
                })
                .ToList()
                .ToDictionary(c => c.TicketId);

            foreach (var row in rows)
            {
                if (!clocks.ContainsKey(row.Id))
                {
                    row.SlaResolutionState = "Unbound";
                    continue;
                }

                var clock = clocks[row.Id];
                row.SlaResolutionDue = clock.TargetDue;
                if (clock.StoppedAt.HasValue)
                {
                    row.SlaResolutionState = clock.BreachState + "/Stopped";
                }
                else if (clock.PausedAt.HasValue)
                {
                    row.SlaResolutionState = clock.BreachState + "/Paused";
                }
                else
                {
                    row.SlaResolutionState = clock.BreachState;
                }
            }

            return PresentQueue(rows);
        }

        private static List<TicketListItemDto> PresentQueue(List<TicketListItemDto> rows)
        {
            if (rows == null)
            {
                return new List<TicketListItemDto>();
            }

            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row == null)
                {
                    continue;
                }

                row.AssigneeName = MasterDataApprovalRules.AssigneeDisplay(
                    row.RequestTypeCode,
                    row.AssigneeCode,
                    string.Equals(row.AssigneeName, MasterDataApprovalRules.UnassignedLabel, StringComparison.OrdinalIgnoreCase)
                        ? null
                        : row.AssigneeName);
            }

            return rows;
        }

        private static List<int> NormalizeFilterIds(List<int> ids)
        {
            var normalized = new List<int>();
            if (ids == null)
            {
                return normalized;
            }

            for (var i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                if (id > 0 && !normalized.Contains(id))
                {
                    normalized.Add(id);
                }
            }

            return normalized;
        }
    }
}
