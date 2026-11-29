// ========================================================================
// When: 2026-11-26
// What: R7 SLA calendar/policy admin BLL (company-scoped).
// Why:  ITSM.SlaConfig.Manage UI needs CRUD without inline SQL / System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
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

    public class SlaPolicyAdminService
    {
        public const string GenericCalendarName = "Generic Business Hours";

        public const string GenericPolicyName = "Generic TAT";

        public const int GenericResponseHours = 4;

        public const int GenericResolutionHours = 24;

        public const int GenericWarningPercent = 80;

        public const string GenericPauseStatus = "On Hold";

        public List<SlaCalendarListItemDto> ListCalendars(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<SlaCalendarListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.SlaCalendars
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
            }
        }

        public List<SlaPolicyListItemDto> ListPolicies(int companyId)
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

                return policies;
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

                // Default Mon–Fri 09:00–18:00 (.NET DayOfWeek: 1=Mon … 5=Fri)
                var provisionalHours = new List<SlaHoursWindow>();
                for (byte dow = 1; dow <= 5; dow++)
                {
                    provisionalHours.Add(new SlaHoursWindow
                    {
                        DayOfWeek = dow,
                        OpenTime = TimeSpan.FromHours(9),
                        CloseTime = TimeSpan.FromHours(18)
                    });
                }

                var hoursError = SlaBusinessTimeCalculator.ValidateWorkingCalendar(
                    new SlaCalendarVersionDto
                    {
                        TimeZoneId = timeZoneId,
                        Hours = provisionalHours
                    });
                if (hoursError != null)
                {
                    return SlaAdminResult.Fail(hoursError);
                }

                foreach (var window in provisionalHours)
                {
                    context.SlaBusinessHours.Add(new SlaBusinessHours
                    {
                        CalendarVersionId = version.Id,
                        DayOfWeek = window.DayOfWeek,
                        OpenTime = window.OpenTime,
                        CloseTime = window.CloseTime
                    });
                }

                context.SaveChanges();
                return SlaAdminResult.Ok(calendar.Id);
            }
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
            {
                var calendar = context.SlaCalendars
                    .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId && c.IsActive);
                if (calendar == null)
                {
                    return SlaAdminResult.Fail("Calendar not found for this company.");
                }

                if (!context.SlaCalendarVersions.Any(v => v.CalendarId == calendarId))
                {
                    return SlaAdminResult.Fail("Calendar has no versions.");
                }

                if (context.SlaPolicies.Any(p => p.CompanyId == companyId && p.Name == name))
                {
                    return SlaAdminResult.Fail("A policy with that name already exists.");
                }

                var now = DateTime.Now;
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
                    // New policies start with company-wide applicability; reject
                    // when another company-wide active policy already covers now.
                    return SlaAdminResult.Fail(
                        "An active company-wide policy already covers this effective window.");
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
                // Default company-wide applicability (all wildcards)
                context.SlaApplicabilities.Add(new SlaApplicability
                {
                    PolicyId = policy.Id,
                    CompanyId = companyId,
                    IsActive = true
                });
                context.SaveChanges();

                string ambiguity;
                if (!ValidateNoAmbiguity(context, companyId, out ambiguity))
                {
                    // Roll back the new policy by deactivating applicability + policy
                    policy.IsActive = false;
                    context.SaveChanges();
                    return SlaAdminResult.Fail(ambiguity);
                }

                return SlaAdminResult.Ok(policy.Id);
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
            {
                var policy = context.SlaPolicies
                    .FirstOrDefault(p => p.Id == policyId && p.CompanyId == companyId);
                if (policy == null)
                {
                    return SlaAdminResult.Fail("Policy not found for this company.");
                }

                var calendar = context.SlaCalendars
                    .FirstOrDefault(c => c.Id == calendarId && c.CompanyId == companyId);
                if (calendar == null)
                {
                    return SlaAdminResult.Fail("Calendar not found for this company.");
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

                policy.Name = name;
                policy.CalendarId = calendarId;
                policy.WarningPercent = warningPercent;
                policy.IsActive = isActive;
                policy.ModifiedOn = DateTime.Now;
                policy.ModifiedByCode = actorCode;

                UpsertTarget(context, policyId, SlaMetricDefinition.Response, responseHours);
                UpsertTarget(context, policyId, SlaMetricDefinition.Resolution, resolutionHours);
                context.SaveChanges();
                return SlaAdminResult.Ok(
                    policyId,
                    "Policy saved. New tickets use these targets. Tickets already opened keep their clocks.");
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
            using (var context = new ItsmDbContext())
            {
                var policy = context.SlaPolicies
                    .FirstOrDefault(p => p.Id == policyId && p.CompanyId == companyId);
                if (policy == null)
                {
                    return SlaAdminResult.Fail("Policy not found.");
                }

                context.SlaApplicabilities.Add(new SlaApplicability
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
                });
                context.SaveChanges();

                string ambiguity;
                if (!ValidateNoAmbiguity(context, companyId, out ambiguity))
                {
                    return SlaAdminResult.Fail(ambiguity);
                }

                policy.ModifiedOn = DateTime.Now;
                policy.ModifiedByCode = actorCode;
                context.SaveChanges();
                return SlaAdminResult.Ok(policyId);
            }
        }

        /// <summary>
        /// Admin gate aligned with runtime ResolvePolicyId: compatible filters at
        /// the same specificity across different policies are rejected.
        /// </summary>
        public static bool ValidateNoAmbiguity(ItsmDbContext context, int companyId, out string error)
        {
            error = null;
            var rows = context.SlaApplicabilities
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId && a.IsActive && a.Policy.IsActive)
                .Select(a => new
                {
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
                    PolicyId = a.PolicyId,
                    BranchId = a.BranchId,
                    RequestTypeId = a.RequestTypeId,
                    PriorityId = a.PriorityId,
                    CategoryId = a.CategoryId,
                    SubCategoryId = a.SubCategoryId,
                    ItemId = a.ItemId,
                    SupportGroupId = a.SupportGroupId,
                    IsActive = true
                })
                .ToList();

            error = SlaPolicyRules.DetectAdminAmbiguity(rows);
            return error == null;
        }
    }
}
