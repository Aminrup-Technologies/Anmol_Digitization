// ========================================================================
// When: 2026-12-14
// What: Category Config reads and saves parent-category availability for
//       each request type. Rows stay parent-only (category and item null).
// Why:  TAX-DISP-1 / C5. The shared catalog is unchanged. Support group
//       routing, approval, and Create Ticket visibility flags are not
//       written here.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Validation;
using System.Diagnostics;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    public class TaxonomyParentColumn
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public bool IsActive { get; set; }

        public string HeaderText { get; set; }
    }

    public class TaxonomyItemChoice
    {
        public int ItemId { get; set; }

        public string Name { get; set; }

        public bool IsSelected { get; set; }
    }

    public class TaxonomyCategoryChoice
    {
        public int SubCategoryId { get; set; }

        public string Name { get; set; }

        public bool IsSelected { get; set; }

        public List<TaxonomyItemChoice> Items { get; set; }
    }

    public class TaxonomyAvailabilityCell
    {
        public int CategoryId { get; set; }

        public string ParentName { get; set; }

        public bool ParentIsActive { get; set; }

        public bool IsAvailable { get; set; }

        public string ChoiceText { get; set; }

        public List<TaxonomyCategoryChoice> Categories { get; set; }
    }

    public class TaxonomyLeafSelection
    {
        public int SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public bool IsSelected { get; set; }
    }

    public class TaxonomyParentSelection
    {
        public int RequestTypeId { get; set; }

        public int CategoryId { get; set; }

        public bool IsAvailable { get; set; }

        public List<TaxonomyLeafSelection> Leaves { get; set; }
    }

    public class TaxonomyRequestTypeAvailabilityRow
    {
        public int RequestTypeId { get; set; }

        public string DisplayName { get; set; }

        public bool IsVisibleOnCreate { get; set; }

        public string SelectedSummary { get; set; }

        public List<TaxonomyAvailabilityCell> Cells { get; set; }
    }

    public class TaxonomyAvailabilityMatrix
    {
        public List<TaxonomyParentColumn> Parents { get; set; }

        public List<TaxonomyRequestTypeAvailabilityRow> RequestTypes { get; set; }
    }

    public class TaxonomyParentAssignment
    {
        public int RequestTypeId { get; set; }

        public int CategoryId { get; set; }

        public bool IsAvailable { get; set; }
    }

    /// <summary>
    /// Admin read and save for request-type parent availability.
    /// Independent of System.Web.
    /// </summary>
    public class TaxonomyAvailabilityAdminService
    {
        public TaxonomyAvailabilityMatrix GetMatrix()
        {
            using (var context = new ItsmDbContext())
            {
                var parents = context.Categories.AsNoTracking()
                    .OrderBy(category => category.SortOrder)
                    .ThenBy(category => category.Id)
                    .Select(category => new TaxonomyParentColumn
                    {
                        Id = category.Id,
                        Name = category.Name,
                        IsActive = category.IsActive
                    })
                    .ToList();

                foreach (var parent in parents)
                {
                    parent.HeaderText = parent.IsActive
                        ? parent.Name
                        : parent.Name + " (inactive)";
                }

                var requestTypes = context.RequestTypes.AsNoTracking()
                    .Where(type => type.IsActive)
                    .OrderBy(type => type.Id)
                    .Select(type => new TaxonomyRequestTypeAvailabilityRow
                    {
                        RequestTypeId = type.Id,
                        DisplayName = type.Code + " - " + type.Name,
                        IsVisibleOnCreate = type.IsVisibleOnCreate
                    })
                    .ToList();

                var scopeRows = context.RequestTypeTaxonomyAvailability.AsNoTracking()
                    .Where(row => row.IsActive)
                    .Select(row => new
                    {
                        row.RequestTypeId,
                        row.CategoryId,
                        row.SubCategoryId,
                        row.ItemId
                    })
                    .ToList();
                var categories = context.SubCategories.AsNoTracking()
                    .Where(category => category.IsActive)
                    .OrderBy(category => category.SortOrder)
                    .ThenBy(category => category.Id)
                    .Select(category => new
                    {
                        category.Id,
                        category.CategoryId,
                        category.Name
                    })
                    .ToList();
                var items = context.Items.AsNoTracking()
                    .Where(item => item.IsActive && item.SubCategory.IsActive)
                    .OrderBy(item => item.SortOrder)
                    .ThenBy(item => item.Id)
                    .Select(item => new
                    {
                        item.Id,
                        item.SubCategoryId,
                        item.Name
                    })
                    .ToList();

                var parentsForChoices = new List<TaxonomyParentColumn>();
                foreach (var parent in parents)
                {
                    if (parent.IsActive)
                    {
                        parentsForChoices.Add(parent);
                    }
                }

                foreach (var parent in parents)
                {
                    if (!parent.IsActive)
                    {
                        parentsForChoices.Add(parent);
                    }
                }

                foreach (var requestType in requestTypes)
                {
                    requestType.Cells = new List<TaxonomyAvailabilityCell>();
                    var selectedNames = new List<string>();
                    foreach (var parent in parentsForChoices)
                    {
                        var parentRows = new List<TaxonomyScopeRow>();
                        var hasAnyRow = false;
                        foreach (var row in scopeRows)
                        {
                            if (row.RequestTypeId != requestType.RequestTypeId
                                || row.CategoryId != parent.Id)
                            {
                                continue;
                            }

                            hasAnyRow = true;
                            parentRows.Add(new TaxonomyScopeRow
                            {
                                CategoryId = row.SubCategoryId,
                                ItemId = row.ItemId
                            });
                        }

                        var availableForParent = hasAnyRow;
                        var cellCategories = new List<TaxonomyCategoryChoice>();
                        foreach (var category in categories)
                        {
                            if (category.CategoryId != parent.Id)
                            {
                                continue;
                            }

                            var categoryItems = new List<TaxonomyItemChoice>();
                            var allItemsSelected = true;
                            foreach (var item in items)
                            {
                                if (item.SubCategoryId != category.Id)
                                {
                                    continue;
                                }

                                var selected = availableForParent
                                    && TaxonomyAvailabilityRules.ItemIsAllowed(
                                        parentRows, category.Id, item.Id);
                                if (!selected)
                                {
                                    allItemsSelected = false;
                                }

                                categoryItems.Add(new TaxonomyItemChoice
                                {
                                    ItemId = item.Id,
                                    Name = item.Name,
                                    IsSelected = selected
                                });
                            }

                            var categorySelected = categoryItems.Count == 0
                                ? availableForParent
                                    && TaxonomyAvailabilityRules.CategoryIsAllowed(parentRows, category.Id)
                                : allItemsSelected;
                            cellCategories.Add(new TaxonomyCategoryChoice
                            {
                                SubCategoryId = category.Id,
                                Name = category.Name,
                                IsSelected = categorySelected,
                                Items = categoryItems
                            });
                        }

                        requestType.Cells.Add(new TaxonomyAvailabilityCell
                        {
                            CategoryId = parent.Id,
                            ParentName = parent.Name,
                            ParentIsActive = parent.IsActive,
                            IsAvailable = availableForParent,
                            ChoiceText = parent.IsActive
                                ? parent.Name
                                : parent.Name + " (inactive)",
                            Categories = cellCategories
                        });
                        if (availableForParent)
                        {
                            selectedNames.Add(parent.Name);
                        }
                    }

                    requestType.SelectedSummary = selectedNames.Count == 0
                        ? "None selected"
                        : selectedNames.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)
                            + " selected: "
                            + string.Join(", ", selectedNames);
                }

                return new TaxonomyAvailabilityMatrix
                {
                    Parents = parents,
                    RequestTypes = requestTypes
                };
            }
        }

        public CatalogSaveResult SaveParentAvailability(
            IList<TaxonomyParentAssignment> assignments,
            string modifiedByCode)
        {
            if (assignments == null)
            {
                return CatalogSaveResult.Fail("Unable to read the request type parents.");
            }

            if (string.IsNullOrWhiteSpace(modifiedByCode)
                || modifiedByCode.Trim().Length > 50)
            {
                return CatalogSaveResult.Fail("A signed-in employee is required.");
            }

            var actor = modifiedByCode.Trim();
            var posted = new Dictionary<string, TaxonomyParentAssignment>();
            foreach (var assignment in assignments)
            {
                var key = PairKey(assignment.RequestTypeId, assignment.CategoryId);
                TaxonomyParentAssignment existing;
                if (posted.TryGetValue(key, out existing)
                    && existing.IsAvailable != assignment.IsAvailable)
                {
                    return CatalogSaveResult.Fail(
                        "Each request type and parent category can be saved only once.");
                }

                posted[key] = assignment;
            }

            try
            {
                using (var context = new ItsmDbContext())
                {
                    var requestTypeIds = new HashSet<int>(
                        context.RequestTypes.AsNoTracking()
                            .Where(type => type.IsActive)
                            .Select(type => type.Id));
                    var categoryIds = new HashSet<int>(
                        context.Categories.AsNoTracking()
                            .Select(category => category.Id));

                    foreach (var assignment in posted.Values)
                    {
                        if (!requestTypeIds.Contains(assignment.RequestTypeId)
                            || !categoryIds.Contains(assignment.CategoryId))
                        {
                            return CatalogSaveResult.Fail(
                                "Select a request type and parent category that already exist.");
                        }
                    }

                    if (posted.Count == 0)
                    {
                        return CatalogSaveResult.Ok();
                    }

                    var requestedTypeIds = posted.Values
                        .Select(assignment => assignment.RequestTypeId)
                        .Distinct()
                        .ToList();
                    var parentRows = context.RequestTypeTaxonomyAvailability
                        .Where(row => requestedTypeIds.Contains(row.RequestTypeId)
                            && row.SubCategoryId == null
                            && row.ItemId == null)
                        .ToList();
                    var now = DateTime.Now;

                    foreach (var assignment in posted.Values)
                    {
                        var matches = new List<RequestTypeTaxonomyAvailability>();
                        foreach (var row in parentRows)
                        {
                            if (row.RequestTypeId == assignment.RequestTypeId
                                && row.CategoryId == assignment.CategoryId)
                            {
                                matches.Add(row);
                            }
                        }

                        if (assignment.IsAvailable)
                        {
                            var active = FindActive(matches);
                            if (active != null)
                            {
                                continue;
                            }

                            var inactive = FindLatest(matches);
                            if (inactive != null)
                            {
                                inactive.IsActive = true;
                                inactive.ModifiedOn = now;
                                inactive.ModifiedByCode = actor;
                                continue;
                            }

                            context.RequestTypeTaxonomyAvailability.Add(
                                new RequestTypeTaxonomyAvailability
                                {
                                    RequestTypeId = assignment.RequestTypeId,
                                    CategoryId = assignment.CategoryId,
                                    IsActive = true,
                                    CreatedOn = now,
                                    CreatedByCode = actor
                                });
                            continue;
                        }

                        foreach (var row in matches)
                        {
                            if (!row.IsActive)
                            {
                                continue;
                            }

                            row.IsActive = false;
                            row.ModifiedOn = now;
                            row.ModifiedByCode = actor;
                        }
                    }

                    context.SaveChanges();
                    return CatalogSaveResult.Ok();
                }
            }
            catch (DbEntityValidationException ex)
            {
                Trace.TraceError("ITSM request type parent availability validation failed. " + ex);
                return CatalogSaveResult.Fail("The request type parents could not be saved.");
            }
            catch (DbUpdateException ex)
            {
                Trace.TraceError("ITSM request type parent availability update failed. " + ex);
                return CatalogSaveResult.Fail("The request type parents could not be saved.");
            }
        }

        public CatalogSaveResult SaveCatalog(
            IList<TaxonomyParentSelection> selections,
            string modifiedByCode)
        {
            if (selections == null)
            {
                return CatalogSaveResult.Fail("Unable to read the request type catalog.");
            }

            if (string.IsNullOrWhiteSpace(modifiedByCode)
                || modifiedByCode.Trim().Length > 50)
            {
                return CatalogSaveResult.Fail("A signed-in employee is required.");
            }

            var actor = modifiedByCode.Trim();
            try
            {
                using (var context = new ItsmDbContext())
                {
                    var requestTypeIds = new HashSet<int>(
                        context.RequestTypes.AsNoTracking()
                            .Where(type => type.IsActive)
                            .Select(type => type.Id));
                    var parentIds = new HashSet<int>(
                        context.Categories.AsNoTracking().Select(category => category.Id));
                    var categoryOwners = context.SubCategories.AsNoTracking()
                        .Select(category => new { category.Id, category.CategoryId })
                        .ToList();
                    var itemOwners = context.Items.AsNoTracking()
                        .Select(item => new { item.Id, item.SubCategoryId })
                        .ToList();

                    foreach (var selection in selections)
                    {
                        if (!requestTypeIds.Contains(selection.RequestTypeId)
                            || !parentIds.Contains(selection.CategoryId))
                        {
                            return CatalogSaveResult.Fail(
                                "Select a request type and parent category that already exist.");
                        }

                        if (selection.Leaves == null)
                        {
                            selection.Leaves = new List<TaxonomyLeafSelection>();
                        }

                        foreach (var leaf in selection.Leaves)
                        {
                            var ownsCategory = false;
                            foreach (var category in categoryOwners)
                            {
                                if (category.Id == leaf.SubCategoryId
                                    && category.CategoryId == selection.CategoryId)
                                {
                                    ownsCategory = true;
                                    break;
                                }
                            }

                            if (!ownsCategory)
                            {
                                return CatalogSaveResult.Fail(
                                    "Select a category that belongs to the chosen parent.");
                            }

                            if (!leaf.ItemId.HasValue)
                            {
                                continue;
                            }

                            var ownsItem = false;
                            foreach (var item in itemOwners)
                            {
                                if (item.Id == leaf.ItemId.Value
                                    && item.SubCategoryId == leaf.SubCategoryId)
                                {
                                    ownsItem = true;
                                    break;
                                }
                            }

                            if (!ownsItem)
                            {
                                return CatalogSaveResult.Fail(
                                    "Select a sub-category that belongs to the chosen category.");
                            }
                        }
                    }

                    if (selections.Count == 0)
                    {
                        return CatalogSaveResult.Ok();
                    }

                    var requestedTypeIds = selections
                        .Select(selection => selection.RequestTypeId)
                        .Distinct()
                        .ToList();
                    var stored = context.RequestTypeTaxonomyAvailability
                        .Where(row => requestedTypeIds.Contains(row.RequestTypeId))
                        .ToList();
                    var now = DateTime.Now;

                    foreach (var selection in selections)
                    {
                        var rows = new List<RequestTypeTaxonomyAvailability>();
                        foreach (var row in stored)
                        {
                            if (row.RequestTypeId == selection.RequestTypeId
                                && row.CategoryId == selection.CategoryId)
                            {
                                rows.Add(row);
                            }
                        }

                        if (!selection.IsAvailable)
                        {
                            DeactivateRows(rows, actor, now);
                            continue;
                        }

                        var selectedLeaves = new List<TaxonomyLeafSelection>();
                        var seen = new HashSet<string>();
                        foreach (var leaf in selection.Leaves)
                        {
                            if (!leaf.IsSelected)
                            {
                                continue;
                            }

                            var key = leaf.SubCategoryId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                                + ":"
                                + (leaf.ItemId.HasValue
                                    ? leaf.ItemId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)
                                    : string.Empty);
                            if (!seen.Add(key))
                            {
                                continue;
                            }

                            selectedLeaves.Add(leaf);
                        }

                        var everyLeafSelected = selection.Leaves.Count == 0
                            || selectedLeaves.Count == selection.Leaves.Count;
                        if (everyLeafSelected)
                        {
                            EnsureParentRow(context, rows, selection, actor, now);
                            DeactivateRows(SpecificRows(rows), actor, now);
                            continue;
                        }

                        DeactivateRows(ParentOnlyRows(rows), actor, now);
                        foreach (var row in SpecificRows(rows))
                        {
                            if (!RowIsSelected(row, selectedLeaves))
                            {
                                DeactivateRows(new List<RequestTypeTaxonomyAvailability> { row }, actor, now);
                            }
                        }

                        foreach (var leaf in selectedLeaves)
                        {
                            EnsureLeafRow(context, rows, selection, leaf, actor, now);
                        }
                    }

                    context.SaveChanges();
                    return CatalogSaveResult.Ok();
                }
            }
            catch (DbEntityValidationException ex)
            {
                Trace.TraceError("ITSM request type catalog validation failed. " + ex);
                return CatalogSaveResult.Fail("The request type catalog could not be saved.");
            }
            catch (DbUpdateException ex)
            {
                Trace.TraceError("ITSM request type catalog update failed. " + ex);
                return CatalogSaveResult.Fail("The request type catalog could not be saved.");
            }
        }

        private static void EnsureParentRow(
            ItsmDbContext context,
            List<RequestTypeTaxonomyAvailability> rows,
            TaxonomyParentSelection selection,
            string actor,
            DateTime now)
        {
            var matches = ParentOnlyRows(rows);
            if (FindActive(matches) != null)
            {
                return;
            }

            var inactive = FindLatest(matches);
            if (inactive != null)
            {
                inactive.IsActive = true;
                inactive.ModifiedOn = now;
                inactive.ModifiedByCode = actor;
                return;
            }

            var created = new RequestTypeTaxonomyAvailability
            {
                RequestTypeId = selection.RequestTypeId,
                CategoryId = selection.CategoryId,
                IsActive = true,
                CreatedOn = now,
                CreatedByCode = actor
            };
            context.RequestTypeTaxonomyAvailability.Add(created);
            rows.Add(created);
        }

        private static void EnsureLeafRow(
            ItsmDbContext context,
            List<RequestTypeTaxonomyAvailability> rows,
            TaxonomyParentSelection selection,
            TaxonomyLeafSelection leaf,
            string actor,
            DateTime now)
        {
            var matches = new List<RequestTypeTaxonomyAvailability>();
            foreach (var row in rows)
            {
                if (row.SubCategoryId == leaf.SubCategoryId && row.ItemId == leaf.ItemId)
                {
                    matches.Add(row);
                }
            }

            if (FindActive(matches) != null)
            {
                return;
            }

            var inactive = FindLatest(matches);
            if (inactive != null)
            {
                inactive.IsActive = true;
                inactive.ModifiedOn = now;
                inactive.ModifiedByCode = actor;
                return;
            }

            var created = new RequestTypeTaxonomyAvailability
            {
                RequestTypeId = selection.RequestTypeId,
                CategoryId = selection.CategoryId,
                SubCategoryId = leaf.SubCategoryId,
                ItemId = leaf.ItemId,
                IsActive = true,
                CreatedOn = now,
                CreatedByCode = actor
            };
            context.RequestTypeTaxonomyAvailability.Add(created);
            rows.Add(created);
        }

        private static bool RowIsSelected(
            RequestTypeTaxonomyAvailability row,
            List<TaxonomyLeafSelection> selectedLeaves)
        {
            foreach (var leaf in selectedLeaves)
            {
                if (row.SubCategoryId == leaf.SubCategoryId && row.ItemId == leaf.ItemId)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<RequestTypeTaxonomyAvailability> ParentOnlyRows(
            List<RequestTypeTaxonomyAvailability> rows)
        {
            var matches = new List<RequestTypeTaxonomyAvailability>();
            foreach (var row in rows)
            {
                if (row.SubCategoryId == null && row.ItemId == null)
                {
                    matches.Add(row);
                }
            }

            return matches;
        }

        private static List<RequestTypeTaxonomyAvailability> SpecificRows(
            List<RequestTypeTaxonomyAvailability> rows)
        {
            var matches = new List<RequestTypeTaxonomyAvailability>();
            foreach (var row in rows)
            {
                if (row.SubCategoryId != null || row.ItemId != null)
                {
                    matches.Add(row);
                }
            }

            return matches;
        }

        private static void DeactivateRows(
            List<RequestTypeTaxonomyAvailability> rows,
            string actor,
            DateTime now)
        {
            foreach (var row in rows)
            {
                if (!row.IsActive)
                {
                    continue;
                }

                row.IsActive = false;
                row.ModifiedOn = now;
                row.ModifiedByCode = actor;
            }
        }

        private static RequestTypeTaxonomyAvailability FindActive(
            List<RequestTypeTaxonomyAvailability> matches)
        {
            RequestTypeTaxonomyAvailability active = null;
            foreach (var row in matches)
            {
                if (row.IsActive)
                {
                    active = row;
                }
            }

            return active;
        }

        private static RequestTypeTaxonomyAvailability FindLatest(
            List<RequestTypeTaxonomyAvailability> matches)
        {
            RequestTypeTaxonomyAvailability latest = null;
            foreach (var row in matches)
            {
                if (latest == null || row.Id > latest.Id)
                {
                    latest = row;
                }
            }

            return latest;
        }

        private static string PairKey(int requestTypeId, int categoryId)
        {
            return requestTypeId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ":"
                + categoryId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
