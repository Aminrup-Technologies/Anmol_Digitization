// ========================================================================
// When: 2026-08-26
// What: BLL service for ITSM master-data lookups and hierarchy validation.
//       Encapsulates all EF6 queries previously in CreateTicket.aspx.cs.
//       UI delegates to this service — zero direct database access in code-behind.
// Why:  Architecture enforcement: UI → BLL → DAL. Master data is company-scoped
//       where applicable. Hierarchy validation is a single consolidated query.
// When: 2026-11-25
// What: Ticket create still reads the same three tables. Parent Category is
//       itsm.MST_Category, Category is itsm.MST_SubCategory, and optional
//       Sub-Category is itsm.MST_Item. ValidateHierarchy now rejects an
//       inactive parent category. The catalog has no CompanyId.
// Why:  Phase 1B R1. Inactive entries must not be accepted on a new ticket,
//       including a posted id whose parent was deactivated after the page loaded.
// When: 2026-11-26
// What: GetCategoryHierarchy reads three flat AsNoTracking projections and
//       orders each by SortOrder, then Id. companyId is still not a filter.
// Why:  Create Ticket shows the display order saved on Category Config.
//       The catalog tables have no CompanyId, so none is added.
// ========================================================================

using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    public class ActiveTaxonomyScopeRow
    {
        public int RequestTypeId { get; set; }

        public int ParentId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }
    }

    public class TaxonomyScopeClientDto
    {
        public int ParentId { get; set; }

        public int CategoryId { get; set; }

        public int ItemId { get; set; }
    }

    public class RequestTypeTaxonomyClientDto
    {
        public string RequestTypeId { get; set; }

        public int[] Parents { get; set; }

        public TaxonomyScopeClientDto[] Scope { get; set; }
    }

    // ====================================================================
    // Presentation DTOs for the category/subcategory/item hierarchy.
    // These are projection DTOs — not EF entities.
    // ====================================================================

    /// <summary>
    /// Presentation DTO for an ITSM Item, projected from
    /// <c>itsm.MST_Item</c>. Used for client-side filtering JSON.
    /// </summary>
    public class TicketItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Presentation DTO for an ITSM SubCategory, projected from
    /// <c>itsm.MST_SubCategory</c>. Contains child items.
    /// </summary>
    public class TicketSubCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<TicketItemDto> Items { get; set; }
    }

    /// <summary>
    /// Presentation DTO for an ITSM Category, projected from
    /// <c>itsm.MST_Category</c>. Contains child subcategories.
    /// </summary>
    public class TicketCategoryDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<TicketSubCategoryDto> SubCategories { get; set; }
    }

    /// <summary>
    /// Presentation DTO for Impact or Urgency (compact button group).
    /// </summary>
    public class TicketLookupItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    /// <summary>
    /// Result of server-side hierarchy validation.
    /// Null Error means valid; non-null Error is a user-facing message.
    /// </summary>
    public class HierarchyValidationResult
    {
        public bool IsValid { get; set; }
        public string Error { get; set; }

        public static HierarchyValidationResult Success()
        {
            return new HierarchyValidationResult { IsValid = true };
        }

        public static HierarchyValidationResult Fail(string error)
        {
            return new HierarchyValidationResult { IsValid = false, Error = error };
        }
    }

    /// <summary>
    /// BLL service for ITSM master-data lookups used by CreateTicket.
    /// All queries are company-scoped where applicable. All projections
    /// use <c>AsNoTracking().Select(...)</c> — no EF entities reach the UI.
    /// </summary>
    public class TicketMasterDataService
    {
        /// <summary>
        /// Loads the active Parent Category → Category → Sub-Category tree.
        /// Each level includes only active children of an active parent.
        /// <paramref name="companyId"/> is not a filter: the catalog tables
        /// have no CompanyId and stay global. The argument remains so the
        /// Create Ticket call site does not change.
        /// When: 2026-11-26. Order is SortOrder, then Id, at every level.
        /// </summary>
        public List<TicketCategoryDto> GetCategoryHierarchy(int companyId)
        {
            using (var context = new ItsmDbContext())
            {
                return LoadCategoryHierarchy(context);
            }
        }

        /// <summary>
        /// Loads the active Parent Category → Category → Sub-Category tree
        /// filtered to branches allowed for <paramref name="requestTypeId"/>
        /// when <c>itsm.MST_RequestTypeTaxonomyAvailability</c> is enforced.
        /// When the availability catalog is empty, returns the full active tree
        /// (same transitional fallback as Create Ticket).
        /// </summary>
        public List<TicketCategoryDto> GetCategoryHierarchyForRequestType(int requestTypeId)
        {
            if (requestTypeId <= 0)
            {
                return new List<TicketCategoryDto>();
            }

            using (var context = new ItsmDbContext())
            {
                var hierarchy = LoadCategoryHierarchy(context);
                var scopeRows = LoadActiveScope(context);
                return FilterHierarchyByAvailability(hierarchy, scopeRows, requestTypeId);
            }
        }

        public static List<TicketCategoryDto> FilterHierarchyByAvailability(
            List<TicketCategoryDto> hierarchy,
            IList<ActiveTaxonomyScopeRow> activeScopeRows,
            int requestTypeId)
        {
            if (hierarchy == null)
            {
                return new List<TicketCategoryDto>();
            }

            var activeCount = activeScopeRows == null ? 0 : activeScopeRows.Count;
            if (!TaxonomyAvailabilityRules.EnforceRequestTypeAvailability(activeCount))
            {
                return hierarchy;
            }

            var filteredParents = new List<TicketCategoryDto>();
            foreach (var parent in hierarchy)
            {
                var rowsForParent = new List<TaxonomyScopeRow>();
                foreach (var row in activeScopeRows)
                {
                    if (row.RequestTypeId != requestTypeId || row.ParentId != parent.Id)
                    {
                        continue;
                    }

                    rowsForParent.Add(new TaxonomyScopeRow
                    {
                        CategoryId = row.SubCategoryId,
                        ItemId = row.ItemId
                    });
                }

                if (rowsForParent.Count == 0)
                {
                    continue;
                }

                var filteredSubCategories = new List<TicketSubCategoryDto>();
                if (parent.SubCategories != null)
                {
                    foreach (var subCategory in parent.SubCategories)
                    {
                        if (!TaxonomyAvailabilityRules.CategoryIsAllowed(rowsForParent, subCategory.Id))
                        {
                            continue;
                        }

                        var filteredItems = new List<TicketItemDto>();
                        if (subCategory.Items != null)
                        {
                            foreach (var item in subCategory.Items)
                            {
                                if (TaxonomyAvailabilityRules.ItemIsAllowed(rowsForParent, subCategory.Id, item.Id))
                                {
                                    filteredItems.Add(item);
                                }
                            }
                        }

                        filteredSubCategories.Add(new TicketSubCategoryDto
                        {
                            Id = subCategory.Id,
                            Name = subCategory.Name,
                            Items = filteredItems
                        });
                    }
                }

                filteredParents.Add(new TicketCategoryDto
                {
                    Id = parent.Id,
                    Name = parent.Name,
                    SubCategories = filteredSubCategories
                });
            }

            return filteredParents;
        }

        private static List<TicketCategoryDto> LoadCategoryHierarchy(ItsmDbContext context)
        {
            var parents = context.Categories.AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.SortOrder)
                .ThenBy(c => c.Id)
                .Select(c => new TicketCategoryDto
                {
                    Id = c.Id,
                    Name = c.Name
                })
                .ToList();

            var categories = context.SubCategories.AsNoTracking()
                .Where(s => s.IsActive && s.Category.IsActive)
                .OrderBy(s => s.SortOrder)
                .ThenBy(s => s.Id)
                .Select(s => new CatalogFlatRow
                {
                    Id = s.Id,
                    Name = s.Name,
                    ParentId = s.CategoryId
                })
                .ToList();

            var items = context.Items.AsNoTracking()
                .Where(i => i.IsActive
                    && i.SubCategory.IsActive
                    && i.SubCategory.Category.IsActive)
                .OrderBy(i => i.SortOrder)
                .ThenBy(i => i.Id)
                .Select(i => new CatalogFlatRow
                {
                    Id = i.Id,
                    Name = i.Name,
                    ParentId = i.SubCategoryId
                })
                .ToList();

            return AssembleHierarchy(parents, categories, items);
        }

        /// <summary>
        /// Flat projection of a category or sub-category row. The list order
        /// is already SortOrder, then Id. Grouping must keep that order.
        /// </summary>
        private sealed class CatalogFlatRow
        {
            public int Id { get; set; }

            public string Name { get; set; }

            public int ParentId { get; set; }
        }

        private static List<TicketCategoryDto> AssembleHierarchy(
            List<TicketCategoryDto> parents,
            List<CatalogFlatRow> categories,
            List<CatalogFlatRow> items)
        {
            var byParent = new Dictionary<int, TicketCategoryDto>();
            foreach (var parent in parents)
            {
                parent.SubCategories = new List<TicketSubCategoryDto>();
                byParent[parent.Id] = parent;
            }

            var byCategory = new Dictionary<int, TicketSubCategoryDto>();
            foreach (var row in categories)
            {
                TicketCategoryDto parent;
                if (!byParent.TryGetValue(row.ParentId, out parent))
                {
                    continue;
                }

                var category = new TicketSubCategoryDto
                {
                    Id = row.Id,
                    Name = row.Name,
                    Items = new List<TicketItemDto>()
                };
                parent.SubCategories.Add(category);
                byCategory[row.Id] = category;
            }

            foreach (var row in items)
            {
                TicketSubCategoryDto category;
                if (!byCategory.TryGetValue(row.ParentId, out category))
                {
                    continue;
                }

                category.Items.Add(new TicketItemDto
                {
                    Id = row.Id,
                    Name = row.Name
                });
            }

            return parents;
        }

        /// <summary>
        /// Loads request types offered on Create Ticket when no employee is known.
        /// Change Request stays off that list.
        /// </summary>
        public List<TicketLookupItemDto> GetRequestTypes()
        {
            return GetRequestTypes(null);
        }

        /// <summary>
        /// IR and SR follow IsVisibleOnCreate. Change Request is added only for an
        /// active Company-Wide IT Team member who is not the Global IT Head.
        /// An enforced taxonomy catalog still hides a request type with no parent.
        /// </summary>
        public List<TicketLookupItemDto> GetRequestTypes(string employeeCode)
        {
            using (var context = new ItsmDbContext())
            {
                var enforced = TaxonomyAvailabilityIsEnforced(context);
                var mappedRequestTypeIds = enforced
                    ? RequestTypeIdsWithParentCategory(context)
                    : null;

                var types = context.RequestTypes.AsNoTracking()
                    .Where(r => r.IsActive && r.IsVisibleOnCreate)
                    .OrderBy(r => r.Name)
                    .Select(r => new TicketLookupItemDto
                    {
                        Id = r.Id,
                        Name = r.Code + " - " + r.Name
                    })
                    .ToList();

                if (CompanyItTeamAccess.ChangeRequestBlockReason(
                        context,
                        employeeCode,
                        ItsmTenantContext.ResolveCompanyId(employeeCode)) == null)
                {
                    var changeRequest = context.RequestTypes.AsNoTracking()
                        .Where(r => r.IsActive && r.Code == ApprovalAuthorityRules.ChangeRequestCode)
                        .Select(r => new TicketLookupItemDto
                        {
                            Id = r.Id,
                            Name = r.Code + " - " + r.Name
                        })
                        .FirstOrDefault();
                    if (changeRequest != null && !types.Any(type => type.Id == changeRequest.Id))
                    {
                        types.Add(changeRequest);
                        types = types.OrderBy(type => type.Name).ToList();
                    }
                }

                if (!enforced)
                {
                    return types;
                }

                return types.Where(type => mappedRequestTypeIds.Contains(type.Id)).ToList();
            }
        }

        /// <summary>
        /// Loads active impacts as display DTOs (for button group rendering).
        /// </summary>
        public List<TicketLookupItemDto> GetImpacts()
        {
            using (var context = new ItsmDbContext())
            {
                return context.Impacts.AsNoTracking()
                    .Where(i => i.IsActive)
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new TicketLookupItemDto
                    {
                        Id = i.Id,
                        Name = i.Name
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// Loads active urgencies as display DTOs (for button group rendering).
        /// </summary>
        public List<TicketLookupItemDto> GetUrgencies()
        {
            using (var context = new ItsmDbContext())
            {
                return context.Urgencies.AsNoTracking()
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.SortOrder)
                    .Select(u => new TicketLookupItemDto
                    {
                        Id = u.Id,
                        Name = u.Name
                    })
                    .ToList();
            }
        }

        /// <summary>
        /// Validates the submitted Parent Category → Category → optional
        /// Sub-Category chain. Stored columns remain CategoryId,
        /// SubCategoryId, and ItemId.
        ///
        /// Validation performed:
        /// - Parent category exists and is active
        /// - Category exists, is active, and belongs to that parent
        /// - Sub-category, when supplied, exists, is active, and belongs to that category
        /// </summary>
        public HierarchyValidationResult ValidateHierarchy(
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            using (var context = new ItsmDbContext())
            {
                var categoryActive = context.Categories
                    .AsNoTracking()
                    .Any(c => c.Id == categoryId && c.IsActive);

                if (!categoryActive)
                {
                    return HierarchyValidationResult.Fail(
                        "The selected parent category is not available.");
                }

                bool subValid = context.SubCategories
                    .AsNoTracking()
                    .Any(s => s.Id == subCategoryId
                             && s.CategoryId == categoryId
                             && s.IsActive);

                if (!subValid)
                {
                    return HierarchyValidationResult.Fail(
                        "The selected category does not belong to the chosen parent category.");
                }

                if (itemId.HasValue)
                {
                    bool itemValid = context.Items
                        .AsNoTracking()
                        .Any(i => i.Id == itemId.Value
                                && i.SubCategoryId == subCategoryId
                                && i.IsActive);

                    if (!itemValid)
                    {
                        return HierarchyValidationResult.Fail(
                            "The selected sub-category does not belong to the chosen category.");
                    }
                }
            }

            return HierarchyValidationResult.Success();
        }

        /// <summary>
        /// Structural hierarchy check, then TAX-DISP-1 / C5 when any availability
        /// row is active. An empty availability catalog keeps the shared masters.
        /// </summary>
        public HierarchyValidationResult ValidateHierarchy(
            int categoryId,
            int subCategoryId,
            int? itemId,
            int requestTypeId)
        {
            var structural = ValidateHierarchy(categoryId, subCategoryId, itemId);
            if (!structural.IsValid)
            {
                return structural;
            }

            using (var context = new ItsmDbContext())
            {
                return ValidateParentAvailability(
                    context, requestTypeId, categoryId, subCategoryId, itemId);
            }
        }

        /// <summary>
        /// Request-type catalog for Create Ticket. Null while the availability
        /// catalog is empty, so the page keeps one shared list. A parent with
        /// no scope rows keeps every category and item under it.
        /// </summary>
        public List<RequestTypeTaxonomyClientDto> GetEnforcedParentCategoriesByRequestType()
        {
            using (var context = new ItsmDbContext())
            {
                if (!TaxonomyAvailabilityIsEnforced(context))
                {
                    return null;
                }

                return BuildClientCatalog(LoadActiveScope(context));
            }
        }

        internal static List<RequestTypeTaxonomyClientDto> BuildClientCatalog(
            List<ActiveTaxonomyScopeRow> rows)
        {
            var result = new List<RequestTypeTaxonomyClientDto>();
            var requestTypeIds = new List<int>();
            foreach (var row in rows)
            {
                if (!requestTypeIds.Contains(row.RequestTypeId))
                {
                    requestTypeIds.Add(row.RequestTypeId);
                }
            }

            foreach (var requestTypeId in requestTypeIds)
            {
                var parents = new List<int>();
                var scope = new List<TaxonomyScopeClientDto>();
                foreach (var row in rows)
                {
                    if (row.RequestTypeId != requestTypeId)
                    {
                        continue;
                    }

                    if (!parents.Contains(row.ParentId))
                    {
                        parents.Add(row.ParentId);
                    }
                }

                foreach (var parentId in parents)
                {
                    var restricted = false;
                    foreach (var row in rows)
                    {
                        if (row.RequestTypeId == requestTypeId
                            && row.ParentId == parentId
                            && row.SubCategoryId.HasValue)
                        {
                            restricted = true;
                            break;
                        }
                    }

                    if (!restricted)
                    {
                        continue;
                    }

                    var categoryIds = new List<int>();
                    foreach (var row in rows)
                    {
                        if (row.RequestTypeId == requestTypeId
                            && row.ParentId == parentId
                            && row.SubCategoryId.HasValue
                            && !categoryIds.Contains(row.SubCategoryId.Value))
                        {
                            categoryIds.Add(row.SubCategoryId.Value);
                        }
                    }

                    foreach (var categoryId in categoryIds)
                    {
                        var allItems = false;
                        var itemIds = new List<int>();
                        foreach (var row in rows)
                        {
                            if (row.RequestTypeId != requestTypeId
                                || row.ParentId != parentId
                                || row.SubCategoryId != categoryId)
                            {
                                continue;
                            }

                            if (!row.ItemId.HasValue)
                            {
                                allItems = true;
                                break;
                            }

                            if (!itemIds.Contains(row.ItemId.Value))
                            {
                                itemIds.Add(row.ItemId.Value);
                            }
                        }

                        if (allItems)
                        {
                            scope.Add(new TaxonomyScopeClientDto
                            {
                                ParentId = parentId,
                                CategoryId = categoryId,
                                ItemId = 0
                            });
                            continue;
                        }

                        foreach (var itemId in itemIds)
                        {
                            scope.Add(new TaxonomyScopeClientDto
                            {
                                ParentId = parentId,
                                CategoryId = categoryId,
                                ItemId = itemId
                            });
                        }
                    }
                }

                result.Add(new RequestTypeTaxonomyClientDto
                {
                    RequestTypeId = requestTypeId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    Parents = parents.ToArray(),
                    Scope = scope.ToArray()
                });
            }

            return result;
        }

        internal static bool TaxonomyAvailabilityIsEnforced(ItsmDbContext context)
        {
            var activeCount = context.RequestTypeTaxonomyAvailability.AsNoTracking()
                .Count(row => row.IsActive);
            return TaxonomyAvailabilityRules.EnforceRequestTypeAvailability(activeCount);
        }

        internal static List<ActiveTaxonomyScopeRow> LoadActiveScope(ItsmDbContext context)
        {
            return context.RequestTypeTaxonomyAvailability.AsNoTracking()
                .Where(row => row.IsActive)
                .Select(row => new ActiveTaxonomyScopeRow
                {
                    RequestTypeId = row.RequestTypeId,
                    ParentId = row.CategoryId,
                    SubCategoryId = row.SubCategoryId,
                    ItemId = row.ItemId
                })
                .ToList();
        }

        internal static HierarchyValidationResult ValidateParentAvailability(
            ItsmDbContext context,
            int requestTypeId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            if (!TaxonomyAvailabilityIsEnforced(context))
            {
                return HierarchyValidationResult.Success();
            }

            var scope = new List<TaxonomyScopeRow>();
            foreach (var row in LoadActiveScope(context))
            {
                if (row.RequestTypeId != requestTypeId || row.ParentId != categoryId)
                {
                    continue;
                }

                scope.Add(new TaxonomyScopeRow
                {
                    CategoryId = row.SubCategoryId,
                    ItemId = row.ItemId
                });
            }

            if (scope.Count == 0
                || !TaxonomyAvailabilityRules.CategoryIsAllowed(scope, subCategoryId)
                || !TaxonomyAvailabilityRules.ItemIsAllowed(scope, subCategoryId, itemId))
            {
                return HierarchyValidationResult.Fail(
                    TaxonomyAvailabilityRules.InvalidRequestTypeTaxonomyMessage);
            }

            return HierarchyValidationResult.Success();
        }

        private static HashSet<int> RequestTypeIdsWithParentCategory(ItsmDbContext context)
        {
            var ids = context.RequestTypeTaxonomyAvailability.AsNoTracking()
                .Where(row => row.IsActive)
                .Select(row => row.RequestTypeId)
                .Distinct()
                .ToList();
            return new HashSet<int>(ids);
        }

        /// <summary>
        /// Validates that the submitted Impact, Urgency, and RequestType IDs
        /// exist and are active. Returns a <see cref="HierarchyValidationResult"/>
        /// with null Error on success.
        /// </summary>
        public HierarchyValidationResult ValidateMasterDataIds(
            int impactId, int urgencyId, int requestTypeId)
        {
            return ValidateMasterDataIds(impactId, urgencyId, requestTypeId, null);
        }

        /// <summary>
        /// Same master-data check. <paramref name="employeeCode"/> is used only
        /// for Change Request membership. A blank code leaves Change Request refused.
        /// </summary>
        public HierarchyValidationResult ValidateMasterDataIds(
            int impactId, int urgencyId, int requestTypeId, string employeeCode)
        {
            using (var context = new ItsmDbContext())
            {
                if (!context.Impacts.AsNoTracking()
                    .Any(i => i.Id == impactId && i.IsActive))
                {
                    return HierarchyValidationResult.Fail(
                        "The selected impact level is not valid.");
                }

                if (!context.Urgencies.AsNoTracking()
                    .Any(u => u.Id == urgencyId && u.IsActive))
                {
                    return HierarchyValidationResult.Fail(
                        "The selected urgency level is not valid.");
                }

                var requestType = context.RequestTypes.AsNoTracking()
                    .Where(r => r.Id == requestTypeId && r.IsActive)
                    .Select(r => new { r.Code, r.IsVisibleOnCreate })
                    .FirstOrDefault();
                if (requestType == null)
                {
                    return HierarchyValidationResult.Fail(
                        "The selected request type is not available.");
                }

                if (ApprovalAuthorityRules.IsChangeRequest(requestType.Code))
                {
                    if (CompanyItTeamAccess.ChangeRequestBlockReason(
                            context,
                            employeeCode,
                            ItsmTenantContext.ResolveCompanyId(employeeCode)) != null)
                    {
                        return HierarchyValidationResult.Fail(
                            "The selected request type is not available.");
                    }
                }
                else if (!requestType.IsVisibleOnCreate)
                {
                    return HierarchyValidationResult.Fail(
                        "The selected request type is not available.");
                }

                if (TaxonomyAvailabilityIsEnforced(context)
                    && !RequestTypeIdsWithParentCategory(context).Contains(requestTypeId))
                {
                    return HierarchyValidationResult.Fail(
                        "The selected request type is not available.");
                }
            }

            return HierarchyValidationResult.Success();
        }

        /// <summary>
        /// Resolves the employee's CompanyId from MST_UserMaster.
        /// Returns 0 if not found (caller should deny access).
        /// </summary>
        public int ResolveCompanyId(string employeeCode)
        {
            return ItsmTenantContext.ResolveCompanyId(employeeCode);
        }
    }
}
