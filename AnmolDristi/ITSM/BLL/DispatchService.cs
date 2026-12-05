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
            if (companyId <= 0)
            {
                return DispatchOutcome.FailCreate(SupportGroupRules.NoDestinationMessage);
            }

            // What: taxonomy covering the ticket nodes — a mapping applies when
            //       its Category matches and its SubCategory / Item is either
            //       blank (broader level) or equal to the ticket value.
            // Why:  Keeps the filter on IQueryable so EF6 emits it as SQL.
            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            // Company, taxonomy, and active-group filters stay on IQueryable
            // (AsNoTracking + Select) before materialization.
            var groups = context.SupportGroupMappings
                .AsNoTracking()
                .Where(m => m.IsActive
                    && m.CompanyId == companyId
                    && m.CategoryId == categoryId
                    && (m.SubCategoryId == null || m.SubCategoryId == subCategoryId)
                    && (m.ItemId == null || (hasItem && m.ItemId == itemKey))
                    && m.SupportGroup != null
                    && m.SupportGroup.IsActive
                    && m.SupportGroup.CompanyId == companyId)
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

            var individuals = LoadIndividuals(context, companyId, categoryId, subCategoryId, itemId);

            var companyDefaultGroupId = LoadCompanyDefaultGroupId(context, companyId);

            return SupportGroupRules.ResolveDispatch(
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
                context);
        }

        private static List<IndividualMappingRow> LoadIndividuals(
            ItsmDbContext context,
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId)
        {
            if (companyId <= 0)
            {
                return new List<IndividualMappingRow>();
            }

            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            return ProjectIndividuals(
                context.SupportMappings
                    .AsNoTracking()
                    .Where(m => m.IsActive
                        && m.CompanyId == companyId
                        && m.CategoryId == categoryId
                        && (m.SubCategoryId == null || m.SubCategoryId == subCategoryId)
                        && (m.ItemId == null || (hasItem && m.ItemId == itemKey))),
                context);
        }

        // What: Join to MST_UserMaster so eligibility fields come from the
        //       agent's current employee row, not the mapping.
        // Why:  SupportGroupRules requires AgentCompanyId + AgentStatus.
        private static List<IndividualMappingRow> ProjectIndividuals(
            IQueryable<SupportMapping> mappings,
            ItsmDbContext context)
        {
            return mappings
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
                        IsActive = m.IsActive
                    })
                .ToList();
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
