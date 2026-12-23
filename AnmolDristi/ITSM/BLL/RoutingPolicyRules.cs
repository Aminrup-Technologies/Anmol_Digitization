// ========================================================================
// When: 2026-12-21
// What: Branch routing layer policy rules: the built-in step order,
//       validation of a saved order, resolution of the order for a ticket
//       (request type → company "All types" → built-in default),
//       branch-routing applicability per request type and Parent Category,
//       and the per-ticket RoutingContext built from both (BuildContext).
// Why:  docs/itsm_branch_routing_layer_design.md §3.2, §3.3, §4.3, §4.5.
//       The built-in order is branch first (agent, then group, at
//       Sub-Category, Category, Parent Category), then the six Phase E
//       company-wide steps. The company default group and fail-closed are
//       not steps: SupportGroupRules always runs them last.
// Pure: no EF, no System.Web. C# 5 compatible. Unit tests compile this file.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>One step of a routing order (itsm.MST_RoutingPolicyStep).</summary>
    public sealed class RoutingPolicyStepRow
    {
        public int CompanyId { get; set; }

        /// <summary>Null = "All types".</summary>
        public int? RequestTypeId { get; set; }

        public int StepOrder { get; set; }

        /// <summary><see cref="RoutingPolicyRules.KindAgent"/> or <see cref="RoutingPolicyRules.KindGroup"/>.</summary>
        public string Kind { get; set; }

        /// <summary><see cref="RoutingPolicyRules.ScopeBranch"/> or <see cref="RoutingPolicyRules.ScopeCompany"/>.</summary>
        public string Scope { get; set; }

        /// <summary>
        /// <see cref="RoutingPolicyRules.LevelSubCategory"/>,
        /// <see cref="RoutingPolicyRules.LevelCategory"/> or
        /// <see cref="RoutingPolicyRules.LevelParent"/>.
        /// </summary>
        public string Level { get; set; }

        public bool IsActive { get; set; }
    }

    /// <summary>One row of itsm.MST_BranchRoutingApplicability.</summary>
    public sealed class BranchApplicabilityRow
    {
        public int CompanyId { get; set; }

        /// <summary>Null = all request types.</summary>
        public int? RequestTypeId { get; set; }

        /// <summary>Parent Category (itsm.MST_Category.Id).</summary>
        public int CategoryId { get; set; }

        public bool BranchRoutingApplies { get; set; }
    }

    /// <summary>
    /// A company's saved routing policy and applicability rows, loaded once
    /// and reused for every ticket of a list.
    /// </summary>
    public sealed class CompanyRoutingConfiguration
    {
        public CompanyRoutingConfiguration()
        {
            PolicyRows = new List<RoutingPolicyStepRow>();
            ApplicabilityRows = new List<BranchApplicabilityRow>();
        }

        public int CompanyId { get; set; }

        public List<RoutingPolicyStepRow> PolicyRows { get; set; }

        public List<BranchApplicabilityRow> ApplicabilityRows { get; set; }
    }

    public static class RoutingPolicyRules
    {
        public const string KindAgent = "Agent";
        public const string KindGroup = "Group";

        public const string ScopeBranch = "Branch";
        public const string ScopeCompany = "Company";

        // Stored level codes use the Create Ticket labels without spaces:
        // SubCategory = UI "Sub-Category" (entity Item), Category = UI
        // "Category" (entity SubCategory), Parent = UI "Parent Category"
        // (entity Category).
        public const string LevelSubCategory = "SubCategory";
        public const string LevelCategory = "Category";
        public const string LevelParent = "Parent";

        public const int StepCount = 12;

        public const string SourceRequestType = "Request type";
        public const string SourceCompany = "All types";
        public const string SourceDefault = "Built-in default";

        private static readonly string[] Kinds = { KindAgent, KindGroup };
        private static readonly string[] Scopes = { ScopeBranch, ScopeCompany };
        private static readonly string[] Levels = { LevelSubCategory, LevelCategory, LevelParent };

        /// <summary>
        /// Built-in branch-first order: branch agents, branch groups, company
        /// agents, company groups; each Sub-Category → Category → Parent.
        /// </summary>
        public static List<RoutingPolicyStepRow> DefaultSteps()
        {
            var steps = new List<RoutingPolicyStepRow>();
            foreach (var scope in Scopes)
            {
                foreach (var kind in Kinds)
                {
                    foreach (var level in Levels)
                    {
                        steps.Add(new RoutingPolicyStepRow
                        {
                            StepOrder = steps.Count + 1,
                            Kind = kind,
                            Scope = scope,
                            Level = level,
                            IsActive = true
                        });
                    }
                }
            }

            return steps;
        }

        /// <summary>
        /// Null when the list is a complete order: exactly the 12 distinct
        /// Kind / Scope / Level steps, StepOrder 1..12 with no gap or repeat.
        /// Otherwise a message for the admin.
        /// </summary>
        public static string Validate(IList<RoutingPolicyStepRow> steps)
        {
            if (steps == null || steps.Count != StepCount)
            {
                return "A routing order must list exactly " + StepCount + " steps.";
            }

            if (steps.Any(s => s == null))
            {
                return "A routing order cannot contain an empty step.";
            }

            foreach (var step in steps)
            {
                if (!Kinds.Contains(step.Kind, StringComparer.Ordinal)
                    || !Scopes.Contains(step.Scope, StringComparer.Ordinal)
                    || !Levels.Contains(step.Level, StringComparer.Ordinal))
                {
                    return "Step " + step.StepOrder + " has an unknown kind, scope or level.";
                }
            }

            var distinct = steps
                .Select(s => s.Kind + "|" + s.Scope + "|" + s.Level)
                .Distinct(StringComparer.Ordinal)
                .Count();
            if (distinct != StepCount)
            {
                return "Each agent / group, branch / company-wide and level combination must appear once.";
            }

            var orders = steps.Select(s => s.StepOrder).OrderBy(o => o).ToList();
            for (var i = 0; i < orders.Count; i++)
            {
                if (orders[i] != i + 1)
                {
                    return "Step positions must run from 1 to " + StepCount + " without gaps or repeats.";
                }
            }

            return null;
        }

        /// <summary>
        /// The order that applies to a ticket: the request type's saved list,
        /// else the company "All types" list, else the built-in default. A
        /// saved list that fails <see cref="Validate"/> is passed over, so a
        /// broken configuration can never remove routing steps.
        /// </summary>
        public static List<RoutingPolicyStepRow> ResolvePolicy(
            int companyId,
            int? requestTypeId,
            IEnumerable<RoutingPolicyStepRow> savedRows,
            out string source)
        {
            var rows = (savedRows ?? Enumerable.Empty<RoutingPolicyStepRow>())
                .Where(r => r != null && r.CompanyId == companyId)
                .ToList();

            if (requestTypeId.HasValue)
            {
                var typeRows = rows
                    .Where(r => r.RequestTypeId.HasValue && r.RequestTypeId.Value == requestTypeId.Value)
                    .ToList();
                if (typeRows.Count > 0 && Validate(typeRows) == null)
                {
                    source = SourceRequestType;
                    return typeRows.OrderBy(r => r.StepOrder).ToList();
                }
            }

            var companyRows = rows.Where(r => !r.RequestTypeId.HasValue).ToList();
            if (companyRows.Count > 0 && Validate(companyRows) == null)
            {
                source = SourceCompany;
                return companyRows.OrderBy(r => r.StepOrder).ToList();
            }

            source = SourceDefault;
            return DefaultSteps();
        }

        /// <summary>
        /// Whether branch steps apply for the request type and Parent
        /// Category: the request-type row, else the all-types row, else true.
        /// </summary>
        public static bool ResolveBranchApplies(
            int companyId,
            int? requestTypeId,
            int parentCategoryId,
            IEnumerable<BranchApplicabilityRow> rows)
        {
            var candidates = (rows ?? Enumerable.Empty<BranchApplicabilityRow>())
                .Where(r => r != null
                    && r.CompanyId == companyId
                    && r.CategoryId == parentCategoryId)
                .ToList();

            if (requestTypeId.HasValue)
            {
                var typeRow = candidates.FirstOrDefault(r =>
                    r.RequestTypeId.HasValue && r.RequestTypeId.Value == requestTypeId.Value);
                if (typeRow != null)
                {
                    return typeRow.BranchRoutingApplies;
                }
            }

            var allTypesRow = candidates.FirstOrDefault(r => !r.RequestTypeId.HasValue);
            return allTypesRow == null || allTypesRow.BranchRoutingApplies;
        }

        /// <summary>
        /// The routing context for one ticket: the policy for its request
        /// type, branch applicability for its Parent Category, and its service
        /// branch. A configuration of another company is ignored.
        /// </summary>
        public static RoutingContext BuildContext(
            CompanyRoutingConfiguration configuration,
            int companyId,
            int? requestTypeId,
            int parentCategoryId,
            int? serviceBranchId)
        {
            var ownConfiguration = configuration != null && configuration.CompanyId == companyId;

            string source;
            var steps = ResolvePolicy(
                companyId,
                requestTypeId,
                ownConfiguration ? configuration.PolicyRows : null,
                out source);
            return new RoutingContext
            {
                ServiceBranchId = serviceBranchId,
                Steps = steps,
                PolicySource = source,
                BranchRoutingApplies = ResolveBranchApplies(
                    companyId,
                    requestTypeId,
                    parentCategoryId,
                    ownConfiguration ? configuration.ApplicabilityRows : null)
            };
        }
    }
}
