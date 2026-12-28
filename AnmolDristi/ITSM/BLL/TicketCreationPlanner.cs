// ========================================================================
// When: 2026-12-21
// What: Create-ticket DECISIONS extracted from TicketService.CreateTicket so
//       that ticket creation and the read-only Routing Dry Run page run the
//       very same code: requester checks, request type, Change Request gate,
//       taxonomy availability, dispatch, approval seeding, IT Head checks and
//       the initial status. Nothing here writes: no SaveChanges, no ticket
//       number, no approval / audit / notification / SLA rows.
// Why:  A dry run that re-implemented the rules would drift from real
//       creation. TicketService now calls this planner and persists only
//       what it returns, with the same checks, order and error text as before.
// Phases are separate so CreateTicket keeps its original order and diagnostic
// stages: (1) requester, (2) request type / gate / availability, then the
// caller's priority calculation, then (3) routing, approvals, status.
// Each phase is a no-op once the plan is blocked; the first block wins.
// When: 2026-12-21 (branch routing layer)
// What: Phase 1 also validates the service branch (PlanServiceBranch): with
//       no enrolled branch it is null; otherwise it must be one of the
//       company's active enrolled branches. Phase 3 routes with the request
//       type, the Parent Category and the service branch.
// Why:  docs/itsm_branch_routing_layer_design.md §3.1–§3.3 (O-1, O-8).
// When: 2026-12-28
// What: Master Data (MD) requests have their own fixed approval route
//       (MasterDataApprovalRules) and are raised only by SkuRequestService,
//       so Create Ticket still refuses them. IR / SR / CR are unchanged.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    internal sealed class TicketCreationPlanStep
    {
        public const string Pass = "Pass";
        public const string Info = "Info";
        public const string Blocked = "Blocked";

        public string Stage { get; set; }

        /// <summary><see cref="Pass"/>, <see cref="Info"/> or <see cref="Blocked"/>.</summary>
        public string Status { get; set; }

        public string Detail { get; set; }
    }

    internal sealed class TicketCreationPlan
    {
        public TicketCreationPlan()
        {
            Steps = new List<TicketCreationPlanStep>();
        }

        public List<TicketCreationPlanStep> Steps { get; private set; }

        public bool IsBlocked
        {
            get { return BlockMessage != null; }
        }

        /// <summary>Exact message ticket creation throws when blocked.</summary>
        public string BlockMessage { get; private set; }

        public string BlockStage { get; private set; }

        public UserMaster Requester { get; set; }

        /// <summary>MST_Branch.Id for Tickets.BranchId (reporting only).</summary>
        public int ResolvedBranchId { get; set; }

        public int? ResolvedPlantId { get; set; }

        /// <summary>MST_Branch.Id for Tickets.ServiceBranchId; null = none.</summary>
        public int? ServiceBranchId { get; set; }

        public RequestType RequestType { get; set; }

        /// <summary>The routing context the dispatch was evaluated with.</summary>
        public RoutingContext Routing { get; set; }

        public DispatchTrace Dispatch { get; set; }

        public ReportingManagerValidity ManagerValidity { get; set; }

        public bool RequesterIsGlobalItHead { get; set; }

        public bool SeedManagerApproval { get; set; }

        public bool SeedItHeadApproval { get; set; }

        /// <summary>True when an IT Head row is seeded but skipped (same person as Manager).</summary>
        public bool SkipDuplicateItHead { get; set; }

        /// <summary>SR with the Manager flag whose Manager row was dropped (QUEUE-1).</summary>
        public bool ManagerRowOmitted { get; set; }

        public string ItHeadCode { get; set; }

        /// <summary>MD only: a QA owner row is seeded after the Manager row.</summary>
        public bool SeedMasterOwnerApproval { get; set; }

        public string MasterOwnerCode { get; set; }

        /// <summary>MD only: why the route is not Manager then QA owner; else null.</summary>
        public string ApprovalNote { get; set; }

        public int StatusId { get; set; }

        public string StatusName { get; set; }

        public void AddStep(string stage, string status, string detail)
        {
            Steps.Add(new TicketCreationPlanStep
            {
                Stage = stage,
                Status = status,
                Detail = detail
            });
        }

        /// <summary>Records the first block; later blocks are ignored.</summary>
        public void Block(string stage, string message)
        {
            if (IsBlocked)
            {
                return;
            }

            BlockStage = stage;
            BlockMessage = message;
            AddStep(stage, TicketCreationPlanStep.Blocked, message);
        }
    }

    internal static class TicketCreationPlanner
    {
        /// <summary>
        /// Phases 1-3 in order, for the read-only dry run. Ticket creation
        /// calls the phases itself so the priority calculation keeps its place.
        /// </summary>
        public static TicketCreationPlan Plan(
            ItsmDbContext context,
            string requesterCode,
            int? serviceBranchId,
            int requestTypeId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool diagnostic)
        {
            var plan = BeginPlan(context, requesterCode);
            PlanServiceBranch(context, plan, serviceBranchId, false);
            PlanRequestType(context, plan, requestTypeId, categoryId, subCategoryId, itemId);
            PlanDestinationAndApprovals(context, plan, categoryId, subCategoryId, itemId, diagnostic);
            return plan;
        }

        // ── Phase 1: requester / branch ──────────────────────────────────
        public static TicketCreationPlan BeginPlan(ItsmDbContext context, string requesterCode)
        {
            var plan = new TicketCreationPlan();

            var requester = context.UserMasters
                .AsNoTracking()
                .FirstOrDefault(u => u.EmployeeCode == requesterCode);

            if (requester == null)
            {
                plan.Block(
                    "Requester",
                    "Requester was not found in MST_UserMaster for code: " + requesterCode);
                return plan;
            }

            plan.Requester = requester;

            if (!requester.CompanyId.HasValue || requester.CompanyId.Value <= 0)
            {
                plan.Block(
                    "Requester",
                    "Requester has no CompanyId on MST_UserMaster; ticket creation is blocked for tenant isolation.");
                return plan;
            }

            if (requester.EmployeeStatus != "Active")
            {
                plan.Block("Requester", "Only an active employee can create a ticket.");
                return plan;
            }

            var branch = context.Branches
                .AsNoTracking()
                .FirstOrDefault(b => b.Branch_ID == requester.BranchId);

            if (branch == null)
            {
                plan.Block(
                    "Requester",
                    "Requester BranchId " + requester.BranchId
                    + " does not resolve to MST_Branch.Branch_ID for EmployeeCode: "
                    + requester.EmployeeCode + ".");
                return plan;
            }

            plan.ResolvedBranchId = branch.Id;
            plan.ResolvedPlantId = ResolvePlantId(context, requester.PlantId);
            plan.AddStep(
                "Requester",
                TicketCreationPlanStep.Pass,
                "Active employee of company " + requester.CompanyId.Value + " with a resolvable branch.");
            return plan;
        }

        /// <summary>
        /// Validates the service branch against the company's active enrolled
        /// branches (<see cref="ServiceBranchRules.ValidateChoice"/>). With
        /// none enrolled the branch is null and no step is added, so the plan
        /// is unchanged for such a company (O-8). With
        /// <paramref name="preselectWhenMissing"/> a missing choice takes the
        /// Create Ticket pre-selection (the home branch when enrolled); the
        /// read-only dry run uses this until it has its own selector.
        /// </summary>
        public static void PlanServiceBranch(
            ItsmDbContext context,
            TicketCreationPlan plan,
            int? chosenServiceBranchId,
            bool preselectWhenMissing)
        {
            if (plan.IsBlocked)
            {
                return;
            }

            var enrolled = ServiceBranchData.LoadEnrolledBranchIds(
                context, plan.Requester.CompanyId.Value);
            if (!ServiceBranchRules.IsOffered(enrolled))
            {
                plan.ServiceBranchId = null;
                return;
            }

            var preselected = false;
            if (!chosenServiceBranchId.HasValue && preselectWhenMissing)
            {
                chosenServiceBranchId = ServiceBranchRules.DefaultServiceBranch(plan.ResolvedBranchId, enrolled);
                preselected = chosenServiceBranchId.HasValue;
            }

            var choice = ServiceBranchRules.ValidateChoice(chosenServiceBranchId, enrolled);
            if (!choice.IsValid)
            {
                plan.Block("Service branch", choice.Error);
                return;
            }

            plan.ServiceBranchId = choice.ServiceBranchId;
            plan.AddStep(
                "Service branch",
                TicketCreationPlanStep.Pass,
                ServiceBranchData.BranchText(context, choice.ServiceBranchId)
                + (preselected
                    ? " (the requester's home branch, pre-selected on Create Ticket)."
                    : " is an enrolled branch of the company."));
        }

        // ── Phase 2: request type, CR gate, taxonomy availability ─────────
        public static void PlanRequestType(
            ItsmDbContext context,
            TicketCreationPlan plan,
            int requestTypeId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool allowMasterData = false)
        {
            if (plan.IsBlocked)
            {
                return;
            }

            var requester = plan.Requester;
            var requestType = context.RequestTypes
                .AsNoTracking()
                .FirstOrDefault(r => r.Id == requestTypeId && r.IsActive);

            if (requestType == null)
            {
                plan.Block(
                    "Request type",
                    "Request type was not found, is inactive, or is not available for ticket creation: "
                    + requestTypeId);
                return;
            }

            plan.RequestType = requestType;
            plan.AddStep(
                "Request type",
                TicketCreationPlanStep.Pass,
                requestType.Code + " - " + requestType.Name + " is active.");

            if (ApprovalAuthorityRules.IsChangeRequest(requestType.Code))
            {
                var block = CompanyItTeamAccess.ChangeRequestBlockReason(
                    context,
                    requester.EmployeeCode,
                    requester.CompanyId.Value);
                if (block != null)
                {
                    plan.Block("Creation gate", block);
                    return;
                }

                plan.AddStep(
                    "Creation gate",
                    TicketCreationPlanStep.Pass,
                    "Active Company IT Team member or the Global IT Head: may raise a Change Request.");
            }
            else if (allowMasterData && MasterDataApprovalRules.IsMasterData(requestType.Code))
            {
                plan.AddStep(
                    "Creation gate",
                    TicketCreationPlanStep.Pass,
                    requestType.Code + " is raised from the SKU request window on the QA forms, not on Create Ticket.");
            }
            else if (!requestType.IsVisibleOnCreate)
            {
                plan.Block(
                    "Creation gate",
                    "Request type was not found, is inactive, or is not available for ticket creation: "
                    + requestTypeId);
                return;
            }
            else
            {
                plan.AddStep(
                    "Creation gate",
                    TicketCreationPlanStep.Pass,
                    requestType.Code + " is visible on Create Ticket.");
            }

            var availability = TicketMasterDataService.ValidateParentAvailability(
                context,
                requestType.Id,
                categoryId,
                subCategoryId,
                itemId);
            if (!availability.IsValid)
            {
                plan.Block("Taxonomy availability", availability.Error);
                return;
            }

            plan.AddStep(
                "Taxonomy availability",
                TicketCreationPlanStep.Pass,
                TicketMasterDataService.TaxonomyAvailabilityIsEnforced(context)
                    ? requestType.Code + " allows the selected Parent Category, Category and Sub-Category."
                    : "Not enforced: the availability catalog is empty, so every category is allowed.");
        }

        // ── Phase 3: dispatch, approvals, initial status ──────────────────
        public static void PlanDestinationAndApprovals(
            ItsmDbContext context,
            TicketCreationPlan plan,
            int categoryId,
            int subCategoryId,
            int? itemId,
            bool diagnostic)
        {
            if (plan.IsBlocked)
            {
                return;
            }

            var requester = plan.Requester;
            var requestType = plan.RequestType;

            // Routed dispatch: the request type's policy, the Parent
            // Category's branch applicability and the service branch (null
            // when none is enrolled, so only company-wide steps match).
            // The home branch (ResolvedBranchId) is not a routing input.
            // An unroutable result blocks here, before the ticket number is
            // generated and before any SaveChanges, so no ticket, number,
            // approval or audit row is written.
            var routing = DispatchService.LoadRoutingContext(
                context,
                requester.CompanyId.Value,
                requestType.Id,
                categoryId,
                plan.ServiceBranchId);
            plan.Routing = routing;
            var trace = DispatchService.ExplainDispatch(
                context,
                requester.CompanyId.Value,
                categoryId,
                subCategoryId,
                itemId,
                diagnostic,
                routing);
            plan.Dispatch = trace;
            if (!trace.Outcome.IsRoutable)
            {
                plan.Block("Routing", trace.Outcome.ConfigurationError);
                return;
            }

            plan.AddStep(
                "Routing",
                TicketCreationPlanStep.Pass,
                trace.Outcome.IsGroupQueue
                    ? "Routed to a support group queue (no assignee)."
                    : "Routed to agent " + trace.Outcome.AssigneeCode + ".");

            PlanApprovals(context, plan);
        }

        /// <summary>
        /// Approval seeding and the initial status for <see cref="TicketCreationPlan.Requester"/>
        /// and <see cref="TicketCreationPlan.RequestType"/>. Shared by ticket creation
        /// and the admin workflow restart (<see cref="WorkflowRetriggerService"/>), so a
        /// restart seeds exactly the approvers creation would seed today.
        /// </summary>
        public static void PlanApprovals(ItsmDbContext context, TicketCreationPlan plan)
        {
            if (plan.IsBlocked)
            {
                return;
            }

            var requester = plan.Requester;
            var requestType = plan.RequestType;

            if (MasterDataApprovalRules.IsMasterData(requestType.Code))
            {
                PlanMasterDataApprovals(context, plan);
                return;
            }

            // WHO-1 flags, then QUEUE-1 / C3.
            bool seedManagerApproval;
            bool seedItHeadApproval;
            string seedFailure;
            var managerValidity = ClassifyReportingManager(context, requester);
            plan.ManagerValidity = managerValidity;
            plan.RequesterIsGlobalItHead = IsRequesterGlobalItHead(context, requester.EmployeeCode);
            ApprovalSeedingRules.ResolveRuntimeSeeds(
                requestType.Code,
                requestType.RequiresManagerApproval,
                requestType.RequiresItHeadApproval,
                plan.RequesterIsGlobalItHead,
                managerValidity,
                out seedManagerApproval,
                out seedItHeadApproval,
                out seedFailure);
            if (seedFailure != null)
            {
                plan.Block("Approval plan", seedFailure);
                return;
            }

            plan.SeedManagerApproval = seedManagerApproval;
            plan.SeedItHeadApproval = seedItHeadApproval;
            plan.ManagerRowOmitted = ApprovalAuthorityRules.IsServiceRequest(requestType.Code)
                && requestType.RequiresManagerApproval
                && !seedManagerApproval
                && seedItHeadApproval
                && managerValidity != ReportingManagerValidity.Valid;

            string itHeadCode = null;
            var skipDuplicateItHead = false;
            if (seedItHeadApproval)
            {
                try
                {
                    itHeadCode = ResolveActiveItHead(context);
                }
                catch (InvalidOperationException ex)
                {
                    plan.Block("Approval plan", ex.Message);
                    return;
                }

                var itHeadIsActive = context.UserMasters
                    .AsNoTracking()
                    .Any(u => u.EmployeeCode == itHeadCode && u.EmployeeStatus == "Active");
                if (!itHeadIsActive)
                {
                    plan.Block(
                        "Approval plan",
                        "IT Head approval is enabled for this request type, "
                        + "but no active IT Head approver is configured. "
                        + "Please contact an ITSM administrator.");
                    return;
                }

                if (string.Equals(
                    requester.EmployeeCode,
                    itHeadCode,
                    StringComparison.OrdinalIgnoreCase))
                {
                    plan.Block(
                        "Approval plan",
                        "Requester cannot be the IT Head approver on their own ticket.");
                    return;
                }

                if (seedManagerApproval
                    && string.Equals(
                        requester.ReportingManagerCode,
                        itHeadCode,
                        StringComparison.OrdinalIgnoreCase))
                {
                    skipDuplicateItHead = true;
                }
            }

            plan.ItHeadCode = itHeadCode;
            plan.SkipDuplicateItHead = skipDuplicateItHead;
            plan.AddStep(
                "Approval plan",
                TicketCreationPlanStep.Pass,
                !(seedManagerApproval || seedItHeadApproval)
                    ? "No approval is required."
                    : "Approval required before work starts.");

            PlanInitialStatus(context, plan, seedManagerApproval || seedItHeadApproval);
        }

        /// <summary>MD route: Reporting Manager, then the company QA owner.</summary>
        private static void PlanMasterDataApprovals(ItsmDbContext context, TicketCreationPlan plan)
        {
            var requester = plan.Requester;
            var companyId = requester.CompanyId.Value;
            var ownerCode = MasterDataApprovalAccess.ActiveOwnerCode(context, companyId);
            var ownerIsUsable = ownerCode != null
                && context.UserMasters.AsNoTracking().Any(u =>
                    u.EmployeeCode == ownerCode
                    && u.EmployeeStatus == "Active"
                    && u.CompanyId == companyId);
            plan.ManagerValidity = ClassifyReportingManager(context, requester);
            var seeds = MasterDataApprovalRules.ResolveSeeds(
                requester.EmployeeCode,
                requester.ReportingManagerCode,
                plan.ManagerValidity,
                ownerCode,
                ownerIsUsable);
            if (seeds.Failure != null)
            {
                plan.Block("Approval plan", seeds.Failure);
                return;
            }

            plan.SeedManagerApproval = seeds.SeedManager;
            plan.SeedMasterOwnerApproval = seeds.SeedMasterOwner;
            plan.MasterOwnerCode = ownerCode;
            plan.ApprovalNote = seeds.Note;
            plan.AddStep(
                "Approval plan",
                TicketCreationPlanStep.Pass,
                seeds.Note ?? "Reporting Manager, then the QA owner. The SKU master is updated on the last approval.");
            PlanInitialStatus(context, plan, true);
        }

        private static void PlanInitialStatus(
            ItsmDbContext context, TicketCreationPlan plan, bool requiresApproval)
        {
            string statusName;
            int statusId;
            try
            {
                statusId = ResolveInitialStatus(context, requiresApproval, out statusName);
            }
            catch (InvalidOperationException ex)
            {
                plan.Block("Initial status", ex.Message);
                return;
            }

            plan.StatusId = statusId;
            plan.StatusName = statusName;
            plan.AddStep("Initial status", TicketCreationPlanStep.Pass, statusName);
        }

        // ── Helpers moved verbatim from TicketService ─────────────────────

        internal static bool IsRequesterGlobalItHead(ItsmDbContext context, string requesterCode)
        {
            var head = context.ApprovalConfigurations
                .AsNoTracking()
                .Where(row => row.IsActive)
                .Select(row => row.ItHeadApproverCode)
                .FirstOrDefault();
            var normalizedHead = SupportGroupRules.NormalizeEmployeeCode(head);
            var normalizedRequester = SupportGroupRules.NormalizeEmployeeCode(requesterCode);
            return normalizedHead != null
                && string.Equals(normalizedHead, normalizedRequester, StringComparison.OrdinalIgnoreCase);
        }

        internal static ReportingManagerValidity ClassifyReportingManager(
            ItsmDbContext context,
            UserMaster requester)
        {
            string status = null;
            int? companyId = null;
            if (!string.IsNullOrWhiteSpace(requester.ReportingManagerCode))
            {
                var managerCode = requester.ReportingManagerCode.Trim();
                var manager = context.UserMasters
                    .AsNoTracking()
                    .Where(u => u.EmployeeCode == managerCode)
                    .Select(u => new { u.EmployeeStatus, u.CompanyId })
                    .FirstOrDefault();
                if (manager != null)
                {
                    status = manager.EmployeeStatus;
                    companyId = manager.CompanyId;
                }
            }

            return ApprovalSeedingRules.ClassifyReportingManager(
                requester.EmployeeCode,
                requester.CompanyId.Value,
                requester.ReportingManagerCode,
                status,
                companyId);
        }

        /// <summary>
        /// Resolves the active IT Head approver from itsm.MST_ApprovalConfiguration.
        /// Returns the EmployeeCode of the single active IT Head.
        /// Throws if no active configuration exists.
        /// </summary>
        internal static string ResolveActiveItHead(ItsmDbContext context)
        {
            var config = context.ApprovalConfigurations
                .AsNoTracking()
                .FirstOrDefault(ac => ac.IsActive);

            if (config == null || string.IsNullOrWhiteSpace(config.ItHeadApproverCode))
            {
                throw new InvalidOperationException(
                    "IT Head approval is enabled for this request type, "
                    + "but no active IT Head approver is configured. "
                    + "Please contact an ITSM administrator.");
            }

            return config.ItHeadApproverCode;
        }

        /// <summary>
        /// Resolves legacy MST_UserMaster.PlantId (PlantID_ID business key) to
        /// MST_Plant.Id (identity PK) for the Tickets.PlantId FK.
        ///
        /// Returns NULL when:
        ///   - PlantId &lt;= 0 (no plant assignment — Corporate Office)
        ///   - Zero MST_Plant rows match PlantID_ID
        ///   - Multiple MST_Plant rows match PlantID_ID (ambiguous — data quality issue)
        ///
        /// Returns MST_Plant.Id only when exactly one row matches (deterministic).
        /// Does NOT use FirstOrDefault, Min, Max, or any ordering to break ties.
        /// </summary>
        internal static int? ResolvePlantId(ItsmDbContext context, int legacyPlantId)
        {
            if (legacyPlantId <= 0)
            {
                return null;
            }

            var matchingPlantIds = context.Plants
                .AsNoTracking()
                .Where(p => p.PlantID_ID == legacyPlantId)
                .Select(p => (int?)p.Id)
                .ToList();

            if (matchingPlantIds.Count == 1)
            {
                return matchingPlantIds[0];
            }

            // Zero matches: PlantID_ID does not exist in MST_Plant.
            // Multiple matches: PlantID_ID is ambiguous (e.g. 3277 → Id 40 + 41).
            // In both cases, return NULL (Corporate Office / unresolved).
            return null;
        }

        internal static int ResolveInitialStatus(
            ItsmDbContext context,
            bool requiresApproval,
            out string statusNameUsed)
        {
            var statusName = requiresApproval ? "Pending Approval" : "New";
            var status = context.TicketStatuses
                .AsNoTracking()
                .Where(s => s.IsActive && s.Name == statusName)
                .Select(s => new { s.Id, s.Name })
                .FirstOrDefault();

            if (status != null)
            {
                statusNameUsed = status.Name;
                return status.Id;
            }

            // Fallback to any active non-terminal status if seed names differ.
            var fallback = context.TicketStatuses
                .AsNoTracking()
                .Where(s => s.IsActive && !s.IsTerminal)
                .OrderBy(s => s.Id)
                .Select(s => new { s.Id, s.Name })
                .FirstOrDefault();

            if (fallback == null)
            {
                throw new InvalidOperationException(
                    "No active ticket status found in MST_TicketStatus. Seed statuses before creating tickets.");
            }

            statusNameUsed = fallback.Name;
            return fallback.Id;
        }
    }
}
