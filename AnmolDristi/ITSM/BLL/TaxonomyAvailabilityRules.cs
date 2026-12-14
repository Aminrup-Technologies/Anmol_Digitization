// ========================================================================
// When: 2026-12-14
// What: TAX-DISP-1 / C5 pure rules for Request Type taxonomy availability.
// ========================================================================

using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public static class TaxonomyAvailabilityRules
    {
        public const string InvalidRequestTypeTaxonomyMessage =
            "The selected taxonomy is not available for this request type.";

        /// <summary>
        /// When the availability catalog is empty, Create Ticket keeps the
        /// legacy shared taxonomy (transitional). Once any active mapping
        /// exists, Request Types without a Parent Category mapping are hidden
        /// and hierarchy combinations are enforced server-side.
        /// </summary>
        public static bool EnforceRequestTypeAvailability(int activeMappingCount)
        {
            return activeMappingCount > 0;
        }

        public static bool HasParentCategory(
            ISet<int> availableParentCategoryIds,
            int categoryId)
        {
            return availableParentCategoryIds != null
                && availableParentCategoryIds.Contains(categoryId);
        }

        /// <summary>
        /// Parent-level availability (SubCategory/Item null) authorizes the
        /// whole Parent Category tree under shared masters. More specific
        /// rows may further restrict; parent-only is the C5 minimum gate.
        /// </summary>
        public static bool IsHierarchyAllowedByParentMapping(
            ISet<int> availableParentCategoryIds,
            int categoryId)
        {
            return HasParentCategory(availableParentCategoryIds, categoryId);
        }

        /// <summary>
        /// A parent with only parent-level rows keeps every category and item.
        /// A category or item row limits that parent to the recorded branches.
        /// A category row with no item allows every item under that category.
        /// The item itself stays optional on Create Ticket.
        /// </summary>
        public static bool CategoryIsAllowed(
            IList<TaxonomyScopeRow> rowsForParent,
            int categoryId)
        {
            if (rowsForParent == null || rowsForParent.Count == 0)
            {
                return false;
            }

            var restricted = false;
            foreach (var row in rowsForParent)
            {
                if (row.CategoryId.HasValue)
                {
                    restricted = true;
                    if (row.CategoryId.Value == categoryId)
                    {
                        return true;
                    }
                }
            }

            return !restricted;
        }

        public static bool ItemIsAllowed(
            IList<TaxonomyScopeRow> rowsForParent,
            int categoryId,
            int? itemId)
        {
            if (!CategoryIsAllowed(rowsForParent, categoryId))
            {
                return false;
            }

            if (!itemId.HasValue)
            {
                return true;
            }

            var listedItems = false;
            foreach (var row in rowsForParent)
            {
                if (row.CategoryId != categoryId)
                {
                    continue;
                }

                if (!row.ItemId.HasValue)
                {
                    return true;
                }

                listedItems = true;
                if (row.ItemId.Value == itemId.Value)
                {
                    return true;
                }
            }

            return !listedItems;
        }
    }

    public class TaxonomyScopeRow
    {
        public int? CategoryId { get; set; }

        public int? ItemId { get; set; }
    }
}
