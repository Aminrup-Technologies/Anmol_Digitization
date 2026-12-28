// ========================================================================
// When: 2026-12-21
// What: Read-only "what would happen" for Create Ticket. Given a requester,
//       Type, Parent Category, Category and optional Sub-Category it runs the
//       SAME decision code ticket creation uses (TicketCreationPlanner,
//       SupportGroupRules.ExplainDispatch) and returns a display model.
// Why:  Lets an ITSM admin verify routing and approval configuration without
//       raising a ticket.
// Guarantees: no SaveChanges, no transaction, no ticket number, no approval,
//       audit, notification or SLA row. The context is used for reads only
//       (AsNoTracking). The requester must belong to the admin's own company.
// Language level: C# 5 compatible.
// When: 2026-12-21 (branch routing layer, Phase 5)
// What: Optional service branch input (null = the Create Ticket
//       pre-selection), a Scope per trace row, and the routing order source
//       and branch applicability of the simulated ticket.
// Why:  docs/itsm_branch_routing_layer_design.md §5. Same planner calls as
//       TicketService, still read-only.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class RoutingDryRunLookup
    {
        public string Value { get; set; }

        public string Text { get; set; }
    }

    public sealed class RoutingDryRunStageDto
    {
        public string Stage { get; set; }

        /// <summary>Pass, Info or Blocked.</summary>
        public string Status { get; set; }

        public string Detail { get; set; }
    }

    public sealed class RoutingDryRunLevelDto
    {
        public RoutingDryRunLevelDto()
        {
            Notes = new List<string>();
        }

        public int Order { get; set; }

        /// <summary>Agent, Group or Company default.</summary>
        public string Kind { get; set; }

        /// <summary>Service branch, Company-wide, or empty for the company default.</summary>
        public string Scope { get; set; }

        public string Level { get; set; }

        /// <summary>Wins, No mapping, Skipped, Not evaluated or Not applicable.</summary>
        public string State { get; set; }

        /// <summary>For a winning level: the agent or group chosen.</summary>
        public string Result { get; set; }

        public List<string> Notes { get; private set; }
    }

    public sealed class RoutingDryRunApproverDto
    {
        /// <summary>Manager or IT Head.</summary>
        public string Level { get; set; }

        public string Approver { get; set; }

        public string Note { get; set; }
    }

    public sealed class RoutingDryRunResult
    {
        public RoutingDryRunResult()
        {
            Stages = new List<RoutingDryRunStageDto>();
            Levels = new List<RoutingDryRunLevelDto>();
            Approvers = new List<RoutingDryRunApproverDto>();
            Notifications = new List<string>();
            NextSteps = new List<string>();
        }

        // What was simulated.
        public string RequesterText { get; set; }

        public string RequestTypeText { get; set; }

        public string ParentCategoryName { get; set; }

        public string CategoryName { get; set; }

        public string SubCategoryName { get; set; }

        /// <summary>The service branch used, or why there is none.</summary>
        public string ServiceBranchText { get; set; }

        /// <summary>Which routing order applied (request type, All types, built-in default).</summary>
        public string PolicySourceText { get; set; }

        /// <summary>Whether service branch steps were tried, and why not.</summary>
        public string BranchRoutingText { get; set; }

        /// <summary>True when ticket creation would succeed with these inputs.</summary>
        public bool WouldCreate { get; set; }

        public string BlockStage { get; set; }

        /// <summary>The exact message ticket creation would throw.</summary>
        public string BlockMessage { get; set; }

        public List<RoutingDryRunStageDto> Stages { get; private set; }

        public List<RoutingDryRunLevelDto> Levels { get; private set; }

        // Destination.
        public bool HasDestination { get; set; }

        /// <summary>"Agent" or "Support group queue".</summary>
        public string DestinationKind { get; set; }

        public string AssigneeText { get; set; }

        public string GroupText { get; set; }

        public string TeamLeaderText { get; set; }

        public int GroupActiveMemberCount { get; set; }

        public bool ViaCompanyDefault { get; set; }

        // Approvals and state.
        public string InitialStatus { get; set; }

        public List<RoutingDryRunApproverDto> Approvers { get; private set; }

        public List<string> Notifications { get; private set; }

        public List<string> NextSteps { get; private set; }
    }

    public sealed class RoutingDryRunService
    {
        private const string PendingApproval = "Pending Approval";

        /// <summary>
        /// Every request type, IR / SR / CR (inactive ones are marked), regardless
        /// of who is simulated: a Change Request the employee may not raise, or a
        /// type that is switched off, is reported as a block in the result
        /// instead of being hidden.
        /// </summary>
        public List<RoutingDryRunLookup> ListRequestTypes()
        {
            using (var context = new ItsmDbContext())
            {
                // Inactive types are listed too (marked), so a Type that is
                // switched off in LIVE is visible and the run reports why
                // creation would be refused instead of the Type vanishing.
                return context.RequestTypes
                    .AsNoTracking()
                    .OrderBy(r => r.Code)
                    .Select(r => new { r.Id, r.Code, r.Name, r.IsActive })
                    .ToList()
                    .Select(r => new RoutingDryRunLookup
                    {
                        Value = r.Id.ToString(CultureInfo.InvariantCulture),
                        Text = r.Code + " - " + r.Name + (r.IsActive ? string.Empty : " (inactive)")
                    })
                    .ToList();
            }
        }

        /// <summary>The admin company's enrolled service branches.</summary>
        public List<RoutingDryRunLookup> ListServiceBranches(int adminCompanyId)
        {
            return new ServiceBranchLookupService().ListEnrolled(adminCompanyId)
                .Select(b => new RoutingDryRunLookup
                {
                    Value = b.BranchId.ToString(CultureInfo.InvariantCulture),
                    Text = b.Name
                })
                .ToList();
        }

        /// <summary>
        /// Runs the dry run. <paramref name="adminCompanyId"/> is the signed-in
        /// admin's company; a requester from another company is refused.
        /// <paramref name="serviceBranchId"/> null simulates the Create Ticket
        /// pre-selection (the home branch when enrolled).
        /// </summary>
        public RoutingDryRunResult Run(
            int adminCompanyId,
            string requesterCode,
            int requestTypeId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            int? serviceBranchId = null)
        {
            var result = new RoutingDryRunResult();
            requesterCode = SupportGroupRules.NormalizeEmployeeCode(requesterCode);

            using (var context = new ItsmDbContext())
            {
                // Read-only by construction: nothing below calls SaveChanges.
                context.Configuration.AutoDetectChangesEnabled = false;

                result.ParentCategoryName = context.Categories.AsNoTracking()
                    .Where(c => c.Id == categoryId).Select(c => c.Name).FirstOrDefault();
                result.CategoryName = context.SubCategories.AsNoTracking()
                    .Where(s => s.Id == subCategoryId).Select(s => s.Name).FirstOrDefault();
                if (itemId.HasValue)
                {
                    var itemKey = itemId.Value;
                    result.SubCategoryName = context.Items.AsNoTracking()
                        .Where(i => i.Id == itemKey).Select(i => i.Name).FirstOrDefault();
                }

                var requestTypeRow = context.RequestTypes.AsNoTracking()
                    .Where(r => r.Id == requestTypeId)
                    .Select(r => new { r.Code, r.Name })
                    .FirstOrDefault();
                result.RequestTypeText = requestTypeRow == null
                    ? null
                    : requestTypeRow.Code + " - " + requestTypeRow.Name;

                if (requesterCode == null)
                {
                    return Finish(result, null, "Requester", "Select the employee to simulate.");
                }

                var plan = TicketCreationPlanner.BeginPlan(context, requesterCode);
                result.RequesterText = plan.Requester == null
                    ? requesterCode
                    : EmployeeText(plan.Requester.EmployeeName, plan.Requester.EmployeeCode);

                if (!plan.IsBlocked)
                {
                    if (adminCompanyId <= 0)
                    {
                        plan.Block(
                            "Requester",
                            "Your user has no CompanyId; the routing dry run is blocked.");
                    }
                    else if (plan.Requester.CompanyId.Value != adminCompanyId)
                    {
                        plan.Block(
                            "Requester",
                            "That employee belongs to another company. "
                            + "The dry run is limited to your own company.");
                    }
                }

                // A chosen branch is validated as Create Ticket would; with
                // none, the Create Ticket pre-selection is simulated.
                TicketCreationPlanner.PlanServiceBranch(context, plan, serviceBranchId, true);

                if (!plan.IsBlocked)
                {
                    var structural = new TicketMasterDataService()
                        .ValidateHierarchy(categoryId, subCategoryId, itemId);
                    if (!structural.IsValid)
                    {
                        plan.Block("Selection", structural.Error);
                    }
                    else
                    {
                        plan.AddStep(
                            "Selection",
                            TicketCreationPlanStep.Pass,
                            "Parent Category, Category and Sub-Category form a valid active chain.");
                    }
                }

                TicketCreationPlanner.PlanRequestType(
                    context, plan, requestTypeId, categoryId, subCategoryId, itemId, true);

                // diagnostic: also load inactive / ineligible rows so the trace
                // can explain why they were skipped. The outcome is unaffected.
                TicketCreationPlanner.PlanDestinationAndApprovals(
                    context, plan, categoryId, subCategoryId, itemId, true);

                return Finish(result, context, plan);
            }
        }

        private static RoutingDryRunResult Finish(
            RoutingDryRunResult result,
            ItsmDbContext context,
            string blockStage,
            string blockMessage)
        {
            result.WouldCreate = false;
            result.BlockStage = blockStage;
            result.BlockMessage = blockMessage;
            result.Stages.Add(new RoutingDryRunStageDto
            {
                Stage = blockStage,
                Status = TicketCreationPlanStep.Blocked,
                Detail = blockMessage
            });
            return result;
        }

        private static RoutingDryRunResult Finish(
            RoutingDryRunResult result,
            ItsmDbContext context,
            TicketCreationPlan plan)
        {
            result.WouldCreate = !plan.IsBlocked;
            result.BlockStage = plan.BlockStage;
            result.BlockMessage = plan.BlockMessage;
            foreach (var step in plan.Steps)
            {
                result.Stages.Add(new RoutingDryRunStageDto
                {
                    Stage = step.Stage,
                    Status = step.Status,
                    Detail = step.Detail
                });
            }

            FillRoutingContext(context, result, plan);
            if (plan.Dispatch != null)
            {
                FillLevels(context, result, plan);
            }

            if (plan.IsBlocked || plan.Dispatch == null || !plan.Dispatch.Outcome.IsRoutable)
            {
                return result;
            }

            FillDestination(context, result, plan);
            FillApprovals(context, result, plan);
            result.InitialStatus = plan.StatusName;
            FillNotifications(context, result, plan);
            FillNextSteps(result, plan);
            return result;
        }

        private static void FillLevels(
            ItsmDbContext context, RoutingDryRunResult result, TicketCreationPlan plan)
        {
            var groupNames = new Dictionary<int, string>();
            foreach (var step in plan.Dispatch.Steps)
            {
                var dto = new RoutingDryRunLevelDto
                {
                    Order = step.Order,
                    Scope = ScopeText(step.Scope),
                    Level = step.Level,
                    State = StateText(step.State)
                };
                dto.Kind = step.Kind == SupportGroupRules.KindCompanyDefault
                    ? "Company default"
                    : step.Kind;
                foreach (var note in step.Notes)
                {
                    dto.Notes.Add(note);
                }

                if (step.State == DispatchStepState.Wins)
                {
                    if (!string.IsNullOrEmpty(step.AgentCode))
                    {
                        dto.Result = EmployeeTextByCode(context, step.AgentCode);
                    }
                    else if (step.SupportGroupId.HasValue)
                    {
                        dto.Result = GroupName(context, groupNames, step.SupportGroupId.Value);
                    }
                }

                result.Levels.Add(dto);
            }
        }

        private static void FillDestination(
            ItsmDbContext context, RoutingDryRunResult result, TicketCreationPlan plan)
        {
            var outcome = plan.Dispatch.Outcome;
            result.HasDestination = true;
            result.ViaCompanyDefault = plan.Dispatch.Steps.Any(s =>
                s.Kind == SupportGroupRules.KindCompanyDefault
                && s.State == DispatchStepState.Wins);

            if (!outcome.IsGroupQueue)
            {
                result.DestinationKind = "Agent";
                result.AssigneeText = EmployeeTextByCode(context, outcome.AssigneeCode);
                return;
            }

            result.DestinationKind = "Support group queue";
            result.AssigneeText = "None. The ticket waits unassigned in the queue.";
            var groupId = outcome.SupportGroupId.Value;
            result.GroupText = GroupName(context, new Dictionary<int, string>(), groupId);

            var members = context.SupportGroupMembers.AsNoTracking()
                .Where(m => m.SupportGroupId == groupId && m.IsActive)
                .Select(m => new { m.EmployeeCode, m.IsTeamLeader })
                .ToList();
            result.GroupActiveMemberCount = members.Count;
            var leader = members.FirstOrDefault(m => m.IsTeamLeader);
            result.TeamLeaderText = leader == null
                ? "No active Team Leader"
                : EmployeeTextByCode(context, leader.EmployeeCode);
        }

        private static void FillApprovals(
            ItsmDbContext context, RoutingDryRunResult result, TicketCreationPlan plan)
        {
            if (plan.SeedManagerApproval)
            {
                result.Approvers.Add(new RoutingDryRunApproverDto
                {
                    Level = "Manager",
                    Approver = EmployeeTextByCode(context, plan.Requester.ReportingManagerCode),
                    Note = "The requester's Reporting Manager."
                });
            }

            if (plan.SeedItHeadApproval)
            {
                var note = "The IT Head configured in Approval Config.";
                if (plan.SkipDuplicateItHead)
                {
                    note = "Not created: the IT Head is already the Manager approver.";
                }
                else if (plan.ManagerRowOmitted)
                {
                    note = "Only approver: the Manager row is omitted because the Reporting Manager is "
                        + ManagerValidityText(plan.ManagerValidity) + ".";
                }

                result.Approvers.Add(new RoutingDryRunApproverDto
                {
                    Level = "IT Head",
                    Approver = EmployeeTextByCode(context, plan.ItHeadCode),
                    Note = note
                });
            }

            if (plan.SeedMasterOwnerApproval)
            {
                result.Approvers.Add(new RoutingDryRunApproverDto
                {
                    Level = MasterDataApprovalRules.MasterOwnerLabel,
                    Approver = EmployeeTextByCode(context, plan.MasterOwnerCode),
                    Note = plan.ApprovalNote ?? "The QA owner set in Approval Config, after the Reporting Manager."
                });
            }
        }

        private static void FillNotifications(
            ItsmDbContext context, RoutingDryRunResult result, TicketCreationPlan plan)
        {
            // Mirrors TicketService.EnqueueTicketCreatedNotification: the
            // assignee when they have an email address, otherwise the requester.
            var outcome = plan.Dispatch.Outcome;
            var toAssignee = false;
            if (!string.IsNullOrWhiteSpace(outcome.AssigneeCode))
            {
                var code = outcome.AssigneeCode;
                toAssignee = context.UserMasters.AsNoTracking()
                    .Any(u => u.EmployeeCode == code
                        && u.Email != null
                        && u.Email.Trim() != "");
            }

            result.Notifications.Add(toAssignee
                ? "Ticket created: emailed to the assignee."
                : "Ticket created: emailed to the requester (no assignee with an email address).");

            foreach (var approver in result.Approvers)
            {
                if (approver.Level == "Manager"
                    || (approver.Level == "IT Head" && !plan.SkipDuplicateItHead))
                {
                    result.Notifications.Add(
                        "Approval requested: emailed to " + approver.Level + " " + approver.Approver + ".");
                }
                else if (approver.Level == MasterDataApprovalRules.MasterOwnerLabel)
                {
                    result.Notifications.Add(
                        "Approval requested: emailed to QA Owner " + approver.Approver
                        + (plan.SeedManagerApproval ? " after the Manager approves." : "."));
                }
            }
        }

        private static void FillNextSteps(RoutingDryRunResult result, TicketCreationPlan plan)
        {
            var outcome = plan.Dispatch.Outcome;
            var needsApproval = plan.SeedManagerApproval || plan.SeedItHeadApproval || plan.SeedMasterOwnerApproval;
            var group = result.GroupText;

            if (needsApproval)
            {
                result.NextSteps.Add("Starts as " + PendingApproval
                    + ". Taking the ticket and assigning it to yourself are blocked until approval is complete.");
                if (outcome.IsGroupQueue)
                {
                    result.NextSteps.Add("While waiting, an active member of " + group
                        + " can assign the unassigned ticket to another member of that group.");
                }
                else
                {
                    result.NextSteps.Add("While waiting, the assigned ticket cannot be reassigned.");
                }

                result.NextSteps.Add(MasterDataApprovalRules.IsMasterData(plan.RequestType.Code)
                    ? "After the last approval: the SKU master is updated and the status becomes Resolved."
                    : "After the last approval: status becomes "
                        + FinalApprovalStatusRules.ResolvePostApprovalStatusName(outcome.AssigneeCode)
                        + ". The assignee and support group are left as routed.");
                result.NextSteps.Add(
                    "If any approver rejects: the ticket is closed as rejected, other pending approvals are closed and SLA clocks stop.");
                return;
            }

            result.NextSteps.Add("Starts as " + result.InitialStatus + "; no approval is needed.");
            if (outcome.IsGroupQueue)
            {
                result.NextSteps.Add("An active member of " + group
                    + " can take the ticket or assign it to another member of the group.");
            }
            else
            {
                result.NextSteps.Add(
                    "The assigned agent owns it and can reassign it to an eligible agent with a reason.");
            }
        }

        private static void FillRoutingContext(
            ItsmDbContext context, RoutingDryRunResult result, TicketCreationPlan plan)
        {
            result.ServiceBranchText = plan.ServiceBranchId.HasValue
                ? ServiceBranchData.BranchText(context, plan.ServiceBranchId)
                : "None. A company with no enrolled branch has no service branch; otherwise see the Service branch stage.";

            var routing = plan.Routing;
            if (routing == null)
            {
                return;
            }

            result.PolicySourceText = string.Equals(routing.PolicySource, RoutingPolicyRules.SourceRequestType, StringComparison.Ordinal)
                ? "This request type's own order (Routing Policy page)."
                : string.Equals(routing.PolicySource, RoutingPolicyRules.SourceCompany, StringComparison.Ordinal)
                    ? "The company All types order (Routing Policy page)."
                    : "The built-in default order: service branch first, then company-wide.";

            if (!routing.ServiceBranchId.HasValue)
            {
                result.BranchRoutingText = "Not used: the ticket has no service branch, so only company-wide steps are tried.";
            }
            else if (!routing.BranchRoutingApplies)
            {
                result.BranchRoutingText = "Not used: branch routing is switched off for this request type and Parent Category.";
            }
            else
            {
                result.BranchRoutingText = "Used: service branch steps are tried in their place in the order.";
            }
        }

        // ── Display helpers ───────────────────────────────────────────────

        private static string ScopeText(string scope)
        {
            if (string.Equals(scope, RoutingPolicyRules.ScopeBranch, StringComparison.Ordinal))
            {
                return "Service branch";
            }

            return string.Equals(scope, RoutingPolicyRules.ScopeCompany, StringComparison.Ordinal)
                ? "Company-wide"
                : string.Empty;
        }

        private static string StateText(DispatchStepState state)
        {
            switch (state)
            {
                case DispatchStepState.Wins: return "Wins";
                case DispatchStepState.Skipped: return "Skipped";
                case DispatchStepState.NotEvaluated: return "Not evaluated";
                case DispatchStepState.NotApplicable: return "Not applicable";
                case DispatchStepState.SwitchedOff: return "Switched off";
                default: return "No mapping";
            }
        }

        private static string ManagerValidityText(ReportingManagerValidity validity)
        {
            switch (validity)
            {
                case ReportingManagerValidity.Missing: return "missing";
                case ReportingManagerValidity.Inactive: return "not an active employee";
                case ReportingManagerValidity.CrossCompany: return "in another company";
                case ReportingManagerValidity.Self: return "the requester";
                default: return "valid";
            }
        }

        private static string EmployeeText(string name, string code)
        {
            return string.IsNullOrWhiteSpace(name) ? code : name.Trim() + " (" + code + ")";
        }

        private static string EmployeeTextByCode(ItsmDbContext context, string code)
        {
            var normalized = SupportGroupRules.NormalizeEmployeeCode(code);
            if (normalized == null)
            {
                return "(none)";
            }

            var name = context.UserMasters.AsNoTracking()
                .Where(u => u.EmployeeCode == normalized)
                .Select(u => u.EmployeeName)
                .FirstOrDefault();
            return EmployeeText(name, normalized);
        }

        private static string GroupName(
            ItsmDbContext context, Dictionary<int, string> cache, int groupId)
        {
            string name;
            if (cache.TryGetValue(groupId, out name))
            {
                return name;
            }

            name = context.SupportGroups.AsNoTracking()
                .Where(g => g.Id == groupId)
                .Select(g => g.Name)
                .FirstOrDefault();
            name = string.IsNullOrWhiteSpace(name) ? "Group #" + groupId : name;
            cache[groupId] = name;
            return name;
        }
    }
}
