// ========================================================================
// When: 2026-12-04
// What: Phase E company-wide dispatch. Branch is no longer an input. Agent
//       mappings are loaded with a join to MST_UserMaster so eligibility
//       (Active status, same company) is evaluated by SupportGroupRules.
//       Group mappings carry ItemId. The active company default group is
//       passed as the final fallback. An unroutable result is returned as
//       IsRoutable=false; callers must fail before persisting.
// Why:  Owner-confirmed company-wide category routing. A ticket must never be
//       created without a destination, and an inactive or cross-company
//       agent must never win a ticket.
// When: 2026-12-08 (Decision A / Gate 1)
// What: ProjectIndividuals stamps AgentHoldsItsmAgentRole from RoleKey
//       ITSM_Agent only so ResolveEligibleAgent fails closed for mapped
//       employees who are Active but not ITSM Agents (ITSMAdmin alone
//       does not qualify).
// Why:  Automatic agent routing must use the same eligibility as manual
//       agent-path assignment.
// When: 2026-12-21 (branch routing layer)
// What: Every dispatch and mapped-agent decision goes through
//       SupportGroupRules.ExplainRoutedDispatch with a RoutingContext: the
//       ticket's service branch, the company's routing policy for the
//       request type, and the branch applicability flag of the Parent
//       Category. Mapping rows carry their BranchId; agent rows carry the
//       agent's home branch (resolved only when a branch-scoped row is
//       loaded). Without a service branch, branch steps do not apply and
//       company steps use only rows with no BranchId.
// Why:  docs/itsm_branch_routing_layer_design.md §3.2–§3.4. The Phase E
//       rules ignore BranchId, so a branch-scoped row passed to them would
//       act company-wide; no caller may use them once BranchId is loaded.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Intelligent Dispatch Matrix with the branch routing layer: the steps
    /// of the resolved routing policy (built-in default: branch agents,
    /// branch groups, company agents, company groups), then the company
    /// default group, then fail closed. Also hosts the mapped-agent helpers
    /// used by list / detail / update / access.
    /// </summary>
    public class DispatchService
    {
        /// <summary>
        /// Legacy wrapper: returns only the agent code (null on group win,
        /// unroutable, or unmapped) for a ticket with no service branch and no
        /// request type. Company-scoped — the first argument is the COMPANY id.
        /// </summary>
        public string ResolveAssignee(int companyId, int categoryId, int subCategoryId, int? itemId)
        {
            using (var context = new ItsmDbContext())
            {
                return ResolveMappedAgent(context, companyId, null, null, categoryId, subCategoryId, itemId);
            }
        }

        /// <summary>
        /// Create-time dispatch for a ticket with no service branch and no
        /// request type.
        /// </summary>
        public DispatchOutcome ResolveDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            using (var context = new ItsmDbContext())
            {
                return ExplainDispatch(
                    context, companyId, categoryId, subCategoryId, itemId, false, null).Outcome;
            }
        }

        /// <summary>
        /// The one dispatch implementation behind both ticket creation and the
        /// routing dry run. <paramref name="includeIneligible"/> only widens
        /// which rows are LOADED (inactive mappings, inactive or cross-company
        /// groups) so the trace can say why they were skipped; the rules never
        /// let such a row win, so the outcome is identical either way.
        /// A null <paramref name="routing"/> means no service branch and the
        /// company's "All types" policy. Read-only.
        /// </summary>
        internal static DispatchTrace ExplainDispatch(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool includeIneligible,
            RoutingContext routing)
        {
            if (routing == null)
            {
                routing = LoadRoutingContext(context, companyId, null, categoryId, null);
            }

            if (companyId <= 0)
            {
                return SupportGroupRules.ExplainRoutedDispatch(
                    companyId, categoryId, subCategoryId, itemId, null, null, null, routing);
            }

            var groups = LoadGroups(context, companyId, categoryId, subCategoryId, itemId, includeIneligible);
            var individuals = LoadIndividuals(
                context, companyId, categoryId, subCategoryId, itemId, includeIneligible);
            var companyDefaultGroupId = LoadCompanyDefaultGroupId(context, companyId);

            return SupportGroupRules.ExplainRoutedDispatch(
                companyId,
                categoryId,
                subCategoryId,
                itemId,
                groups,
                individuals,
                companyDefaultGroupId,
                routing);
        }

        /// <summary>
        /// The agent routing would assign for the ticket's request type and
        /// service branch, or null when a group, the company default, or
        /// nothing wins.
        /// </summary>
        public static string ResolveMappedAgent(
            ItsmDbContext context,
            int companyId,
            int? requestTypeId,
            int? serviceBranchId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            if (companyId <= 0)
            {
                return null;
            }

            var routing = LoadRoutingContext(context, companyId, requestTypeId, categoryId, serviceBranchId);
            return SupportGroupRules.ResolveRoutedAgent(
                companyId,
                categoryId,
                subCategoryId,
                itemId,
                LoadGroups(context, companyId, categoryId, subCategoryId, itemId, false),
                LoadIndividuals(context, companyId, categoryId, subCategoryId, itemId),
                routing);
        }

        /// <summary>
        /// True when the actor is the agent routing would assign for the
        /// ticket's company, request type, service branch and taxonomy node.
        /// </summary>
        public static bool IsMappedAgent(
            ItsmDbContext context,
            int companyId,
            int? requestTypeId,
            int? serviceBranchId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            string actorCode)
        {
            if (companyId <= 0 || string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            var resolved = ResolveMappedAgent(
                context, companyId, requestTypeId, serviceBranchId, categoryId, subCategoryId, itemId);
            return !string.IsNullOrWhiteSpace(resolved)
                && string.Equals(resolved.Trim(), actorCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolution over already-loaded rows (list queues load once and
        /// resolve per ticket). Rows must come from
        /// <see cref="LoadCompanyIndividuals"/> and
        /// <see cref="LoadCompanyGroups"/>.
        /// </summary>
        public static string ResolveMappedAgentFromRows(
            IEnumerable<IndividualMappingRow> individuals,
            IEnumerable<GroupMappingRow> groups,
            CompanyRoutingConfiguration configuration,
            int companyId,
            int? requestTypeId,
            int? serviceBranchId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            var routing = RoutingPolicyRules.BuildContext(
                configuration, companyId, requestTypeId, categoryId, serviceBranchId);
            return SupportGroupRules.ResolveRoutedAgent(
                companyId, categoryId, subCategoryId, itemId, groups, individuals, routing);
        }

        /// <summary>
        /// All active agent mappings for the company joined to the agent's
        /// MST_UserMaster row (CompanyId, EmployeeStatus). Used by list queues.
        /// </summary>
        public static List<IndividualMappingRow> LoadCompanyIndividuals(
            ItsmDbContext context,
            int companyId)
        {
            if (companyId <= 0)
            {
                return new List<IndividualMappingRow>();
            }

            return ProjectIndividuals(
                context.SupportMappings
                    .AsNoTracking()
                    .Where(m => m.IsActive
                        && m.CompanyId == companyId
                        && m.CategoryId != null),
                context,
                companyId);
        }

        /// <summary>
        /// All active group mappings of active same-company groups. Used by
        /// list queues: under a saved policy, or for a ticket with a service
        /// branch, a group step can come before an agent step.
        /// </summary>
        public static List<GroupMappingRow> LoadCompanyGroups(
            ItsmDbContext context,
            int companyId)
        {
            if (companyId <= 0)
            {
                return new List<GroupMappingRow>();
            }

            return ProjectGroups(
                context.SupportGroupMappings
                    .AsNoTracking()
                    .Where(m => m.CompanyId == companyId
                        && m.IsActive
                        && m.SupportGroup != null
                        && m.SupportGroup.IsActive
                        && m.SupportGroup.CompanyId == companyId));
        }

        /// <summary>The company's saved routing policy and applicability rows.</summary>
        public static CompanyRoutingConfiguration LoadRoutingConfiguration(
            ItsmDbContext context,
            int companyId)
        {
            var configuration = new CompanyRoutingConfiguration { CompanyId = companyId };
            if (context == null || companyId <= 0)
            {
                return configuration;
            }

            configuration.PolicyRows = context.RoutingPolicySteps
                .AsNoTracking()
                .Where(s => s.CompanyId == companyId)
                .Select(s => new RoutingPolicyStepRow
                {
                    CompanyId = s.CompanyId,
                    RequestTypeId = s.RequestTypeId,
                    StepOrder = s.StepOrder,
                    Kind = s.Kind,
                    Scope = s.Scope,
                    Level = s.Level,
                    IsActive = s.IsActive
                })
                .ToList();

            configuration.ApplicabilityRows = context.BranchRoutingApplicabilities
                .AsNoTracking()
                .Where(a => a.CompanyId == companyId)
                .Select(a => new BranchApplicabilityRow
                {
                    CompanyId = a.CompanyId,
                    RequestTypeId = a.RequestTypeId,
                    CategoryId = a.CategoryId,
                    BranchRoutingApplies = a.BranchRoutingApplies
                })
                .ToList();

            return configuration;
        }

        /// <summary>Loads the configuration and builds one ticket's routing context.</summary>
        public static RoutingContext LoadRoutingContext(
            ItsmDbContext context,
            int companyId,
            int? requestTypeId,
            int parentCategoryId,
            int? serviceBranchId)
        {
            return RoutingPolicyRules.BuildContext(
                LoadRoutingConfiguration(context, companyId),
                companyId,
                requestTypeId,
                parentCategoryId,
                serviceBranchId);
        }

        // What: taxonomy covering the ticket nodes — a mapping applies when
        //       its Category matches and its SubCategory / Item is either
        //       blank (broader level) or equal to the ticket value.
        // Why:  Keeps the filter on IQueryable so EF6 emits it as SQL. The
        //       live path also filters active mappings / groups in SQL; the
        //       dry run loads them too and lets the rules say why they are
        //       skipped. Branch scope is decided by the rules, not here.
        private static List<GroupMappingRow> LoadGroups(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool includeIneligible)
        {
            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            var groupQuery = context.SupportGroupMappings
                .AsNoTracking()
                .Where(m => m.CompanyId == companyId
                    && m.CategoryId == categoryId
                    && (m.SubCategoryId == null || m.SubCategoryId == subCategoryId)
                    && (m.ItemId == null || (hasItem && m.ItemId == itemKey)));
            if (!includeIneligible)
            {
                groupQuery = groupQuery.Where(m => m.IsActive
                    && m.SupportGroup != null
                    && m.SupportGroup.IsActive
                    && m.SupportGroup.CompanyId == companyId);
            }

            return ProjectGroups(groupQuery);
        }

        private static List<GroupMappingRow> ProjectGroups(IQueryable<SupportGroupMapping> mappings)
        {
            return mappings
                .Select(m => new GroupMappingRow
                {
                    Id = m.Id,
                    CompanyId = m.CompanyId,
                    BranchId = m.BranchId,
                    CategoryId = m.CategoryId,
                    SubCategoryId = m.SubCategoryId,
                    ItemId = m.ItemId,
                    SupportGroupId = m.SupportGroupId,
                    IsActive = m.IsActive,
                    SupportGroupIsActive = m.SupportGroup != null && m.SupportGroup.IsActive,
                    SupportGroupCompanyId = m.SupportGroup != null
                        ? (int?)m.SupportGroup.CompanyId
                        : null,
                    SupportGroupName = m.SupportGroup != null ? m.SupportGroup.Name : null
                })
                .ToList();
        }

        private static List<IndividualMappingRow> LoadIndividuals(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool includeInactive = false)
        {
            if (companyId <= 0)
            {
                return new List<IndividualMappingRow>();
            }

            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            var query = context.SupportMappings
                .AsNoTracking()
                .Where(m => m.CompanyId == companyId
                    && m.CategoryId == categoryId
                    && (m.SubCategoryId == null || m.SubCategoryId == subCategoryId)
                    && (m.ItemId == null || (hasItem && m.ItemId == itemKey)));
            if (!includeInactive)
            {
                query = query.Where(m => m.IsActive);
            }

            return ProjectIndividuals(query, context, companyId);
        }

        // What: Join to MST_UserMaster so eligibility fields come from the
        //       agent's current employee row, not the mapping. Gate 1 then
        //       stamps AgentHoldsItsmAgentRole from ITSM_Agent RoleKey only
        //       using the caller-supplied companyId (L-1: never infer company
        //       from the first mapping row alone). When any row is branch
        //       scoped, each agent's home branch is resolved from the legacy
        //       MST_UserMaster.BranchId (Branch_ID) to MST_Branch.Id.
        // Why:  SupportGroupRules requires AgentCompanyId + AgentStatus +
        //       ITSM_Agent role capability, and a branch step requires the
        //       agent to be based in that branch (O-3) unless the mapping
        //       carries a home-branch override. Early empty mapping
        //       exit leaves AgentHoldsItsmAgentRole false (fail closed).
        private static List<IndividualMappingRow> ProjectIndividuals(
            IQueryable<SupportMapping> mappings,
            ItsmDbContext context,
            int companyId)
        {
            var loaded = mappings
                .Join(
                    context.UserMasters.AsNoTracking(),
                    m => m.SupportAgentCode,
                    u => u.EmployeeCode,
                    (m, u) => new
                    {
                        m.Id,
                        m.CompanyId,
                        m.BranchId,
                        m.CategoryId,
                        m.SubCategoryId,
                        m.ItemId,
                        m.SupportAgentCode,
                        AgentCompanyId = u.CompanyId,
                        AgentStatus = u.EmployeeStatus,
                        m.IsActive,
                        AgentLegacyBranchId = u.BranchId
                    })
                .ToList();

            var rows = loaded
                .Select(x => new IndividualMappingRow
                {
                    Id = x.Id,
                    CompanyId = x.CompanyId,
                    BranchId = x.BranchId,
                    CategoryId = x.CategoryId,
                    SubCategoryId = x.SubCategoryId,
                    ItemId = x.ItemId,
                    SupportAgentCode = x.SupportAgentCode,
                    AgentCompanyId = x.AgentCompanyId,
                    AgentStatus = x.AgentStatus,
                    IsActive = x.IsActive,
                    AgentHoldsItsmAgentRole = false
                })
                .ToList();

            // L-1: empty mapping set — nothing to stamp; all remain false.
            if (rows.Count == 0 || companyId <= 0)
            {
                return rows;
            }

            if (rows.Any(r => r.BranchId.HasValue))
            {
                var branchIds = ServiceBranchData.ResolveBranchIds(
                    context, loaded.Select(x => x.AgentLegacyBranchId));
                var overrides = SupportMappingHomeBranchOverrideAccess.LoadByCompany(
                    context, companyId);
                for (var i = 0; i < rows.Count; i++)
                {
                    int branchId;
                    rows[i].AgentHomeBranchId = branchIds.TryGetValue(loaded[i].AgentLegacyBranchId, out branchId)
                        ? (int?)branchId
                        : null;
                    SupportMappingHomeBranchOverrideRow stored;
                    if (overrides.TryGetValue(rows[i].Id, out stored) && stored != null)
                    {
                        rows[i].AllowOtherHomeBranch = stored.AllowOtherHomeBranch;
                    }
                }
            }

            var agentCodes = ItsmTicketAccess.LoadItsmAgentEmployeeCodes(context, companyId);
            for (var i = 0; i < rows.Count; i++)
            {
                var code = SupportGroupRules.NormalizeEmployeeCode(rows[i].SupportAgentCode);
                rows[i].AgentHoldsItsmAgentRole = code != null && agentCodes.Contains(code);
            }

            return rows;
        }

        // What: Active company default group Id, or null when none.
        // Why:  Final fallback before fail-closed. Lowest Id wins if more than
        //       one is (mis)configured, so the result stays deterministic.
        //       Reused by reopen ownership fallback (same selection rules).
        internal static int? LoadCompanyDefaultGroupId(ItsmDbContext context, int companyId)
        {
            if (context == null || companyId <= 0)
            {
                return null;
            }

            return context.SupportGroups
                .AsNoTracking()
                .Where(g => g.CompanyId == companyId
                    && g.IsActive
                    && g.IsCompanyDefault)
                .OrderBy(g => g.Id)
                .Select(g => (int?)g.Id)
                .FirstOrDefault();
        }
    }
}
