// ========================================================================
// When: 2026-12-29
// What: Company-scoped ITSM dashboard aggregates and agent scorecards.
//       Batch-loads tickets, clocks, audits, and approvals, then applies
//       TicketTatRules. Does not call TicketTatService.MeasureForTicket
//       per ticket. One ItsmDbContext per call, disposed here.
// Why: Reporting UI stays DTO-bound. Missing company returns no rows.
//      Company ops require ITSM.Queue.View; scorecards follow the BLL scope.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public class TicketDashboardService
    {
        private const int QueryChunkSize = 400;

        public bool HasSameCompanyReportee(string actorCode)
        {
            var actor = NormalizeCode(actorCode);
            if (actor == null)
            {
                return false;
            }

            using (var context = new ItsmDbContext())
            {
                var employees = LoadCompanyEmployees(context, actor);
                var actorRow = employees.FirstOrDefault(e =>
                    string.Equals(e.EmployeeCode, actor, StringComparison.OrdinalIgnoreCase));
                var companyId = actorRow != null && actorRow.CompanyId.HasValue
                    ? actorRow.CompanyId.Value
                    : 0;
                return DashboardScopeRules.HasSameCompanyReportee(actor, companyId, employees);
            }
        }

        public bool CanOpenPage(string actorCode, bool hasDashboardView, bool hasQueueView)
        {
            return DashboardAccessRules.CanOpenPage(
                hasDashboardView,
                hasQueueView,
                HasSameCompanyReportee(actorCode));
        }

        public DashboardPageDto LoadDashboard(DashboardQuery query)
        {
            var result = new DashboardPageDto();
            if (query == null || string.IsNullOrWhiteSpace(query.ActorCode))
            {
                result.AccessDenied = true;
                result.DeniedMessage = "You do not have access to the ITSM dashboard.";
                return result;
            }

            var actor = query.ActorCode.Trim();
            DateTime periodFrom;
            DateTime periodToInclusive;
            DashboardMetricRules.NormalizePeriod(
                query.PeriodFrom, query.PeriodTo, DateTime.Today, out periodFrom, out periodToInclusive);
            result.PeriodFrom = periodFrom;
            result.PeriodTo = periodToInclusive;
            var periodToExclusive = DashboardMetricRules.PeriodToExclusive(periodToInclusive);

            using (var context = new ItsmDbContext())
            {
                var employees = LoadCompanyEmployees(context, actor);
                var actorRow = employees.FirstOrDefault(e =>
                    string.Equals(e.EmployeeCode, actor, StringComparison.OrdinalIgnoreCase));
                var companyId = actorRow != null && actorRow.CompanyId.HasValue
                    ? actorRow.CompanyId.Value
                    : 0;
                var hasReportee = DashboardScopeRules.HasSameCompanyReportee(actor, companyId, employees);

                if (!DashboardAccessRules.CanOpenPage(
                    query.HasDashboardView, query.HasQueueView, hasReportee))
                {
                    result.AccessDenied = true;
                    result.DeniedMessage = "You do not have access to the ITSM dashboard.";
                    return result;
                }

                var requestedNormalized = DashboardAccessRules.NormalizeScope(query.RequestedScope);
                result.EffectiveScope = DashboardAccessRules.ResolveScope(
                    query.RequestedScope,
                    query.HasDashboardView,
                    query.HasQueueView,
                    hasReportee);
                result.RequestedScopeRefused = requestedNormalized != null
                    && !string.Equals(requestedNormalized, result.EffectiveScope, StringComparison.OrdinalIgnoreCase);
                result.AllowedScopes = DashboardAccessRules.AllowedScopes(
                    query.HasDashboardView, query.HasQueueView, hasReportee);
                result.ShowCompanyOps = DashboardAccessRules.CanViewCompanyOps(query.HasQueueView);
                result.ShowScopedOps = true;
                result.ActorName = actorRow != null ? actorRow.EmployeeName : null;

                BindLookups(context, result, companyId);
                bool branchRefused;
                query.BranchIds = DashboardMetricRules.ResolveBranchFilters(
                    query.BranchIds, result.Branches.Select(b => b.Id).ToList(), out branchRefused);
                result.RequestedBranchRefused = branchRefused;

                if (companyId <= 0)
                {
                    result.EmptyOrgScope = true;
                    result.ShowScopedOps = false;
                    result.EmptyOrgScopeMessage = "No company is mapped to your employee record, so no dashboard rows are shown.";
                    return result;
                }

                var scopePeople = DashboardScopeRules.SelectScope(
                    result.EffectiveScope, actor, companyId, employees);
                result.ScopeHeader = BuildScopeHeader(context, result.EffectiveScope, actorRow);

                if (scopePeople.Count == 0
                    && (string.Equals(result.EffectiveScope, DashboardAccessRules.ScopeRegion, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(result.EffectiveScope, DashboardAccessRules.ScopeDepartment, StringComparison.OrdinalIgnoreCase)))
                {
                    result.EmptyOrgScope = true;
                    result.EmptyOrgScopeMessage = string.Equals(
                        result.EffectiveScope, DashboardAccessRules.ScopeRegion, StringComparison.OrdinalIgnoreCase)
                        ? "Your employee record has no Region, so the Region scope is empty."
                        : "Your employee record has no Department, so the Department scope is empty.";
                }

                var tickets = LoadCompanyTickets(context, companyId, query);
                var ticketIds = tickets.Select(t => t.Id).ToList();
                var clocks = LoadClocks(context, companyId, ticketIds);
                var audits = LoadAudits(context, companyId, ticketIds);
                var approvals = LoadApprovals(context, ticketIds);
                var calendars = LoadTatSupport(context, companyId, clocks);

                var now = DateTime.Now;
                var reopenTicketIds = new HashSet<int>(
                    audits.Where(a =>
                            DashboardMetricRules.IsReopenEvent(a.ActionType, a.OldValue, a.NewValue)
                            && DashboardMetricRules.DateInWindow(a.ActionedOn, periodFrom, periodToExclusive))
                        .Select(a => a.TicketId));
                if (result.ShowCompanyOps)
                {
                    FillOps(
                        result,
                        tickets,
                        clocks,
                        approvals,
                        periodFrom,
                        periodToExclusive,
                        now);

                    FillSnapshotDrill(
                        context,
                        result,
                        query,
                        actor,
                        companyId,
                        employees,
                        tickets,
                        clocks,
                        periodFrom,
                        periodToExclusive,
                        now);
                }

                var scopeCodes = new HashSet<string>(
                    scopePeople.Select(p => p.EmployeeCode).Where(c => !string.IsNullOrWhiteSpace(c)),
                    StringComparer.OrdinalIgnoreCase);
                FillScopedOps(
                    result,
                    tickets,
                    clocks,
                    scopeCodes,
                    periodFrom,
                    periodToExclusive,
                    now);

                FillScorecards(
                    context,
                    result,
                    query,
                    actor,
                    companyId,
                    scopePeople,
                    employees,
                    tickets,
                    clocks,
                    audits,
                    calendars,
                    reopenTicketIds,
                    periodFrom,
                    periodToExclusive,
                    now);

                // The drill-down replaces the attention list, so skip its access lookups.
                if (result.SnapshotDrill == null || query.ForExport)
                {
                    FillReviewQueue(
                        context,
                        result,
                        query,
                        actor,
                        companyId,
                        scopeCodes,
                        employees,
                        tickets,
                        clocks,
                        reopenTicketIds,
                        now);
                }
            }

            return result;
        }

        private static List<DashboardEmployeeRow> LoadCompanyEmployees(ItsmDbContext context, string actor)
        {
            var companyId = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == actor)
                .Select(u => u.CompanyId)
                .FirstOrDefault();
            if (!companyId.HasValue || companyId.Value <= 0)
            {
                var actorOnly = context.UserMasters.AsNoTracking()
                    .Where(u => u.EmployeeCode == actor)
                    .Select(u => new DashboardEmployeeRow
                    {
                        EmployeeCode = u.EmployeeCode,
                        EmployeeName = u.EmployeeName,
                        EmployeeStatus = u.EmployeeStatus,
                        CompanyId = u.CompanyId,
                        ReportingManagerCode = u.ReportingManagerCode,
                        RegionId = u.RegionId,
                        DepartmentId = u.DepartmentId
                    })
                    .FirstOrDefault();
                return actorOnly == null
                    ? new List<DashboardEmployeeRow>()
                    : new List<DashboardEmployeeRow> { actorOnly };
            }

            var company = companyId.Value;
            return context.UserMasters.AsNoTracking()
                .Where(u => u.CompanyId == company)
                .Select(u => new DashboardEmployeeRow
                {
                    EmployeeCode = u.EmployeeCode,
                    EmployeeName = u.EmployeeName,
                    EmployeeStatus = u.EmployeeStatus,
                    CompanyId = u.CompanyId,
                    ReportingManagerCode = u.ReportingManagerCode,
                    RegionId = u.RegionId,
                    DepartmentId = u.DepartmentId
                })
                .ToList();
        }

        private static void BindLookups(ItsmDbContext context, DashboardPageDto result, int companyId)
        {
            result.RequestTypes = context.RequestTypes.AsNoTracking()
                .Where(t => t.IsActive)
                .OrderBy(t => t.Id)
                .Select(t => new LookupItemDto { Id = t.Id, Name = t.Code + " - " + t.Name })
                .ToList();
            result.Priorities = context.Priorities.AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.Id)
                .Select(p => new LookupItemDto { Id = p.Id, Name = p.Name })
                .ToList();
            // Active itsm.MST_CompanyBranch rows of this company, the same rule
            // CompanyBranchConfig shows as Enrolled. The id is MST_Branch.Id,
            // which is also what Tickets.BranchId stores.
            if (companyId > 0)
            {
                result.Branches = ServiceBranchLookupService.ListEnrolled(context, companyId)
                    .Select(b => new LookupItemDto { Id = b.BranchId, Name = b.Name })
                    .ToList();
            }
            result.Categories = context.Categories.AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Id)
                .Select(c => new LookupItemDto { Id = c.Id, Name = c.Name })
                .ToList();
            if (companyId > 0)
            {
                result.SupportGroups = context.SupportGroups.AsNoTracking()
                    .Where(g => g.CompanyId == companyId && g.IsActive)
                    .OrderBy(g => g.Name)
                    .ThenBy(g => g.Id)
                    .Select(g => new LookupItemDto { Id = g.Id, Name = g.Name })
                    .ToList();
            }
        }

        private static string BuildScopeHeader(
            ItsmDbContext context,
            string scope,
            DashboardEmployeeRow actorRow)
        {
            if (string.Equals(scope, DashboardAccessRules.ScopeRegion, StringComparison.OrdinalIgnoreCase))
            {
                if (actorRow == null || !actorRow.RegionId.HasValue)
                {
                    return "Region (none)";
                }

                var key = actorRow.RegionId.Value.ToString();
                var name = context.Regions.AsNoTracking()
                    .Where(r => r.Region_ID == key)
                    .Select(r => r.Region_Description)
                    .FirstOrDefault();
                return DashboardMetricRules.FormatOrgScopeHeader("Region", key, name);
            }

            if (string.Equals(scope, DashboardAccessRules.ScopeDepartment, StringComparison.OrdinalIgnoreCase))
            {
                if (actorRow == null || !actorRow.DepartmentId.HasValue)
                {
                    return "Department (none)";
                }

                var departmentId = actorRow.DepartmentId.Value;
                var key = DashboardMetricRules.DepartmentBusinessKey(departmentId);
                var name = context.Departments.AsNoTracking()
                    .Where(d => d.Department_ID == key)
                    .Select(d => d.Department_Description)
                    .FirstOrDefault();
                return DashboardMetricRules.FormatOrgScopeHeader("Department", key, name);
            }

            if (string.Equals(scope, DashboardAccessRules.ScopeReportee, StringComparison.OrdinalIgnoreCase))
            {
                return "Reportee tree (includes you)";
            }

            return "Self";
        }

        private static List<DashTicketRow> LoadCompanyTickets(
            ItsmDbContext context,
            int companyId,
            DashboardQuery query)
        {
            DateTime periodFrom;
            DateTime periodToInclusive;
            DashboardMetricRules.NormalizePeriod(
                query.PeriodFrom, query.PeriodTo, DateTime.Today, out periodFrom, out periodToInclusive);
            var periodToExclusive = DashboardMetricRules.PeriodToExclusive(periodToInclusive);

            var q = context.Tickets.AsNoTracking()
                .Where(t => t.CompanyId == companyId
                    && ((t.CreatedOn >= periodFrom && t.CreatedOn < periodToExclusive)
                        || (t.ResolvedOn.HasValue && t.ResolvedOn.Value >= periodFrom && t.ResolvedOn.Value < periodToExclusive)
                        || (t.ClosedOn.HasValue && t.ClosedOn.Value >= periodFrom && t.ClosedOn.Value < periodToExclusive)
                        || (t.Status != null && !t.Status.IsTerminal)));
            var requestTypeIds = DashboardMetricRules.NormalizeFilterIds(query.RequestTypeIds);
            if (requestTypeIds.Count > 0)
            {
                q = q.Where(t => requestTypeIds.Contains(t.RequestTypeId));
            }

            var priorityIds = DashboardMetricRules.NormalizeFilterIds(query.PriorityIds);
            if (priorityIds.Count > 0)
            {
                q = q.Where(t => priorityIds.Contains(t.PriorityId));
            }

            var branchIds = DashboardMetricRules.NormalizeFilterIds(query.BranchIds);
            if (branchIds.Count > 0)
            {
                q = q.Where(t => branchIds.Contains(t.BranchId));
            }

            var categoryIds = DashboardMetricRules.NormalizeFilterIds(query.CategoryIds);
            if (categoryIds.Count > 0)
            {
                q = q.Where(t => categoryIds.Contains(t.CategoryId));
            }

            var supportGroupIds = DashboardMetricRules.NormalizeFilterIds(query.SupportGroupIds);
            if (supportGroupIds.Count > 0)
            {
                q = q.Where(t => t.SupportGroupId.HasValue && supportGroupIds.Contains(t.SupportGroupId.Value));
            }

            var rows = q.Select(t => new DashTicketRow
            {
                Id = t.Id,
                TicketNumber = t.TicketNumber,
                Title = t.Title,
                RequestTypeId = t.RequestTypeId,
                RequestTypeName = t.RequestType.Code + " - " + t.RequestType.Name,
                PriorityId = t.PriorityId,
                PriorityName = t.Priority.Name,
                StatusName = t.Status.Name,
                IsTerminal = t.Status.IsTerminal,
                AssigneeCode = t.AssigneeCode,
                RequesterCode = t.RequesterCode,
                BranchId = t.BranchId,
                BranchName = t.Branch.Branch_Description,
                ServiceBranchId = t.ServiceBranchId,
                CategoryId = t.CategoryId,
                CategoryName = t.Category.Name,
                SubCategoryId = t.SubCategoryId,
                SubCategoryName = t.SubCategory.Name,
                ItemId = t.ItemId,
                SupportGroupId = t.SupportGroupId,
                SupportGroupName = t.SupportGroup != null ? t.SupportGroup.Name : null,
                ImpactName = t.Impact.Name,
                UrgencyName = t.Urgency.Name,
                CompanyId = t.CompanyId,
                CsatScore = t.CsatScore,
                CreatedOn = t.CreatedOn,
                ResolvedOn = t.ResolvedOn,
                ClosedOn = t.ClosedOn
            }).ToList();

            var serviceBranchIds = rows
                .Where(r => r.ServiceBranchId.HasValue)
                .Select(r => r.ServiceBranchId.Value)
                .Distinct()
                .ToList();
            if (serviceBranchIds.Count > 0)
            {
                var names = context.Branches.AsNoTracking()
                    .Where(b => serviceBranchIds.Contains(b.Id))
                    .Select(b => new { b.Id, b.Branch_Description })
                    .ToList()
                    .ToDictionary(b => b.Id, b => b.Branch_Description);
                foreach (var row in rows)
                {
                    if (!row.ServiceBranchId.HasValue)
                    {
                        continue;
                    }

                    string serviceName;
                    if (names.TryGetValue(row.ServiceBranchId.Value, out serviceName))
                    {
                        row.ServiceBranchName = serviceName;
                    }
                }
            }

            return rows;
        }

        private static List<DashClockRow> LoadClocks(
            ItsmDbContext context,
            int companyId,
            List<int> ticketIds)
        {
            var result = new List<DashClockRow>();
            foreach (var chunk in Chunk(ticketIds, QueryChunkSize))
            {
                var ids = chunk;
                result.AddRange(context.TicketSlaClocks.AsNoTracking()
                    .Where(c => c.CompanyId == companyId && ids.Contains(c.TicketId))
                    .Select(c => new DashClockRow
                    {
                        TicketId = c.TicketId,
                        MetricCode = c.MetricCode,
                        PolicyId = c.PolicyId,
                        SnapshotId = c.SnapshotId,
                        CalendarVersionId = c.CalendarVersionId,
                        StoppedAt = c.StoppedAt,
                        BreachState = c.BreachState
                    })
                    .ToList());
            }

            return result;
        }

        private static List<DashAuditRow> LoadAudits(
            ItsmDbContext context,
            int companyId,
            List<int> ticketIds)
        {
            var result = new List<DashAuditRow>();
            foreach (var chunk in Chunk(ticketIds, QueryChunkSize))
            {
                var ids = chunk;
                result.AddRange(context.TicketAuditLogs.AsNoTracking()
                    .Where(a => a.CompanyId == companyId && ids.Contains(a.TicketId))
                    .Select(a => new DashAuditRow
                    {
                        TicketId = a.TicketId,
                        ActionType = a.ActionType,
                        OldValue = a.OldValue,
                        NewValue = a.NewValue,
                        ActionedOn = a.ActionedOn
                    })
                    .ToList());
            }

            return result;
        }

        private static List<DashApprovalRow> LoadApprovals(ItsmDbContext context, List<int> ticketIds)
        {
            var result = new List<DashApprovalRow>();
            foreach (var chunk in Chunk(ticketIds, QueryChunkSize))
            {
                var ids = chunk;
                result.AddRange(context.TicketApprovals.AsNoTracking()
                    .Where(a => ids.Contains(a.TicketId)
                                && a.ApprovalStatus != WorkflowRetriggerRules.SupersededStatus)
                    .Select(a => new DashApprovalRow
                    {
                        TicketId = a.TicketId,
                        ApprovalLevel = a.ApprovalLevel,
                        ApprovalStatus = a.ApprovalStatus,
                        CreatedOn = a.CreatedOn,
                        ActionedOn = a.ActionedOn
                    })
                    .ToList());
            }

            return result;
        }

        private static TatSupportMaps LoadTatSupport(
            ItsmDbContext context,
            int companyId,
            List<DashClockRow> clocks)
        {
            var maps = new TatSupportMaps();
            if (clocks.Count == 0)
            {
                return maps;
            }

            var snapshotIds = clocks.Select(c => c.SnapshotId).Distinct().ToList();
            var policyIds = clocks.Select(c => c.PolicyId).Distinct().ToList();
            var versionIds = clocks.Select(c => c.CalendarVersionId).Distinct().ToList();

            foreach (var chunk in Chunk(snapshotIds, QueryChunkSize))
            {
                var ids = chunk;
                foreach (var snap in context.SlaPolicySnapshots.AsNoTracking()
                    .Where(s => ids.Contains(s.Id))
                    .Select(s => new { s.Id, s.CompanyId, s.PolicyId, s.CalendarVersionId })
                    .ToList())
                {
                    maps.Snapshots[snap.Id] = new SnapRef
                    {
                        CompanyId = snap.CompanyId,
                        PolicyId = snap.PolicyId,
                        CalendarVersionId = snap.CalendarVersionId
                    };
                }
            }

            foreach (var chunk in Chunk(policyIds, QueryChunkSize))
            {
                var ids = chunk;
                foreach (var policy in context.SlaPolicies.AsNoTracking()
                    .Where(p => ids.Contains(p.Id))
                    .Select(p => new { p.Id, p.CompanyId })
                    .ToList())
                {
                    maps.PolicyCompany[policy.Id] = policy.CompanyId;
                }

                foreach (var pause in context.SlaPolicyPauseStatuses.AsNoTracking()
                    .Where(ps => ids.Contains(ps.PolicyId)
                                 && ps.Policy != null
                                 && ps.Policy.CompanyId == companyId)
                    .Select(ps => new { ps.PolicyId, ps.StatusName })
                    .ToList())
                {
                    List<string> names;
                    if (!maps.PauseNames.TryGetValue(pause.PolicyId, out names))
                    {
                        names = new List<string>();
                        maps.PauseNames[pause.PolicyId] = names;
                    }

                    names.Add(pause.StatusName);
                }
            }

            foreach (var chunk in Chunk(versionIds, QueryChunkSize))
            {
                var ids = chunk;
                var projected = context.SlaCalendarVersions.AsNoTracking()
                    .Where(v => ids.Contains(v.Id)
                                && v.Calendar != null
                                && v.Calendar.CompanyId == companyId)
                    .Select(v => new
                    {
                        v.Id,
                        CalendarCompanyId = v.Calendar.CompanyId,
                        TimeZoneId = v.Calendar.TimeZoneId,
                        Hours = v.BusinessHours.Select(h => new
                        {
                            h.DayOfWeek,
                            h.OpenTime,
                            h.CloseTime
                        }),
                        Holidays = v.Holidays.Select(h => h.HolidayDate)
                    })
                    .ToList();

                foreach (var item in projected)
                {
                    maps.CalendarCompany[item.Id] = item.CalendarCompanyId;
                    if (!TicketTatRules.TryValidateCalendarOwnership(companyId, item.CalendarCompanyId))
                    {
                        continue;
                    }

                    var tz = !string.IsNullOrWhiteSpace(item.TimeZoneId)
                        ? item.TimeZoneId
                        : "India Standard Time";
                    maps.Calendars[item.Id] = new SlaCalendarVersionDto
                    {
                        Id = item.Id,
                        TimeZoneId = tz,
                        Hours = item.Hours
                            .Select(h => new SlaHoursWindow
                            {
                                DayOfWeek = h.DayOfWeek,
                                OpenTime = h.OpenTime,
                                CloseTime = h.CloseTime
                            })
                            .ToList(),
                        Holidays = item.Holidays.Select(d => d.Date).ToList()
                    };
                }
            }

            return maps;
        }

        private static void FillOps(
            DashboardPageDto result,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            List<DashApprovalRow> approvals,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var windowTickets = tickets.Where(t => TicketTouchesWindow(t, periodFrom, periodToExclusive)).ToList();
            Func<string, List<DashboardSnapshotRow<DashTicketRow, DashClockRow>>> members =
                key => DashboardSnapshotRules.Select(key, tickets, clocks, periodFrom, periodToExclusive);
            var openTickets = members(DashboardSnapshotRules.Open).Select(r => r.Ticket).ToList();
            result.OpsTiles.OpenCount = openTickets.Count;
            result.OpsTiles.UnassignedCount = members(DashboardSnapshotRules.Unassigned)
                .Count(r => MasterDataApprovalRules.AgentAssignmentExpectedFromName(r.Ticket.RequestTypeName));
            result.OpsTiles.PendingApprovalCount = members(DashboardSnapshotRules.PendingApproval).Count;
            result.OpsTiles.InProgressCount = members(DashboardSnapshotRules.InProgress).Count;
            result.OpsTiles.OnHoldCount = members(DashboardSnapshotRules.OnHold).Count;
            result.OpsTiles.ResolvedAwaitingCloseCount = members(DashboardSnapshotRules.ResolvedAwaitingClose).Count;
            result.OpsTiles.CreatedInPeriod = members(DashboardSnapshotRules.Created).Count;
            result.OpsTiles.ResolvedInPeriod = members(DashboardSnapshotRules.Resolved).Count;
            result.OpsTiles.ClosedInPeriod = members(DashboardSnapshotRules.Closed).Count;
            result.OpsTiles.SlaWarningCount = members(DashboardSnapshotRules.SlaWarning).Count;
            result.OpsTiles.SlaBreachedCount = members(DashboardSnapshotRules.SlaBreached).Count;

            foreach (var ticket in openTickets)
            {
                var bucket = DashboardMetricRules.AgingBucket(ticket.CreatedOn, now);
                if (bucket == DashboardMetricRules.AgingBucket0To1)
                {
                    result.Aging.Bucket0To1++;
                }
                else if (bucket == DashboardMetricRules.AgingBucket1To3)
                {
                    result.Aging.Bucket1To3++;
                }
                else if (bucket == DashboardMetricRules.AgingBucket3To7)
                {
                    result.Aging.Bucket3To7++;
                }
                else
                {
                    result.Aging.Bucket7Plus++;
                }
            }

            var dayMap = new Dictionary<string, DashboardDayCountDto>(StringComparer.Ordinal);
            for (var day = periodFrom.Date; day < periodToExclusive; day = day.AddDays(1))
            {
                var key = day.ToString("yyyy-MM-dd");
                dayMap[key] = new DashboardDayCountDto { Day = key };
            }

            foreach (var ticket in tickets)
            {
                IncrementDay(dayMap, ticket.CreatedOn, periodFrom, periodToExclusive, d => d.Created++);
                if (ticket.ResolvedOn.HasValue)
                {
                    IncrementDay(dayMap, ticket.ResolvedOn.Value, periodFrom, periodToExclusive, d => d.Resolved++);
                }

                if (ticket.ClosedOn.HasValue)
                {
                    IncrementDay(dayMap, ticket.ClosedOn.Value, periodFrom, periodToExclusive, d => d.Closed++);
                }
            }

            result.VolumeByDay = dayMap.Values.OrderBy(d => d.Day).ToList();
            result.VolumeByRequestType = NamedCounts(windowTickets, t => t.RequestTypeName, "Unknown");
            result.VolumeByPriority = NamedCounts(windowTickets, t => t.PriorityName, "Unknown");
            result.VolumeByCategory = NamedCounts(windowTickets, t => t.CategoryName, "Unknown");
            result.VolumeBySubCategory = NamedCounts(windowTickets, t => t.SubCategoryName, "Unknown");
            result.VolumeBySupportGroup = NamedCounts(windowTickets, t => t.SupportGroupName, "No support group");
            result.VolumeByBranch = NamedCounts(windowTickets, t => t.BranchName, "Unknown branch");
            result.VolumeByServiceBranch = NamedCounts(windowTickets, t => t.ServiceBranchName, "No service branch");
            result.VolumeByStatus = NamedCounts(windowTickets, t => t.StatusName, "Unknown");
            result.VolumeByImpact = NamedCounts(windowTickets, t => t.ImpactName, "Unknown");

            var companyTicketIds = new HashSet<int>(tickets.Select(t => t.Id));
            var stoppedResolution = members(DashboardSnapshotRules.ResolutionSla);
            var met = stoppedResolution.Count(r => DashboardSnapshotRules.IsSlaMet(r.Clock.BreachState));
            result.OpsTiles.ResolutionSlaCompliancePercent =
                DashboardMetricRules.CompliancePercent(met, stoppedResolution.Count);

            var opsApprovals = approvals.Where(a => companyTicketIds.Contains(a.TicketId)).ToList();
            var pending = opsApprovals.Where(a =>
                string.Equals(a.ApprovalStatus, "Pending", StringComparison.OrdinalIgnoreCase)).ToList();
            result.Approvals.PendingCount = pending.Count;
            if (pending.Count > 0)
            {
                result.Approvals.AveragePendingAgeHours = pending
                    .Average(a => Math.Max(0, (now - a.CreatedOn).TotalHours));
            }

            result.Approvals.ApprovedInPeriod = opsApprovals.Count(a =>
                string.Equals(a.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)
                && DashboardMetricRules.TimestampInWindow(a.ActionedOn, periodFrom, periodToExclusive));
            result.Approvals.RejectedInPeriod = opsApprovals.Count(a =>
                string.Equals(a.ApprovalStatus, "Rejected", StringComparison.OrdinalIgnoreCase)
                && DashboardMetricRules.TimestampInWindow(a.ActionedOn, periodFrom, periodToExclusive));

            result.ApprovalsByLevel = pending
                .GroupBy(a => DashboardMetricRules.NamedOrFallback(a.ApprovalLevel, "Unknown"))
                .Select(g => new DashboardApprovalLevelDto
                {
                    ApprovalLevel = g.Key,
                    PendingCount = g.Count(),
                    AveragePendingAgeHours = g.Average(a => Math.Max(0, (now - a.CreatedOn).TotalHours))
                })
                .OrderByDescending(x => x.PendingCount)
                .ThenBy(x => x.ApprovalLevel)
                .ToList();
        }

        private static void FillScopedOps(
            DashboardPageDto result,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            HashSet<string> scopeCodes,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var scoped = tickets
                .Where(t => DashboardMetricRules.TicketAssignedToScope(t.AssigneeCode, scopeCodes))
                .ToList();
            var windowTickets = scoped.Where(t => TicketTouchesWindow(t, periodFrom, periodToExclusive)).ToList();
            var openTickets = scoped.Where(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)).ToList();
            result.ScopedOpsTiles.OpenCount = openTickets.Count;
            result.ScopedOpsTiles.UnassignedCount = 0;
            result.ScopedOpsTiles.PendingApprovalCount = openTickets.Count(t =>
                string.Equals(t.StatusName, TicketLifecycleStages.PendingApprovalStatus, StringComparison.Ordinal));
            result.ScopedOpsTiles.InProgressCount = openTickets.Count(t =>
                string.Equals(t.StatusName, TicketLifecycleStages.InProgressStatus, StringComparison.Ordinal));
            result.ScopedOpsTiles.OnHoldCount = openTickets.Count(t =>
                string.Equals(t.StatusName, TicketLifecycleStages.OnHoldStatus, StringComparison.Ordinal));
            result.ScopedOpsTiles.ResolvedAwaitingCloseCount = scoped.Count(t =>
                string.Equals(t.StatusName, TicketLifecycleStages.ResolvedStatus, StringComparison.Ordinal));
            result.ScopedOpsTiles.CreatedInPeriod = scoped.Count(t =>
                DashboardMetricRules.DateInWindow(t.CreatedOn, periodFrom, periodToExclusive));
            result.ScopedOpsTiles.ResolvedInPeriod = scoped.Count(t =>
                DashboardMetricRules.TimestampInWindow(t.ResolvedOn, periodFrom, periodToExclusive));
            result.ScopedOpsTiles.ClosedInPeriod = scoped.Count(t =>
                DashboardMetricRules.TimestampInWindow(t.ClosedOn, periodFrom, periodToExclusive));

            var openIds = new HashSet<int>(openTickets.Select(t => t.Id));
            var openResolution = clocks.Where(c =>
                openIds.Contains(c.TicketId)
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && !c.StoppedAt.HasValue).ToList();
            result.ScopedOpsTiles.SlaWarningCount = openResolution.Count(c =>
                DashboardMetricRules.IsSlaWarning(c.BreachState));
            result.ScopedOpsTiles.SlaBreachedCount = openResolution.Count(c =>
                DashboardMetricRules.IsSlaBreached(c.BreachState));

            var scopedIds = new HashSet<int>(scoped.Select(t => t.Id));
            var stoppedResolution = clocks.Where(c =>
                scopedIds.Contains(c.TicketId)
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && DashboardMetricRules.TimestampInWindow(c.StoppedAt, periodFrom, periodToExclusive)).ToList();
            var met = stoppedResolution.Count(c => !DashboardMetricRules.IsSlaBreached(c.BreachState));
            result.ScopedOpsTiles.ResolutionSlaCompliancePercent =
                DashboardMetricRules.CompliancePercent(met, stoppedResolution.Count);

            foreach (var ticket in openTickets)
            {
                var bucket = DashboardMetricRules.AgingBucket(ticket.CreatedOn, now);
                if (bucket == DashboardMetricRules.AgingBucket0To1)
                {
                    result.ScopedAging.Bucket0To1++;
                }
                else if (bucket == DashboardMetricRules.AgingBucket1To3)
                {
                    result.ScopedAging.Bucket1To3++;
                }
                else if (bucket == DashboardMetricRules.AgingBucket3To7)
                {
                    result.ScopedAging.Bucket3To7++;
                }
                else
                {
                    result.ScopedAging.Bucket7Plus++;
                }
            }

            result.ScopedVolumeByCategory = NamedCounts(windowTickets, t => t.CategoryName, "Unknown");
            result.ScopedVolumeBySupportGroup = NamedCounts(windowTickets, t => t.SupportGroupName, "No support group");
            result.ScopedVolumeByBranch = NamedCounts(windowTickets, t => t.BranchName, "Unknown branch");
        }

        private static void FillScorecards(
            ItsmDbContext context,
            DashboardPageDto result,
            DashboardQuery query,
            string actor,
            int companyId,
            List<DashboardEmployeeRow> scopePeople,
            List<DashboardEmployeeRow> companyEmployees,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            List<DashAuditRow> audits,
            TatSupportMaps calendars,
            HashSet<int> reopenTicketIds,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var scopeCodes = new HashSet<string>(
                scopePeople.Select(p => p.EmployeeCode).Where(c => !string.IsNullOrWhiteSpace(c)),
                StringComparer.OrdinalIgnoreCase);

            var agentRoleCodes = ItsmTicketAccess.LoadItsmAgentEmployeeCodes(context, companyId);
            var groupMemberCodes = new HashSet<string>(
                context.SupportGroupMembers.AsNoTracking()
                    .Where(m => m.IsActive
                                && m.SupportGroup != null
                                && m.SupportGroup.IsActive
                                && m.SupportGroup.CompanyId == companyId)
                    .Select(m => m.EmployeeCode)
                    .ToList(),
                StringComparer.OrdinalIgnoreCase);

            var assigneeCodesInWindow = new HashSet<string>(
                tickets.Where(t => TicketTouchesWindow(t, periodFrom, periodToExclusive)
                                   && DashboardMetricRules.HasAgentCredit(t.AssigneeCode))
                    .Select(t => t.AssigneeCode.Trim()),
                StringComparer.OrdinalIgnoreCase);

            var employeesByCode = companyEmployees
                .Where(e => !string.IsNullOrWhiteSpace(e.EmployeeCode))
                .GroupBy(e => e.EmployeeCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

            var scorePeople = new List<DashboardEmployeeRow>();
            foreach (var person in scopePeople)
            {
                var code = person.EmployeeCode == null ? null : person.EmployeeCode.Trim();
                if (code == null)
                {
                    continue;
                }

                if (DashboardMetricRules.IncludeOnScorecard(
                    person,
                    companyId,
                    true,
                    agentRoleCodes.Contains(code),
                    groupMemberCodes.Contains(code),
                    assigneeCodesInWindow.Contains(code)))
                {
                    scorePeople.Add(person);
                }
            }

            var auditsByTicket = audits.GroupBy(a => a.TicketId).ToDictionary(g => g.Key, g => g.ToList());
            var clocksByTicket = clocks.GroupBy(c => c.TicketId).ToDictionary(g => g.Key, g => g.ToList());
            var tatByTicket = new Dictionary<int, TicketTatMeasurement>();
            foreach (var ticket in tickets)
            {
                List<DashAuditRow> ticketAudits;
                if (!auditsByTicket.TryGetValue(ticket.Id, out ticketAudits))
                {
                    ticketAudits = new List<DashAuditRow>();
                }

                List<DashClockRow> ticketClocks;
                if (!clocksByTicket.TryGetValue(ticket.Id, out ticketClocks))
                {
                    ticketClocks = new List<DashClockRow>();
                }

                tatByTicket[ticket.Id] = MeasureTicket(ticket, ticketAudits, ticketClocks, calendars, companyId);
            }

            var rows = new List<DashboardScorecardRowDto>();
            foreach (var person in scorePeople.OrderBy(p => p.EmployeeName).ThenBy(p => p.EmployeeCode))
            {
                rows.Add(BuildScorecardRow(
                    person,
                    tickets,
                    clocks,
                    tatByTicket,
                    reopenTicketIds,
                    periodFrom,
                    periodToExclusive,
                    now));
            }

            result.Scorecards = rows;
            result.ScopeTotals = BuildScopeTotals(rows, tickets, clocks, tatByTicket, reopenTicketIds, scopeCodes, periodFrom, periodToExclusive, now);

            var selected = NormalizeCode(query.SelectedAgentCode);
            if (selected != null && scopeCodes.Contains(selected))
            {
                DashboardEmployeeRow selectedPerson;
                employeesByCode.TryGetValue(selected, out selectedPerson);
                result.SelectedAgentCode = selected;
                result.SelectedAgentName = selectedPerson != null ? selectedPerson.EmployeeName : selected;
                result.SelectedAgentTickets = tickets
                    .Where(t => DashboardMetricRules.TicketCreditsAgent(t.AssigneeCode, selected)
                                && (TicketTouchesWindow(t, periodFrom, periodToExclusive) || !t.IsTerminal))
                    .OrderByDescending(t => t.CreatedOn)
                    .Select(t => new DashboardAgentTicketDto
                    {
                        TicketId = t.Id,
                        TicketNumber = t.TicketNumber,
                        Title = t.Title,
                        StatusName = t.StatusName,
                        PriorityName = t.PriorityName,
                        CategoryName = DashboardMetricRules.NamedOrFallback(t.CategoryName, "Unknown"),
                        SupportGroupName = DashboardMetricRules.NamedOrFallback(t.SupportGroupName, "No support group"),
                        BranchName = DashboardMetricRules.NamedOrFallback(t.BranchName, "Unknown branch"),
                        SlaState = OpenResolutionState(clocks, t.Id),
                        AgingBucket = DashboardMetricRules.DisplayAgingBucket(t.IsTerminal, t.StatusName, t.CreatedOn, now),
                        CreatedOn = t.CreatedOn,
                        CanOpenDetail = !query.ForExport && ItsmTicketAccess.CanViewTicket(
                            context,
                            t.Id,
                            actor,
                            t.RequesterCode,
                            t.AssigneeCode,
                            query.HasTicketView,
                            companyId,
                            t.CompanyId,
                            t.BranchId,
                            t.CategoryId,
                            t.SubCategoryId,
                            t.ItemId,
                            t.SupportGroupId)
                    })
                    .ToList();
            }
        }

        private static DashboardScorecardRowDto BuildScorecardRow(
            DashboardEmployeeRow person,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            Dictionary<int, TicketTatMeasurement> tatByTicket,
            HashSet<int> reopenTicketIds,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var assigned = tickets.Where(t => DashboardMetricRules.TicketCreditsAgent(t.AssigneeCode, person.EmployeeCode)).ToList();
            var assignedIds = new HashSet<int>(assigned.Select(t => t.Id));
            var openAssignedIds = new HashSet<int>(assigned.Where(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)).Select(t => t.Id));
            var resolutionTats = new List<double>();
            var closureTats = new List<double>();
            var csat = new List<double>();
            foreach (var ticket in assigned)
            {
                TicketTatMeasurement tat;
                if (tatByTicket.TryGetValue(ticket.Id, out tat) && tat != null)
                {
                    if (tat.ResolutionBusinessHours.HasValue
                        && DashboardMetricRules.TimestampInWindow(ticket.ResolvedOn, periodFrom, periodToExclusive))
                    {
                        resolutionTats.Add(tat.ResolutionBusinessHours.Value);
                    }

                    if (tat.ClosureBusinessHours.HasValue
                        && DashboardMetricRules.TimestampInWindow(ticket.ClosedOn, periodFrom, periodToExclusive))
                    {
                        closureTats.Add(tat.ClosureBusinessHours.Value);
                    }
                }

                if (ticket.CsatScore.HasValue
                    && DashboardMetricRules.TimestampInWindow(ticket.ClosedOn, periodFrom, periodToExclusive))
                {
                    csat.Add(ticket.CsatScore.Value);
                }
            }

            var stoppedResolution = clocks.Where(c =>
                assignedIds.Contains(c.TicketId)
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && DashboardMetricRules.TimestampInWindow(c.StoppedAt, periodFrom, periodToExclusive)).ToList();
            var met = stoppedResolution.Count(c =>
                !string.Equals(c.BreachState, TicketSlaClock.StateBreached, StringComparison.OrdinalIgnoreCase));

            return new DashboardScorecardRowDto
            {
                EmployeeCode = person.EmployeeCode,
                EmployeeName = person.EmployeeName,
                IsActive = person.IsActive,
                AssignedOpen = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)),
                Resolved = assigned.Count(t =>
                    DashboardMetricRules.TimestampInWindow(t.ResolvedOn, periodFrom, periodToExclusive)),
                Closed = assigned.Count(t =>
                    DashboardMetricRules.TimestampInWindow(t.ClosedOn, periodFrom, periodToExclusive)),
                ReopenCount = assigned.Count(t => reopenTicketIds.Contains(t.Id)),
                ResolutionSlaCompliancePercent = DashboardMetricRules.CompliancePercent(met, stoppedResolution.Count),
                AverageResolutionTatHours = DashboardMetricRules.Average(resolutionTats),
                AverageClosureTatHours = DashboardMetricRules.Average(closureTats),
                AverageCsat = csat.Count == 0 ? (double?)null : csat.Average(),
                CsatResponseCount = csat.Count,
                SlaWarningCount = CountOpenSla(clocks, openAssignedIds, DashboardMetricRules.SlaStateWarning),
                SlaBreachedCount = CountOpenSla(clocks, openAssignedIds, DashboardMetricRules.SlaStateBreached),
                Aging0To1 = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName) && DashboardMetricRules.AgingBucket(t.CreatedOn, now) == DashboardMetricRules.AgingBucket0To1),
                Aging1To3 = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName) && DashboardMetricRules.AgingBucket(t.CreatedOn, now) == DashboardMetricRules.AgingBucket1To3),
                Aging3To7 = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName) && DashboardMetricRules.AgingBucket(t.CreatedOn, now) == DashboardMetricRules.AgingBucket3To7),
                Aging7Plus = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName) && DashboardMetricRules.AgingBucket(t.CreatedOn, now) == DashboardMetricRules.AgingBucket7Plus)
            };
        }

        private static DashboardScopeTotalsDto BuildScopeTotals(
            List<DashboardScorecardRowDto> rows,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            Dictionary<int, TicketTatMeasurement> tatByTicket,
            HashSet<int> reopenTicketIds,
            HashSet<string> scopeCodes,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var assigned = tickets.Where(t =>
                DashboardMetricRules.HasAgentCredit(t.AssigneeCode)
                && scopeCodes.Contains(t.AssigneeCode.Trim())).ToList();
            var assignedIds = new HashSet<int>(assigned.Select(t => t.Id));
            var openAssignedIds = new HashSet<int>(assigned.Where(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)).Select(t => t.Id));
            var resolutionTats = new List<double>();
            var closureTats = new List<double>();
            var csat = new List<double>();
            foreach (var ticket in assigned)
            {
                TicketTatMeasurement tat;
                if (tatByTicket.TryGetValue(ticket.Id, out tat) && tat != null)
                {
                    if (tat.ResolutionBusinessHours.HasValue
                        && DashboardMetricRules.TimestampInWindow(ticket.ResolvedOn, periodFrom, periodToExclusive))
                    {
                        resolutionTats.Add(tat.ResolutionBusinessHours.Value);
                    }

                    if (tat.ClosureBusinessHours.HasValue
                        && DashboardMetricRules.TimestampInWindow(ticket.ClosedOn, periodFrom, periodToExclusive))
                    {
                        closureTats.Add(tat.ClosureBusinessHours.Value);
                    }
                }

                if (ticket.CsatScore.HasValue
                    && DashboardMetricRules.TimestampInWindow(ticket.ClosedOn, periodFrom, periodToExclusive))
                {
                    csat.Add(ticket.CsatScore.Value);
                }
            }

            var stoppedResolution = clocks.Where(c =>
                assignedIds.Contains(c.TicketId)
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && DashboardMetricRules.TimestampInWindow(c.StoppedAt, periodFrom, periodToExclusive)).ToList();
            var met = stoppedResolution.Count(c =>
                !string.Equals(c.BreachState, TicketSlaClock.StateBreached, StringComparison.OrdinalIgnoreCase));

            return new DashboardScopeTotalsDto
            {
                AssignedOpen = assigned.Count(t => DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)),
                Resolved = assigned.Count(t =>
                    DashboardMetricRules.TimestampInWindow(t.ResolvedOn, periodFrom, periodToExclusive)),
                Closed = assigned.Count(t =>
                    DashboardMetricRules.TimestampInWindow(t.ClosedOn, periodFrom, periodToExclusive)),
                ReopenCount = assigned.Count(t => reopenTicketIds.Contains(t.Id)),
                ResolutionSlaCompliancePercent = DashboardMetricRules.CompliancePercent(met, stoppedResolution.Count),
                AverageResolutionTatHours = DashboardMetricRules.Average(resolutionTats),
                AverageClosureTatHours = DashboardMetricRules.Average(closureTats),
                AverageCsat = csat.Count == 0 ? (double?)null : csat.Average(),
                CsatResponseCount = csat.Count,
                SlaWarningCount = CountOpenSla(clocks, openAssignedIds, DashboardMetricRules.SlaStateWarning),
                SlaBreachedCount = CountOpenSla(clocks, openAssignedIds, DashboardMetricRules.SlaStateBreached),
                Aging7PlusCount = assigned.Count(t =>
                    DashboardMetricRules.IsDashboardOpenWork(t.IsTerminal, t.StatusName)
                    && DashboardMetricRules.AgingBucket(t.CreatedOn, now) == DashboardMetricRules.AgingBucket7Plus)
            };
        }

        private static TicketTatMeasurement MeasureTicket(
            DashTicketRow ticket,
            List<DashAuditRow> audits,
            List<DashClockRow> clocks,
            TatSupportMaps maps,
            int companyId)
        {
            var tatAudits = audits
                .OrderBy(a => a.ActionedOn)
                .Select(a => new TatAuditEvent
                {
                    ActionType = a.ActionType,
                    OldValue = a.OldValue,
                    NewValue = a.NewValue,
                    ActionedOn = a.ActionedOn
                })
                .ToList();

            var claimedFromUnassigned = tatAudits.Any(a =>
                string.Equals(a.ActionType, TicketTatRules.ActionReassignment, StringComparison.OrdinalIgnoreCase)
                && string.Equals(a.OldValue, TicketTatRules.UnassignedValue, StringComparison.OrdinalIgnoreCase));
            var createdWithAssignee = !claimedFromUnassigned
                && (!string.IsNullOrWhiteSpace(ticket.AssigneeCode)
                    || tatAudits.Any(a =>
                        string.Equals(a.ActionType, TicketTatRules.ActionReassignment, StringComparison.OrdinalIgnoreCase)
                        && !string.IsNullOrWhiteSpace(a.NewValue)));

            TatPauseConfiguration pauseConfiguration;
            SlaCalendarVersionDto calendar;
            ResolvePauseAndCalendar(clocks, maps, companyId, out pauseConfiguration, out calendar);

            return TicketTatRules.Measure(
                ticket.CreatedOn,
                createdWithAssignee,
                ticket.ResolvedOn,
                ticket.ClosedOn,
                tatAudits,
                pauseConfiguration,
                calendar);
        }

        private static void ResolvePauseAndCalendar(
            List<DashClockRow> clocks,
            TatSupportMaps maps,
            int companyId,
            out TatPauseConfiguration pauseConfiguration,
            out SlaCalendarVersionDto calendar)
        {
            var refs = new List<TicketTatRules.TatClockReference>();
            foreach (var clock in clocks)
            {
                SnapRef snap;
                maps.Snapshots.TryGetValue(clock.SnapshotId, out snap);
                int policyCompany;
                var hasPolicy = maps.PolicyCompany.TryGetValue(clock.PolicyId, out policyCompany);
                int calendarCompany;
                var hasCalendar = maps.CalendarCompany.TryGetValue(clock.CalendarVersionId, out calendarCompany);
                refs.Add(new TicketTatRules.TatClockReference
                {
                    MetricCode = clock.MetricCode,
                    PolicyId = clock.PolicyId,
                    SnapshotId = clock.SnapshotId,
                    CalendarVersionId = clock.CalendarVersionId,
                    SnapshotCompanyId = snap == null ? (int?)null : snap.CompanyId,
                    SnapshotPolicyId = snap == null ? (int?)null : snap.PolicyId,
                    SnapshotCalendarVersionId = snap == null ? (int?)null : snap.CalendarVersionId,
                    PolicyCompanyId = hasPolicy ? (int?)policyCompany : null,
                    CalendarCompanyId = hasCalendar ? (int?)calendarCompany : null
                });
            }

            var validation = TicketTatRules.ValidateTatClockSet(companyId, refs);
            if (!validation.HasClocks)
            {
                pauseConfiguration = TatPauseConfiguration.NoClockBound();
                calendar = null;
                return;
            }

            if (!validation.IsValid)
            {
                pauseConfiguration = TatPauseConfiguration.Invalid();
                calendar = null;
                return;
            }

            List<string> names;
            if (!maps.PauseNames.TryGetValue(validation.SharedPolicyId, out names))
            {
                names = new List<string>();
            }

            pauseConfiguration = TatPauseConfiguration.Valid(names);
            if (!maps.Calendars.TryGetValue(validation.SharedCalendarVersionId, out calendar) || calendar == null)
            {
                pauseConfiguration = TatPauseConfiguration.Invalid();
                calendar = null;
            }
        }

        private static bool TicketTouchesWindow(DashTicketRow ticket, DateTime fromInclusive, DateTime toExclusive)
        {
            return DashboardMetricRules.DateInWindow(ticket.CreatedOn, fromInclusive, toExclusive)
                || DashboardMetricRules.TimestampInWindow(ticket.ResolvedOn, fromInclusive, toExclusive)
                || DashboardMetricRules.TimestampInWindow(ticket.ClosedOn, fromInclusive, toExclusive);
        }

        private static void IncrementDay(
            Dictionary<string, DashboardDayCountDto> dayMap,
            DateTime value,
            DateTime fromInclusive,
            DateTime toExclusive,
            Action<DashboardDayCountDto> increment)
        {
            if (!DashboardMetricRules.DateInWindow(value, fromInclusive, toExclusive))
            {
                return;
            }

            DashboardDayCountDto row;
            if (dayMap.TryGetValue(value.ToString("yyyy-MM-dd"), out row))
            {
                increment(row);
            }
        }

        private static List<List<T>> Chunk<T>(List<T> items, int size)
        {
            var result = new List<List<T>>();
            if (items == null || items.Count == 0)
            {
                return result;
            }

            for (var i = 0; i < items.Count; i += size)
            {
                result.Add(items.GetRange(i, Math.Min(size, items.Count - i)));
            }

            return result;
        }

        /// <summary>
        /// Tickets behind one company snapshot card, from the same filtered,
        /// company-isolated rows and predicates as FillOps. Ticket-link access
        /// is evaluated only for the requested page.
        /// </summary>
        private static void FillSnapshotDrill(
            ItsmDbContext context,
            DashboardPageDto result,
            DashboardQuery query,
            string actor,
            int companyId,
            List<DashboardEmployeeRow> employees,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            DateTime periodFrom,
            DateTime periodToExclusive,
            DateTime now)
        {
            var key = DashboardSnapshotRules.Resolve(
                query.SelectedSnapshotMetric,
                result.ShowCompanyOps && DashboardAccessRules.CanViewCompanyOps(query.HasQueueView));
            if (key == null)
            {
                return;
            }

            var members = DashboardSnapshotRules.Select(key, tickets, clocks, periodFrom, periodToExclusive);
            if (key == DashboardSnapshotRules.Unassigned)
            {
                members = members
                    .Where(r => MasterDataApprovalRules.AgentAssignmentExpectedFromName(r.Ticket.RequestTypeName))
                    .ToList();
            }

            var pageIndex = DashboardSnapshotRules.ClampPage(query.SnapshotPageIndex, members.Count);
            var names = employees
                .Where(e => !string.IsNullOrWhiteSpace(e.EmployeeCode))
                .GroupBy(e => e.EmployeeCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().EmployeeName, StringComparer.OrdinalIgnoreCase);

            string breakdownHeader;
            Func<DashboardSnapshotRow<DashTicketRow, DashClockRow>, string> breakdown;
            if (key == DashboardSnapshotRules.ResolutionSla)
            {
                breakdownHeader = "SLA outcome";
                breakdown = r => DashboardSnapshotRules.SlaOutcome(r.Clock.BreachState);
            }
            else if (key == DashboardSnapshotRules.PendingApproval
                || key == DashboardSnapshotRules.InProgress
                || key == DashboardSnapshotRules.OnHold
                || key == DashboardSnapshotRules.ResolvedAwaitingClose)
            {
                breakdownHeader = "Priority";
                breakdown = r => r.Ticket.PriorityName;
            }
            else
            {
                breakdownHeader = "Status";
                breakdown = r => r.Ticket.StatusName;
            }

            var summary = members
                .GroupBy(r => DashboardMetricRules.NamedOrFallback(breakdown(r), "Unknown"))
                .Select(g => new DashboardNamedCountDto
                {
                    Name = g.Key,
                    Count = g.Count(),
                    Percent = DashboardMetricRules.SharePercent(g.Count(), members.Count)
                })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .ToList();

            var rows = new List<DashboardSnapshotTicketDto>();
            foreach (var member in members
                .OrderByDescending(r => r.SortOn)
                .ThenByDescending(r => r.Ticket.Id)
                .Skip(query.ForExport ? 0 : pageIndex * DashboardSnapshotRules.PageSize)
                .Take(query.ForExport ? members.Count : DashboardSnapshotRules.PageSize))
            {
                var ticket = member.Ticket;
                var hasAgent = DashboardMetricRules.HasAgentCredit(ticket.AssigneeCode);
                string assigneeName = null;
                if (hasAgent)
                {
                    names.TryGetValue(ticket.AssigneeCode.Trim(), out assigneeName);
                }

                string slaState;
                if (key == DashboardSnapshotRules.ResolutionSla)
                {
                    slaState = DashboardSnapshotRules.SlaOutcome(member.Clock.BreachState);
                }
                else
                {
                    slaState = member.Clock != null ? member.Clock.BreachState : OpenResolutionState(clocks, ticket.Id);
                }

                rows.Add(new DashboardSnapshotTicketDto
                {
                    TicketId = ticket.Id,
                    TicketNumber = ticket.TicketNumber,
                    Title = ticket.Title,
                    StatusName = ticket.StatusName,
                    PriorityName = ticket.PriorityName,
                    CategoryName = DashboardMetricRules.NamedOrFallback(ticket.CategoryName, "Unknown"),
                    SupportGroupName = DashboardMetricRules.NamedOrFallback(ticket.SupportGroupName, "No support group"),
                    AssigneeName = hasAgent
                        ? DashboardMetricRules.NamedOrFallback(assigneeName, ticket.AssigneeCode)
                        : MasterDataApprovalRules.AssigneeDisplayFromName(ticket.RequestTypeName, ticket.AssigneeCode, null),
                    SlaState = DashboardMetricRules.NamedOrFallback(slaState, DashboardMetricRules.DisplayUnavailable),
                    AgingBucket = DashboardMetricRules.DisplayAgingBucket(ticket.IsTerminal, ticket.StatusName, ticket.CreatedOn, now),
                    CreatedOn = ticket.CreatedOn,
                    ResolvedOn = ticket.ResolvedOn,
                    ClosedOn = ticket.ClosedOn,
                    SlaStoppedAt = member.Clock != null ? member.Clock.StoppedAt : null,
                    CanOpenDetail = !query.ForExport && ItsmTicketAccess.CanViewTicket(
                        context,
                        ticket.Id,
                        actor,
                        ticket.RequesterCode,
                        ticket.AssigneeCode,
                        query.HasTicketView,
                        companyId,
                        ticket.CompanyId,
                        ticket.BranchId,
                        ticket.CategoryId,
                        ticket.SubCategoryId,
                        ticket.ItemId,
                        ticket.SupportGroupId)
                });
            }

            result.SnapshotDrill = new DashboardSnapshotDrillDto
            {
                Metric = key,
                Label = DashboardSnapshotRules.Label(key),
                TotalCount = members.Count,
                DistinctTicketCount = members.Select(r => r.Ticket.Id).Distinct().Count(),
                PageIndex = pageIndex,
                PageCount = DashboardSnapshotRules.PageCount(members.Count),
                BreakdownHeader = breakdownHeader,
                Breakdown = summary,
                Rows = rows
            };
        }

        private static void FillReviewQueue(
            ItsmDbContext context,
            DashboardPageDto result,
            DashboardQuery query,
            string actor,
            int companyId,
            HashSet<string> scopeCodes,
            List<DashboardEmployeeRow> employees,
            List<DashTicketRow> tickets,
            List<DashClockRow> clocks,
            HashSet<int> reopenTicketIds,
            DateTime now)
        {
            var names = employees
                .Where(e => !string.IsNullOrWhiteSpace(e.EmployeeCode))
                .GroupBy(e => e.EmployeeCode.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().EmployeeName, StringComparer.OrdinalIgnoreCase);

            var rows = new List<DashboardReviewTicketDto>();
            foreach (var ticket in tickets.OrderByDescending(t => t.CreatedOn))
            {
                if (!DashboardMetricRules.IsDashboardOpenWork(ticket.IsTerminal, ticket.StatusName))
                {
                    continue;
                }

                var inScope = DashboardMetricRules.TicketAssignedToScope(ticket.AssigneeCode, scopeCodes);
                var unassigned = !DashboardMetricRules.HasAgentCredit(ticket.AssigneeCode)
                    && MasterDataApprovalRules.AgentAssignmentExpectedFromName(ticket.RequestTypeName);
                if (!result.ShowCompanyOps && !inScope)
                {
                    continue;
                }

                var slaState = OpenResolutionState(clocks, ticket.Id);
                var reasons = DashboardMetricRules.ReviewReasons(
                    DashboardMetricRules.IsDashboardOpenWork(ticket.IsTerminal, ticket.StatusName),
                    unassigned,
                    string.Equals(ticket.StatusName, TicketLifecycleStages.PendingApprovalStatus, StringComparison.Ordinal),
                    slaState,
                    reopenTicketIds.Contains(ticket.Id),
                    ticket.CreatedOn,
                    now);
                if (reasons.Count == 0)
                {
                    continue;
                }

                if (!result.ShowCompanyOps)
                {
                    reasons = reasons
                        .Where(r => r != DashboardMetricRules.ReviewReasonUnassigned
                                    && r != DashboardMetricRules.ReviewReasonPendingApproval)
                        .ToList();
                    if (reasons.Count == 0)
                    {
                        continue;
                    }
                }

                string assigneeName = null;
                if (DashboardMetricRules.HasAgentCredit(ticket.AssigneeCode))
                {
                    names.TryGetValue(ticket.AssigneeCode.Trim(), out assigneeName);
                }

                rows.Add(new DashboardReviewTicketDto
                {
                    TicketId = ticket.Id,
                    TicketNumber = ticket.TicketNumber,
                    Title = ticket.Title,
                    StatusName = ticket.StatusName,
                    PriorityName = ticket.PriorityName,
                    CategoryName = DashboardMetricRules.NamedOrFallback(ticket.CategoryName, "Unknown"),
                    SupportGroupName = DashboardMetricRules.NamedOrFallback(ticket.SupportGroupName, "No support group"),
                    BranchName = DashboardMetricRules.NamedOrFallback(ticket.BranchName, "Unknown branch"),
                    AssigneeCode = DashboardMetricRules.HasAgentCredit(ticket.AssigneeCode)
                        ? ticket.AssigneeCode
                        : MasterDataApprovalRules.AssigneeDisplayFromName(ticket.RequestTypeName, ticket.AssigneeCode, null),
                    AssigneeName = DashboardMetricRules.HasAgentCredit(ticket.AssigneeCode)
                        ? DashboardMetricRules.NamedOrFallback(assigneeName, ticket.AssigneeCode)
                        : MasterDataApprovalRules.AssigneeDisplayFromName(ticket.RequestTypeName, ticket.AssigneeCode, null),
                    Reasons = string.Join(", ", reasons),
                    AgingBucket = DashboardMetricRules.DisplayAgingBucket(ticket.IsTerminal, ticket.StatusName, ticket.CreatedOn, now),
                    CreatedOn = ticket.CreatedOn,
                    CanOpenDetail = !query.ForExport && ItsmTicketAccess.CanViewTicket(
                        context,
                        ticket.Id,
                        actor,
                        ticket.RequesterCode,
                        ticket.AssigneeCode,
                        query.HasTicketView,
                        companyId,
                        ticket.CompanyId,
                        ticket.BranchId,
                        ticket.CategoryId,
                        ticket.SubCategoryId,
                        ticket.ItemId,
                        ticket.SupportGroupId)
                });

                if (rows.Count >= DashboardMetricRules.ReviewQueueMaxRows)
                {
                    break;
                }
            }

            result.ReviewQueue = rows;
        }

        private static List<DashboardNamedCountDto> NamedCounts(
            IEnumerable<DashTicketRow> tickets,
            Func<DashTicketRow, string> selector,
            string fallback)
        {
            var rows = tickets
                .GroupBy(t => DashboardMetricRules.NamedOrFallback(selector(t), fallback))
                .Select(g => new DashboardNamedCountDto { Name = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Name)
                .ToList();
            var total = rows.Sum(r => r.Count);
            foreach (var row in rows)
            {
                row.Percent = DashboardMetricRules.SharePercent(row.Count, total);
            }

            return rows;
        }

        private static string OpenResolutionState(List<DashClockRow> clocks, int ticketId)
        {
            var clock = clocks.FirstOrDefault(c =>
                c.TicketId == ticketId
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && !c.StoppedAt.HasValue);
            return clock == null ? null : clock.BreachState;
        }

        private static int CountOpenSla(List<DashClockRow> clocks, HashSet<int> ticketIds, string state)
        {
            return clocks.Count(c =>
                ticketIds.Contains(c.TicketId)
                && string.Equals(c.MetricCode, TicketTatRules.MetricResolution, StringComparison.OrdinalIgnoreCase)
                && !c.StoppedAt.HasValue
                && string.Equals(c.BreachState, state, StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        }

        private sealed class DashTicketRow : IDashboardSnapshotTicket
        {
            public int Id { get; set; }
            public string TicketNumber { get; set; }
            public string Title { get; set; }
            public int RequestTypeId { get; set; }
            public string RequestTypeName { get; set; }
            public int PriorityId { get; set; }
            public string PriorityName { get; set; }
            public string StatusName { get; set; }
            public bool IsTerminal { get; set; }
            public string AssigneeCode { get; set; }
            public string RequesterCode { get; set; }
            public int BranchId { get; set; }
            public string BranchName { get; set; }
            public int? ServiceBranchId { get; set; }
            public string ServiceBranchName { get; set; }
            public int CategoryId { get; set; }
            public string CategoryName { get; set; }
            public int SubCategoryId { get; set; }
            public string SubCategoryName { get; set; }
            public int? ItemId { get; set; }
            public int? SupportGroupId { get; set; }
            public string SupportGroupName { get; set; }
            public string ImpactName { get; set; }
            public string UrgencyName { get; set; }
            public int? CompanyId { get; set; }
            public byte? CsatScore { get; set; }
            public DateTime CreatedOn { get; set; }
            public DateTime? ResolvedOn { get; set; }
            public DateTime? ClosedOn { get; set; }
        }

        private sealed class DashClockRow : IDashboardSnapshotClock
        {
            public int TicketId { get; set; }
            public string MetricCode { get; set; }
            public int PolicyId { get; set; }
            public int SnapshotId { get; set; }
            public int CalendarVersionId { get; set; }
            public DateTime? StoppedAt { get; set; }
            public string BreachState { get; set; }
        }

        private sealed class DashAuditRow
        {
            public int TicketId { get; set; }
            public string ActionType { get; set; }
            public string OldValue { get; set; }
            public string NewValue { get; set; }
            public DateTime ActionedOn { get; set; }
        }

        private sealed class DashApprovalRow
        {
            public int TicketId { get; set; }
            public string ApprovalLevel { get; set; }
            public string ApprovalStatus { get; set; }
            public DateTime CreatedOn { get; set; }
            public DateTime? ActionedOn { get; set; }
        }

        private sealed class SnapRef
        {
            public int CompanyId { get; set; }
            public int PolicyId { get; set; }
            public int CalendarVersionId { get; set; }
        }

        private sealed class TatSupportMaps
        {
            public Dictionary<int, SnapRef> Snapshots { get; private set; }
            public Dictionary<int, int> PolicyCompany { get; private set; }
            public Dictionary<int, int> CalendarCompany { get; private set; }
            public Dictionary<int, List<string>> PauseNames { get; private set; }
            public Dictionary<int, SlaCalendarVersionDto> Calendars { get; private set; }

            public TatSupportMaps()
            {
                Snapshots = new Dictionary<int, SnapRef>();
                PolicyCompany = new Dictionary<int, int>();
                CalendarCompany = new Dictionary<int, int>();
                PauseNames = new Dictionary<int, List<string>>();
                Calendars = new Dictionary<int, SlaCalendarVersionDto>();
            }
        }
    }
}
