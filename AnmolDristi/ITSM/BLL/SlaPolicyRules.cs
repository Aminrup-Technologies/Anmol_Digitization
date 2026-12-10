// ========================================================================
// When: 2026-11-26
// What: Pure R7 SLA policy matching — specificity, ties, pause membership.
// Why:  Admin validation and ticket bind share one deterministic rule set.
//       No EF, no System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class SlaApplicabilityRow
    {
        public int Id { get; set; }

        public int PolicyId { get; set; }

        public int? BranchId { get; set; }

        public int? RequestTypeId { get; set; }

        public int? PriorityId { get; set; }

        public int? CategoryId { get; set; }

        public int? SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? SupportGroupId { get; set; }

        public bool IsActive { get; set; }

        /// <summary>
        /// Policy effective window (optional on pure dimension rows).
        /// When unset, admin ambiguity treats the row as open-ended.
        /// </summary>
        public DateTime? PolicyEffectiveFrom { get; set; }

        public DateTime? PolicyEffectiveTo { get; set; }
    }

    public sealed class SlaTicketDimensions
    {
        public int CompanyId { get; set; }

        public int BranchId { get; set; }

        public int RequestTypeId { get; set; }

        public int PriorityId { get; set; }

        public int CategoryId { get; set; }

        public int SubCategoryId { get; set; }

        public int? ItemId { get; set; }

        public int? SupportGroupId { get; set; }
    }

    public static class SlaPolicyRules
    {
        public static int SpecificityScore(SlaApplicabilityRow row)
        {
            if (row == null)
            {
                return 0;
            }

            var score = 0;
            if (row.ItemId.HasValue) score += 32;
            if (row.SubCategoryId.HasValue) score += 16;
            if (row.CategoryId.HasValue) score += 8;
            if (row.PriorityId.HasValue) score += 4;
            if (row.RequestTypeId.HasValue) score += 2;
            if (row.BranchId.HasValue) score += 2;
            if (row.SupportGroupId.HasValue) score += 2;
            return score;
        }

        public static bool Matches(SlaApplicabilityRow row, SlaTicketDimensions ticket)
        {
            if (row == null || ticket == null || !row.IsActive)
            {
                return false;
            }

            return MatchesOptional(row.BranchId, ticket.BranchId)
                && MatchesOptional(row.RequestTypeId, ticket.RequestTypeId)
                && MatchesOptional(row.PriorityId, ticket.PriorityId)
                && MatchesOptional(row.CategoryId, ticket.CategoryId)
                && MatchesOptional(row.SubCategoryId, ticket.SubCategoryId)
                && MatchesOptionalNullable(row.ItemId, ticket.ItemId)
                && MatchesOptionalNullable(row.SupportGroupId, ticket.SupportGroupId);
        }

        /// <summary>
        /// Returns winning policy id, or null if none / ambiguous tie.
        /// </summary>
        public static int? ResolvePolicyId(
            IEnumerable<SlaApplicabilityRow> rows,
            SlaTicketDimensions ticket,
            out string ambiguityError)
        {
            ambiguityError = null;
            var matched = (rows ?? Enumerable.Empty<SlaApplicabilityRow>())
                .Where(r => Matches(r, ticket))
                .Select(r => new { Row = r, Score = SpecificityScore(r) })
                .OrderByDescending(x => x.Score)
                .ThenBy(x => x.Row.PolicyId)
                .ToList();

            if (matched.Count == 0)
            {
                return null;
            }

            var top = matched[0];
            if (matched.Count > 1
                && matched[1].Score == top.Score
                && matched[1].Row.PolicyId != top.Row.PolicyId)
            {
                ambiguityError = "Ambiguous SLA policy match at specificity "
                    + top.Score + ".";
                return null;
            }

            return top.Row.PolicyId;
        }

        public static bool IsPauseStatus(IEnumerable<string> configured, string statusName)
        {
            if (string.IsNullOrWhiteSpace(statusName) || configured == null)
            {
                return false;
            }

            return configured.Any(s =>
                !string.IsNullOrWhiteSpace(s)
                && string.Equals(s.Trim(), statusName.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static bool IsQualifyingSupportResponse(
            string actorCode,
            string requesterCode,
            bool isInternalComment)
        {
            if (isInternalComment)
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(actorCode) || string.IsNullOrWhiteSpace(requesterCode))
            {
                return false;
            }

            return !string.Equals(
                actorCode.Trim(),
                requesterCode.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when two applicability rows can both match the same ticket
        /// (no conflicting non-null dimension values).
        /// </summary>
        public static bool AreCompatible(SlaApplicabilityRow a, SlaApplicabilityRow b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            return Compatible(a.BranchId, b.BranchId)
                && Compatible(a.RequestTypeId, b.RequestTypeId)
                && Compatible(a.PriorityId, b.PriorityId)
                && Compatible(a.CategoryId, b.CategoryId)
                && Compatible(a.SubCategoryId, b.SubCategoryId)
                && Compatible(a.ItemId, b.ItemId)
                && Compatible(a.SupportGroupId, b.SupportGroupId);
        }

        /// <summary>
        /// Admin gate: same specificity + compatible filters across different
        /// policies whose effective windows overlap ⇒ future tickets can tie.
        /// Aligns with runtime ResolvePolicyId (which only loads overlapping windows).
        /// </summary>
        public static string DetectAdminAmbiguity(IEnumerable<SlaApplicabilityRow> rows)
        {
            var list = (rows ?? Enumerable.Empty<SlaApplicabilityRow>())
                .Where(r => r != null && r.IsActive)
                .ToList();

            for (var i = 0; i < list.Count; i++)
            {
                for (var j = i + 1; j < list.Count; j++)
                {
                    if (list[i].PolicyId == list[j].PolicyId)
                    {
                        continue;
                    }

                    if (!ApplicabilityWindowsOverlap(list[i], list[j]))
                    {
                        continue;
                    }

                    if (SpecificityScore(list[i]) != SpecificityScore(list[j]))
                    {
                        continue;
                    }

                    if (AreCompatible(list[i], list[j]))
                    {
                        return "Ambiguous SLA applicability: "
                            + FormatPolicyRef(list[i].PolicyId) + " and "
                            + FormatPolicyRef(list[j].PolicyId)
                            + " share compatible filters at specificity "
                            + SpecificityScore(list[i]) + ".";
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// True when two applicability rows' policy windows can both be live
        /// for some instant. Missing From is treated as the beginning of time;
        /// missing To remains open-ended.
        /// </summary>
        public static bool ApplicabilityWindowsOverlap(SlaApplicabilityRow a, SlaApplicabilityRow b)
        {
            if (a == null || b == null)
            {
                return false;
            }

            var aFrom = a.PolicyEffectiveFrom ?? DateTime.MinValue;
            var bFrom = b.PolicyEffectiveFrom ?? DateTime.MinValue;
            return EffectiveWindowsOverlap(aFrom, a.PolicyEffectiveTo, bFrom, b.PolicyEffectiveTo);
        }

        /// <summary>
        /// User-facing policy label. Non-positive ids are pre-persist candidates —
        /// never surface sentinel values such as int.MinValue.
        /// </summary>
        public static string FormatPolicyRef(int policyId)
        {
            return policyId > 0 ? ("policy " + policyId) : "the new policy";
        }

        /// <summary>
        /// Effective windows overlap (null EffectiveTo = open-ended).
        /// </summary>
        public static bool EffectiveWindowsOverlap(
            DateTime aFrom,
            DateTime? aTo,
            DateTime bFrom,
            DateTime? bTo)
        {
            var aEnd = aTo ?? DateTime.MaxValue;
            var bEnd = bTo ?? DateTime.MaxValue;
            return aFrom <= bEnd && bFrom <= aEnd;
        }

        /// <summary>
        /// Same predicate as ticket bind: EffectiveFrom &lt;= at and open-ended or EffectiveTo &gt;= at.
        /// </summary>
        public static bool IsPolicyEffectiveAt(DateTime effectiveFrom, DateTime? effectiveTo, DateTime at)
        {
            return effectiveFrom <= at
                && (!effectiveTo.HasValue || effectiveTo.Value >= at);
        }

        public static bool SameApplicabilityDimensions(SlaApplicabilityRow left, SlaApplicabilityRow right)
        {
            if (left == null || right == null)
            {
                return false;
            }

            return left.BranchId == right.BranchId
                && left.RequestTypeId == right.RequestTypeId
                && left.PriorityId == right.PriorityId
                && left.CategoryId == right.CategoryId
                && left.SubCategoryId == right.SubCategoryId
                && left.ItemId == right.ItemId
                && left.SupportGroupId == right.SupportGroupId;
        }

        /// <summary>
        /// Pre-persist applicability gate: identical active dimensions or DetectAdminAmbiguity.
        /// Soft-removed (IsActive=false) rows must be excluded by the caller.
        /// Ambiguity considers effective-window overlap only.
        /// Returns null when the candidate is acceptable.
        /// </summary>
        public static string ValidateApplicabilityCandidate(
            IEnumerable<SlaApplicabilityRow> existingActive,
            SlaApplicabilityRow candidate)
        {
            if (candidate == null || !candidate.IsActive)
            {
                return "Applicability candidate must be active.";
            }

            var existing = (existingActive ?? Enumerable.Empty<SlaApplicabilityRow>())
                .Where(r => r != null && r.IsActive)
                .ToList();

            if (existing.Any(r => SameApplicabilityDimensions(r, candidate)
                && r.PolicyId == candidate.PolicyId
                && ApplicabilityWindowsOverlap(r, candidate)))
            {
                return "An identical active applicability rule already exists.";
            }

            var combined = new List<SlaApplicabilityRow>(existing) { candidate };
            return DetectAdminAmbiguity(combined);
        }

        private static bool MatchesOptional(int? filter, int actual)
        {
            return !filter.HasValue || filter.Value == actual;
        }

        private static bool MatchesOptionalNullable(int? filter, int? actual)
        {
            if (!filter.HasValue)
            {
                return true;
            }

            return actual.HasValue && filter.Value == actual.Value;
        }

        private static bool Compatible(int? left, int? right)
        {
            return !left.HasValue || !right.HasValue || left.Value == right.Value;
        }
    }
}
