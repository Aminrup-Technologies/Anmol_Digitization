// ========================================================================
// When: 2026-12-22
// What: Read-only configuration counts for the ITSM Admin Home hub page.
// Why:  One page lists the ITSM admin screens in build order, each tile
//       with a status badge so the admin sees what is still missing.
//       Taxonomy, request types and the IT Head approver are global; every
//       other count is scoped to the caller's company. Reads only.
//       No System.Web. C# 5 compatible.
// ========================================================================

using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class ItsmAdminHomeStatus
    {
        public int ActiveParentCategories { get; set; }
        public int ActiveCategories { get; set; }
        public int ActiveSubCategories { get; set; }
        public int ActiveRequestTypeParentLinks { get; set; }
        public int EnrolledBranches { get; set; }
        public int ActiveItTeamMembers { get; set; }

        public int ActiveAgentMappings { get; set; }
        public int ActiveBranchAgentMappings { get; set; }
        public int ActiveGroups { get; set; }
        public int ActiveGroupMembers { get; set; }
        public string CompanyDefaultGroupName { get; set; }
        public int ActiveGroupMappings { get; set; }

        public int ActiveCalendars { get; set; }
        public int BusinessHourRows { get; set; }
        public int HolidayRows { get; set; }
        public int ActiveSlaPolicies { get; set; }
        public int ActiveSlaApplicabilityRules { get; set; }
        public int EnrolledBranchesMissingSlaCalendar { get; set; }
        public bool SlaCalendarBranchInstalled { get; set; }

        public int SavedRoutingOrders { get; set; }
        public int ApplicabilitySettings { get; set; }

        public int ActiveRequestTypes { get; set; }
        public int ManagerApprovalTypes { get; set; }
        public int ItHeadApprovalTypes { get; set; }
        public string ItHeadApproverCode { get; set; }
        public string ItHeadApproverName { get; set; }

        public int CompanyNotificationsEnabled { get; set; }
        public int RequestTypeNotificationsEnabled { get; set; }
        public bool MailTimingTableInstalled { get; set; }
        public bool NotifyLaterApproverInParallel { get; set; }
    }

    public class ItsmAdminHomeService
    {
        public ItsmAdminHomeStatus Load(int companyId)
        {
            var status = new ItsmAdminHomeStatus();
            using (var context = new ItsmDbContext())
            {
                status.ActiveParentCategories = context.Categories.AsNoTracking().Count(c => c.IsActive);
                status.ActiveCategories = context.SubCategories.AsNoTracking().Count(c => c.IsActive);
                status.ActiveSubCategories = context.Items.AsNoTracking().Count(c => c.IsActive);
                status.ActiveRequestTypeParentLinks = context.RequestTypeTaxonomyAvailability.AsNoTracking()
                    .Count(a => a.IsActive);
                status.ActiveRequestTypes = context.RequestTypes.AsNoTracking().Count(r => r.IsActive);
                status.ManagerApprovalTypes = context.RequestTypes.AsNoTracking()
                    .Count(r => r.IsActive && r.RequiresManagerApproval);
                status.ItHeadApprovalTypes = context.RequestTypes.AsNoTracking()
                    .Count(r => r.IsActive && r.RequiresItHeadApproval);

                var itHead = (from a in context.ApprovalConfigurations.AsNoTracking()
                              where a.IsActive
                              join u in context.UserMasters.AsNoTracking()
                                  on a.ItHeadApproverCode equals u.EmployeeCode into users
                              from u in users.DefaultIfEmpty()
                              select new { a.ItHeadApproverCode, Name = u == null ? null : u.EmployeeName })
                    .FirstOrDefault();
                if (itHead != null)
                {
                    status.ItHeadApproverCode = itHead.ItHeadApproverCode;
                    status.ItHeadApproverName = itHead.Name;
                }

                if (companyId <= 0)
                {
                    return status;
                }

                status.EnrolledBranches = context.CompanyBranches.AsNoTracking()
                    .Count(b => b.CompanyId == companyId && b.IsActive);
                status.ActiveItTeamMembers = context.CompanyItTeamMembers.AsNoTracking()
                    .Count(m => m.CompanyId == companyId && m.IsActive);

                status.ActiveAgentMappings = context.SupportMappings.AsNoTracking()
                    .Count(m => m.CompanyId == companyId && m.IsActive);
                status.ActiveBranchAgentMappings = context.SupportMappings.AsNoTracking()
                    .Count(m => m.CompanyId == companyId && m.IsActive && m.BranchId != null);

                var groupIds = context.SupportGroups.AsNoTracking()
                    .Where(g => g.CompanyId == companyId && g.IsActive)
                    .Select(g => g.Id);
                status.ActiveGroups = groupIds.Count();
                status.ActiveGroupMembers = context.SupportGroupMembers.AsNoTracking()
                    .Count(m => m.IsActive && groupIds.Contains(m.SupportGroupId));
                status.CompanyDefaultGroupName = context.SupportGroups.AsNoTracking()
                    .Where(g => g.CompanyId == companyId && g.IsActive && g.IsCompanyDefault)
                    .Select(g => g.Name)
                    .FirstOrDefault();
                status.ActiveGroupMappings = context.SupportGroupMappings.AsNoTracking()
                    .Count(m => m.CompanyId == companyId && m.IsActive);

                var calendarIds = context.SlaCalendars.AsNoTracking()
                    .Where(c => c.CompanyId == companyId && c.IsActive)
                    .Select(c => c.Id);
                status.ActiveCalendars = calendarIds.Count();
                var versionIds = context.SlaCalendarVersions.AsNoTracking()
                    .Where(v => calendarIds.Contains(v.CalendarId))
                    .Select(v => v.Id);
                status.BusinessHourRows = context.SlaBusinessHours.AsNoTracking()
                    .Count(h => versionIds.Contains(h.CalendarVersionId));
                status.HolidayRows = context.SlaCalendarHolidays.AsNoTracking()
                    .Count(h => versionIds.Contains(h.CalendarVersionId));
                status.ActiveSlaPolicies = context.SlaPolicies.AsNoTracking()
                    .Count(p => p.CompanyId == companyId && p.IsActive);
                status.ActiveSlaApplicabilityRules = context.SlaApplicabilities.AsNoTracking()
                    .Count(a => a.CompanyId == companyId && a.IsActive);
                status.SlaCalendarBranchInstalled = SlaCalendarBranchAccess.IsInstalled(context);
                status.EnrolledBranchesMissingSlaCalendar = status.SlaCalendarBranchInstalled
                    ? SlaCalendarBranchAccess.CountEnrolledBranchesMissingCalendar(context, companyId)
                    : 0;

                status.SavedRoutingOrders = context.RoutingPolicySteps.AsNoTracking()
                    .Where(s => s.CompanyId == companyId)
                    .Select(s => s.RequestTypeId)
                    .Distinct()
                    .Count();
                status.ApplicabilitySettings = context.BranchRoutingApplicabilities.AsNoTracking()
                    .Count(a => a.CompanyId == companyId);

                status.CompanyNotificationsEnabled = context.TicketNotificationSettings.AsNoTracking()
                    .Count(n => n.CompanyId == companyId && n.RequestTypeId == null && n.IsEnabled);
                status.RequestTypeNotificationsEnabled = context.TicketNotificationSettings.AsNoTracking()
                    .Count(n => n.CompanyId == companyId && n.RequestTypeId != null && n.IsEnabled);

                status.MailTimingTableInstalled = ApprovalMailTimingService.IsInstalled(context);
                status.NotifyLaterApproverInParallel = status.MailTimingTableInstalled
                    && ApprovalMailTimingService.IsParallel(context, companyId);
            }

            return status;
        }
    }
}
