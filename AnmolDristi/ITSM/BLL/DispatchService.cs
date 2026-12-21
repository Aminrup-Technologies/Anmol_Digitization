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
    /// Intelligent Dispatch Matrix — Phase E: eligible agent (Item → Category →
    /// Parent) → eligible group (Item → Category → Parent) → company default
    /// group → fail closed. Also hosts the mapped-agent helpers used by
    /// list / detail / update / access.
    /// </summary>
    public class DispatchService
    {
        /// <summary>
        /// Legacy wrapper: returns only the agent code (null on group win,
        /// unroutable, or unmapped). Company-scoped — the first argument is
        /// the COMPANY id, not a branch id. Prefer <see cref="ResolveDispatch(int,int,int,int?)"/>.
        /// </summary>
        public string ResolveAssignee(int companyId, int categoryId, int subCategoryId, int? itemId)
        {
            using (var context = new ItsmDbContext())
            {
                return ResolveAssignee(context, companyId, categoryId, subCategoryId, itemId);
            }
        }

        /// <summary>
        /// In-context agent resolution: the eligible mapped agent for the
        /// company and taxonomy node, or null. Eligibility is applied by
        /// <see cref="SupportGroupRules.ResolveEligibleAgent"/>.
        /// </summary>
        public static string ResolveAssignee(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            var individuals = LoadIndividuals(context, companyId, categoryId, subCategoryId, itemId);
            return ResolveEligibleAgentFromMappings(
                individuals, companyId, categoryId, subCategoryId, itemId);
        }

        /// <summary>
        /// Phase E create-time dispatch (company scope, no branch).
        /// </summary>
        public DispatchOutcome ResolveDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            using (var context = new ItsmDbContext())
            {
                return ResolveDispatch(context, companyId, categoryId, subCategoryId, itemId);
            }
        }

        /// <summary>
        /// Phase E create-time dispatch in an existing context. Callers must
        /// check <see cref="DispatchOutcome.IsRoutable"/> before persisting.
        /// </summary>
        internal static DispatchOutcome ResolveDispatch(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            return ExplainDispatch(
                context, companyId, categoryId, subCategoryId, itemId, false).Outcome;
        }

        /// <summary>
        /// The one dispatch implementation behind both ticket creation and the
        /// routing dry run. <paramref name="includeIneligible"/> only widens
        /// which rows are LOADED (inactive mappings, inactive or cross-company
        /// groups) so the trace can say why they were skipped; the rules never
        /// let such a row win, so the outcome is identical either way.
        /// Read-only.
        /// </summary>
        internal static DispatchTrace ExplainDispatch(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool includeIneligible)
        {
            if (companyId <= 0)
            {
                return SupportGroupRules.ExplainDispatch(
                    companyId, categoryId, subCategoryId, itemId, null, null, null);
            }

            // What: taxonomy covering the ticket nodes — a mapping applies when
            //       its Category matches and its SubCategory / Item is either
            //       blank (broader level) or equal to the ticket value.
            // Why:  Keeps the filter on IQueryable so EF6 emits it as SQL.
            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            // Company and taxonomy filters stay on IQueryable (AsNoTracking +
            // Select) before materialization. The live path additionally
            // filters active mappings / groups in SQL; the dry run loads them
            // too and lets the rules report why they are skipped.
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

            var groups = groupQuery
                .Select(m => new GroupMappingRow
                {
                    Id = m.Id,
                    CompanyId = m.CompanyId,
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

            var individuals = LoadIndividuals(
                context, companyId, categoryId, subCategoryId, itemId, includeIneligible);

            var companyDefaultGroupId = LoadCompanyDefaultGroupId(context, companyId);

            return SupportGroupRules.ExplainDispatch(
                companyId,
                categoryId,
                subCategoryId,
                itemId,
                groups,
                individuals,
                companyDefaultGroupId);
        }

        /// <summary>
        /// True when the actor is the eligible mapped agent for the company
        /// and taxonomy node. Branch is not an input.
        /// </summary>
        public static bool IsMappedAgent(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            string actorCode)
        {
            if (companyId <= 0 || string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            var resolved = ResolveAssignee(context, companyId, categoryId, subCategoryId, itemId);
            return !string.IsNullOrWhiteSpace(resolved)
                && string.Equals(resolved.Trim(), actorCode.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Company-scoped resolution over already-loaded rows (list queues
        /// load once and resolve per ticket). Rows must carry agent
        /// eligibility fields (see <see cref="LoadCompanyIndividuals"/>);
        /// inactive or cross-company agents are skipped by the rules.
        /// </summary>
        public static string ResolveEligibleAgentFromMappings(
            IEnumerable<IndividualMappingRow> mappings,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            return SupportGroupRules.ResolveEligibleAgent(
                companyId, categoryId, subCategoryId, itemId, mappings);
        }

        /// <summary>
        /// Kept name for existing callers. Branch cascade and IsBranchDefault
        /// are retired (Phase E); this now delegates to the company-scoped
        /// eligible-agent cascade (Item → Category → Parent Category).
        /// </summary>
        public static string ResolveFromMappings(
            IEnumerable<IndividualMappingRow> mappings,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            return ResolveEligibleAgentFromMappings(
                mappings, companyId, categoryId, subCategoryId, itemId);
        }

        /// <summary>
        /// All active mappings for the company joined to the agent's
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
        //       from the first mapping row alone).
        // Why:  SupportGroupRules requires AgentCompanyId + AgentStatus +
        //       ITSM_Agent role capability. Early empty mapping exit leaves
        //       AgentHoldsItsmAgentRole false (fail closed).
        private static List<IndividualMappingRow> ProjectIndividuals(
            IQueryable<SupportMapping> mappings,
            ItsmDbContext context,
            int companyId)
        {
            var rows = mappings
                .Join(
                    context.UserMasters.AsNoTracking(),
                    m => m.SupportAgentCode,
                    u => u.EmployeeCode,
                    (m, u) => new IndividualMappingRow
                    {
                        Id = m.Id,
                        CompanyId = m.CompanyId,
                        CategoryId = m.CategoryId,
                        SubCategoryId = m.SubCategoryId,
                        ItemId = m.ItemId,
                        SupportAgentCode = m.SupportAgentCode,
                        AgentCompanyId = u.CompanyId,
                        AgentStatus = u.EmployeeStatus,
                        IsActive = m.IsActive,
                        AgentHoldsItsmAgentRole = false
                    })
                .ToList();

            // L-1: empty mapping set — nothing to stamp; all remain false.
            if (rows.Count == 0 || companyId <= 0)
            {
                return rows;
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
