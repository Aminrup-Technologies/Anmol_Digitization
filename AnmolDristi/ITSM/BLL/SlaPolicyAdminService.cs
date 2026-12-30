// ========================================================================
// When: 2026-11-26 / 2026-11-29
// What: R7 SLA calendar/policy admin BLL (company-scoped).
// Why:  ITSM.SlaConfig.Manage UI needs CRUD without inline SQL / System.Web.
// Note: Concurrent calendar/policy protection uses private helpers that call
//       SlaCalendarConcurrency (parameterized UPDLOCK/HOLDLOCK SQL) inside
//       EF6 transactions — not ad-hoc concatenated SQL.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class SlaCalendarListItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string TimeZoneId { get; set; }

        public bool IsActive { get; set; }

        public int LatestVersionNumber { get; set; }

        public int? BranchId { get; set; }
    }

    public sealed class SlaPolicyListItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public int CalendarId { get; set; }

        public string CalendarName { get; set; }

        public bool IsActive { get; set; }

        public int WarningPercent { get; set; }

        public int ResponseHours { get; set; }

        public int ResolutionHours { get; set; }

        public int ApplicabilityCount { get; set; }

        public string PauseStatusNames { get; set; }
    }

    public sealed class SlaAdminResult
    {
        public bool Success { get; set; }

        public string Error { get; set; }

        public string Message { get; set; }

        public int? Id { get; set; }

        public static SlaAdminResult Ok(int? id = null, string message = null)
        {
            return new SlaAdminResult { Success = true, Id = id, Message = message };
        }

        public static SlaAdminResult Fail(string error)
        {
            return new SlaAdminResult { Success = false, Error = error };
        }
    }

    public sealed class SlaLookupOptionDto
    {
        public int Id { get; set; }

        public string Name { get; set; }
    }

    public sealed class SlaApplicabilityListItemDto
    {
        public int Id { get; set; }

        public int PolicyId { get; set; }

        public string PolicyName { get; set; }

        public int? BranchId { get; set; }

        public string BranchName { get; set; }

        public int? RequestTypeId { get; set; }

        public string RequestTypeName { get; set; }

        public int? PriorityId { get; set; }

        public string PriorityName { get; set; }

        public int? CategoryId { get; set; }

        public string CategoryName { get; set; }

        public int? SubCategoryId { get; set; }

        public string SubCategoryName { get; set; }

        public int? SupportGroupId { get; set; }

        public string SupportGroupName { get; set; }

        public int? ItemId { get; set; }

        public int SpecificityScore { get; set; }

        public string Summary { get; set; }

        /// <summary>False for Item-scoped rules this UI does not edit.</summary>
        public bool CanRemove { get; set; }
    }

    public sealed class SlaBusinessHoursListItemDto
    {
        public int Id { get; set; }

        public byte DayOfWeek { get; set; }

        public string DayName { get; set; }

        public string OpenTime { get; set; }

        public string CloseTime { get; set; }
    }

    public sealed class SlaCalendarHoursPanelDto
    {
        public int CalendarId { get; set; }

        public string CalendarName { get; set; }

        public int VersionId { get; set; }

        public int VersionNumber { get; set; }

        public bool VersionIsImmutable { get; set; }

        public string TimeZoneId { get; set; }

        public List<SlaBusinessHoursListItemDto> Hours { get; set; }

        public SlaCalendarHoursPanelDto()
        {
            Hours = new List<SlaBusinessHoursListItemDto>();
        }
    }

    public sealed class SlaHolidayListItemDto
    {
        public int Id { get; set; }

        public int CalendarVersionId { get; set; }

        public DateTime HolidayDate { get; set; }

        public string Name { get; set; }
    }

    public class SlaPolicyAdminService
    {
        public const string GenericCalendarName = "Generic Business Hours";

        public const string GenericPolicyName = "Generic TAT";

        public const int GenericResponseHours = 4;

        public const int GenericResolutionHours = 24;

        public const int GenericWarningPercent = 80;

        public const string GenericPauseStatus = "On Hold";

        public bool IsBranchCalendarInstalled()
        {
            using (var context = new ItsmDbContext())
            {
                return SlaCalendarBranchAccess.IsInstalled(context);
            }
        }

        public List<SlaCalendarListItemDto> ListCalendars(int companyId)
        {
            return ListCalendars(companyId, null, false);
        }

        public List<SlaCalendarListItemDto> ListCalendars(
            int companyId,
            int? scopeBranchId,
            bool scoped)
        {
            if (companyId <= 0)
            {
                return new List<SlaCalendarListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var rows = context.SlaCalendars
                    .AsNoTracking()
                    .Where(c => c.CompanyId == companyId)
                    .Select(c => new SlaCalendarListItemDto
                    {
                        Id = c.Id,
                        Name = c.Name,
                        TimeZoneId = c.TimeZoneId,
                        IsActive = c.IsActive,
                        LatestVersionNumber = c.Versions.Select(v => (int?)v.VersionNumber).Max() ?? 0
                    })
                    .OrderBy(c => c.Name)
                    .ToList();

                var branchIds = SlaCalendarBranchAccess.LoadBranchIds(context, companyId);
                foreach (var row in rows)
                {
                    int? branchId;
                    if (branchIds.TryGetValue(row.Id, out branchId))
                    {
                        row.BranchId = branchId;
                    }
                }

                if (!scoped || !SlaCalendarBranchAccess.IsInstalled(context))
                {
                    return rows;
                }

                if (scopeBranchId.HasValue)
                {
                    return rows.Where(r => r.BranchId == scopeBranchId.Value).ToList();
                }

                return rows.Where(r => !r.BranchId.HasValue).ToList();
            }
        }

        public List<SlaPolicyListItemDto> ListPolicies(int companyId)
        {
            return ListPolicies(companyId, null, false);
        }

        public List<SlaPolicyListItemDto> ListPolicies(
            int companyId,
            int? scopeBranchId,
            bool scoped)
        {
            if (companyId <= 0)
            {
                return new List<SlaPolicyListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var policies = context.SlaPolicies
                    .AsNoTracking()
                    .Where(p => p.CompanyId == companyId)
                    .Select(p => new SlaPolicyListItemDto
                    {
                        Id = p.Id,
                        Name = p.Name,
                        CalendarId = p.CalendarId,
                        CalendarName = p.Calendar != null ? p.Calendar.Name : "",
                        IsActive = p.IsActive,
                        WarningPercent = p.WarningPercent,
                        ResponseHours = p.Targets
                            .Where(t => t.MetricCode == SlaMetricDefinition.Response)
                            .Select(t => t.TargetHours)
                            .FirstOrDefault(),
                        ResolutionHours = p.Targets
                            .Where(t => t.MetricCode == SlaMetricDefinition.Resolution)
                            .Select(t => t.TargetHours)
                            .FirstOrDefault(),
                        ApplicabilityCount = p.Applicabilities.Count(a => a.IsActive)
                    })
                    .OrderBy(p => p.Name)
                    .ToList();

                var ids = policies.Select(p => p.Id).ToList();
                if (ids.Count == 0)
                {
                    return policies;
                }

                var pauses = context.SlaPolicyPauseStatuses
                    .AsNoTracking()
                    .Where(s => ids.Contains(s.PolicyId))
                    .Select(s => new { s.PolicyId, s.StatusName })
                    .ToList();
                foreach (var policy in policies)
                {
                    policy.PauseStatusNames = string.Join(
                        ", ",
                        pauses.Where(s => s.PolicyId == policy.Id)
                            .Select(s => s.StatusName)
                            .OrderBy(n => n));
                }

                if (!scoped)
                {
                    return policies;
                }

                var applicability = context.SlaApplicabilities
                    .AsNoTracking()
                    .Where(a => a.CompanyId == companyId && a.IsActive)
                    .Select(a => new { a.PolicyId, a.BranchId })
                    .ToList();
                if (scopeBranchId.HasValue)
                {
                    var branchPolicyIds = applicability
                        .Where(a => a.BranchId == scopeBranchId.Value)
                        .Select(a => a.PolicyId)
                        .Distinct()
                        .ToList();
                    return policies.Where(p => branchPolicyIds.Contains(p.Id)).ToList();
                }

                var companyPolicyIds = applicability
                    .Where(a => !a.BranchId.HasValue)
                    .Select(a => a.PolicyId)
                    .Distinct()
                    .ToList();
                return policies.Where(p => companyPolicyIds.Contains(p.Id)).ToList();
            }
        }

        /// <summary>
        /// Inserts one company-wide calendar and TAT policy when that sample
        /// is not already stored for the company. Does not overwrite an
        /// existing Generic TAT row.
        /// </summary>
        public SlaAdminResult EnsureGenericExample(int companyId, string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            int calendarId;
            using (var context = new ItsmDbContext())
            {
                calendarId = context.SlaCalendars
                    .AsNoTracking()
                    .Where(c => c.CompanyId == companyId && c.Name == GenericCalendarName)
                    .Select(c => c.Id)
                    .FirstOrDefault();
            }

            if (calendarId <= 0)
            {
                var createdCalendar = CreateCalendar(
                    companyId, GenericCalendarName, "India Standard Time", actorCode);
                if (!createdCalendar.Success)
                {
                    return createdCalendar;
                }

                calendarId = createdCalendar.Id ?? 0;
            }

            if (calendarId <= 0)
            {
                return SlaAdminResult.Fail("Generic calendar could not be saved.");
            }

            int existingPolicyId;
            using (var context = new ItsmDbContext())
            {
                existingPolicyId = context.SlaPolicies
                    .AsNoTracking()
                    .Where(p => p.CompanyId == companyId && p.Name == GenericPolicyName)
                    .Select(p => p.Id)
                    .FirstOrDefault();
            }

            if (existingPolicyId > 0)
            {
                return SlaAdminResult.Ok(
                    existingPolicyId,
                    "Generic TAT is already on file for your company.");
            }

            var createdPolicy = CreatePolicy(
                companyId,
                GenericPolicyName,
                calendarId,
                GenericResponseHours,
                GenericResolutionHours,
                GenericWarningPercent,
                actorCode);
            if (!createdPolicy.Success || !createdPolicy.Id.HasValue)
            {
                return createdPolicy.Success
                    ? SlaAdminResult.Fail("Generic policy could not be saved.")
                    : createdPolicy;
            }

            var pause = SetPauseStatuses(
                companyId,
                createdPolicy.Id.Value,
                new[] { GenericPauseStatus },
                actorCode);
            if (!pause.Success)
            {
                return pause;
            }

            return SlaAdminResult.Ok(
                createdPolicy.Id,
                "Generic example saved: response 4 business hours, resolution 24 business hours, warning at 80%, pause while On Hold. It applies to every category and priority in your company.");
        }

        public SlaAdminResult CreateCalendar(
            int companyId,
            string name,
            string timeZoneId,
            string actorCode)
        {
            return CreateCalendar(companyId, name, timeZoneId, actorCode, null);
        }

        public SlaAdminResult CreateCalendar(
            int companyId,
            string name,
            string timeZoneId,
            string actorCode,
            int? branchId)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return SlaAdminResult.Fail("Calendar name is required.");
            }

            timeZoneId = string.IsNullOrWhiteSpace(timeZoneId)
                ? "India Standard Time"
                : timeZoneId.Trim();

            using (var context = new ItsmDbContext())
            {
                if (branchId.HasValue)
                {
                    if (!SlaCalendarBranchAccess.IsInstalled(context))
                    {
                        return SlaAdminResult.Fail(
                            "Branch calendars need itsm.MST_SlaCalendar.BranchId. Run the deployment script first.");
                    }

                    if (!ServiceBranchData.LoadEnrolledBranchIds(context, companyId).Contains(branchId.Value))
                    {
                        return SlaAdminResult.Fail("That branch is not enrolled and active for your company.");
                    }

                    if (SlaCalendarBranchAccess.FindActiveCalendarId(context, companyId, branchId.Value).HasValue)
                    {
                        return SlaAdminResult.Fail("This branch already has an active service calendar.");
                    }
                }
            }

            List<SlaHoursWindow> hours;
            List<SlaHolidayCopy> holidays;
            string copyTimeZone;
            LoadCalendarSeed(companyId, branchId, timeZoneId, out hours, out holidays, out copyTimeZone);
            if (!string.IsNullOrWhiteSpace(copyTimeZone))
            {
                timeZoneId = copyTimeZone;
            }

            var hoursError = SlaBusinessTimeCalculator.ValidateWorkingCalendar(
                new SlaCalendarVersionDto
                {
                    TimeZoneId = timeZoneId,
                    Hours = hours
                });
            if (hoursError != null)
            {
                return SlaAdminResult.Fail(hoursError);
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    if (context.SlaCalendars.Any(c => c.CompanyId == companyId && c.Name == name))
                    {
                        return SlaAdminResult.Fail("A calendar with that name already exists.");
                    }

                    var now = DateTime.Now;
                    var calendar = new SlaCalendar
                    {
                        CompanyId = companyId,
                        Name = name,
                        TimeZoneId = timeZoneId,
                        IsActive = true,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    };
                    context.SlaCalendars.Add(calendar);
                    context.SaveChanges();

                    if (branchId.HasValue)
                    {
                        SlaCalendarBranchAccess.SetBranchId(context, calendar.Id, companyId, branchId);
                    }

                    var version = new SlaCalendarVersion
                    {
                        CalendarId = calendar.Id,
                        VersionNumber = 1,
                        EffectiveFrom = now.Date,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    };
                    context.SlaCalendarVersions.Add(version);
                    context.SaveChanges();

                    foreach (var window in hours)
                    {
                        context.SlaBusinessHours.Add(new SlaBusinessHours
                        {
                            CalendarVersionId = version.Id,
                            DayOfWeek = window.DayOfWeek,
                            OpenTime = window.OpenTime,
                            CloseTime = window.CloseTime
                        });
                    }

                    foreach (var holiday in holidays)
                    {
                        context.SlaCalendarHolidays.Add(new SlaCalendarHoliday
                        {
                            CalendarVersionId = version.Id,
                            HolidayDate = holiday.HolidayDate,
                            Name = holiday.Name
                        });
                    }

                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(calendar.Id);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// Creates the branch calendar when missing. Copies the company-default
        /// hours and holidays when one exists. Does not create a TAT policy.
        /// </summary>
        public SlaAdminResult EnsureBranchCalendar(int companyId, int branchId, string actorCode)
        {
            if (companyId <= 0 || branchId <= 0)
            {
                return SlaAdminResult.Fail("Company and branch are required.");
            }

            using (var context = new ItsmDbContext())
            {
                if (!SlaCalendarBranchAccess.IsInstalled(context))
                {
                    return SlaAdminResult.Ok(null, "Branch calendar column is not installed.");
                }

                var existing = SlaCalendarBranchAccess.FindActiveCalendarId(context, companyId, branchId);
                if (existing.HasValue)
                {
                    return SlaAdminResult.Ok(existing, "Branch calendar already exists.");
                }
            }

            var branchName = new ServiceBranchLookupService()
                .ListEnrolled(companyId)
                .Where(b => b.BranchId == branchId)
                .Select(b => b.Name)
                .FirstOrDefault();
            if (string.IsNullOrWhiteSpace(branchName))
            {
                return SlaAdminResult.Fail("That branch is not enrolled and active for your company.");
            }

            var calendarName = branchName.Trim();
            if (calendarName.Length > 100)
            {
                calendarName = calendarName.Substring(0, 100);
            }

            var created = CreateCalendar(
                companyId, calendarName, "India Standard Time", actorCode, branchId);
            if (!created.Success && created.Error != null
                && created.Error.IndexOf("name already exists", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                var suffixed = calendarName;
                var suffix = " (" + branchId + ")";
                if (suffixed.Length + suffix.Length > 100)
                {
                    suffixed = suffixed.Substring(0, 100 - suffix.Length);
                }

                created = CreateCalendar(
                    companyId, suffixed + suffix, "India Standard Time", actorCode, branchId);
            }

            return created;
        }

        public SlaAdminResult CreatePolicy(
            int companyId,
            string name,
            int calendarId,
            int responseHours,
            int resolutionHours,
            int warningPercent,
            string actorCode)
        {
            return CreatePolicy(
                companyId,
                name,
                calendarId,
                responseHours,
                resolutionHours,
                warningPercent,
                actorCode,
                null);
        }

        public SlaAdminResult CreatePolicy(
            int companyId,
            string name,
            int calendarId,
            int responseHours,
            int resolutionHours,
            int warningPercent,
            string actorCode,
            int? applicabilityBranchId)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return SlaAdminResult.Fail("Policy name is required.");
            }

            if (responseHours <= 0 || resolutionHours <= 0)
            {
                return SlaAdminResult.Fail("Response and Resolution target hours must be positive.");
            }

            if (warningPercent < 0 || warningPercent > 100)
            {
                return SlaAdminResult.Fail("Warning percent must be 0–100.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    SlaCalendarConcurrency.LockCompanyPolicies(context, companyId);

                    var calendar = context.SlaCalendars
                        .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId && c.IsActive);
                    if (calendar == null)
                    {
                        return SlaAdminResult.Fail("Calendar not found for this company.");
                    }

                    if (SlaCalendarBranchAccess.GetBranchId(context, calendarId).HasValue)
                    {
                        return SlaAdminResult.Fail(
                            "Policies use a company-default calendar. Branch hours are applied when the ticket clock is bound.");
                    }

                    if (!context.SlaCalendarVersions.Any(v => v.CalendarId == calendarId))
                    {
                        return SlaAdminResult.Fail("Calendar has no versions.");
                    }

                    if (context.SlaPolicies.Any(p => p.CompanyId == companyId && p.Name == name))
                    {
                        return SlaAdminResult.Fail("A policy with that name already exists.");
                    }

                    if (applicabilityBranchId.HasValue
                        && !ServiceBranchData.LoadEnrolledBranchIds(context, companyId)
                            .Contains(applicabilityBranchId.Value))
                    {
                        return SlaAdminResult.Fail("That branch is not enrolled and active for your company.");
                    }

                    var now = DateTime.Now;
                    if (!applicabilityBranchId.HasValue)
                    {
                        var overlapping = context.SlaPolicies
                            .AsNoTracking()
                            .Where(p => p.CompanyId == companyId && p.IsActive)
                            .ToList()
                            .Any(p => SlaPolicyRules.EffectiveWindowsOverlap(
                                p.EffectiveFrom, p.EffectiveTo, now, null)
                                && context.SlaApplicabilities.Any(a =>
                                    a.PolicyId == p.Id && a.IsActive
                                    && a.BranchId == null && a.RequestTypeId == null
                                    && a.PriorityId == null && a.CategoryId == null
                                    && a.SubCategoryId == null && a.ItemId == null
                                    && a.SupportGroupId == null));
                        if (overlapping)
                        {
                            return SlaAdminResult.Fail(
                                "An active company-wide policy already covers this effective window.");
                        }
                    }

                    // Pre-persist ambiguity gate: PolicyId 0 marks the unpersisted candidate.
                    // FormatPolicyRef never surfaces non-positive ids to users. Window-aware
                    // DetectAdminAmbiguity allows disjoint future/past company-wide policies.
                    var candidate = new SlaApplicabilityRow
                    {
                        PolicyId = 0,
                        BranchId = applicabilityBranchId,
                        IsActive = true,
                        PolicyEffectiveFrom = now,
                        PolicyEffectiveTo = null
                    };
                    var gateError = SlaPolicyRules.ValidateApplicabilityCandidate(
                        LoadActiveApplicabilityRows(context, companyId),
                        candidate);
                    if (gateError != null)
                    {
                        return SlaAdminResult.Fail(gateError);
                    }

                    var policy = new SlaPolicy
                    {
                        CompanyId = companyId,
                        Name = name,
                        CalendarId = calendarId,
                        IsActive = true,
                        EffectiveFrom = now,
                        WarningPercent = warningPercent,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    };
                    context.SlaPolicies.Add(policy);
                    context.SaveChanges();

                    context.SlaPolicyTargets.Add(new SlaPolicyTarget
                    {
                        PolicyId = policy.Id,
                        MetricCode = SlaMetricDefinition.Response,
                        TargetHours = responseHours
                    });
                    context.SlaPolicyTargets.Add(new SlaPolicyTarget
                    {
                        PolicyId = policy.Id,
                        MetricCode = SlaMetricDefinition.Resolution,
                        TargetHours = resolutionHours
                    });
                    context.SlaApplicabilities.Add(new SlaApplicability
                    {
                        PolicyId = policy.Id,
                        CompanyId = companyId,
                        BranchId = applicabilityBranchId,
                        IsActive = true
                    });
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(policy.Id);
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public SlaAdminResult UpdateCalendar(
            int companyId,
            int calendarId,
            string name,
            bool isActive,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return SlaAdminResult.Fail("Calendar name is required.");
            }

            using (var context = new ItsmDbContext())
            {
                var calendar = context.SlaCalendars
                    .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                if (calendar == null)
                {
                    return SlaAdminResult.Fail("Calendar not found for this company.");
                }

                if (context.SlaCalendars.Any(c =>
                    c.CompanyId == companyId && c.Name == name && c.Id != calendarId))
                {
                    return SlaAdminResult.Fail("A calendar with that name already exists.");
                }

                if (!isActive && context.SlaPolicies.Any(p =>
                    p.CompanyId == companyId && p.CalendarId == calendarId && p.IsActive))
                {
                    return SlaAdminResult.Fail(
                        "This calendar is used by an active policy. Deactivate that policy first.");
                }

                var calendarBranchId = SlaCalendarBranchAccess.GetBranchId(context, calendarId);
                if (isActive && calendarBranchId.HasValue)
                {
                    var otherActive = SlaCalendarBranchAccess.FindActiveCalendarId(
                        context, companyId, calendarBranchId.Value);
                    if (otherActive.HasValue && otherActive.Value != calendarId)
                    {
                        return SlaAdminResult.Fail("This branch already has an active service calendar.");
                    }
                }

                calendar.Name = name;
                calendar.IsActive = isActive;
                calendar.ModifiedOn = DateTime.Now;
                calendar.ModifiedByCode = actorCode;
                context.SaveChanges();
                return SlaAdminResult.Ok(calendarId, "Calendar saved. Working hours are unchanged.");
            }
        }

        public SlaAdminResult UpdatePolicy(
            int companyId,
            int policyId,
            string name,
            int calendarId,
            int responseHours,
            int resolutionHours,
            int warningPercent,
            bool isActive,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            name = (name ?? string.Empty).Trim();
            if (name.Length == 0)
            {
                return SlaAdminResult.Fail("Policy name is required.");
            }

            if (responseHours <= 0 || resolutionHours <= 0)
            {
                return SlaAdminResult.Fail("Response and Resolution target hours must be positive.");
            }

            if (warningPercent < 0 || warningPercent > 100)
            {
                return SlaAdminResult.Fail("Warning percent must be 0–100.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    SlaCalendarConcurrency.LockCompanyPolicies(context, companyId);

                    var policy = context.SlaPolicies
                        .FirstOrDefault(p => p.Id == policyId && p.CompanyId == companyId);
                    if (policy == null)
                    {
                        return SlaAdminResult.Fail("Policy not found for this company.");
                    }

                    var wasActive = policy.IsActive;

                    var calendar = context.SlaCalendars
                        .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                    if (calendar == null)
                    {
                        return SlaAdminResult.Fail("Calendar not found for this company.");
                    }

                    if (SlaCalendarBranchAccess.GetBranchId(context, calendarId).HasValue)
                    {
                        return SlaAdminResult.Fail(
                            "Policies use a company-default calendar. Branch hours are applied when the ticket clock is bound.");
                    }

                    if (!context.SlaCalendarVersions.Any(v => v.CalendarId == calendarId))
                    {
                        return SlaAdminResult.Fail("Calendar has no versions.");
                    }

                    if (context.SlaPolicies.Any(p =>
                        p.CompanyId == companyId && p.Name == name && p.Id != policyId))
                    {
                        return SlaAdminResult.Fail("A policy with that name already exists.");
                    }

                    var hasCompanyWide = context.SlaApplicabilities.Any(a =>
                        a.PolicyId == policyId && a.IsActive
                        && a.BranchId == null && a.RequestTypeId == null
                        && a.PriorityId == null && a.CategoryId == null
                        && a.SubCategoryId == null && a.ItemId == null
                        && a.SupportGroupId == null);
                    if (isActive && hasCompanyWide)
                    {
                        var overlapping = context.SlaPolicies
                            .AsNoTracking()
                            .Where(p => p.CompanyId == companyId && p.IsActive && p.Id != policyId)
                            .ToList()
                            .Any(p => SlaPolicyRules.EffectiveWindowsOverlap(
                                p.EffectiveFrom, p.EffectiveTo, policy.EffectiveFrom, policy.EffectiveTo)
                                && context.SlaApplicabilities.Any(a =>
                                    a.PolicyId == p.Id && a.IsActive
                                    && a.BranchId == null && a.RequestTypeId == null
                                    && a.PriorityId == null && a.CategoryId == null
                                    && a.SubCategoryId == null && a.ItemId == null
                                    && a.SupportGroupId == null));
                        if (overlapping)
                        {
                            return SlaAdminResult.Fail(
                                "Another active company-wide policy already covers this effective window.");
                        }
                    }

                    // Reactivation: inactive policies are invisible to LoadActiveApplicabilityRows.
                    // Include this policy's active rows before DetectAdminAmbiguity.
                    if (isActive && !wasActive)
                    {
                        var existing = LoadActiveApplicabilityRows(context, companyId);
                        var ownRows = context.SlaApplicabilities
                            .AsNoTracking()
                            .Where(a => a.PolicyId == policyId && a.IsActive)
                            .Select(a => new
                            {
                                a.Id,
                                a.PolicyId,
                                a.BranchId,
                                a.RequestTypeId,
                                a.PriorityId,
                                a.CategoryId,
                                a.SubCategoryId,
                                a.ItemId,
                                a.SupportGroupId
                            })
                            .ToList()
                            .Select(a => new SlaApplicabilityRow
                            {
                                Id = a.Id,
                                PolicyId = a.PolicyId,
                                BranchId = a.BranchId,
                                RequestTypeId = a.RequestTypeId,
                                PriorityId = a.PriorityId,
                                CategoryId = a.CategoryId,
                                SubCategoryId = a.SubCategoryId,
                                ItemId = a.ItemId,
                                SupportGroupId = a.SupportGroupId,
                                IsActive = true,
                                PolicyEffectiveFrom = policy.EffectiveFrom,
                                PolicyEffectiveTo = policy.EffectiveTo
                            });
                        var combined = new List<SlaApplicabilityRow>(existing);
                        combined.AddRange(ownRows);
                        var reactivationError = SlaPolicyRules.DetectAdminAmbiguity(combined);
                        if (reactivationError != null)
                        {
                            return SlaAdminResult.Fail(reactivationError);
                        }
                    }

                    policy.Name = name;
                    policy.CalendarId = calendarId;
                    policy.WarningPercent = warningPercent;
                    policy.IsActive = isActive;
                    policy.ModifiedOn = DateTime.Now;
                    policy.ModifiedByCode = actorCode;

                    UpsertTarget(context, policyId, SlaMetricDefinition.Response, responseHours);
                    UpsertTarget(context, policyId, SlaMetricDefinition.Resolution, resolutionHours);
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(
                        policyId,
                        "Policy saved. New tickets use these targets. Tickets already opened keep their clocks.");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static void UpsertTarget(
            ItsmDbContext context,
            int policyId,
            string metricCode,
            int targetHours)
        {
            var target = context.SlaPolicyTargets
                .FirstOrDefault(t => t.PolicyId == policyId && t.MetricCode == metricCode);
            if (target == null)
            {
                context.SlaPolicyTargets.Add(new SlaPolicyTarget
                {
                    PolicyId = policyId,
                    MetricCode = metricCode,
                    TargetHours = targetHours
                });
                return;
            }

            target.TargetHours = targetHours;
        }

        public SlaAdminResult SetPauseStatuses(
            int companyId,
            int policyId,
            IEnumerable<string> statusNames,
            string actorCode)
        {
            using (var context = new ItsmDbContext())
            {
                var policy = context.SlaPolicies
                    .FirstOrDefault(p => p.Id == policyId && p.CompanyId == companyId);
                if (policy == null)
                {
                    return SlaAdminResult.Fail("Policy not found.");
                }

                var cleaned = (statusNames ?? Enumerable.Empty<string>())
                    .Where(s => !string.IsNullOrWhiteSpace(s))
                    .Select(s => s.Trim())
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var existing = context.SlaPolicyPauseStatuses
                    .Where(p => p.PolicyId == policyId)
                    .ToList();
                context.SlaPolicyPauseStatuses.RemoveRange(existing);
                foreach (var name in cleaned)
                {
                    context.SlaPolicyPauseStatuses.Add(new SlaPolicyPauseStatus
                    {
                        PolicyId = policyId,
                        StatusName = name
                    });
                }

                policy.ModifiedOn = DateTime.Now;
                policy.ModifiedByCode = actorCode;
                context.SaveChanges();
                return SlaAdminResult.Ok(policyId);
            }
        }

        public SlaAdminResult AddApplicability(
            int companyId,
            int policyId,
            int? branchId,
            int? requestTypeId,
            int? priorityId,
            int? categoryId,
            int? subCategoryId,
            int? itemId,
            int? supportGroupId,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            if (!branchId.HasValue
                && !requestTypeId.HasValue
                && !priorityId.HasValue
                && !categoryId.HasValue
                && !subCategoryId.HasValue
                && !itemId.HasValue
                && !supportGroupId.HasValue)
            {
                return SlaAdminResult.Fail(
                    "Select at least one dimension. Company-wide coverage is created with the policy.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    SlaCalendarConcurrency.LockCompanyPolicies(context, companyId);

                    var policy = context.SlaPolicies
                        .FirstOrDefault(p => p.Id == policyId && p.CompanyId == companyId);
                    if (policy == null)
                    {
                        return SlaAdminResult.Fail("Policy not found for this company.");
                    }

                    if (!policy.IsActive)
                    {
                        return SlaAdminResult.Fail("Cannot add applicability to an inactive policy.");
                    }

                    var now = DateTime.Now;
                    if (!SlaPolicyRules.IsPolicyEffectiveAt(policy.EffectiveFrom, policy.EffectiveTo, now))
                    {
                        return SlaAdminResult.Fail(
                            "Cannot add applicability: policy is outside its effective window.");
                    }

                    string dimensionError;
                    if (!ValidateApplicabilityDimensions(
                        context,
                        companyId,
                        branchId,
                        requestTypeId,
                        priorityId,
                        categoryId,
                        subCategoryId,
                        itemId,
                        supportGroupId,
                        out dimensionError))
                    {
                        return SlaAdminResult.Fail(dimensionError);
                    }

                    var candidate = new SlaApplicabilityRow
                    {
                        PolicyId = policyId,
                        BranchId = branchId,
                        RequestTypeId = requestTypeId,
                        PriorityId = priorityId,
                        CategoryId = categoryId,
                        SubCategoryId = subCategoryId,
                        ItemId = itemId,
                        SupportGroupId = supportGroupId,
                        IsActive = true,
                        PolicyEffectiveFrom = policy.EffectiveFrom,
                        PolicyEffectiveTo = policy.EffectiveTo
                    };
                    var existing = LoadActiveApplicabilityRows(context, companyId);
                    var gateError = SlaPolicyRules.ValidateApplicabilityCandidate(existing, candidate);
                    if (gateError != null)
                    {
                        return SlaAdminResult.Fail(gateError);
                    }

                    var entity = new SlaApplicability
                    {
                        PolicyId = policyId,
                        CompanyId = companyId,
                        BranchId = branchId,
                        RequestTypeId = requestTypeId,
                        PriorityId = priorityId,
                        CategoryId = categoryId,
                        SubCategoryId = subCategoryId,
                        ItemId = itemId,
                        SupportGroupId = supportGroupId,
                        IsActive = true
                    };
                    context.SlaApplicabilities.Add(entity);
                    policy.ModifiedOn = now;
                    policy.ModifiedByCode = actorCode;
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(entity.Id, "Applicability rule saved.");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public SlaAdminResult RemoveApplicability(int companyId, int applicabilityId, string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            using (var context = new ItsmDbContext())
            {
                var row = context.SlaApplicabilities
                    .FirstOrDefault(a => a.Id == applicabilityId && a.CompanyId == companyId);
                if (row == null)
                {
                    return SlaAdminResult.Fail("Applicability rule not found for this company.");
                }

                if (row.ItemId.HasValue)
                {
                    return SlaAdminResult.Fail(
                        "Item-level applicability cannot be removed from this admin page.");
                }

                var policy = context.SlaPolicies
                    .FirstOrDefault(p => p.Id == row.PolicyId && p.CompanyId == companyId);
                row.IsActive = false;
                if (policy != null)
                {
                    policy.ModifiedOn = DateTime.Now;
                    policy.ModifiedByCode = actorCode;
                }

                context.SaveChanges();
                return SlaAdminResult.Ok(applicabilityId, "Applicability rule removed.");
            }
        }

        public List<SlaApplicabilityListItemDto> ListApplicabilities(int companyId)
        {
            return ListApplicabilities(companyId, null, false);
        }

        public List<SlaApplicabilityListItemDto> ListApplicabilities(
            int companyId,
            int? scopeBranchId,
            bool scoped)
        {
            if (companyId <= 0)
            {
                return new List<SlaApplicabilityListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var rows = context.SlaApplicabilities
                    .AsNoTracking()
                    .Where(a => a.CompanyId == companyId && a.IsActive)
                    .Select(a => new
                    {
                        a.Id,
                        a.PolicyId,
                        PolicyName = a.Policy != null ? a.Policy.Name : "",
                        a.BranchId,
                        a.RequestTypeId,
                        a.PriorityId,
                        a.CategoryId,
                        a.SubCategoryId,
                        a.ItemId,
                        a.SupportGroupId
                    })
                    .ToList();

                if (rows.Count == 0)
                {
                    return new List<SlaApplicabilityListItemDto>();
                }

                var branchIds = rows.Where(r => r.BranchId.HasValue).Select(r => r.BranchId.Value).Distinct().ToList();
                var requestTypeIds = rows.Where(r => r.RequestTypeId.HasValue).Select(r => r.RequestTypeId.Value).Distinct().ToList();
                var priorityIds = rows.Where(r => r.PriorityId.HasValue).Select(r => r.PriorityId.Value).Distinct().ToList();
                var categoryIds = rows.Where(r => r.CategoryId.HasValue).Select(r => r.CategoryId.Value).Distinct().ToList();
                var subCategoryIds = rows.Where(r => r.SubCategoryId.HasValue).Select(r => r.SubCategoryId.Value).Distinct().ToList();
                var supportGroupIds = rows.Where(r => r.SupportGroupId.HasValue).Select(r => r.SupportGroupId.Value).Distinct().ToList();

                var branches = context.Branches.AsNoTracking()
                    .Where(b => branchIds.Contains(b.Id))
                    .Select(b => new { b.Id, Name = b.Branch_Description })
                    .ToList()
                    .ToDictionary(b => b.Id, b => b.Name ?? ("Branch " + b.Id));
                var requestTypes = context.RequestTypes.AsNoTracking()
                    .Where(r => requestTypeIds.Contains(r.Id))
                    .Select(r => new { r.Id, r.Name })
                    .ToList()
                    .ToDictionary(r => r.Id, r => r.Name);
                var priorities = context.Priorities.AsNoTracking()
                    .Where(p => priorityIds.Contains(p.Id))
                    .Select(p => new { p.Id, Name = p.Code + " — " + p.Name })
                    .ToList()
                    .ToDictionary(p => p.Id, p => p.Name);
                var categories = context.Categories.AsNoTracking()
                    .Where(c => categoryIds.Contains(c.Id))
                    .Select(c => new { c.Id, c.Name })
                    .ToList()
                    .ToDictionary(c => c.Id, c => c.Name);
                var subCategories = context.SubCategories.AsNoTracking()
                    .Where(s => subCategoryIds.Contains(s.Id))
                    .Select(s => new { s.Id, s.Name })
                    .ToList()
                    .ToDictionary(s => s.Id, s => s.Name);
                var supportGroups = context.SupportGroups.AsNoTracking()
                    .Where(g => g.CompanyId == companyId && supportGroupIds.Contains(g.Id))
                    .Select(g => new { g.Id, g.Name })
                    .ToList()
                    .ToDictionary(g => g.Id, g => g.Name);

                var list = rows
                    .Select(r =>
                    {
                        var scoreRow = new SlaApplicabilityRow
                        {
                            PolicyId = r.PolicyId,
                            BranchId = r.BranchId,
                            RequestTypeId = r.RequestTypeId,
                            PriorityId = r.PriorityId,
                            CategoryId = r.CategoryId,
                            SubCategoryId = r.SubCategoryId,
                            ItemId = r.ItemId,
                            SupportGroupId = r.SupportGroupId,
                            IsActive = true
                        };
                        var parts = new List<string>();
                        string branchName = null;
                        string requestTypeName = null;
                        string priorityName = null;
                        string categoryName = null;
                        string subCategoryName = null;
                        string supportGroupName = null;
                        AppendApplicabilityPart(parts, "Branch", r.BranchId, branches, out branchName);
                        AppendApplicabilityPart(parts, "Type", r.RequestTypeId, requestTypes, out requestTypeName);
                        AppendApplicabilityPart(parts, "Priority", r.PriorityId, priorities, out priorityName);
                        AppendApplicabilityPart(parts, "Category", r.CategoryId, categories, out categoryName);
                        AppendApplicabilityPart(parts, "SubCategory", r.SubCategoryId, subCategories, out subCategoryName);
                        AppendApplicabilityPart(parts, "Group", r.SupportGroupId, supportGroups, out supportGroupName);

                        if (r.ItemId.HasValue)
                        {
                            parts.Add("Item=" + r.ItemId.Value + " (not editable in this UI)");
                        }

                        var hasAnyDimension = r.BranchId.HasValue
                            || r.RequestTypeId.HasValue
                            || r.PriorityId.HasValue
                            || r.CategoryId.HasValue
                            || r.SubCategoryId.HasValue
                            || r.ItemId.HasValue
                            || r.SupportGroupId.HasValue;
                        if (!hasAnyDimension)
                        {
                            parts.Add("Company-wide");
                        }

                        return new SlaApplicabilityListItemDto
                        {
                            Id = r.Id,
                            PolicyId = r.PolicyId,
                            PolicyName = r.PolicyName,
                            BranchId = r.BranchId,
                            BranchName = branchName,
                            RequestTypeId = r.RequestTypeId,
                            RequestTypeName = requestTypeName,
                            PriorityId = r.PriorityId,
                            PriorityName = priorityName,
                            CategoryId = r.CategoryId,
                            CategoryName = categoryName,
                            SubCategoryId = r.SubCategoryId,
                            SubCategoryName = subCategoryName,
                            SupportGroupId = r.SupportGroupId,
                            SupportGroupName = supportGroupName,
                            ItemId = r.ItemId,
                            SpecificityScore = SlaPolicyRules.SpecificityScore(scoreRow),
                            Summary = string.Join("; ", parts),
                            CanRemove = !r.ItemId.HasValue
                        };
                    })
                    .OrderBy(r => r.PolicyName)
                    .ThenByDescending(r => r.SpecificityScore)
                    .ThenBy(r => r.Id)
                    .ToList();

                if (!scoped)
                {
                    return list;
                }

                if (scopeBranchId.HasValue)
                {
                    return list.Where(r => r.BranchId == scopeBranchId.Value).ToList();
                }

                return list.Where(r => !r.BranchId.HasValue).ToList();
            }
        }

        public List<SlaLookupOptionDto> ListPriorityOptions()
        {
            using (var context = new ItsmDbContext())
            {
                return context.Priorities
                    .AsNoTracking()
                    .Where(p => p.IsActive)
                    .OrderBy(p => p.Code)
                    .Select(p => new SlaLookupOptionDto
                    {
                        Id = p.Id,
                        Name = p.Code + " — " + p.Name
                    })
                    .ToList();
            }
        }

        public List<SlaLookupOptionDto> ListCategoryOptions()
        {
            using (var context = new ItsmDbContext())
            {
                return context.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.SortOrder)
                    .ThenBy(c => c.Name)
                    .Select(c => new SlaLookupOptionDto { Id = c.Id, Name = c.Name })
                    .ToList();
            }
        }

        public List<SlaLookupOptionDto> ListSubCategoryOptions()
        {
            using (var context = new ItsmDbContext())
            {
                return context.SubCategories
                    .AsNoTracking()
                    .Where(s => s.IsActive)
                    .OrderBy(s => s.Category.SortOrder)
                    .ThenBy(s => s.Category.Name)
                    .ThenBy(s => s.SortOrder)
                    .ThenBy(s => s.Name)
                    .Select(s => new SlaLookupOptionDto
                    {
                        Id = s.Id,
                        Name = s.Category.Name + " / " + s.Name
                    })
                    .ToList();
            }
        }

        public List<SlaLookupOptionDto> ListRequestTypeOptions()
        {
            using (var context = new ItsmDbContext())
            {
                return context.RequestTypes
                    .AsNoTracking()
                    .Where(r => r.IsActive)
                    .OrderBy(r => r.Code)
                    .Select(r => new SlaLookupOptionDto
                    {
                        Id = r.Id,
                        Name = r.Code + " — " + r.Name
                    })
                    .ToList();
            }
        }

        public List<SlaLookupOptionDto> ListBranchOptions(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<SlaLookupOptionDto>();
            }

            return new ServiceBranchLookupService()
                .ListEnrolled(companyId)
                .Select(b => new SlaLookupOptionDto { Id = b.BranchId, Name = b.Name })
                .ToList();
        }

        public List<SlaLookupOptionDto> ListSupportGroupOptions(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<SlaLookupOptionDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.SupportGroups
                    .AsNoTracking()
                    .Where(g => g.CompanyId == companyId && g.IsActive)
                    .OrderBy(g => g.Name)
                    .Select(g => new SlaLookupOptionDto { Id = g.Id, Name = g.Name })
                    .ToList();
            }
        }

        public SlaCalendarHoursPanelDto GetCalendarHoursPanel(int companyId, int calendarId)
        {
            if (companyId <= 0 || calendarId <= 0)
            {
                return null;
            }

            using (var context = new ItsmDbContext())
            {
                var calendar = context.SlaCalendars
                    .AsNoTracking()
                    .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                if (calendar == null)
                {
                    return null;
                }

                var version = context.SlaCalendarVersions
                    .AsNoTracking()
                    .Where(v => v.CalendarId == calendarId)
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => new { v.Id, v.VersionNumber })
                    .FirstOrDefault();
                if (version == null)
                {
                    return new SlaCalendarHoursPanelDto
                    {
                        CalendarId = calendar.Id,
                        CalendarName = calendar.Name,
                        TimeZoneId = calendar.TimeZoneId
                    };
                }

                var immutable = context.SlaPolicySnapshots
                    .AsNoTracking()
                    .Any(s => s.CalendarVersionId == version.Id && s.CompanyId == companyId);

                var hours = context.SlaBusinessHours
                    .AsNoTracking()
                    .Where(h => h.CalendarVersionId == version.Id)
                    .OrderBy(h => h.DayOfWeek)
                    .ThenBy(h => h.OpenTime)
                    .Select(h => new
                    {
                        h.Id,
                        h.DayOfWeek,
                        h.OpenTime,
                        h.CloseTime
                    })
                    .ToList()
                    .Select(h => new SlaBusinessHoursListItemDto
                    {
                        Id = h.Id,
                        DayOfWeek = h.DayOfWeek,
                        DayName = DayName(h.DayOfWeek),
                        OpenTime = FormatTime(h.OpenTime),
                        CloseTime = FormatTime(h.CloseTime)
                    })
                    .ToList();

                return new SlaCalendarHoursPanelDto
                {
                    CalendarId = calendar.Id,
                    CalendarName = calendar.Name,
                    VersionId = version.Id,
                    VersionNumber = version.VersionNumber,
                    VersionIsImmutable = immutable,
                    TimeZoneId = calendar.TimeZoneId,
                    Hours = hours
                };
            }
        }

        public SlaAdminResult SaveBusinessHours(
            int companyId,
            int calendarId,
            IList<SlaHoursWindow> hours,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    var calendar = context.SlaCalendars
                        .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                    if (calendar == null)
                    {
                        return SlaAdminResult.Fail("Calendar not found for this company.");
                    }

                    var provisional = new SlaCalendarVersionDto
                    {
                        TimeZoneId = calendar.TimeZoneId,
                        Hours = (hours ?? new List<SlaHoursWindow>()).ToList()
                    };
                    var hoursError = SlaBusinessTimeCalculator.ValidateWorkingCalendar(provisional);
                    if (hoursError != null)
                    {
                        return SlaAdminResult.Fail(hoursError);
                    }

                    // N2: lock the calendar's version range before reading latest / allocating.
                    SlaCalendarConcurrency.LockCalendarVersionRange(context, calendarId);

                    var latest = context.SlaCalendarVersions
                        .Where(v => v.CalendarId == calendarId)
                        .OrderByDescending(v => v.VersionNumber)
                        .FirstOrDefault();
                    if (latest == null)
                    {
                        return SlaAdminResult.Fail("Calendar has no versions.");
                    }

                    var now = DateTime.Now;
                    var immutable = context.SlaPolicySnapshots
                        .Any(s => s.CalendarVersionId == latest.Id && s.CompanyId == companyId);

                    if (immutable)
                    {
                        latest.EffectiveTo = now;
                        var next = new SlaCalendarVersion
                        {
                            CalendarId = calendarId,
                            VersionNumber = latest.VersionNumber + 1,
                            EffectiveFrom = now,
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        };
                        context.SlaCalendarVersions.Add(next);
                        context.SaveChanges();

                        CopyHolidaysToVersion(context, latest.Id, next.Id, excludeHolidayId: null);
                        foreach (var window in provisional.Hours)
                        {
                            context.SlaBusinessHours.Add(new SlaBusinessHours
                            {
                                CalendarVersionId = next.Id,
                                DayOfWeek = window.DayOfWeek,
                                OpenTime = window.OpenTime,
                                CloseTime = window.CloseTime
                            });
                        }

                        calendar.ModifiedOn = now;
                        calendar.ModifiedByCode = actorCode;
                        context.SaveChanges();
                        transaction.Commit();
                        return SlaAdminResult.Ok(
                            next.Id,
                            "Working hours saved as calendar version " + next.VersionNumber
                            + " (prior version kept for existing ticket clocks).");
                    }

                    // Flush deletes before inserts so UX_MST_SlaBusinessHours_Ver_Day_Window
                    // is not violated when EF6 would otherwise insert first on double-save.
                    var existingHours = context.SlaBusinessHours
                        .Where(h => h.CalendarVersionId == latest.Id)
                        .ToList();
                    context.SlaBusinessHours.RemoveRange(existingHours);
                    context.SaveChanges();
                    foreach (var window in provisional.Hours)
                    {
                        context.SlaBusinessHours.Add(new SlaBusinessHours
                        {
                            CalendarVersionId = latest.Id,
                            DayOfWeek = window.DayOfWeek,
                            OpenTime = window.OpenTime,
                            CloseTime = window.CloseTime
                        });
                    }

                    calendar.ModifiedOn = now;
                    calendar.ModifiedByCode = actorCode;
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(
                        latest.Id,
                        "Working hours saved on calendar version " + latest.VersionNumber + ".");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public List<SlaHolidayListItemDto> ListHolidays(int companyId, int calendarId)
        {
            if (companyId <= 0 || calendarId <= 0)
            {
                return new List<SlaHolidayListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                if (!context.SlaCalendars.AsNoTracking()
                    .Any(c => c.Id == calendarId && c.CompanyId == companyId))
                {
                    return new List<SlaHolidayListItemDto>();
                }

                var versionId = context.SlaCalendarVersions
                    .AsNoTracking()
                    .Where(v => v.CalendarId == calendarId)
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => (int?)v.Id)
                    .FirstOrDefault();
                if (!versionId.HasValue)
                {
                    return new List<SlaHolidayListItemDto>();
                }

                return context.SlaCalendarHolidays
                    .AsNoTracking()
                    .Where(h => h.CalendarVersionId == versionId.Value)
                    .OrderBy(h => h.HolidayDate)
                    .Select(h => new SlaHolidayListItemDto
                    {
                        Id = h.Id,
                        CalendarVersionId = h.CalendarVersionId,
                        HolidayDate = h.HolidayDate,
                        Name = h.Name
                    })
                    .ToList();
            }
        }

        public SlaAdminResult AddHoliday(
            int companyId,
            int calendarId,
            DateTime holidayDate,
            string name,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            name = (name ?? string.Empty).Trim();
            if (name.Length > 100)
            {
                return SlaAdminResult.Fail("Holiday name must be 100 characters or fewer.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    var calendar = context.SlaCalendars
                        .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                    if (calendar == null)
                    {
                        return SlaAdminResult.Fail("Calendar not found for this company.");
                    }

                    SlaCalendarConcurrency.LockCalendarVersionRange(context, calendarId);

                    var latest = context.SlaCalendarVersions
                        .Where(v => v.CalendarId == calendarId)
                        .OrderByDescending(v => v.VersionNumber)
                        .FirstOrDefault();
                    if (latest == null)
                    {
                        return SlaAdminResult.Fail("Calendar has no versions.");
                    }

                    var day = holidayDate.Date;
                    if (context.SlaCalendarHolidays.AsNoTracking()
                        .Any(h => h.CalendarVersionId == latest.Id && h.HolidayDate == day))
                    {
                        return SlaAdminResult.Fail("That holiday date is already on this calendar version.");
                    }

                    var now = DateTime.Now;
                    var immutable = context.SlaPolicySnapshots
                        .Any(s => s.CalendarVersionId == latest.Id && s.CompanyId == companyId);

                    if (immutable)
                    {
                        latest.EffectiveTo = now;
                        var next = new SlaCalendarVersion
                        {
                            CalendarId = calendarId,
                            VersionNumber = latest.VersionNumber + 1,
                            EffectiveFrom = now,
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        };
                        context.SlaCalendarVersions.Add(next);
                        context.SaveChanges();

                        CopyBusinessHoursToVersion(context, latest.Id, next.Id);
                        CopyHolidaysToVersion(context, latest.Id, next.Id, excludeHolidayId: null);

                        context.SlaCalendarHolidays.Add(new SlaCalendarHoliday
                        {
                            CalendarVersionId = next.Id,
                            HolidayDate = day,
                            Name = string.IsNullOrEmpty(name) ? null : name
                        });
                        calendar.ModifiedOn = now;
                        calendar.ModifiedByCode = actorCode;
                        context.SaveChanges();
                        transaction.Commit();
                        return SlaAdminResult.Ok(
                            next.Id,
                            "Holiday saved on new calendar version " + next.VersionNumber + ".");
                    }

                    context.SlaCalendarHolidays.Add(new SlaCalendarHoliday
                    {
                        CalendarVersionId = latest.Id,
                        HolidayDate = day,
                        Name = string.IsNullOrEmpty(name) ? null : name
                    });
                    calendar.ModifiedOn = now;
                    calendar.ModifiedByCode = actorCode;
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(latest.Id, "Holiday saved.");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        public SlaAdminResult RemoveHoliday(int companyId, int calendarId, int holidayId, string actorCode)
        {
            if (companyId <= 0)
            {
                return SlaAdminResult.Fail("Company is required.");
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction(IsolationLevel.ReadCommitted))
            {
                try
                {
                    var calendar = context.SlaCalendars
                        .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                    if (calendar == null)
                    {
                        return SlaAdminResult.Fail("Calendar not found for this company.");
                    }

                    SlaCalendarConcurrency.LockCalendarVersionRange(context, calendarId);

                    var latest = context.SlaCalendarVersions
                        .Where(v => v.CalendarId == calendarId)
                        .OrderByDescending(v => v.VersionNumber)
                        .FirstOrDefault();
                    if (latest == null)
                    {
                        return SlaAdminResult.Fail("Calendar has no versions.");
                    }

                    var holiday = context.SlaCalendarHolidays
                        .FirstOrDefault(h => h.Id == holidayId && h.CalendarVersionId == latest.Id);
                    if (holiday == null)
                    {
                        return SlaAdminResult.Fail("Holiday not found on the latest calendar version.");
                    }

                    var now = DateTime.Now;
                    var immutable = context.SlaPolicySnapshots
                        .Any(s => s.CalendarVersionId == latest.Id && s.CompanyId == companyId);

                    if (immutable)
                    {
                        latest.EffectiveTo = now;
                        var next = new SlaCalendarVersion
                        {
                            CalendarId = calendarId,
                            VersionNumber = latest.VersionNumber + 1,
                            EffectiveFrom = now,
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        };
                        context.SlaCalendarVersions.Add(next);
                        context.SaveChanges();

                        CopyBusinessHoursToVersion(context, latest.Id, next.Id);
                        CopyHolidaysToVersion(context, latest.Id, next.Id, holidayId);

                        calendar.ModifiedOn = now;
                        calendar.ModifiedByCode = actorCode;
                        context.SaveChanges();
                        transaction.Commit();
                        return SlaAdminResult.Ok(
                            next.Id,
                            "Holiday removed on new calendar version " + next.VersionNumber + ".");
                    }

                    context.SlaCalendarHolidays.Remove(holiday);
                    calendar.ModifiedOn = now;
                    calendar.ModifiedByCode = actorCode;
                    context.SaveChanges();
                    transaction.Commit();
                    return SlaAdminResult.Ok(holidayId, "Holiday removed.");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        /// <summary>
        /// Admin gate aligned with runtime ResolvePolicyId: compatible filters at
        /// the same specificity across different policies are rejected.
        /// </summary>
        public static bool ValidateNoAmbiguity(ItsmDbContext context, int companyId, out string error)
        {
            error = SlaPolicyRules.DetectAdminAmbiguity(LoadActiveApplicabilityRows(context, companyId));
            return error == null;
        }

        private static List<SlaApplicabilityRow> LoadActiveApplicabilityRows(
            ItsmDbContext context,
            int companyId)
        {
            return context.SlaApplicabilities
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId && a.IsActive && a.Policy.IsActive)
                .Select(a => new
                {
                    a.Id,
                    a.PolicyId,
                    a.BranchId,
                    a.RequestTypeId,
                    a.PriorityId,
                    a.CategoryId,
                    a.SubCategoryId,
                    a.ItemId,
                    a.SupportGroupId,
                    a.Policy.EffectiveFrom,
                    a.Policy.EffectiveTo
                })
                .ToList()
                .Select(a => new SlaApplicabilityRow
                {
                    Id = a.Id,
                    PolicyId = a.PolicyId,
                    BranchId = a.BranchId,
                    RequestTypeId = a.RequestTypeId,
                    PriorityId = a.PriorityId,
                    CategoryId = a.CategoryId,
                    SubCategoryId = a.SubCategoryId,
                    ItemId = a.ItemId,
                    SupportGroupId = a.SupportGroupId,
                    IsActive = true,
                    PolicyEffectiveFrom = a.EffectiveFrom,
                    PolicyEffectiveTo = a.EffectiveTo
                })
                .ToList();
        }

        private static void CopyBusinessHoursToVersion(
            ItsmDbContext context,
            int sourceVersionId,
            int targetVersionId)
        {
            foreach (var hour in context.SlaBusinessHours
                .AsNoTracking()
                .Where(h => h.CalendarVersionId == sourceVersionId)
                .ToList())
            {
                context.SlaBusinessHours.Add(new SlaBusinessHours
                {
                    CalendarVersionId = targetVersionId,
                    DayOfWeek = hour.DayOfWeek,
                    OpenTime = hour.OpenTime,
                    CloseTime = hour.CloseTime
                });
            }
        }

        private static void CopyHolidaysToVersion(
            ItsmDbContext context,
            int sourceVersionId,
            int targetVersionId,
            int? excludeHolidayId)
        {
            var query = context.SlaCalendarHolidays
                .AsNoTracking()
                .Where(h => h.CalendarVersionId == sourceVersionId);
            if (excludeHolidayId.HasValue)
            {
                var excluded = excludeHolidayId.Value;
                query = query.Where(h => h.Id != excluded);
            }

            foreach (var holiday in query.ToList())
            {
                context.SlaCalendarHolidays.Add(new SlaCalendarHoliday
                {
                    CalendarVersionId = targetVersionId,
                    HolidayDate = holiday.HolidayDate,
                    Name = holiday.Name
                });
            }
        }

        private static void AppendApplicabilityPart(
            List<string> parts,
            string label,
            int? id,
            IDictionary<int, string> names,
            out string resolvedName)
        {
            resolvedName = null;
            if (!id.HasValue)
            {
                return;
            }

            if (names != null && names.TryGetValue(id.Value, out resolvedName)
                && !string.IsNullOrWhiteSpace(resolvedName))
            {
                parts.Add(label + "=" + resolvedName);
                return;
            }

            parts.Add(label + "Id=" + id.Value + " (missing)");
        }

        private static bool ValidateApplicabilityDimensions(
            ItsmDbContext context,
            int companyId,
            int? branchId,
            int? requestTypeId,
            int? priorityId,
            int? categoryId,
            int? subCategoryId,
            int? itemId,
            int? supportGroupId,
            out string error)
        {
            error = null;
            if (branchId.HasValue
                && !context.Branches.AsNoTracking().Any(b => b.Id == branchId.Value))
            {
                error = "Branch was not found.";
                return false;
            }

            if (branchId.HasValue
                && !ServiceBranchData.LoadEnrolledBranchIds(context, companyId).Contains(branchId.Value))
            {
                error = "Branch is not enrolled and active for your company.";
                return false;
            }

            if (requestTypeId.HasValue
                && !context.RequestTypes.AsNoTracking()
                    .Any(r => r.Id == requestTypeId.Value && r.IsActive))
            {
                error = "Request type was not found or is inactive.";
                return false;
            }

            if (priorityId.HasValue
                && !context.Priorities.AsNoTracking()
                    .Any(p => p.Id == priorityId.Value && p.IsActive))
            {
                error = "Priority was not found or is inactive.";
                return false;
            }

            if (categoryId.HasValue
                && !context.Categories.AsNoTracking()
                    .Any(c => c.Id == categoryId.Value && c.IsActive))
            {
                error = "Category was not found or is inactive.";
                return false;
            }

            if (subCategoryId.HasValue)
            {
                var sub = context.SubCategories.AsNoTracking()
                    .Where(s => s.Id == subCategoryId.Value && s.IsActive)
                    .Select(s => new { s.Id, s.CategoryId })
                    .FirstOrDefault();
                if (sub == null)
                {
                    error = "Sub-category was not found or is inactive.";
                    return false;
                }

                if (categoryId.HasValue && categoryId.Value != sub.CategoryId)
                {
                    error = "Sub-category does not belong to the selected category.";
                    return false;
                }
            }

            if (itemId.HasValue)
            {
                error = "Item-level applicability is not exposed in this admin page.";
                return false;
            }

            if (supportGroupId.HasValue
                && !context.SupportGroups.AsNoTracking()
                    .Any(g => g.Id == supportGroupId.Value
                        && g.CompanyId == companyId
                        && g.IsActive))
            {
                error = "Support group was not found for this company.";
                return false;
            }

            return true;
        }

        private static string DayName(byte dayOfWeek)
        {
            if (dayOfWeek > 6)
            {
                return "Day " + dayOfWeek;
            }

            return ((DayOfWeek)dayOfWeek).ToString();
        }

        private static string FormatTime(TimeSpan value)
        {
            return value.Hours.ToString("00") + ":" + value.Minutes.ToString("00");
        }

        private sealed class SlaHolidayCopy
        {
            public DateTime HolidayDate { get; set; }

            public string Name { get; set; }
        }

        private static List<SlaHoursWindow> DefaultWeekdayHours()
        {
            var hours = new List<SlaHoursWindow>();
            for (byte dow = 1; dow <= 5; dow++)
            {
                hours.Add(new SlaHoursWindow
                {
                    DayOfWeek = dow,
                    OpenTime = TimeSpan.FromHours(9),
                    CloseTime = TimeSpan.FromHours(18)
                });
            }

            return hours;
        }

        private void LoadCalendarSeed(
            int companyId,
            int? branchId,
            string requestedTimeZone,
            out List<SlaHoursWindow> hours,
            out List<SlaHolidayCopy> holidays,
            out string timeZoneId)
        {
            hours = DefaultWeekdayHours();
            holidays = new List<SlaHolidayCopy>();
            timeZoneId = requestedTimeZone;
            if (!branchId.HasValue)
            {
                return;
            }

            using (var context = new ItsmDbContext())
            {
                var calendars = context.SlaCalendars
                    .AsNoTracking()
                    .Where(c => c.CompanyId == companyId && c.IsActive)
                    .Select(c => new { c.Id, c.Name, c.TimeZoneId })
                    .ToList();
                var branchMap = SlaCalendarBranchAccess.LoadBranchIds(context, companyId);
                var source = calendars
                    .Where(c =>
                    {
                        int? calendarBranchId;
                        return !branchMap.TryGetValue(c.Id, out calendarBranchId)
                            || !calendarBranchId.HasValue;
                    })
                    .OrderBy(c => c.Name == GenericCalendarName ? 0 : 1)
                    .ThenBy(c => c.Id)
                    .FirstOrDefault();
                if (source == null)
                {
                    return;
                }

                var version = context.SlaCalendarVersions
                    .AsNoTracking()
                    .Where(v => v.CalendarId == source.Id)
                    .OrderByDescending(v => v.VersionNumber)
                    .Select(v => v.Id)
                    .FirstOrDefault();
                if (version <= 0)
                {
                    return;
                }

                var copiedHours = context.SlaBusinessHours
                    .AsNoTracking()
                    .Where(h => h.CalendarVersionId == version)
                    .Select(h => new { h.DayOfWeek, h.OpenTime, h.CloseTime })
                    .ToList()
                    .Select(h => new SlaHoursWindow
                    {
                        DayOfWeek = h.DayOfWeek,
                        OpenTime = h.OpenTime,
                        CloseTime = h.CloseTime
                    })
                    .ToList();
                if (copiedHours.Count > 0)
                {
                    hours = copiedHours;
                    timeZoneId = source.TimeZoneId;
                }

                holidays = context.SlaCalendarHolidays
                    .AsNoTracking()
                    .Where(h => h.CalendarVersionId == version)
                    .Select(h => new { h.HolidayDate, h.Name })
                    .ToList()
                    .Select(h => new SlaHolidayCopy
                    {
                        HolidayDate = h.HolidayDate,
                        Name = h.Name
                    })
                    .ToList();
            }
        }
    }
}
