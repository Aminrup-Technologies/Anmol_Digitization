// ========================================================================
// When: 2026-12-25
// What: Pure rules for Change Request drafts: what a draft needs before it
//       can be saved, the planned-submit-date rule, and the due labels.
// Why:  A draft is not a ticket. It carries no number, no approvals and no
//       SLA clock, so the gates that matter (Change Request eligibility,
//       routing, approver seeding) all run again when the draft is submitted.
//       These rules only keep an unfinished draft well-formed.
// ========================================================================

using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    public static class CrDraftRules
    {
        public const int TitleMaxLength = 200;

        public const string NotChangeRequest =
            "Only a Change Request can be saved as a draft.";

        public const string TitleRequired =
            "Enter a title before saving the draft.";

        public const string TitleTooLong =
            "The title is longer than 200 characters.";

        public const string PlannedDateInPast =
            "The planned submit date cannot be before today.";

        public const string PlannedDateInvalid =
            "Enter the planned submit date as a valid date.";

        public const string NotEligible =
            "Only the Company IT Team or the Global IT Head can keep Change Request drafts.";

        public const string DraftNotFound =
            "That draft was not found. It may already have been submitted or deleted.";

        /// <summary>Null when the draft can be saved.</summary>
        public static string ValidateForSave(bool isChangeRequest, string title)
        {
            if (!isChangeRequest)
            {
                return NotChangeRequest;
            }

            var trimmed = (title ?? string.Empty).Trim();
            if (trimmed.Length == 0)
            {
                return TitleRequired;
            }

            return trimmed.Length > TitleMaxLength ? TitleTooLong : null;
        }

        /// <summary>
        /// Null when the date is acceptable. A new or changed date may not be
        /// in the past; an unchanged date on an old draft stays valid so an
        /// overdue draft can still be edited.
        /// </summary>
        public static string PlannedDateError(
            DateTime? planned,
            DateTime? existing,
            DateTime today)
        {
            if (!planned.HasValue)
            {
                return null;
            }

            if (planned.Value.Date >= today.Date)
            {
                return null;
            }

            if (existing.HasValue && existing.Value.Date == planned.Value.Date)
            {
                return null;
            }

            return PlannedDateInPast;
        }

        /// <summary>
        /// Parses the yyyy-MM-dd value of an HTML date input. Blank means no date.
        /// Returns false for text that is not a date.
        /// </summary>
        public static bool TryParsePlannedDate(string text, out DateTime? planned)
        {
            planned = null;
            var value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return true;
            }

            DateTime parsed;
            if (!DateTime.TryParseExact(
                value,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsed))
            {
                return false;
            }

            planned = parsed.Date;
            return true;
        }

        public static bool IsOverdue(DateTime? planned, DateTime today)
        {
            return planned.HasValue && planned.Value.Date < today.Date;
        }

        public static int? DaysUntil(DateTime? planned, DateTime today)
        {
            if (!planned.HasValue)
            {
                return null;
            }

            return (int)(planned.Value.Date - today.Date).TotalDays;
        }

        /// <summary>Short text for the draft list.</summary>
        public static string DueLabel(DateTime? planned, DateTime today)
        {
            var days = DaysUntil(planned, today);
            if (!days.HasValue)
            {
                return "No date set";
            }

            if (days.Value == 0)
            {
                return "Due today";
            }

            if (days.Value > 0)
            {
                return "In " + Days(days.Value);
            }

            return "Overdue by " + Days(-days.Value);
        }

        /// <summary>
        /// Draft list order: dated drafts first, earliest date first, then
        /// undated drafts; the most recently saved wins a tie.
        /// </summary>
        public static int Compare(
            DateTime? plannedA,
            DateTime updatedA,
            DateTime? plannedB,
            DateTime updatedB)
        {
            if (plannedA.HasValue && !plannedB.HasValue)
            {
                return -1;
            }

            if (!plannedA.HasValue && plannedB.HasValue)
            {
                return 1;
            }

            if (plannedA.HasValue)
            {
                var byDate = plannedA.Value.Date.CompareTo(plannedB.Value.Date);
                if (byDate != 0)
                {
                    return byDate;
                }
            }

            return updatedB.CompareTo(updatedA);
        }

        private static string Days(int count)
        {
            return count.ToString(CultureInfo.InvariantCulture)
                + (count == 1 ? " day" : " days");
        }
    }
}
