// ========================================================================
// When: 2026-12-04
// What: Phase E company-wide support group admin. branchId is removed from
//       every public signature and from every filter. Groups, members and
//       mappings are scoped by CompanyId only. A member may belong to any
//       branch of the company. Group mappings gain an optional Item level.
//       SetCompanyDefault keeps at most one active company default group.
// Why:  Owner-confirmed company-wide routing (R-1). The fallback for an
//       unmapped category is the company default group, and a Pan India
//       group needs members from several branches. BranchId stays on old
//       rows for history only (nullable); new rows write null.
//       Language level: C# 5 compatible; no System.Web.
// When: 2026-12-21
// What: Branch routing layer. SaveMapping takes an optional service branch:
//       null = company-wide, otherwise an enrolled, active branch of the
//       company. The conflict check and the row lookup compare BranchId, so a
//       branch row and a company-wide row may map the same node. Groups and
//       membership stay company-wide (O-10). Mapping rows show their scope.
// Why:  docs/itsm_branch_routing_layer_design.md §3.2, §4.2.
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
    public class SupportGroupListItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int CompanyId { get; set; }
        public bool IsActive { get; set; }
        public bool IsCompanyDefault { get; set; }
        public string TeamLeaderCode { get; set; }
        public string TeamLeaderName { get; set; }
        public int ActiveMemberCount { get; set; }
    }

    public class SupportGroupMemberDto
    {
        public int Id { get; set; }
        public int SupportGroupId { get; set; }
        public string EmployeeCode { get; set; }
        public string EmployeeName { get; set; }
        public bool IsTeamLeader { get; set; }
        public bool IsActive { get; set; }
    }

    public class SupportGroupMappingDto
    {
        public int Id { get; set; }
        public int SupportGroupId { get; set; }
        public string SupportGroupName { get; set; }
        public bool GroupIsActive { get; set; }
        public int CompanyId { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public int? SubCategoryId { get; set; }
        public string SubCategoryName { get; set; }
        public int? ItemId { get; set; }
        public string ItemName { get; set; }
        public bool IsActive { get; set; }
        public string LevelLabel { get; set; }

        /// <summary>Service branch (MST_Branch.Id); null = company-wide.</summary>
        public int? BranchId { get; set; }

        /// <summary>"Company-wide" or the branch name.</summary>
        public string BranchName { get; set; }
    }

    public class SupportGroupAdminResult
    {
        public bool Success { get; set; }
        public string Error { get; set; }
        public int? Id { get; set; }

        public static SupportGroupAdminResult Ok(int? id = null)
        {
            return new SupportGroupAdminResult { Success = true, Id = id };
        }

        public static SupportGroupAdminResult Fail(string error)
        {
            return new SupportGroupAdminResult { Success = false, Error = error };
        }
    }

    /// <summary>
    /// R6 admin BLL, company-scoped (Phase E). No System.Web.
    /// </summary>
    public class SupportGroupAdminService
    {
        private const string GroupNotFoundMessage = "Support group not found.";

        private const string MappingConflictSaveMessage =
            "The mapping could not be saved because another active mapping already exists for this company and catalog selection.";

        public List<SupportGroupListItemDto> ListGroups(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<SupportGroupListItemDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var groups = context.SupportGroups
                    .AsNoTracking()
                    .Where(g => g.CompanyId == companyId)
                    .Select(g => new
                    {
                        g.Id,
                        g.Name,
                        g.CompanyId,
                        g.IsActive,
                        g.IsCompanyDefault
                    })
                    .ToList();

                var groupIds = groups.Select(g => g.Id).ToList();
                var members = context.SupportGroupMembers
                    .AsNoTracking()
                    .Where(m => groupIds.Contains(m.SupportGroupId) && m.IsActive)
                    .Select(m => new
                    {
                        m.SupportGroupId,
                        m.EmployeeCode,
                        m.IsTeamLeader,
                        EmployeeName = m.Employee != null ? m.Employee.EmployeeName : m.EmployeeCode
                    })
                    .ToList();

                return groups.Select(g =>
                {
                    var active = members.Where(m => m.SupportGroupId == g.Id).ToList();
                    var tl = active.FirstOrDefault(m => m.IsTeamLeader);
                    return new SupportGroupListItemDto
                    {
                        Id = g.Id,
                        Name = g.Name,
                        CompanyId = g.CompanyId,
                        IsActive = g.IsActive,
                        IsCompanyDefault = g.IsCompanyDefault,
                        TeamLeaderCode = tl != null ? tl.EmployeeCode : null,
                        TeamLeaderName = tl != null ? tl.EmployeeName : null,
                        ActiveMemberCount = active.Count
                    };
                }).OrderBy(g => g.Name).ToList();
            }
        }

        public List<SupportGroupMemberDto> ListMembers(int companyId, int supportGroupId)
        {
            using (var context = new ItsmDbContext())
            {
                if (!GroupOwned(context, companyId, supportGroupId))
                {
                    return new List<SupportGroupMemberDto>();
                }

                return context.SupportGroupMembers
                    .AsNoTracking()
                    .Where(m => m.SupportGroupId == supportGroupId)
                    .Select(m => new SupportGroupMemberDto
                    {
                        Id = m.Id,
                        SupportGroupId = m.SupportGroupId,
                        EmployeeCode = m.EmployeeCode,
                        EmployeeName = m.Employee != null ? m.Employee.EmployeeName : m.EmployeeCode,
                        IsTeamLeader = m.IsTeamLeader,
                        IsActive = m.IsActive
                    })
                    .OrderByDescending(m => m.IsTeamLeader)
                    .ThenBy(m => m.EmployeeName)
                    .ToList();
            }
        }

        /// <summary>
        /// Mappings of one group (Parent Category, Category and Item level).
        /// </summary>
        public List<SupportGroupMappingDto> ListMappings(int companyId, int supportGroupId)
        {
            using (var context = new ItsmDbContext())
            {
                if (!GroupOwned(context, companyId, supportGroupId))
                {
                    return new List<SupportGroupMappingDto>();
                }

                return LoadMappings(context, companyId, supportGroupId);
            }
        }

        /// <summary>
        /// Every group mapping in the company (all groups), for the fallback
        /// mapping panel on the category configuration page.
        /// </summary>
        public List<SupportGroupMappingDto> ListCompanyMappings(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<SupportGroupMappingDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return LoadMappings(context, companyId, null);
            }
        }

        public SupportGroupAdminResult CreateGroup(
            int companyId,
            string name,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SupportGroupAdminResult.Fail("Company is required.");
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                return SupportGroupAdminResult.Fail("Group name is required.");
            }

            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                var group = new SupportGroup
                {
                    CompanyId = companyId,
                    BranchId = null,
                    Name = name.Trim(),
                    IsActive = false,
                    IsCompanyDefault = false,
                    CreatedOn = DateTime.Now,
                    CreatedByCode = actorCode
                };
                context.SupportGroups.Add(group);
                context.SaveChanges();
                tx.Commit();
                return SupportGroupAdminResult.Ok(group.Id);
            }
        }

        public SupportGroupAdminResult SetGroupActive(
            int companyId,
            int supportGroupId,
            bool isActive,
            string actorCode)
        {
            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                var group = context.SupportGroups
                    .FirstOrDefault(g => g.Id == supportGroupId
                        && g.CompanyId == companyId);
                if (group == null)
                {
                    return SupportGroupAdminResult.Fail(GroupNotFoundMessage);
                }

                if (isActive)
                {
                    var members = LoadMemberRows(context, supportGroupId);
                    var leaderError = SupportGroupRules.ValidateActiveGroupHasLeader(
                        members, supportGroupId, true);
                    if (leaderError != null)
                    {
                        return SupportGroupAdminResult.Fail(leaderError);
                    }

                    // At most one ACTIVE default per company (database index).
                    if (group.IsCompanyDefault
                        && context.SupportGroups.AsNoTracking().Any(g =>
                            g.CompanyId == companyId
                            && g.Id != supportGroupId
                            && g.IsActive
                            && g.IsCompanyDefault))
                    {
                        return SupportGroupAdminResult.Fail(
                            "Another active group is already the company default. Clear its default flag first.");
                    }
                }
                else
                {
                    var hasOpen = HasUnresolvedTickets(context, supportGroupId);
                    var deactivateError = SupportGroupRules.ValidateDeactivateGroup(hasOpen);
                    if (deactivateError != null)
                    {
                        return SupportGroupAdminResult.Fail(deactivateError);
                    }
                }

                group.IsActive = isActive;
                group.ModifiedOn = DateTime.Now;
                group.ModifiedByCode = actorCode;
                context.SaveChanges();
                tx.Commit();
                return SupportGroupAdminResult.Ok(group.Id);
            }
        }

        /// <summary>
        /// Sets or clears the company default group. Setting one clears the
        /// flag on every other group of the company first, so at most one
        /// active default exists per company. The group must be active.
        /// </summary>
        public SupportGroupAdminResult SetCompanyDefault(
            int companyId,
            int supportGroupId,
            bool isDefault,
            string actorCode)
        {
            if (companyId <= 0)
            {
                return SupportGroupAdminResult.Fail("Company is required.");
            }

            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                var group = context.SupportGroups
                    .FirstOrDefault(g => g.Id == supportGroupId
                        && g.CompanyId == companyId);
                if (group == null)
                {
                    return SupportGroupAdminResult.Fail(GroupNotFoundMessage);
                }

                if (isDefault && !group.IsActive)
                {
                    return SupportGroupAdminResult.Fail(
                        "Activate the group (it needs an active Team Leader) before making it the company default.");
                }

                var now = DateTime.Now;
                if (isDefault)
                {
                    var others = context.SupportGroups
                        .Where(g => g.CompanyId == companyId
                            && g.Id != supportGroupId
                            && g.IsCompanyDefault)
                        .ToList();
                    foreach (var other in others)
                    {
                        other.IsCompanyDefault = false;
                        other.ModifiedOn = now;
                        other.ModifiedByCode = actorCode;
                    }

                    // Clear first so the one-active-default index is never violated.
                    if (others.Count > 0)
                    {
                        context.SaveChanges();
                    }
                }

                group.IsCompanyDefault = isDefault;
                group.ModifiedOn = now;
                group.ModifiedByCode = actorCode;
                try
                {
                    context.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return SupportGroupAdminResult.Fail(
                        "The company default could not be saved because another active default exists.");
                }

                tx.Commit();
                return SupportGroupAdminResult.Ok(group.Id);
            }
        }

        public SupportGroupAdminResult UpsertMember(
            int companyId,
            int supportGroupId,
            string employeeCode,
            bool isTeamLeader,
            bool isActive,
            string actorCode)
        {
            if (string.IsNullOrWhiteSpace(employeeCode))
            {
                return SupportGroupAdminResult.Fail("Employee code is required.");
            }

            employeeCode = employeeCode.Trim();

            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                if (!GroupOwned(context, companyId, supportGroupId))
                {
                    return SupportGroupAdminResult.Fail(GroupNotFoundMessage);
                }

                var user = context.UserMasters.AsNoTracking()
                    .FirstOrDefault(u => u.EmployeeCode == employeeCode);
                if (user == null)
                {
                    return SupportGroupAdminResult.Fail("Employee was not found.");
                }

                // Same company, any branch. Never another company.
                if (user.CompanyId != companyId)
                {
                    return SupportGroupAdminResult.Fail("Employee is not in this company.");
                }

                if (isActive && !string.Equals(user.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    return SupportGroupAdminResult.Fail("Inactive employees cannot be active group members.");
                }

                var members = LoadMemberRows(context, supportGroupId);
                var leaderError = SupportGroupRules.ValidateOneActiveLeader(
                    members, supportGroupId, employeeCode, isTeamLeader, isActive);
                if (leaderError != null)
                {
                    return SupportGroupAdminResult.Fail(leaderError);
                }

                var existing = context.SupportGroupMembers
                    .FirstOrDefault(m => m.SupportGroupId == supportGroupId
                        && m.EmployeeCode == employeeCode);

                if (existing == null)
                {
                    existing = new SupportGroupMember
                    {
                        SupportGroupId = supportGroupId,
                        EmployeeCode = employeeCode,
                        CreatedOn = DateTime.Now
                    };
                    context.SupportGroupMembers.Add(existing);
                }

                existing.IsTeamLeader = isTeamLeader;
                existing.IsActive = isActive;
                existing.ModifiedOn = DateTime.Now;

                // If group is active, ensure a leader remains after this change.
                var group = context.SupportGroups.First(g => g.Id == supportGroupId);
                context.SaveChanges();

                var after = LoadMemberRows(context, supportGroupId);
                var activeError = SupportGroupRules.ValidateActiveGroupHasLeader(
                    after, supportGroupId, group.IsActive);
                if (activeError != null)
                {
                    tx.Rollback();
                    return SupportGroupAdminResult.Fail(activeError);
                }

                group.ModifiedOn = DateTime.Now;
                group.ModifiedByCode = actorCode;
                context.SaveChanges();
                tx.Commit();
                return SupportGroupAdminResult.Ok(existing.Id);
            }
        }

        /// <summary>
        /// Maps a taxonomy node to a group for the company. Level: Item when
        /// itemId is set (subCategoryId required), Category when only
        /// subCategoryId is set, otherwise Parent Category. branchId null =
        /// company-wide; otherwise an enrolled, active service branch.
        /// </summary>
        public SupportGroupAdminResult SaveMapping(
            int companyId,
            int supportGroupId,
            int categoryId,
            int? subCategoryId,
            int? itemId,
            string actorCode,
            int? branchId = null)
        {
            if (companyId <= 0)
            {
                return SupportGroupAdminResult.Fail("Company is required.");
            }

            if (branchId.HasValue && branchId.Value <= 0)
            {
                branchId = null;
            }

            if (itemId.HasValue && !subCategoryId.HasValue)
            {
                return SupportGroupAdminResult.Fail("Select a Category before a Sub-Category.");
            }

            var isCategoryLevel = subCategoryId.HasValue;

            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                var groupRow = context.SupportGroups.AsNoTracking()
                    .Where(g => g.Id == supportGroupId && g.CompanyId == companyId)
                    .Select(g => new { g.IsActive })
                    .FirstOrDefault();
                if (groupRow == null)
                {
                    return SupportGroupAdminResult.Fail(GroupNotFoundMessage);
                }

                if (!groupRow.IsActive)
                {
                    return SupportGroupAdminResult.Fail(
                        "Activate the support group before mapping it to a category.");
                }

                if (!context.Categories.AsNoTracking().Any(c => c.Id == categoryId && c.IsActive))
                {
                    return SupportGroupAdminResult.Fail("Parent Category was not found.");
                }

                if (isCategoryLevel)
                {
                    var subOk = context.SubCategories.AsNoTracking()
                        .Any(s => s.Id == subCategoryId.Value
                            && s.CategoryId == categoryId
                            && s.IsActive);
                    if (!subOk)
                    {
                        return SupportGroupAdminResult.Fail("Category was not found under that Parent Category.");
                    }
                }

                if (itemId.HasValue)
                {
                    var itemOk = context.Items.AsNoTracking()
                        .Any(i => i.Id == itemId.Value
                            && i.SubCategoryId == subCategoryId.Value
                            && i.IsActive);
                    if (!itemOk)
                    {
                        return SupportGroupAdminResult.Fail("Sub-Category was not found under that Category.");
                    }
                }

                // Phase E (2026-12-04): agent and group mappings MAY coexist at the
                // same company/taxonomy node. Dispatch prefers any eligible agent
                // over any group. Do NOT reject a group mapping merely because an
                // individual agent mapping exists (legacy R6 mutual-exclusion retired).
                // Uniqueness among active GROUP mappings at the same node remains.
                string branchError;
                if (!SupportMappingAdminService.TryBranchScope(context, companyId, branchId, null, out branchError))
                {
                    return SupportGroupAdminResult.Fail(branchError);
                }

                var existingActive = context.SupportGroupMappings
                    .AsNoTracking()
                    .Where(m => m.IsActive && m.CompanyId == companyId && m.BranchId == branchId)
                    .Select(m => new GroupMappingRow
                    {
                        Id = m.Id,
                        CompanyId = m.CompanyId,
                        CategoryId = m.CategoryId,
                        SubCategoryId = m.SubCategoryId,
                        ItemId = m.ItemId,
                        SupportGroupId = m.SupportGroupId,
                        IsActive = m.IsActive
                    })
                    .ToList();

                // Allow re-saving the same group at the same node; reject other groups.
                var otherGroups = existingActive.Where(m => m.SupportGroupId != supportGroupId);
                var groupConflict = SupportGroupRules.ValidateNoConflictingGroup(
                    isCategoryLevel, categoryId, subCategoryId, otherGroups, itemId);
                if (groupConflict != null)
                {
                    return SupportGroupAdminResult.Fail(groupConflict);
                }

                var mapping = context.SupportGroupMappings
                    .Where(m => m.CompanyId == companyId
                        && m.BranchId == branchId
                        && m.CategoryId == categoryId
                        && m.SubCategoryId == subCategoryId
                        && m.ItemId == itemId)
                    .OrderByDescending(m => m.IsActive)
                    .ThenBy(m => m.Id)
                    .FirstOrDefault();

                var now = DateTime.Now;
                if (mapping == null)
                {
                    mapping = new SupportGroupMapping
                    {
                        CompanyId = companyId,
                        BranchId = branchId,
                        CategoryId = categoryId,
                        SubCategoryId = subCategoryId,
                        ItemId = itemId,
                        CreatedOn = now,
                        CreatedByCode = actorCode
                    };
                    context.SupportGroupMappings.Add(mapping);
                }
                else
                {
                    mapping.ModifiedByCode = actorCode;
                }

                mapping.SupportGroupId = supportGroupId;
                mapping.IsActive = true;
                mapping.ModifiedOn = now;

                try
                {
                    context.SaveChanges();
                }
                catch (DbUpdateException)
                {
                    return SupportGroupAdminResult.Fail(MappingConflictSaveMessage);
                }

                tx.Commit();
                return SupportGroupAdminResult.Ok(mapping.Id);
            }
        }

        public SupportGroupAdminResult DeactivateMapping(
            int companyId,
            int mappingId,
            string actorCode)
        {
            using (var context = new ItsmDbContext())
            using (var tx = context.Database.BeginTransaction())
            {
                var mapping = context.SupportGroupMappings.FirstOrDefault(m =>
                    m.Id == mappingId
                    && m.CompanyId == companyId);
                if (mapping == null)
                {
                    return SupportGroupAdminResult.Fail("Mapping not found.");
                }

                mapping.IsActive = false;
                mapping.ModifiedOn = DateTime.Now;
                mapping.ModifiedByCode = actorCode;
                context.SaveChanges();
                tx.Commit();
                return SupportGroupAdminResult.Ok(mapping.Id);
            }
        }

        /// <summary>
        /// Active employees of the company in any branch.
        /// </summary>
        public List<AgentLookupDto> ListCompanyActiveAgents(int companyId)
        {
            if (companyId <= 0)
            {
                return new List<AgentLookupDto>();
            }

            using (var context = new ItsmDbContext())
            {
                return context.UserMasters
                    .AsNoTracking()
                    .Where(u => u.CompanyId == companyId
                        && u.EmployeeStatus == "Active")
                    .OrderBy(u => u.EmployeeName)
                    .Select(u => new AgentLookupDto
                    {
                        EmployeeCode = u.EmployeeCode,
                        EmployeeName = u.EmployeeName
                    })
                    .ToList();
            }
        }

        private static List<SupportGroupMappingDto> LoadMappings(
            ItsmDbContext context,
            int companyId,
            int? supportGroupId)
        {
            var query = context.SupportGroupMappings
                .AsNoTracking()
                .Where(m => m.CompanyId == companyId);
            if (supportGroupId.HasValue)
            {
                var groupId = supportGroupId.Value;
                query = query.Where(m => m.SupportGroupId == groupId);
            }

            var rows = query
                .Select(m => new SupportGroupMappingDto
                {
                    Id = m.Id,
                    SupportGroupId = m.SupportGroupId,
                    SupportGroupName = m.SupportGroup != null ? m.SupportGroup.Name : "",
                    GroupIsActive = m.SupportGroup != null && m.SupportGroup.IsActive,
                    CompanyId = m.CompanyId,
                    CategoryId = m.CategoryId,
                    CategoryName = m.Category != null ? m.Category.Name : "",
                    SubCategoryId = m.SubCategoryId,
                    SubCategoryName = m.SubCategory != null ? m.SubCategory.Name : null,
                    ItemId = m.ItemId,
                    ItemName = m.Item != null ? m.Item.Name : null,
                    IsActive = m.IsActive,
                    BranchId = m.BranchId
                })
                .ToList();

            var branchNames = SupportMappingAdminService.LoadBranchNames(context, rows.Select(r => r.BranchId));
            foreach (var row in rows)
            {
                row.LevelLabel = row.ItemId.HasValue
                    ? "Sub-Category"
                    : (row.SubCategoryId.HasValue ? "Category" : "Parent Category");
                row.BranchName = SupportMappingAdminService.BranchScopeName(row.BranchId, branchNames);
            }

            return rows
                .OrderBy(m => m.BranchId.HasValue ? 1 : 0)
                .ThenBy(m => m.BranchName)
                .ThenBy(m => m.CategoryName)
                .ThenBy(m => m.SubCategoryName)
                .ThenBy(m => m.ItemName)
                .ThenBy(m => m.Id)
                .ToList();
        }

        private static bool GroupOwned(
            ItsmDbContext context,
            int companyId,
            int supportGroupId)
        {
            return context.SupportGroups.AsNoTracking()
                .Any(g => g.Id == supportGroupId
                    && g.CompanyId == companyId);
        }

        private static List<GroupMemberRow> LoadMemberRows(ItsmDbContext context, int supportGroupId)
        {
            return context.SupportGroupMembers
                .AsNoTracking()
                .Where(m => m.SupportGroupId == supportGroupId)
                .Select(m => new GroupMemberRow
                {
                    SupportGroupId = m.SupportGroupId,
                    EmployeeCode = m.EmployeeCode,
                    IsTeamLeader = m.IsTeamLeader,
                    IsActive = m.IsActive,
                    EmployeeStatus = m.Employee != null ? m.Employee.EmployeeStatus : null,
                    EmployeeCompanyId = m.Employee != null ? m.Employee.CompanyId : (int?)null
                })
                .ToList();
        }

        private static bool HasUnresolvedTickets(ItsmDbContext context, int supportGroupId)
        {
            return context.Tickets.AsNoTracking()
                .Any(t => t.SupportGroupId == supportGroupId
                    && t.Status != null
                    && !t.Status.IsTerminal);
        }
    }
}
