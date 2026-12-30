// Dashboard query and result models. No EF, so export tests can compile them.

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public class DashboardQuery
    {
        public string ActorCode { get; set; }

        public string RequestedScope { get; set; }

        public DateTime? PeriodFrom { get; set; }

        public DateTime? PeriodTo { get; set; }

        public IList<int> RequestTypeIds { get; set; }

        public IList<int> PriorityIds { get; set; }

        public IList<int> BranchIds { get; set; }

        public IList<int> CategoryIds { get; set; }

        public IList<int> SupportGroupIds { get; set; }

        public DashboardQuery()
        {
            RequestTypeIds = new List<int>();
            PriorityIds = new List<int>();
            BranchIds = new List<int>();
            CategoryIds = new List<int>();
            SupportGroupIds = new List<int>();
        }

        public bool HasDashboardView { get; set; }

        public bool HasQueueView { get; set; }

        public bool HasTicketView { get; set; }

        public string SelectedAgentCode { get; set; }

        public string SelectedSnapshotMetric { get; set; }

        public int SnapshotPageIndex { get; set; }

        /// <summary>Load every row for export and skip ticket-link checks.</summary>
        public bool ForExport { get; set; }
    }

    public class DashboardSnapshotTicketDto
    {
        public int TicketId { get; set; }
        public string TicketNumber { get; set; }
        public string Title { get; set; }
        public string StatusName { get; set; }
        public string PriorityName { get; set; }
        public string CategoryName { get; set; }
        public string SupportGroupName { get; set; }
        public string AssigneeName { get; set; }
        public string SlaState { get; set; }
        public string AgingBucket { get; set; }
        public DateTime CreatedOn { get; set; }
        public DateTime? ResolvedOn { get; set; }
        public DateTime? ClosedOn { get; set; }
        public DateTime? SlaStoppedAt { get; set; }
        public bool CanOpenDetail { get; set; }
    }

    public class DashboardSnapshotDrillDto
    {
        public string Metric { get; set; }
        public string Label { get; set; }
        public int TotalCount { get; set; }
        public int DistinctTicketCount { get; set; }
        public int PageIndex { get; set; }
        public int PageCount { get; set; }
        public string BreakdownHeader { get; set; }
        public List<DashboardNamedCountDto> Breakdown { get; set; }
        public List<DashboardSnapshotTicketDto> Rows { get; set; }
    }

    public class DashboardNamedCountDto
    {
        public string Name { get; set; }

        public int Count { get; set; }

        public double? Percent { get; set; }
    }

    public class DashboardMetricValueDto
    {
        public string Name { get; set; }

        public string Value { get; set; }
    }

    public class DashboardDayCountDto
    {
        public string Day { get; set; }

        public int Created { get; set; }

        public int Resolved { get; set; }

        public int Closed { get; set; }
    }

    public class DashboardOpsTilesDto
    {
        public int OpenCount { get; set; }

        public int UnassignedCount { get; set; }

        public int PendingApprovalCount { get; set; }

        public int InProgressCount { get; set; }

        public int OnHoldCount { get; set; }

        public int ResolvedAwaitingCloseCount { get; set; }

        public int CreatedInPeriod { get; set; }

        public int ResolvedInPeriod { get; set; }

        public int ClosedInPeriod { get; set; }

        public int SlaWarningCount { get; set; }

        public int SlaBreachedCount { get; set; }

        public double? ResolutionSlaCompliancePercent { get; set; }
    }

    public class DashboardAgingDto
    {
        public int Bucket0To1 { get; set; }

        public int Bucket1To3 { get; set; }

        public int Bucket3To7 { get; set; }

        public int Bucket7Plus { get; set; }
    }

    public class DashboardApprovalWaitDto
    {
        public int PendingCount { get; set; }

        public double? AveragePendingAgeHours { get; set; }

        public int ApprovedInPeriod { get; set; }

        public int RejectedInPeriod { get; set; }
    }

    public class DashboardScopeTotalsDto
    {
        public int AssignedOpen { get; set; }

        public int Resolved { get; set; }

        public int Closed { get; set; }

        public int ReopenCount { get; set; }

        public double? ResolutionSlaCompliancePercent { get; set; }

        public double? AverageResolutionTatHours { get; set; }

        public double? AverageClosureTatHours { get; set; }

        public double? AverageCsat { get; set; }

        public int CsatResponseCount { get; set; }

        public int SlaWarningCount { get; set; }

        public int SlaBreachedCount { get; set; }

        public int Aging7PlusCount { get; set; }
    }

    public class DashboardScorecardRowDto
    {
        public string EmployeeCode { get; set; }

        public string EmployeeName { get; set; }

        public bool IsActive { get; set; }

        public int AssignedOpen { get; set; }

        public int Resolved { get; set; }

        public int Closed { get; set; }

        public int ReopenCount { get; set; }

        public double? ResolutionSlaCompliancePercent { get; set; }

        public double? AverageResolutionTatHours { get; set; }

        public double? AverageClosureTatHours { get; set; }

        public double? AverageCsat { get; set; }

        public int CsatResponseCount { get; set; }

        public int SlaWarningCount { get; set; }

        public int SlaBreachedCount { get; set; }

        public int Aging0To1 { get; set; }

        public int Aging1To3 { get; set; }

        public int Aging3To7 { get; set; }

        public int Aging7Plus { get; set; }
    }

    public class DashboardAgentTicketDto
    {
        public int TicketId { get; set; }

        public string TicketNumber { get; set; }

        public string Title { get; set; }

        public string StatusName { get; set; }

        public string PriorityName { get; set; }

        public string CategoryName { get; set; }

        public string SupportGroupName { get; set; }

        public string BranchName { get; set; }

        public string SlaState { get; set; }

        public string AgingBucket { get; set; }

        public DateTime CreatedOn { get; set; }

        public bool CanOpenDetail { get; set; }
    }

    public class DashboardReviewTicketDto
    {
        public int TicketId { get; set; }

        public string TicketNumber { get; set; }

        public string Title { get; set; }

        public string StatusName { get; set; }

        public string PriorityName { get; set; }

        public string CategoryName { get; set; }

        public string SupportGroupName { get; set; }

        public string BranchName { get; set; }

        public string AssigneeCode { get; set; }

        public string AssigneeName { get; set; }

        public string Reasons { get; set; }

        public string AgingBucket { get; set; }

        public DateTime CreatedOn { get; set; }

        public bool CanOpenDetail { get; set; }
    }

    public class DashboardApprovalLevelDto
    {
        public string ApprovalLevel { get; set; }

        public int PendingCount { get; set; }

        public double? AveragePendingAgeHours { get; set; }
    }

    public class DashboardPageDto
    {
        public bool AccessDenied { get; set; }

        public string DeniedMessage { get; set; }

        public string EffectiveScope { get; set; }

        public string ActorName { get; set; }

        public bool RequestedScopeRefused { get; set; }

        public bool RequestedBranchRefused { get; set; }

        public bool ShowCompanyOps { get; set; }

        public bool ShowScopedOps { get; set; }

        public bool EmptyOrgScope { get; set; }

        public string EmptyOrgScopeMessage { get; set; }

        public string ScopeHeader { get; set; }

        public DateTime PeriodFrom { get; set; }

        public DateTime PeriodTo { get; set; }

        public List<string> AllowedScopes { get; set; }

        public DashboardOpsTilesDto OpsTiles { get; set; }

        public DashboardAgingDto Aging { get; set; }

        public List<DashboardDayCountDto> VolumeByDay { get; set; }

        public List<DashboardNamedCountDto> VolumeByRequestType { get; set; }

        public List<DashboardNamedCountDto> VolumeByPriority { get; set; }

        public List<DashboardNamedCountDto> VolumeByCategory { get; set; }

        public List<DashboardNamedCountDto> VolumeBySubCategory { get; set; }

        public List<DashboardNamedCountDto> VolumeBySupportGroup { get; set; }

        public List<DashboardNamedCountDto> VolumeByBranch { get; set; }

        public List<DashboardNamedCountDto> VolumeByServiceBranch { get; set; }

        public List<DashboardNamedCountDto> VolumeByStatus { get; set; }

        public List<DashboardNamedCountDto> VolumeByImpact { get; set; }

        public DashboardApprovalWaitDto Approvals { get; set; }

        public List<DashboardApprovalLevelDto> ApprovalsByLevel { get; set; }

        public List<DashboardReviewTicketDto> ReviewQueue { get; set; }

        public DashboardSnapshotDrillDto SnapshotDrill { get; set; }

        public DashboardOpsTilesDto ScopedOpsTiles { get; set; }

        public DashboardAgingDto ScopedAging { get; set; }

        public List<DashboardNamedCountDto> ScopedVolumeByCategory { get; set; }

        public List<DashboardNamedCountDto> ScopedVolumeBySupportGroup { get; set; }

        public List<DashboardNamedCountDto> ScopedVolumeByBranch { get; set; }

        public DashboardScopeTotalsDto ScopeTotals { get; set; }

        public List<DashboardScorecardRowDto> Scorecards { get; set; }

        public string SelectedAgentCode { get; set; }

        public string SelectedAgentName { get; set; }

        public List<DashboardAgentTicketDto> SelectedAgentTickets { get; set; }

        public List<LookupItemDto> RequestTypes { get; set; }

        public List<LookupItemDto> Priorities { get; set; }

        public List<LookupItemDto> Branches { get; set; }

        public List<LookupItemDto> Categories { get; set; }

        public List<LookupItemDto> SupportGroups { get; set; }

        public DashboardPageDto()
        {
            AllowedScopes = new List<string>();
            OpsTiles = new DashboardOpsTilesDto();
            Aging = new DashboardAgingDto();
            VolumeByDay = new List<DashboardDayCountDto>();
            VolumeByRequestType = new List<DashboardNamedCountDto>();
            VolumeByPriority = new List<DashboardNamedCountDto>();
            VolumeByCategory = new List<DashboardNamedCountDto>();
            VolumeBySubCategory = new List<DashboardNamedCountDto>();
            VolumeBySupportGroup = new List<DashboardNamedCountDto>();
            VolumeByBranch = new List<DashboardNamedCountDto>();
            VolumeByServiceBranch = new List<DashboardNamedCountDto>();
            VolumeByStatus = new List<DashboardNamedCountDto>();
            VolumeByImpact = new List<DashboardNamedCountDto>();
            Approvals = new DashboardApprovalWaitDto();
            ApprovalsByLevel = new List<DashboardApprovalLevelDto>();
            ReviewQueue = new List<DashboardReviewTicketDto>();
            ScopedOpsTiles = new DashboardOpsTilesDto();
            ScopedAging = new DashboardAgingDto();
            ScopedVolumeByCategory = new List<DashboardNamedCountDto>();
            ScopedVolumeBySupportGroup = new List<DashboardNamedCountDto>();
            ScopedVolumeByBranch = new List<DashboardNamedCountDto>();
            ScopeTotals = new DashboardScopeTotalsDto();
            Scorecards = new List<DashboardScorecardRowDto>();
            SelectedAgentTickets = new List<DashboardAgentTicketDto>();
            RequestTypes = new List<LookupItemDto>();
            Priorities = new List<LookupItemDto>();
            Branches = new List<LookupItemDto>();
            Categories = new List<LookupItemDto>();
            SupportGroups = new List<LookupItemDto>();
        }
    }
}
