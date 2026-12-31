// ========================================================================
// When: 2026-11-26
// What: Read and save itsm.MST_SupportMapping for the signed-in branch.
// Why:  Category configuration already owns this dispatch table. The row
//       is branch plus catalog, or a branch default, and one active agent.
//       CompanyId is the employee's company. The mapping table has none.
//       Dispatch rules stay in DispatchService. Rows are deactivated,
//       not deleted. No ticket, workflow, or audit write.
// When: 2026-12-04
// What: Phase E company-wide rewrite. Mappings are keyed by the actor's
//       CompanyId plus Parent Category / Category / Sub-Category. Branch is
//       not an input: GetForCompany replaces GetForBranch, Add and Save lose
//       the branch arguments, and branch-default rows can no longer be
//       created or edited. The agent must be an Active employee of the same
//       company in any branch. One active mapping per
//       (CompanyId, CategoryId, SubCategoryId, ItemId) node.
// Why:  Owner-confirmed company-wide routing (R-2, R-3). Branch defaults are
//       retired; the company default is a Support Group, not an agent.
//       Language level: C# 5 compatible.
// When: 2026-12-21
// What: Branch routing layer. A mapping is company-wide (BranchId null) or
//       for one enrolled, active service branch. A branch mapping names an
//       agent whose home branch is that branch (O-3), checked on Add and
//       whenever a row is saved active. Duplicate checks compare BranchId as
//       part of the node, matching the company-wide and _Branch unique
//       indexes of ITSM_BranchRoutingLayer_Schema_20261221.sql.
// Why:  docs/itsm_branch_routing_layer_design.md §3.2, §4.2.
// When: 2026-12-31
// What: A branch mapping still requires an agent based in that branch
//       unless a Category Config admin overrides that row with a reason.
//       Override columns are read and written only after they exist.
// Why:  Case-by-case exception to O-3; the default refusal stays.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// One support-agent mapping row for the category configuration grid.
    /// </summary>
    public class SupportMappingRowDto
    {
        public int Id { get; set; }

        public int CompanyId { get; set; }

        public int? CategoryId { get; set; }

        public string CategoryName { get; set; }

        public int? SubCategoryId { get; set; }

        public string SubCategoryName { get; set; }

        public int? ItemId { get; set; }

        public string ItemName { get; set; }

        public string AgentCode { get; set; }

        public string AgentName { get; set; }

        public bool IsActive { get; set; }

        public string Scope { get; set; }

        /// <summary>Service branch (MST_Branch.Id); null = company-wide.</summary>
        public int? BranchId { get; set; }

        /// <summary>"Company-wide" or the branch name.</summary>
        public string BranchName { get; set; }

        /// <summary>
        /// True when this branch mapping may name an agent based elsewhere.
        /// </summary>
        public bool AllowOtherHomeBranch { get; set; }

        public string OtherHomeBranchReason { get; set; }

        public int? CategorySort { get; set; }

        public int? SubCategorySort { get; set; }

        public int? ItemSort { get; set; }
    }

    /// <summary>
    /// Active catalog choice for a new mapping. ParentId is the row above.
    /// </summary>
    public class MappingChoiceDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public int ParentId { get; set; }
    }

    /// <summary>
    /// Active employee in the signed-in company (any branch).
    /// </summary>
    public class MappingEmployeeDto
    {
        public string EmployeeCode { get; set; }

        public string EmployeeName { get; set; }
    }

    /// <summary>
    /// Mapping grid, employee list, and catalog choices for one company.
    /// </summary>
    public class SupportMappingPageDto
    {
        public int CompanyId { get; set; }

        public string Error { get; set; }

        public List<SupportMappingRowDto> Rows { get; set; }

        public List<MappingEmployeeDto> Employees { get; set; }

        public List<MappingChoiceDto> Parents { get; set; }

        public List<MappingChoiceDto> Categories { get; set; }

        public List<MappingChoiceDto> SubCategories { get; set; }

        /// <summary>Enrolled, active service branches; empty = company-wide only.</summary>
        public List<ServiceBranchOptionDto> Branches { get; set; }

        /// <summary>
        /// True when the override columns exist and the admin controls may show.
        /// </summary>
        public bool OverrideColumnsInstalled { get; set; }

        public SupportMappingPageDto()
        {
            Rows = new List<SupportMappingRowDto>();
            Employees = new List<MappingEmployeeDto>();
            Parents = new List<MappingChoiceDto>();
            Categories = new List<MappingChoiceDto>();
            SubCategories = new List<MappingChoiceDto>();
            Branches = new List<ServiceBranchOptionDto>();
        }
    }

    /// <summary>
    /// BLL for support-agent mapping on the category configuration page.
    /// Reads are AsNoTracking projections. Writes load one mapping row.
    /// </summary>
    public class SupportMappingAdminService
    {
        private const string NoCompanyMessage =
            "Your account has no company, so support agent mappings cannot be changed.";

        private const string DuplicateNodeMessage =
            "An active mapping already exists for this company, scope and catalog selection.";

        internal const string BranchNotEnrolledMessage =
            "Choose Company-wide or a service branch enrolled for your company on the Company Branches page.";

        internal const string AgentNotInBranchMessage =
            SupportMappingHomeBranchOverrideRules.AgentNotInBranchMessage;

        public SupportMappingPageDto GetForCompany(string actorCode)
        {
            var page = new SupportMappingPageDto();
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                page.Error = NoCompanyMessage;
                return page;
            }

            page.CompanyId = companyId;

            using (var context = new ItsmDbContext())
            {
                // Active employees in the company, any branch.
                page.Employees = context.UserMasters
                    .AsNoTracking()
                    .Where(u => u.EmployeeStatus == "Active" && u.CompanyId == companyId)
                    .OrderBy(u => u.EmployeeName)
                    .ThenBy(u => u.EmployeeCode)
                    .Select(u => new MappingEmployeeDto
                    {
                        EmployeeCode = u.EmployeeCode,
                        EmployeeName = u.EmployeeName
                    })
                    .ToList();
                page.Parents = context.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.SortOrder)
                    .ThenBy(c => c.Id)
                    .Select(c => new MappingChoiceDto
                    {
                        Id = c.Id,
                        Name = c.Name
                    })
                    .ToList();
                page.Categories = context.SubCategories
                    .AsNoTracking()
                    .Where(s => s.IsActive && s.Category.IsActive)
                    .OrderBy(s => s.Category.SortOrder)
                    .ThenBy(s => s.CategoryId)
                    .ThenBy(s => s.SortOrder)
                    .ThenBy(s => s.Id)
                    .Select(s => new MappingChoiceDto
                    {
                        Id = s.Id,
                        Name = s.Name,
                        ParentId = s.CategoryId
                    })
                    .ToList();
                page.SubCategories = context.Items
                    .AsNoTracking()
                    .Where(i => i.IsActive && i.SubCategory.IsActive && i.SubCategory.Category.IsActive)
                    .OrderBy(i => i.SubCategory.Category.SortOrder)
                    .ThenBy(i => i.SubCategory.CategoryId)
                    .ThenBy(i => i.SubCategory.SortOrder)
                    .ThenBy(i => i.SubCategoryId)
                    .ThenBy(i => i.SortOrder)
                    .ThenBy(i => i.Id)
                    .Select(i => new MappingChoiceDto
                    {
                        Id = i.Id,
                        Name = i.Name,
                        ParentId = i.SubCategoryId
                    })
                    .ToList();

                // Company scope only. Retired branch-default rows (no catalog
                // entry) are not editable here, so they are not listed. The
                // agent join does not filter by company so an agent who has
                // since moved company is still visible (and flagged by the
                // picker not finding the code).
                var rows = (
                    from mapping in context.SupportMappings.AsNoTracking()
                    where mapping.CompanyId == companyId && !mapping.IsBranchDefault
                    join agent in context.UserMasters.AsNoTracking()
                        on mapping.SupportAgentCode equals agent.EmployeeCode
                    join category in context.Categories.AsNoTracking()
                        on mapping.CategoryId equals (int?)category.Id into categoryJoin
                    from category in categoryJoin.DefaultIfEmpty()
                    join subCategory in context.SubCategories.AsNoTracking()
                        on mapping.SubCategoryId equals (int?)subCategory.Id into subJoin
                    from subCategory in subJoin.DefaultIfEmpty()
                    join item in context.Items.AsNoTracking()
                        on mapping.ItemId equals (int?)item.Id into itemJoin
                    from item in itemJoin.DefaultIfEmpty()
                    select new SupportMappingRowDto
                    {
                        Id = mapping.Id,
                        CompanyId = mapping.CompanyId,
                        CategoryId = mapping.CategoryId,
                        CategoryName = category.Name,
                        CategorySort = category.SortOrder,
                        SubCategoryId = mapping.SubCategoryId,
                        SubCategoryName = subCategory.Name,
                        SubCategorySort = subCategory.SortOrder,
                        ItemId = mapping.ItemId,
                        ItemName = item.Name,
                        ItemSort = item.SortOrder,
                        AgentCode = agent.EmployeeCode,
                        AgentName = agent.EmployeeName,
                        IsActive = mapping.IsActive,
                        BranchId = mapping.BranchId
                    }).ToList();

                page.Branches = ServiceBranchLookupService.ListEnrolled(context, companyId);
                page.OverrideColumnsInstalled =
                    SupportMappingHomeBranchOverrideAccess.IsInstalled(context);
                var overrides = SupportMappingHomeBranchOverrideAccess.LoadByCompany(
                    context, companyId);
                var branchNames = LoadBranchNames(context, rows.Select(r => r.BranchId));
                foreach (var row in rows)
                {
                    row.Scope = ScopeName(row);
                    row.BranchName = BranchScopeName(row.BranchId, branchNames);
                    SupportMappingHomeBranchOverrideRow stored;
                    if (overrides.TryGetValue(row.Id, out stored) && stored != null)
                    {
                        row.AllowOtherHomeBranch = stored.AllowOtherHomeBranch;
                        row.OtherHomeBranchReason = stored.OtherHomeBranchReason;
                    }
                }

                page.Rows = rows
                    .OrderBy(row => row.CategorySort ?? 0)
                    .ThenBy(row => row.CategoryId)
                    .ThenBy(row => row.SubCategorySort ?? 0)
                    .ThenBy(row => row.SubCategoryId)
                    .ThenBy(row => row.ItemSort ?? 0)
                    .ThenBy(row => row.ItemId)
                    .ThenBy(row => row.Id)
                    .ToList();
                return page;
            }
        }

        /// <summary>
        /// Adds (or reactivates) the mapping for one taxonomy node, company-wide
        /// (branchId null) or for one enrolled service branch. A parent
        /// category is required; there is no branch-default entry.
        /// </summary>
        public CatalogSaveResult Add(
            string actorCode,
            int? categoryId,
            int? subCategoryId,
            int? itemId,
            string agentCode,
            int? branchId = null,
            bool allowOtherHomeBranch = false,
            string otherHomeBranchReason = null)
        {
            string error;
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return CatalogSaveResult.Fail(NoCompanyMessage);
            }

            categoryId = NullIfEmpty(categoryId);
            subCategoryId = NullIfEmpty(subCategoryId);
            itemId = NullIfEmpty(itemId);
            branchId = NullIfEmpty(branchId);

            using (var context = new ItsmDbContext())
            {
                if (!TryEligibleAgent(context, companyId, agentCode, out error))
                {
                    return CatalogSaveResult.Fail(error);
                }

                if (!TryValidTarget(context, categoryId, subCategoryId, itemId, out error))
                {
                    return CatalogSaveResult.Fail(error);
                }

                bool persistOverride;
                string persistReason;
                if (!TryBranchScope(
                    context,
                    companyId,
                    branchId,
                    agentCode,
                    allowOtherHomeBranch,
                    otherHomeBranchReason,
                    out persistOverride,
                    out persistReason,
                    out error))
                {
                    return CatalogSaveResult.Fail(error);
                }

                var nodeRows = context.SupportMappings
                    .Where(row => row.CompanyId == companyId && !row.IsBranchDefault)
                    .ToList()
                    .Where(row => SameNode(row, branchId, categoryId, subCategoryId, itemId))
                    .ToList();
                if (nodeRows.Any(row => row.IsActive))
                {
                    return CatalogSaveResult.Fail(DuplicateNodeMessage);
                }

                var trimmedAgent = agentCode.Trim();
                var inactive = nodeRows
                    .OrderBy(row => row.Id)
                    .FirstOrDefault();
                using (var transaction = context.Database.BeginTransaction())
                {
                    try
                    {
                        if (inactive != null)
                        {
                            inactive.SupportAgentCode = trimmedAgent;
                            inactive.IsActive = true;
                            inactive.ModifiedOn = DateTime.Now;
                            inactive.ModifiedByCode = actorCode;
                            var reactivate = Commit(context);
                            if (!reactivate.Succeeded)
                            {
                                transaction.Rollback();
                                return reactivate;
                            }

                            SupportMappingHomeBranchOverrideAccess.Save(
                                context, inactive.Id, companyId, persistOverride, persistReason);
                            transaction.Commit();
                            return reactivate;
                        }

                        var created = new SupportMapping
                        {
                            CompanyId = companyId,
                            BranchId = branchId,
                            CategoryId = categoryId,
                            SubCategoryId = subCategoryId,
                            ItemId = itemId,
                            SupportAgentCode = trimmedAgent,
                            IsBranchDefault = false,
                            IsActive = true,
                            CreatedOn = DateTime.Now,
                            CreatedByCode = actorCode
                        };
                        context.SupportMappings.Add(created);
                        var inserted = Commit(context);
                        if (!inserted.Succeeded)
                        {
                            transaction.Rollback();
                            return inserted;
                        }

                        SupportMappingHomeBranchOverrideAccess.Save(
                            context, created.Id, companyId, persistOverride, persistReason);
                        transaction.Commit();
                        return inserted;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public CatalogSaveResult Save(
            string actorCode,
            int mappingId,
            string agentCode,
            bool isActive,
            bool allowOtherHomeBranch = false,
            string otherHomeBranchReason = null)
        {
            string error;
            var companyId = ItsmTenantContext.ResolveCompanyId(actorCode);
            if (companyId <= 0)
            {
                return CatalogSaveResult.Fail(NoCompanyMessage);
            }

            using (var context = new ItsmDbContext())
            {
                var row = context.SupportMappings
                    .FirstOrDefault(item => item.Id == mappingId
                        && item.CompanyId == companyId
                        && !item.IsBranchDefault);
                if (row == null)
                {
                    return CatalogSaveResult.Fail("That mapping was not found for your company.");
                }

                if (isActive && !TryEligibleAgent(context, companyId, agentCode, out error))
                {
                    return CatalogSaveResult.Fail(error);
                }

                if (!isActive && string.IsNullOrWhiteSpace(agentCode))
                {
                    agentCode = row.SupportAgentCode;
                }
                else if (!isActive && !SameAgent(row.SupportAgentCode, agentCode))
                {
                    if (!TryEligibleAgent(context, companyId, agentCode, out error))
                    {
                        return CatalogSaveResult.Fail(error);
                    }
                }

                bool persistOverride = false;
                string persistReason = null;
                if (isActive && !TryBranchScope(
                    context,
                    companyId,
                    row.BranchId,
                    agentCode,
                    allowOtherHomeBranch,
                    otherHomeBranchReason,
                    out persistOverride,
                    out persistReason,
                    out error))
                {
                    return CatalogSaveResult.Fail(error);
                }

                if (isActive)
                {
                    var duplicate = context.SupportMappings
                        .Where(item => item.Id != row.Id
                            && item.CompanyId == companyId
                            && item.IsActive
                            && !item.IsBranchDefault)
                        .ToList()
                        .Any(item => SameNode(item, row.BranchId, row.CategoryId, row.SubCategoryId, row.ItemId));
                    if (duplicate)
                    {
                        return CatalogSaveResult.Fail(DuplicateNodeMessage);
                    }
                }

                using (var transaction = context.Database.BeginTransaction())
                {
                    try
                    {
                        row.SupportAgentCode = agentCode.Trim();
                        row.IsActive = isActive;
                        row.ModifiedOn = DateTime.Now;
                        row.ModifiedByCode = actorCode;
                        var saved = Commit(context);
                        if (!saved.Succeeded)
                        {
                            transaction.Rollback();
                            return saved;
                        }

                        if (isActive)
                        {
                            SupportMappingHomeBranchOverrideAccess.Save(
                                context, row.Id, companyId, persistOverride, persistReason);
                        }

                        transaction.Commit();
                        return saved;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // The filtered unique indexes are the final guard against a racing
        // duplicate; report them as the same message the pre-check uses.
        private static CatalogSaveResult Commit(ItsmDbContext context)
        {
            try
            {
                context.SaveChanges();
                return CatalogSaveResult.Ok();
            }
            catch (DbUpdateException)
            {
                return CatalogSaveResult.Fail(DuplicateNodeMessage);
            }
        }

        private static bool TryEligibleAgent(
            ItsmDbContext context,
            int companyId,
            string agentCode,
            out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(agentCode))
            {
                error = "Select an active employee in your company.";
                return false;
            }

            var code = agentCode.Trim();
            var eligible = context.UserMasters
                .AsNoTracking()
                .Any(user => user.EmployeeCode == code
                    && user.EmployeeStatus == "Active"
                    && user.CompanyId == companyId);
            if (!eligible)
            {
                error = "Select an active employee in your company.";
                return false;
            }

            return true;
        }

        private static bool TryValidTarget(
            ItsmDbContext context,
            int? categoryId,
            int? subCategoryId,
            int? itemId,
            out string error)
        {
            error = null;
            if (!categoryId.HasValue)
            {
                error = "Select a parent category.";
                return false;
            }

            var parentActive = context.Categories
                .AsNoTracking()
                .Any(category => category.Id == categoryId.Value && category.IsActive);
            if (!parentActive)
            {
                error = "Select an active parent category.";
                return false;
            }

            if (!subCategoryId.HasValue)
            {
                if (itemId.HasValue)
                {
                    error = "Select a category before a sub-category.";
                    return false;
                }

                return true;
            }

            var categoryMatches = context.SubCategories
                .AsNoTracking()
                .Any(subCategory => subCategory.Id == subCategoryId.Value
                    && subCategory.CategoryId == categoryId.Value
                    && subCategory.IsActive);
            if (!categoryMatches)
            {
                error = "Select an active category under that parent.";
                return false;
            }

            if (!itemId.HasValue)
            {
                return true;
            }

            var itemMatches = context.Items
                .AsNoTracking()
                .Any(item => item.Id == itemId.Value
                    && item.SubCategoryId == subCategoryId.Value
                    && item.IsActive);
            if (!itemMatches)
            {
                error = "Select an active sub-category under that category.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Company-wide always passes. A branch must be enrolled and active
        /// for the company. The agent's home branch must be that branch
        /// unless a case-by-case override with a reason is accepted.
        /// </summary>
        internal static bool TryBranchScope(
            ItsmDbContext context,
            int companyId,
            int? branchId,
            string agentCode,
            out string error)
        {
            bool persistOverride;
            string persistReason;
            return TryBranchScope(
                context,
                companyId,
                branchId,
                agentCode,
                false,
                null,
                out persistOverride,
                out persistReason,
                out error);
        }

        internal static bool TryBranchScope(
            ItsmDbContext context,
            int companyId,
            int? branchId,
            string agentCode,
            bool allowOtherHomeBranch,
            string otherHomeBranchReason,
            out bool persistOverride,
            out string persistReason,
            out string error)
        {
            persistOverride = false;
            persistReason = null;
            error = null;
            if (!branchId.HasValue)
            {
                return true;
            }

            if (!ServiceBranchData.LoadEnrolledBranchIds(context, companyId).Contains(branchId.Value))
            {
                error = BranchNotEnrolledMessage;
                return false;
            }

            var homeBranchId = agentCode == null
                ? (int?)null
                : ServiceBranchData.ResolveHomeBranchId(context, agentCode);
            return SupportMappingHomeBranchOverrideRules.TryDecide(
                SupportMappingHomeBranchOverrideAccess.IsInstalled(context),
                SupportMappingHomeBranchOverrideRules.HomeBranchMatches(
                    homeBranchId, branchId.Value),
                allowOtherHomeBranch,
                otherHomeBranchReason,
                out persistOverride,
                out persistReason,
                out error);
        }

        internal static Dictionary<int, string> LoadBranchNames(
            ItsmDbContext context,
            IEnumerable<int?> branchIds)
        {
            var ids = (branchIds ?? Enumerable.Empty<int?>())
                .Where(id => id.HasValue)
                .Select(id => id.Value)
                .Distinct()
                .ToList();
            if (ids.Count == 0)
            {
                return new Dictionary<int, string>();
            }

            return context.Branches
                .AsNoTracking()
                .Where(b => ids.Contains(b.Id))
                .Select(b => new { b.Id, b.Branch_Description })
                .ToList()
                .ToDictionary(
                    b => b.Id,
                    b => ServiceBranchLookupService.BranchName(b.Branch_Description, b.Id));
        }

        internal static string BranchScopeName(int? branchId, IDictionary<int, string> names)
        {
            if (!branchId.HasValue)
            {
                return "Company-wide";
            }

            string name;
            return names != null && names.TryGetValue(branchId.Value, out name)
                ? name
                : "Branch " + branchId.Value;
        }

        private static bool SameNode(
            SupportMapping row,
            int? branchId,
            int? categoryId,
            int? subCategoryId,
            int? itemId)
        {
            return row.BranchId == branchId
                && row.CategoryId == categoryId
                && row.SubCategoryId == subCategoryId
                && row.ItemId == itemId;
        }

        private static bool SameAgent(string stored, string posted)
        {
            return string.Equals(
                (stored ?? string.Empty).Trim(),
                (posted ?? string.Empty).Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        private static int? NullIfEmpty(int? value)
        {
            if (!value.HasValue || value.Value <= 0)
            {
                return null;
            }

            return value;
        }

        private static string ScopeName(SupportMappingRowDto row)
        {
            if (row.ItemId.HasValue)
            {
                return "Sub-category";
            }

            if (row.SubCategoryId.HasValue)
            {
                return "Category";
            }

            return "Parent category";
        }
    }
}
