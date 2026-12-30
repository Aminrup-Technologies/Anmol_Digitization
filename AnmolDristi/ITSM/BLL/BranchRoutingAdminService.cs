// ========================================================================
// When: 2026-12-21
// What: Branch routing layer administration and lookups:
//       - ServiceBranchLookupService: the company's enrolled branches for
//         Create Ticket, Routing Dry Run and the mapping scope selectors.
//       - CompanyBranchAdminService: enrol / deactivate MST_Branch rows for
//         the company (itsm.MST_CompanyBranch).
//       - RoutingPolicyAdminService: the routing order per request type and
//         the request type × Parent Category applicability flags.
// Why:  docs/itsm_branch_routing_layer_design.md §3.1, §3.3, §4.3–§4.5
//       (O-1, O-4 option B). dbo.MST_Branch is read only. A saved order is
//       replaced as a whole in one transaction and must pass
//       RoutingPolicyRules.Validate. Every write is scoped to the caller's
//       company. No System.Web. C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Globalization;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class BranchRoutingAdminResult
    {
        public bool Success { get; private set; }

        public string Error { get; private set; }

        public string Message { get; private set; }

        public static BranchRoutingAdminResult Ok()
        {
            return new BranchRoutingAdminResult { Success = true };
        }

        public static BranchRoutingAdminResult Ok(string message)
        {
            return new BranchRoutingAdminResult { Success = true, Message = message };
        }

        public static BranchRoutingAdminResult Fail(string error)
        {
            return new BranchRoutingAdminResult { Success = false, Error = error };
        }
    }

    public sealed class ServiceBranchOptionDto
    {
        /// <summary>MST_Branch.Id.</summary>
        public int BranchId { get; set; }

        public string Name { get; set; }
    }

    /// <summary>What Create Ticket offers the requester (design §3.1, O-8).</summary>
    public sealed class ServiceBranchCreateOptions
    {
        public ServiceBranchCreateOptions()
        {
            Branches = new List<ServiceBranchOptionDto>();
        }

        /// <summary>False when the company has no enrolled branch: no dropdown.</summary>
        public bool Offered { get; set; }

        public List<ServiceBranchOptionDto> Branches { get; private set; }

        /// <summary>The home branch when it is enrolled; otherwise null.</summary>
        public int? DefaultBranchId { get; set; }
    }

    public sealed class ServiceBranchLookupService
    {
        /// <summary>Active enrolled branches of the company, by name.</summary>
        public List<ServiceBranchOptionDto> ListEnrolled(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<ServiceBranchOptionDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return ListEnrolled(context, companyId);
            }
        }

        internal static List<ServiceBranchOptionDto> ListEnrolled(ItsmDbContext context, int companyId)
        {
            return (from cb in context.CompanyBranches.AsNoTracking()
                    where cb.CompanyId == companyId && cb.IsActive
                    join b in context.Branches.AsNoTracking() on cb.BranchId equals b.Id
                    select new { b.Id, b.Branch_Description })
                .ToList()
                .Select(b => new ServiceBranchOptionDto
                {
                    BranchId = b.Id,
                    Name = BranchName(b.Branch_Description, b.Id)
                })
                .GroupBy(b => b.BranchId)
                .Select(g => g.First())
                .OrderBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Dropdown content and pre-selection for the requester.</summary>
        public ServiceBranchCreateOptions GetCreateOptions(string requesterCode)
        {
            var options = new ServiceBranchCreateOptions();
            var companyId = ItsmTenantContext.ResolveCompanyId(requesterCode);
            if (companyId <= 0)
            {
                return options;
            }

            using (var context = new ItsmDbContext())
            {
                options.Branches.AddRange(ListEnrolled(context, companyId));
                options.Offered = options.Branches.Count > 0;
                if (options.Offered)
                {
                    options.DefaultBranchId = ServiceBranchRules.DefaultServiceBranch(
                        ServiceBranchData.ResolveHomeBranchId(context, requesterCode),
                        options.Branches.Select(b => b.BranchId));
                }
            }

            return options;
        }

        internal static string BranchName(string description, int branchId)
        {
            return string.IsNullOrWhiteSpace(description)
                ? "Branch " + branchId.ToString(CultureInfo.InvariantCulture)
                : description.Trim();
        }
    }

    public sealed class CompanyBranchRowDto
    {
        /// <summary>MST_Branch.Id.</summary>
        public int BranchId { get; set; }

        /// <summary>MST_Branch.Branch_ID (legacy key on MST_UserMaster).</summary>
        public int BranchCode { get; set; }

        public string BranchName { get; set; }

        /// <summary>Active employees of the company based in this branch.</summary>
        public int ActiveEmployees { get; set; }

        public bool IsEnrolled { get; set; }

        /// <summary>A row exists but is deactivated.</summary>
        public bool IsDeactivated { get; set; }

        public string Status
        {
            get { return IsEnrolled ? "Enrolled" : (IsDeactivated ? "Deactivated" : "Not enrolled"); }
        }
    }

    /// <summary>itsm.MST_CompanyBranch maintenance (decision O-1).</summary>
    public sealed class CompanyBranchAdminService
    {
        /// <summary>
        /// Every MST_Branch row with the company's enrolment and its active
        /// employee count: enrolled first, then by employees, then by name.
        /// </summary>
        public List<CompanyBranchRowDto> ListBranches(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<CompanyBranchRowDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var enrolments = context.CompanyBranches.AsNoTracking()
                    .Where(cb => cb.CompanyId == companyId)
                    .Select(cb => new { cb.BranchId, cb.IsActive })
                    .ToList();
                var employees = context.UserMasters.AsNoTracking()
                    .Where(u => u.CompanyId == companyId && u.EmployeeStatus == "Active")
                    .GroupBy(u => u.BranchId)
                    .Select(g => new { LegacyBranchId = g.Key, Count = g.Count() })
                    .ToList()
                    .ToDictionary(x => x.LegacyBranchId, x => x.Count);
                var branches = context.Branches.AsNoTracking()
                    .Select(b => new { b.Id, b.Branch_ID, b.Branch_Description })
                    .ToList();

                return branches
                    .Select(b =>
                    {
                        int count;
                        var enrolment = enrolments.FirstOrDefault(e => e.BranchId == b.Id);
                        return new CompanyBranchRowDto
                        {
                            BranchId = b.Id,
                            BranchCode = b.Branch_ID,
                            BranchName = ServiceBranchLookupService.BranchName(b.Branch_Description, b.Id),
                            ActiveEmployees = employees.TryGetValue(b.Branch_ID, out count) ? count : 0,
                            IsEnrolled = enrolment != null && enrolment.IsActive,
                            IsDeactivated = enrolment != null && !enrolment.IsActive
                        };
                    })
                    .OrderByDescending(r => r.IsEnrolled)
                    .ThenByDescending(r => r.ActiveEmployees)
                    .ThenBy(r => r.BranchName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
        }

        public BranchRoutingAdminResult Enrol(int companyId, int branchId, string actorCode)
        {
            if (companyId <= 0 || branchId <= 0)
            {
                return BranchRoutingAdminResult.Fail("Company and branch are required.");
            }

            using (var context = new ItsmDbContext())
            {
                if (!context.Branches.AsNoTracking().Any(b => b.Id == branchId))
                {
                    return BranchRoutingAdminResult.Fail("That branch was not found.");
                }

                var now = DateTime.Now;
                var row = context.CompanyBranches
                    .FirstOrDefault(cb => cb.CompanyId == companyId && cb.BranchId == branchId);
                if (row == null)
                {
                    context.CompanyBranches.Add(new CompanyBranch
                    {
                        CompanyId = companyId,
                        BranchId = branchId,
                        IsActive = true,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    });
                }
                else if (row.IsActive)
                {
                    return EnrolWithCalendar(companyId, branchId, actorCode);
                }
                else
                {
                    row.IsActive = true;
                    row.ModifiedOn = now;
                    row.ModifiedByCode = actorCode;
                }

                try
                {
                    context.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return BranchRoutingAdminResult.Fail(
                        "The branch could not be enrolled because it was changed at the same time. Refresh and try again.");
                }

                return EnrolWithCalendar(companyId, branchId, actorCode);
            }
        }

        private static BranchRoutingAdminResult EnrolWithCalendar(
            int companyId,
            int branchId,
            string actorCode)
        {
            var calendar = new SlaPolicyAdminService().EnsureBranchCalendar(
                companyId, branchId, actorCode);
            if (!calendar.Success)
            {
                return BranchRoutingAdminResult.Ok(
                    "Branch enrolled. The SLA calendar still needs to be created on SLA Configuration: "
                    + calendar.Error);
            }

            if (!string.IsNullOrEmpty(calendar.Message)
                && calendar.Message.IndexOf("not installed", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return BranchRoutingAdminResult.Ok("Branch enrolled.");
            }

            return BranchRoutingAdminResult.Ok(
                "Branch enrolled. Its SLA calendar is ready; working hours can be changed on SLA Configuration.");
        }

        /// <summary>
        /// Hides the branch from new tickets and new mappings. Existing
        /// tickets and mappings are not changed (design §4.4).
        /// </summary>
        public BranchRoutingAdminResult Deactivate(int companyId, int branchId, string actorCode)
        {
            if (companyId <= 0 || branchId <= 0)
            {
                return BranchRoutingAdminResult.Fail("Company and branch are required.");
            }

            using (var context = new ItsmDbContext())
            {
                var row = context.CompanyBranches
                    .FirstOrDefault(cb => cb.CompanyId == companyId && cb.BranchId == branchId);
                if (row == null || !row.IsActive)
                {
                    return BranchRoutingAdminResult.Fail("That branch is not enrolled for your company.");
                }

                row.IsActive = false;
                row.ModifiedOn = DateTime.Now;
                row.ModifiedByCode = actorCode;
                context.SaveChanges();
                return BranchRoutingAdminResult.Ok();
            }
        }
    }

    public sealed class RoutingPolicyRequestTypeDto
    {
        public int Id { get; set; }

        public string Text { get; set; }
    }

    public sealed class RoutingPolicyStepDto
    {
        public int StepOrder { get; set; }

        public string Kind { get; set; }

        public string Scope { get; set; }

        public string Level { get; set; }

        public bool IsActive { get; set; }

        public string KindText
        {
            get { return Kind == RoutingPolicyRules.KindAgent ? "Support agent" : "Support group"; }
        }

        public string ScopeText
        {
            get { return Scope == RoutingPolicyRules.ScopeBranch ? "Service branch" : "Company-wide"; }
        }

        public string LevelText
        {
            get
            {
                if (Level == RoutingPolicyRules.LevelSubCategory)
                {
                    return SupportGroupRules.LevelItem;
                }

                return Level == RoutingPolicyRules.LevelCategory
                    ? SupportGroupRules.LevelCategory
                    : SupportGroupRules.LevelParent;
            }
        }
    }

    public sealed class RoutingPolicyView
    {
        public RoutingPolicyView()
        {
            Steps = new List<RoutingPolicyStepDto>();
        }

        /// <summary>The list shown: the saved list, or the one that applies now.</summary>
        public List<RoutingPolicyStepDto> Steps { get; private set; }

        /// <summary>True when this scope has its own saved list.</summary>
        public bool IsSaved { get; set; }

        /// <summary>Which list applies to tickets of this scope today.</summary>
        public string EffectiveSource { get; set; }

        /// <summary>A saved list exists but fails validation and is passed over.</summary>
        public bool SavedListInvalid { get; set; }
    }

    public sealed class ApplicabilityRowDto
    {
        public ApplicabilityRowDto()
        {
            ByRequestType = new Dictionary<int, bool?>();
        }

        /// <summary>Parent Category (MST_Category.Id).</summary>
        public int CategoryId { get; set; }

        public string CategoryName { get; set; }

        /// <summary>All-types flag: null = no row (applies).</summary>
        public bool? AllTypes { get; set; }

        /// <summary>Request-type flags: null = no row (inherits All types).</summary>
        public Dictionary<int, bool?> ByRequestType { get; private set; }
    }

    public sealed class ApplicabilitySetting
    {
        /// <summary>Null = all request types.</summary>
        public int? RequestTypeId { get; set; }

        public int CategoryId { get; set; }

        /// <summary>Null removes the row (no flag: applies or inherits).</summary>
        public bool? BranchRoutingApplies { get; set; }
    }

    /// <summary>Routing Policy page BLL (design §3.3, §4.3, §4.5).</summary>
    public sealed class RoutingPolicyAdminService
    {
        public List<RoutingPolicyRequestTypeDto> ListRequestTypes()
        {
            using (var context = new ItsmDbContext())
            {
                return context.RequestTypes.AsNoTracking()
                    .OrderBy(r => r.Code)
                    .Select(r => new { r.Id, r.Code, r.Name, r.IsActive })
                    .ToList()
                    .Select(r => new RoutingPolicyRequestTypeDto
                    {
                        Id = r.Id,
                        Text = r.Code + " - " + r.Name + (r.IsActive ? string.Empty : " (inactive)")
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// The list for "All types" (null) or one request type: its saved list
        /// when valid, otherwise the list that applies to it today.
        /// </summary>
        public RoutingPolicyView GetPolicy(int companyId, int? requestTypeId)
        {
            var view = new RoutingPolicyView();
            var configuration = new CompanyRoutingConfiguration { CompanyId = companyId };
            if (companyId > 0)
            {
                using (var context = new ItsmDbContext())
                {
                    configuration = DispatchService.LoadRoutingConfiguration(context, companyId);
                }
            }

            var own = configuration.PolicyRows
                .Where(r => r.RequestTypeId == requestTypeId)
                .ToList();
            view.IsSaved = own.Count > 0 && RoutingPolicyRules.Validate(own) == null;
            view.SavedListInvalid = own.Count > 0 && !view.IsSaved;

            List<RoutingPolicyStepRow> steps;
            string source;
            if (requestTypeId.HasValue)
            {
                steps = RoutingPolicyRules.ResolvePolicy(companyId, requestTypeId, configuration.PolicyRows, out source);
            }
            else
            {
                // "All types" ignores request-type lists.
                steps = RoutingPolicyRules.ResolvePolicy(
                    companyId,
                    null,
                    configuration.PolicyRows.Where(r => !r.RequestTypeId.HasValue),
                    out source);
            }

            view.EffectiveSource = source;
            view.Steps.AddRange(ToDtos(steps));
            return view;
        }

        public static List<RoutingPolicyStepDto> DefaultStepDtos()
        {
            return ToDtos(RoutingPolicyRules.DefaultSteps());
        }

        /// <summary>
        /// Replaces the saved list for the scope in one transaction. The list
        /// must pass <see cref="RoutingPolicyRules.Validate"/>.
        /// </summary>
        public BranchRoutingAdminResult SavePolicy(
            int companyId,
            int? requestTypeId,
            IList<RoutingPolicyStepDto> steps,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return BranchRoutingAdminResult.Fail("Your user has no CompanyId; the routing policy cannot be saved.");
            }

            var rows = (steps ?? new List<RoutingPolicyStepDto>())
                .Select(s => new RoutingPolicyStepRow
                {
                    CompanyId = companyId,
                    RequestTypeId = requestTypeId,
                    StepOrder = s.StepOrder,
                    Kind = s.Kind,
                    Scope = s.Scope,
                    Level = s.Level,
                    IsActive = s.IsActive
                })
                .ToList();
            var error = RoutingPolicyRules.Validate(rows);
            if (error != null)
            {
                return BranchRoutingAdminResult.Fail(error);
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                if (requestTypeId.HasValue)
                {
                    var typeId = requestTypeId.Value;
                    if (!context.RequestTypes.AsNoTracking().Any(r => r.Id == typeId))
                    {
                        return BranchRoutingAdminResult.Fail("That request type was not found.");
                    }
                }

                var existing = context.RoutingPolicySteps
                    .Where(s => s.CompanyId == companyId && s.RequestTypeId == requestTypeId)
                    .ToList();
                context.RoutingPolicySteps.RemoveRange(existing);
                context.SaveChanges();

                var now = DateTime.Now;
                foreach (var row in rows)
                {
                    context.RoutingPolicySteps.Add(new RoutingPolicyStep
                    {
                        CompanyId = companyId,
                        RequestTypeId = requestTypeId,
                        StepOrder = row.StepOrder,
                        Kind = row.Kind,
                        Scope = row.Scope,
                        Level = row.Level,
                        IsActive = row.IsActive,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    });
                }

                try
                {
                    context.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return BranchRoutingAdminResult.Fail(
                        "The routing order could not be saved because it was changed at the same time. Refresh and try again.");
                }

                transaction.Commit();
                return BranchRoutingAdminResult.Ok();
            }
        }

        /// <summary>
        /// Removes the saved list for the scope: a request type then uses the
        /// "All types" list, and "All types" uses the built-in default.
        /// </summary>
        public BranchRoutingAdminResult DeletePolicy(int companyId, int? requestTypeId)
        {
            if (companyId <= 0)
            {
                return BranchRoutingAdminResult.Fail("Your user has no CompanyId; the routing policy cannot be changed.");
            }

            using (var context = new ItsmDbContext())
            {
                var existing = context.RoutingPolicySteps
                    .Where(s => s.CompanyId == companyId && s.RequestTypeId == requestTypeId)
                    .ToList();
                if (existing.Count == 0)
                {
                    return BranchRoutingAdminResult.Fail("There is no saved list to remove.");
                }

                context.RoutingPolicySteps.RemoveRange(existing);
                context.SaveChanges();
                return BranchRoutingAdminResult.Ok();
            }
        }

        /// <summary>One row per active Parent Category with its saved flags.</summary>
        public List<ApplicabilityRowDto> GetApplicability(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<ApplicabilityRowDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var flags = context.BranchRoutingApplicabilities.AsNoTracking()
                    .Where(a => a.CompanyId == companyId)
                    .Select(a => new { a.RequestTypeId, a.CategoryId, a.BranchRoutingApplies })
                    .ToList();
                var parents = context.Categories.AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.SortOrder)
                    .ThenBy(c => c.Id)
                    .Select(c => new { c.Id, c.Name })
                    .ToList();

                var rows = new List<ApplicabilityRowDto>();
                foreach (var parent in parents)
                {
                    var row = new ApplicabilityRowDto { CategoryId = parent.Id, CategoryName = parent.Name };
                    foreach (var flag in flags.Where(f => f.CategoryId == parent.Id))
                    {
                        if (flag.RequestTypeId.HasValue)
                        {
                            row.ByRequestType[flag.RequestTypeId.Value] = flag.BranchRoutingApplies;
                        }
                        else
                        {
                            row.AllTypes = flag.BranchRoutingApplies;
                        }
                    }

                    rows.Add(row);
                }

                return rows;
            }
        }

        /// <summary>
        /// Writes the grid in one transaction: a value upserts the flag row,
        /// null removes it.
        /// </summary>
        public BranchRoutingAdminResult SaveApplicability(
            int companyId,
            IList<ApplicabilitySetting> settings,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return BranchRoutingAdminResult.Fail("Your user has no CompanyId; applicability cannot be saved.");
            }

            var list = (settings ?? new List<ApplicabilitySetting>()).Where(s => s != null).ToList();
            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                var parentIds = context.Categories.AsNoTracking().Select(c => c.Id).ToList();
                var typeIds = context.RequestTypes.AsNoTracking().Select(r => r.Id).ToList();
                if (list.Any(s => !parentIds.Contains(s.CategoryId)
                    || (s.RequestTypeId.HasValue && !typeIds.Contains(s.RequestTypeId.Value))))
                {
                    return BranchRoutingAdminResult.Fail("A Parent Category or request type in the grid was not found.");
                }

                var existing = context.BranchRoutingApplicabilities
                    .Where(a => a.CompanyId == companyId)
                    .ToList();
                var now = DateTime.Now;
                foreach (var setting in list)
                {
                    var row = existing.FirstOrDefault(a =>
                        a.CategoryId == setting.CategoryId && a.RequestTypeId == setting.RequestTypeId);
                    if (!setting.BranchRoutingApplies.HasValue)
                    {
                        if (row != null)
                        {
                            context.BranchRoutingApplicabilities.Remove(row);
                        }

                        continue;
                    }

                    if (row == null)
                    {
                        context.BranchRoutingApplicabilities.Add(new BranchRoutingApplicability
                        {
                            CompanyId = companyId,
                            RequestTypeId = setting.RequestTypeId,
                            CategoryId = setting.CategoryId,
                            BranchRoutingApplies = setting.BranchRoutingApplies.Value,
                            CreatedOn = now,
                            CreatedByCode = actorCode
                        });
                    }
                    else if (row.BranchRoutingApplies != setting.BranchRoutingApplies.Value)
                    {
                        row.BranchRoutingApplies = setting.BranchRoutingApplies.Value;
                        row.ModifiedOn = now;
                        row.ModifiedByCode = actorCode;
                    }
                }

                try
                {
                    context.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return BranchRoutingAdminResult.Fail(
                        "Applicability could not be saved because it was changed at the same time. Refresh and try again.");
                }

                transaction.Commit();
                return BranchRoutingAdminResult.Ok();
            }
        }

        private static List<RoutingPolicyStepDto> ToDtos(IEnumerable<RoutingPolicyStepRow> steps)
        {
            return steps
                .OrderBy(s => s.StepOrder)
                .Select(s => new RoutingPolicyStepDto
                {
                    StepOrder = s.StepOrder,
                    Kind = s.Kind,
                    Scope = s.Scope,
                    Level = s.Level,
                    IsActive = s.IsActive
                })
                .ToList();
        }
    }
}
