// What: Phase E company-wide ITSM routing. Agent-before-group precedence,
//       company-scoped eligibility, company default group, and fail-closed
//       outcome when no destination exists. Branch is no longer an input.
// Why:  Owner-confirmed company-wide category routing (Phase E). A Parent
//       Category agent now beats ANY group mapping, including an Item-level
//       group, and a ticket with no destination must not be created silently
//       unrouted.
// When: 2026-12-04.
//       2026-12-07 (G-01/G-02): membership predicates also require an active
//       group owned by the ticket company; claim and reassignment decisions
//       (CanTakeOwnership, ResolveReassignActorPath, CheckReassignTarget) are
//       the predicates TicketUpdateService calls with EF-loaded rows.
//       2026-12-08 (Decision A): agent-path routing and group-less reassign /
//       claim require an established ITSM Agent role capability in addition
//       to Active same-company employee status. Group-routed membership
//       paths are unchanged.
//       2026-12-21 (branch routing layer): ExplainRoutedDispatch evaluates a
//       routing policy that puts branch-scoped steps (mapping BranchId =
//       service branch, agent based in that branch) ahead of the company-wide
//       steps below. ExplainDispatch / ResolveDispatch keep the Phase E order
//       and ignore BranchId. See docs/itsm_branch_routing_layer_design.md.
//       2026-12-31: a branch mapping with AllowOtherHomeBranch skips the
//       home-branch check. Without that flag, O-3 still skips the agent.
//
// Phase E routing priority (ExplainDispatch; no branchId anywhere):
//   1. Most-specific eligible AGENT:  Item -> Category (SubCategory) -> Parent Category
//   2. Most-specific eligible GROUP:  Item -> Category (SubCategory) -> Parent Category
//   3. Active company default group (companyDefaultGroupId > 0)
//   4. Fail closed: IsRoutable=false, ConfigurationError set, no assignee/group.
// Agent precedence is global: any eligible agent level beats every group level.
//
// Language level: C# 5 compatible (no ?., no nameof, no interpolation, no
// expression-bodied members, no auto-property initializers).

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Pure R6 / Phase E dispatch and membership rules — no EF, no System.Web.
    /// Unit tests compile this file directly.
    /// </summary>
    public sealed class DispatchOutcome
    {
        public string AssigneeCode { get; set; }

        public int? SupportGroupId { get; set; }

        /// <summary>
        /// True when an agent or a group (category or company default) won.
        /// False means fail-closed: the caller must not create the ticket.
        /// </summary>
        public bool IsRoutable { get; set; }

        /// <summary>
        /// Set only when the outcome is fail-closed (IsRoutable == false).
        /// </summary>
        public string ConfigurationError { get; set; }

        public bool IsGroupQueue
        {
            get
            {
                return SupportGroupId.HasValue
                    && string.IsNullOrWhiteSpace(AssigneeCode);
            }
        }

        /// <summary>
        /// Fail-closed outcome: no assignee, no group, not routable.
        /// </summary>
        public static DispatchOutcome FailCreate(string message)
        {
            return new DispatchOutcome
            {
                AssigneeCode = null,
                SupportGroupId = null,
                IsRoutable = false,
                ConfigurationError = string.IsNullOrWhiteSpace(message)
                    ? SupportGroupRules.NoDestinationMessage
                    : message
            };
        }
    }

    public sealed class GroupMappingRow
    {
        public GroupMappingRow()
        {
            // Defaults keep every existing caller's behavior: the live loader
            // already drops inactive / cross-company groups in SQL, so a row
            // that does not state otherwise is treated as an eligible group.
            SupportGroupIsActive = true;
        }

        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int CategoryId { get; set; }
        public int? SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public int SupportGroupId { get; set; }
        public bool IsActive { get; set; }

        /// <summary>
        /// Support group IsActive. Defaults to true. The diagnostic (dry run)
        /// loader sets it so an inactive group is skipped with a reason.
        /// </summary>
        public bool SupportGroupIsActive { get; set; }

        /// <summary>
        /// Support group CompanyId. Null = not asserted (live loader filters
        /// in SQL); when set it must equal the ticket company.
        /// </summary>
        public int? SupportGroupCompanyId { get; set; }

        /// <summary>Display name only; never read by routing.</summary>
        public string SupportGroupName { get; set; }

        /// <summary>
        /// Mapping scope (2026-12-21). Null = company-wide; a value = that
        /// branch only. Read by <see cref="SupportGroupRules.ExplainRoutedDispatch"/>;
        /// the Phase E <see cref="SupportGroupRules.ExplainDispatch"/> ignores it.
        /// </summary>
        public int? BranchId { get; set; }
    }

    /// <summary>
    /// What a single routing level concluded during a dispatch explanation.
    /// </summary>
    public enum DispatchStepState
    {
        /// <summary>Nothing is configured at this level.</summary>
        NoMapping = 0,

        /// <summary>Mapping(s) exist but none is eligible.</summary>
        Skipped = 1,

        /// <summary>This level decided the destination.</summary>
        Wins = 2,

        /// <summary>A higher-precedence level already decided.</summary>
        NotEvaluated = 3,

        /// <summary>
        /// The level does not apply to this ticket (no Sub-Category; for a
        /// branch step: no service branch, or branch routing switched off).
        /// </summary>
        NotApplicable = 4,

        /// <summary>The routing policy switches this step off.</summary>
        SwitchedOff = 5
    }

    /// <summary>One level of the Phase E routing cascade, in precedence order.</summary>
    public sealed class DispatchStep
    {
        public DispatchStep()
        {
            Notes = new List<string>();
        }

        /// <summary>1-based precedence position.</summary>
        public int Order { get; set; }

        /// <summary>
        /// <see cref="SupportGroupRules.KindAgent"/>,
        /// <see cref="SupportGroupRules.KindGroup"/> or
        /// <see cref="SupportGroupRules.KindCompanyDefault"/>.
        /// </summary>
        public string Kind { get; set; }

        /// <summary>User-facing taxonomy level name.</summary>
        public string Level { get; set; }

        /// <summary>
        /// <see cref="RoutingPolicyRules.ScopeBranch"/> or
        /// <see cref="RoutingPolicyRules.ScopeCompany"/> for a routed trace;
        /// null for the Phase E trace and the company default step.
        /// </summary>
        public string Scope { get; set; }

        public DispatchStepState State { get; set; }

        /// <summary>Set when an agent level wins.</summary>
        public string AgentCode { get; set; }

        /// <summary>Set when a group or the company default group wins.</summary>
        public int? SupportGroupId { get; set; }

        public string SupportGroupName { get; set; }

        /// <summary>Why mappings at this level were skipped, or other remarks.</summary>
        public List<string> Notes { get; private set; }
    }

    /// <summary>
    /// Dispatch decision plus the ordered level-by-level reasoning. The
    /// <see cref="Outcome"/> is the only thing routing acts on.
    /// </summary>
    public sealed class DispatchTrace
    {
        public DispatchTrace()
        {
            Steps = new List<DispatchStep>();
        }

        public DispatchOutcome Outcome { get; set; }

        public List<DispatchStep> Steps { get; private set; }
    }

    /// <summary>
    /// Branch routing layer input (2026-12-21) for
    /// <see cref="SupportGroupRules.ExplainRoutedDispatch"/>.
    /// </summary>
    public sealed class RoutingContext
    {
        public RoutingContext()
        {
            BranchRoutingApplies = true;
            PolicySource = RoutingPolicyRules.SourceDefault;
        }

        /// <summary>The ticket's service branch (MST_Branch.Id); null = none.</summary>
        public int? ServiceBranchId { get; set; }

        /// <summary>
        /// Resolved routing order (<see cref="RoutingPolicyRules.ResolvePolicy"/>).
        /// Null or empty = built-in default.
        /// </summary>
        public IList<RoutingPolicyStepRow> Steps { get; set; }

        /// <summary>
        /// <see cref="RoutingPolicyRules.ResolveBranchApplies"/> for the
        /// ticket's request type and Parent Category. Defaults to true.
        /// </summary>
        public bool BranchRoutingApplies { get; set; }

        /// <summary>Which saved list supplied <see cref="Steps"/> (display only).</summary>
        public string PolicySource { get; set; }
    }

    public sealed class IndividualMappingRow
    {
        public int Id { get; set; }
        public int CompanyId { get; set; }
        public int? CategoryId { get; set; }
        public int? SubCategoryId { get; set; }
        public int? ItemId { get; set; }
        public string SupportAgentCode { get; set; }

        /// <summary>Agent's employee company (null = unknown, ineligible).</summary>
        public int? AgentCompanyId { get; set; }

        /// <summary>Agent's employee status; "Active" is required.</summary>
        public string AgentStatus { get; set; }

        public bool IsActive { get; set; }

        /// <summary>
        /// Gate 1: true when the mapped agent holds RoleKey ITSM_Agent.
        /// ITSMAdmin alone must remain false. Unknown / false fails closed.
        /// </summary>
        public bool AgentHoldsItsmAgentRole { get; set; }

        /// <summary>
        /// Mapping scope (2026-12-21). Null = company-wide; a value = that
        /// branch only. Read by <see cref="SupportGroupRules.ExplainRoutedDispatch"/>;
        /// the Phase E <see cref="SupportGroupRules.ExplainDispatch"/> ignores it.
        /// </summary>
        public int? BranchId { get; set; }

        /// <summary>
        /// Agent's home branch (MST_Branch.Id resolved from
        /// MST_UserMaster.BranchId). A branch step requires it to equal the
        /// service branch (decision O-3). Null = unknown, ineligible there.
        /// </summary>
        public int? AgentHomeBranchId { get; set; }

        /// <summary>
        /// Case-by-case override of the branch home-branch rule (2026-12-31).
        /// False keeps O-3. True lets this mapping win even when the agent
        /// is not based in the service branch.
        /// </summary>
        public bool AllowOtherHomeBranch { get; set; }
    }

    public sealed class GroupMemberRow
    {
        public int SupportGroupId { get; set; }
        public string EmployeeCode { get; set; }
        public bool IsTeamLeader { get; set; }
        public bool IsActive { get; set; }
        public string EmployeeStatus { get; set; }
        public int? EmployeeCompanyId { get; set; }

        /// <summary>Support group IsActive; an inactive group grants nothing.</summary>
        public bool GroupIsActive { get; set; }

        /// <summary>Support group CompanyId (null = unknown, ineligible).</summary>
        public int? GroupCompanyId { get; set; }
    }

    /// <summary>
    /// Employee fields used for actor / target authorization.
    /// </summary>
    public sealed class EmployeeAuthRow
    {
        public string EmployeeCode { get; set; }
        public string EmployeeStatus { get; set; }
        public int? CompanyId { get; set; }
    }

    /// <summary>
    /// How the actor is allowed to reassign. Denied fails closed.
    /// </summary>
    public enum ReassignActorPath
    {
        Denied = 0,

        /// <summary>Unassigned group ticket; actor is an active group member.</summary>
        GroupAssign = 1,

        /// <summary>Assigned group ticket; actor is an active member, not the assignee.</summary>
        GroupReassign = 2,

        /// <summary>Actor is the current assignee.</summary>
        CurrentAssignee = 3
    }

    public enum ReassignTargetCheck
    {
        Eligible = 0,
        NotActive = 1,
        OtherCompany = 2,
        NotGroupMember = 3,

        /// <summary>Group-less / agent-path target lacks ITSM_Agent eligibility.</summary>
        NotItsmAgent = 4
    }

    public static class SupportGroupRules
    {
        public const string NoDestinationMessage =
            "No eligible support agent, support group, or company default group is "
            + "configured for this category. Configure ITSM routing before creating the ticket.";

        /// <summary>
        /// Phase E precedence: eligible Agent (Item, Category, Parent) →
        /// eligible Group (Item, Category, Parent) → company default group →
        /// fail closed. Requester branch is not an input.
        /// </summary>
        public static DispatchOutcome ResolveDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<GroupMappingRow> groupMappings,
            IEnumerable<IndividualMappingRow> individualMappings,
            int? companyDefaultGroupId = null)
        {
            // Single implementation: the dry run and ticket creation share it,
            // so the explanation can never disagree with the real decision.
            return ExplainDispatch(
                companyId,
                categoryId,
                subCategoryId,
                itemId,
                groupMappings,
                individualMappings,
                companyDefaultGroupId).Outcome;
        }

        public const string KindAgent = "Agent";
        public const string KindGroup = "Group";
        public const string KindCompanyDefault = "CompanyDefault";

        // User-facing level names (Create Ticket labels). Item is the UI
        // "Sub-Category"; SubCategory is the UI "Category".
        public const string LevelItem = "Sub-Category";
        public const string LevelCategory = "Category";
        public const string LevelParent = "Parent Category";
        public const string LevelCompanyDefault = "Company default group";

        /// <summary>
        /// The Phase E decision with its reasoning. Precedence is unchanged:
        /// 1-3 eligible Agent (Item, Category, Parent Category); 4-6 eligible
        /// Group (Item, Category, Parent Category); 7 company default group;
        /// otherwise fail closed. Rows that are inactive or ineligible may be
        /// supplied: they never win and are reported as skipped.
        /// </summary>
        public static DispatchTrace ExplainDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<GroupMappingRow> groupMappings,
            IEnumerable<IndividualMappingRow> individualMappings,
            int? companyDefaultGroupId = null)
        {
            var trace = new DispatchTrace();
            if (companyId <= 0)
            {
                trace.Outcome = DispatchOutcome.FailCreate(NoDestinationMessage);
                return trace;
            }

            // Tenant guard: another company's rows are never shown or used.
            var agents = (individualMappings ?? Enumerable.Empty<IndividualMappingRow>())
                .Where(m => m != null && m.CompanyId == companyId)
                .OrderBy(m => m.Id)
                .ToList();
            var groups = (groupMappings ?? Enumerable.Empty<GroupMappingRow>())
                .Where(m => m != null && m.CompanyId == companyId)
                .OrderBy(m => m.Id)
                .ToList();

            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;

            // 1-3. Agent precedence is global: beats every group level.
            ExplainAgentLevel(
                trace, LevelItem, hasItem, agents, companyId,
                m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemKey);
            ExplainAgentLevel(
                trace, LevelCategory, true, agents, companyId,
                m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && !m.ItemId.HasValue);
            ExplainAgentLevel(
                trace, LevelParent, true, agents, companyId,
                m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && !m.SubCategoryId.HasValue
                    && !m.ItemId.HasValue);

            // 4-6. Most-specific eligible group. Category-level mappings must
            // match both SubCategoryId and parent CategoryId.
            ExplainGroupLevel(
                trace, LevelItem, hasItem, groups, companyId,
                m => m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemKey);
            ExplainGroupLevel(
                trace, LevelCategory, true, groups, companyId,
                m => m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && !m.ItemId.HasValue);
            ExplainGroupLevel(
                trace, LevelParent, true, groups, companyId,
                m => m.CategoryId == categoryId
                    && !m.SubCategoryId.HasValue
                    && !m.ItemId.HasValue);

            // 7-8. Company default group, then fail closed.
            FinishWithCompanyDefault(trace, companyDefaultGroupId);
            return trace;
        }

        /// <summary>
        /// Branch routing layer (2026-12-21). Evaluates the steps of
        /// <paramref name="context"/> in order (built-in default: branch
        /// agents, branch groups, company agents, company groups; each
        /// Sub-Category → Category → Parent Category), then the company
        /// default group, then fails closed. A branch step uses only rows whose
        /// BranchId equals the service branch, and an agent there must be based
        /// in that branch; a company step uses only rows with no BranchId.
        /// Branch steps do not apply without a service branch or when branch
        /// routing is switched off. A null context is the Phase E
        /// <see cref="ExplainDispatch"/>, unchanged.
        /// </summary>
        public static DispatchTrace ExplainRoutedDispatch(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<GroupMappingRow> groupMappings,
            IEnumerable<IndividualMappingRow> individualMappings,
            int? companyDefaultGroupId,
            RoutingContext context)
        {
            if (context == null)
            {
                return ExplainDispatch(
                    companyId, categoryId, subCategoryId, itemId,
                    groupMappings, individualMappings, companyDefaultGroupId);
            }

            var trace = new DispatchTrace();
            if (companyId <= 0)
            {
                trace.Outcome = DispatchOutcome.FailCreate(NoDestinationMessage);
                return trace;
            }

            var agents = (individualMappings ?? Enumerable.Empty<IndividualMappingRow>())
                .Where(m => m != null && m.CompanyId == companyId)
                .OrderBy(m => m.Id)
                .ToList();
            var groups = (groupMappings ?? Enumerable.Empty<GroupMappingRow>())
                .Where(m => m != null && m.CompanyId == companyId)
                .OrderBy(m => m.Id)
                .ToList();

            var hasItem = itemId.HasValue;
            var itemKey = hasItem ? itemId.Value : 0;
            int? serviceBranchId = context.ServiceBranchId.HasValue && context.ServiceBranchId.Value > 0
                ? context.ServiceBranchId
                : null;
            var branchKey = serviceBranchId.HasValue ? serviceBranchId.Value : 0;

            var policySteps = (context.Steps != null && context.Steps.Count > 0
                    ? context.Steps.Where(s => s != null).ToList()
                    : RoutingPolicyRules.DefaultSteps())
                .OrderBy(s => s.StepOrder)
                .ToList();

            foreach (var policyStep in policySteps)
            {
                var isBranch = policyStep.Scope == RoutingPolicyRules.ScopeBranch;
                var isAgent = policyStep.Kind == RoutingPolicyRules.KindAgent;
                var level = DisplayLevel(policyStep.Level);
                var kind = isAgent ? KindAgent : KindGroup;
                var scope = isBranch ? RoutingPolicyRules.ScopeBranch : RoutingPolicyRules.ScopeCompany;

                string blockedNote = null;
                var blockedState = DispatchStepState.NoMapping;
                if (!policyStep.IsActive)
                {
                    blockedState = DispatchStepState.SwitchedOff;
                    blockedNote = "Switched off by the routing policy.";
                }
                else if (isBranch && !serviceBranchId.HasValue)
                {
                    blockedState = DispatchStepState.NotApplicable;
                    blockedNote = "The ticket has no service branch.";
                }
                else if (isBranch && !context.BranchRoutingApplies)
                {
                    blockedState = DispatchStepState.NotApplicable;
                    blockedNote = "Branch routing is switched off for this request type and Parent Category.";
                }

                if (blockedNote != null)
                {
                    var blocked = NewStep(trace, kind, level, scope);
                    if (trace.Outcome != null)
                    {
                        blocked.State = DispatchStepState.NotEvaluated;
                    }
                    else
                    {
                        blocked.State = blockedState;
                        blocked.Notes.Add(blockedNote);
                    }

                    continue;
                }

                var applicable = policyStep.Level != RoutingPolicyRules.LevelSubCategory || hasItem;
                if (isAgent)
                {
                    var agentShape = AgentShape(policyStep.Level, categoryId, subCategoryId, itemKey);
                    ExplainAgentLevel(
                        trace, level, applicable, agents, companyId,
                        m => (isBranch
                                ? m.BranchId.HasValue && m.BranchId.Value == branchKey
                                : !m.BranchId.HasValue)
                            && agentShape(m),
                        scope,
                        isBranch
                            ? (Func<IndividualMappingRow, string>)(m =>
                                SupportMappingHomeBranchOverrideRules.BranchHomeSkipReason(
                                    m.AllowOtherHomeBranch, m.AgentHomeBranchId, branchKey))
                            : null);
                }
                else
                {
                    var groupShape = GroupShape(policyStep.Level, categoryId, subCategoryId, itemKey);
                    ExplainGroupLevel(
                        trace, level, applicable, groups, companyId,
                        m => (isBranch
                                ? m.BranchId.HasValue && m.BranchId.Value == branchKey
                                : !m.BranchId.HasValue)
                            && groupShape(m),
                        scope);
                }
            }

            FinishWithCompanyDefault(trace, companyDefaultGroupId);
            return trace;
        }

        /// <summary>
        /// The agent routing would assign: the agent of the routed outcome, or
        /// null when a group, the company default, or nothing wins. Keeps
        /// post-creation mapped-agent checks equal to the creation decision.
        /// A null context is the Phase E <see cref="ResolveEligibleAgent"/>.
        /// </summary>
        public static string ResolveRoutedAgent(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<GroupMappingRow> groupMappings,
            IEnumerable<IndividualMappingRow> individualMappings,
            RoutingContext context)
        {
            if (context == null)
            {
                return ResolveEligibleAgent(
                    companyId, categoryId, subCategoryId, itemId, individualMappings);
            }

            var outcome = ExplainRoutedDispatch(
                companyId, categoryId, subCategoryId, itemId,
                groupMappings, individualMappings, null, context).Outcome;
            return outcome.IsRoutable ? outcome.AssigneeCode : null;
        }

        private static string DisplayLevel(string policyLevel)
        {
            if (policyLevel == RoutingPolicyRules.LevelSubCategory)
            {
                return LevelItem;
            }

            return policyLevel == RoutingPolicyRules.LevelCategory ? LevelCategory : LevelParent;
        }

        private static Func<IndividualMappingRow, bool> AgentShape(
            string policyLevel, int categoryId, int subCategoryId, int itemKey)
        {
            if (policyLevel == RoutingPolicyRules.LevelSubCategory)
            {
                return m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemKey;
            }

            if (policyLevel == RoutingPolicyRules.LevelCategory)
            {
                return m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && !m.ItemId.HasValue;
            }

            return m => m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue;
        }

        private static Func<GroupMappingRow, bool> GroupShape(
            string policyLevel, int categoryId, int subCategoryId, int itemKey)
        {
            if (policyLevel == RoutingPolicyRules.LevelSubCategory)
            {
                return m => m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemKey;
            }

            if (policyLevel == RoutingPolicyRules.LevelCategory)
            {
                return m => m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && !m.ItemId.HasValue;
            }

            return m => m.CategoryId == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue;
        }

        private static void FinishWithCompanyDefault(DispatchTrace trace, int? companyDefaultGroupId)
        {
            // Company default group (caller supplies only an active one).
            var defaultStep = NewStep(trace, KindCompanyDefault, LevelCompanyDefault);
            if (trace.Outcome != null)
            {
                defaultStep.State = DispatchStepState.NotEvaluated;
            }
            else if (companyDefaultGroupId.HasValue && companyDefaultGroupId.Value > 0)
            {
                defaultStep.State = DispatchStepState.Wins;
                defaultStep.SupportGroupId = companyDefaultGroupId.Value;
                trace.Outcome = GroupWin(companyDefaultGroupId.Value);
            }
            else
            {
                defaultStep.State = DispatchStepState.NoMapping;
                defaultStep.Notes.Add("No active company default group is configured.");
            }

            // Fail closed.
            if (trace.Outcome == null)
            {
                trace.Outcome = DispatchOutcome.FailCreate(NoDestinationMessage);
            }
        }

        private static DispatchStep NewStep(
            DispatchTrace trace, string kind, string level, string scope = null)
        {
            var step = new DispatchStep
            {
                Order = trace.Steps.Count + 1,
                Kind = kind,
                Level = level,
                Scope = scope,
                State = DispatchStepState.NoMapping
            };
            trace.Steps.Add(step);
            return step;
        }

        private static void ExplainAgentLevel(
            DispatchTrace trace,
            string level,
            bool applicable,
            List<IndividualMappingRow> agents,
            int companyId,
            Func<IndividualMappingRow, bool> shape,
            string scope = null,
            Func<IndividualMappingRow, string> extraRule = null)
        {
            var step = NewStep(trace, KindAgent, level, scope);
            if (trace.Outcome != null)
            {
                step.State = DispatchStepState.NotEvaluated;
                return;
            }

            if (!applicable)
            {
                step.State = DispatchStepState.NotApplicable;
                step.Notes.Add("The ticket has no Sub-Category.");
                return;
            }

            var candidates = agents.Where(shape).ToList();
            IndividualMappingRow winner = null;
            foreach (var candidate in candidates)
            {
                var extraReason = extraRule == null ? null : extraRule(candidate);
                if (!IsEligibleAgentMapping(candidate, companyId) || extraReason != null)
                {
                    step.Notes.Add(DescribeIneligibleAgent(candidate, companyId, extraReason));
                }
                else if (winner == null)
                {
                    winner = candidate;
                }
                else
                {
                    step.Notes.Add("Mapping #" + candidate.Id + " (agent "
                        + NormalizeAgent(candidate.SupportAgentCode)
                        + ") is also eligible but has a higher Id, so the lowest Id wins.");
                }
            }

            if (winner != null)
            {
                var code = NormalizeAgent(winner.SupportAgentCode);
                step.State = DispatchStepState.Wins;
                step.AgentCode = code;
                if (winner.BranchId.HasValue
                    && SupportMappingHomeBranchOverrideRules.OverrideAllowedMismatch(
                        winner.AllowOtherHomeBranch,
                        winner.AgentHomeBranchId,
                        winner.BranchId.Value))
                {
                    step.Notes.Add("Mapping #" + winner.Id + " (agent "
                        + code
                        + ") allowed by home-branch override.");
                }

                trace.Outcome = AgentWin(code);
                return;
            }

            step.State = candidates.Count > 0
                ? DispatchStepState.Skipped
                : DispatchStepState.NoMapping;
        }

        private static void ExplainGroupLevel(
            DispatchTrace trace,
            string level,
            bool applicable,
            List<GroupMappingRow> groups,
            int companyId,
            Func<GroupMappingRow, bool> shape,
            string scope = null)
        {
            var step = NewStep(trace, KindGroup, level, scope);
            if (trace.Outcome != null)
            {
                step.State = DispatchStepState.NotEvaluated;
                return;
            }

            if (!applicable)
            {
                step.State = DispatchStepState.NotApplicable;
                step.Notes.Add("The ticket has no Sub-Category.");
                return;
            }

            var candidates = groups.Where(shape).ToList();
            GroupMappingRow winner = null;
            foreach (var candidate in candidates)
            {
                if (!IsEligibleGroupMapping(candidate, companyId))
                {
                    step.Notes.Add(DescribeIneligibleGroup(candidate, companyId));
                }
                else if (winner == null)
                {
                    winner = candidate;
                }
                else
                {
                    step.Notes.Add("Mapping #" + candidate.Id
                        + " is also eligible but has a higher Id, so the lowest Id wins.");
                }
            }

            if (winner != null)
            {
                step.State = DispatchStepState.Wins;
                step.SupportGroupId = winner.SupportGroupId;
                step.SupportGroupName = winner.SupportGroupName;
                trace.Outcome = GroupWin(winner.SupportGroupId);
                return;
            }

            step.State = candidates.Count > 0
                ? DispatchStepState.Skipped
                : DispatchStepState.NoMapping;
        }

        private static bool IsEligibleGroupMapping(GroupMappingRow m, int companyId)
        {
            return m != null
                && m.IsActive
                && m.CompanyId == companyId
                && m.SupportGroupIsActive
                && (!m.SupportGroupCompanyId.HasValue
                    || m.SupportGroupCompanyId.Value == companyId);
        }

        private static string DescribeIneligibleGroup(GroupMappingRow m, int companyId)
        {
            var reasons = new List<string>();
            if (!m.IsActive)
            {
                reasons.Add("the mapping is inactive");
            }

            if (!m.SupportGroupIsActive)
            {
                reasons.Add("the support group is inactive");
            }

            if (m.SupportGroupCompanyId.HasValue && m.SupportGroupCompanyId.Value != companyId)
            {
                reasons.Add("the support group belongs to another company");
            }

            if (reasons.Count == 0)
            {
                reasons.Add("not eligible");
            }

            var name = string.IsNullOrWhiteSpace(m.SupportGroupName)
                ? "group #" + m.SupportGroupId
                : "group '" + m.SupportGroupName + "'";
            return "Mapping #" + m.Id + " to " + name + " skipped: "
                + string.Join("; ", reasons) + ".";
        }

        private static string DescribeIneligibleAgent(
            IndividualMappingRow m, int companyId, string extraReason = null)
        {
            var reasons = new List<string>();
            if (extraReason != null)
            {
                reasons.Add(extraReason);
            }

            if (!m.IsActive)
            {
                reasons.Add("the mapping is inactive");
            }

            var code = NormalizeAgent(m.SupportAgentCode);
            if (code == null)
            {
                reasons.Add("the agent code is blank");
            }
            else
            {
                if (!m.AgentHoldsItsmAgentRole)
                {
                    reasons.Add("the employee does not hold the ITSM_Agent role");
                }

                if (!IsActiveStatus(m.AgentStatus))
                {
                    reasons.Add("the employee status is '"
                        + (string.IsNullOrWhiteSpace(m.AgentStatus) ? "unknown" : m.AgentStatus.Trim())
                        + "', not Active");
                }

                if (!m.AgentCompanyId.HasValue || m.AgentCompanyId.Value != companyId)
                {
                    reasons.Add("the employee does not belong to this company");
                }
            }

            if (reasons.Count == 0)
            {
                reasons.Add("not eligible");
            }

            return "Mapping #" + m.Id + " to agent " + (code ?? "(blank)") + " skipped: "
                + string.Join("; ", reasons) + ".";
        }

        public static DispatchOutcome GroupWin(int supportGroupId)
        {
            return new DispatchOutcome
            {
                AssigneeCode = null,
                SupportGroupId = supportGroupId,
                IsRoutable = true,
                ConfigurationError = null
            };
        }

        public static DispatchOutcome AgentWin(string assigneeCode)
        {
            return new DispatchOutcome
            {
                AssigneeCode = assigneeCode,
                SupportGroupId = null,
                IsRoutable = true,
                ConfigurationError = null
            };
        }

        /// <summary>
        /// Company-scoped agent resolution. Cascade: Item → Category →
        /// Parent Category. A mapping is eligible only when it is active, its
        /// CompanyId and AgentCompanyId both equal companyId, AgentStatus is
        /// "Active" and the agent code is non-blank. Ineligible mappings are
        /// skipped so resolution falls through to the next level.
        /// </summary>
        public static string ResolveEligibleAgent(
            int companyId,
            int categoryId,
            int subCategoryId,
            int? itemId,
            IEnumerable<IndividualMappingRow> individualMappings)
        {
            if (companyId <= 0)
            {
                return null;
            }

            var rows = (individualMappings ?? Enumerable.Empty<IndividualMappingRow>())
                .Where(m => IsEligibleAgentMapping(m, companyId))
                .OrderBy(m => m.Id)
                .ToList();

            if (itemId.HasValue)
            {
                var item = rows.FirstOrDefault(m =>
                    m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);
                if (item != null)
                {
                    return NormalizeAgent(item.SupportAgentCode);
                }
            }

            var sub = rows.FirstOrDefault(m =>
                m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId
                && !m.ItemId.HasValue);
            if (sub != null)
            {
                return NormalizeAgent(sub.SupportAgentCode);
            }

            var cat = rows.FirstOrDefault(m =>
                m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue);
            if (cat != null)
            {
                return NormalizeAgent(cat.SupportAgentCode);
            }

            return null;
        }

        /// <summary>
        /// L-1: mapping-row gates (active, mapping company) then the centralized
        /// Active + same-company + ITSM_Agent predicate. Caller-supplied
        /// AgentHoldsItsmAgentRole alone never wins.
        /// </summary>
        private static bool IsEligibleAgentMapping(IndividualMappingRow m, int companyId)
        {
            if (m == null
                || !m.IsActive
                || m.CompanyId != companyId
                || string.IsNullOrWhiteSpace(m.SupportAgentCode))
            {
                return false;
            }

            var employee = new EmployeeAuthRow
            {
                EmployeeCode = m.SupportAgentCode,
                EmployeeStatus = m.AgentStatus,
                CompanyId = m.AgentCompanyId
            };
            return ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                employee, m.SupportAgentCode, companyId, m.AgentHoldsItsmAgentRole);
        }

        public static bool IsActiveTeamLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string actorCode,
            int ticketCompanyId)
        {
            if (string.IsNullOrWhiteSpace(actorCode) || ticketCompanyId <= 0)
            {
                return false;
            }

            return (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                IsEligibleMembership(m, supportGroupId, actorCode, ticketCompanyId)
                && m.IsTeamLeader);
        }

        public static bool IsActiveGroupMember(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string employeeCode,
            int ticketCompanyId)
        {
            if (string.IsNullOrWhiteSpace(employeeCode) || ticketCompanyId <= 0)
            {
                return false;
            }

            return (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                IsEligibleMembership(m, supportGroupId, employeeCode, ticketCompanyId));
        }

        /// <summary>
        /// Active membership of an active employee in an active group, where
        /// the employee and the group both belong to the ticket company.
        /// </summary>
        private static bool IsEligibleMembership(
            GroupMemberRow m,
            int supportGroupId,
            string employeeCode,
            int ticketCompanyId)
        {
            return m != null
                && m.SupportGroupId == supportGroupId
                && m.IsActive
                && SameEmployeeCode(m.EmployeeCode, employeeCode)
                && IsActiveStatus(m.EmployeeStatus)
                && m.EmployeeCompanyId.HasValue
                && m.EmployeeCompanyId.Value == ticketCompanyId
                && m.GroupIsActive
                && m.GroupCompanyId.HasValue
                && m.GroupCompanyId.Value == ticketCompanyId;
        }

        /// <summary>
        /// Trimmed employee code, or null when blank. Codes compare without case.
        /// </summary>
        public static string NormalizeEmployeeCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        }

        /// <summary>
        /// The row is the named employee, Active, and in companyId.
        /// A missing row, blank code, or unknown company fails closed.
        /// </summary>
        public static bool IsActiveEmployeeOfCompany(
            EmployeeAuthRow employee,
            string employeeCode,
            int companyId)
        {
            return employee != null
                && companyId > 0
                && SameEmployeeCode(employee.EmployeeCode, employeeCode)
                && IsActiveStatus(employee.EmployeeStatus)
                && employee.CompanyId.HasValue
                && employee.CompanyId.Value == companyId;
        }

        /// <summary>
        /// Claim of an unassigned ticket. The claimant must be an active
        /// employee of the ticket company. Group-owned: active membership of
        /// that group is required (mapped agent alone is not enough).
        /// Group-less (Decision A): mapped agent must also hold an established
        /// ITSM Agent assignment role; Active status alone is not enough.
        /// </summary>
        public static bool CanTakeOwnership(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            int ticketCompanyId,
            string currentAssigneeCode,
            string actorCode,
            EmployeeAuthRow actor,
            bool isMappedAgent,
            bool holdsItsmAgentAssignmentRole)
        {
            if (!string.IsNullOrWhiteSpace(currentAssigneeCode)
                || !IsActiveEmployeeOfCompany(actor, actorCode, ticketCompanyId))
            {
                return false;
            }

            var isMember = supportGroupId.HasValue
                && IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId);
            if (supportGroupId.HasValue)
            {
                return AllowTakeOwnership(supportGroupId, isMappedAgent, isMember);
            }

            // Gate 1 / L-2: role Boolean alone is never enough — Active +
            // company are re-checked through the centralized predicate.
            return isMappedAgent
                && ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    actor, actorCode, ticketCompanyId, holdsItsmAgentAssignmentRole);
        }

        /// <summary>
        /// Reassignment authority of the actor. The actor must be an active
        /// employee of the ticket company, then: an active group member may
        /// assign an unassigned group ticket or hand off an assigned one; the
        /// current assignee keeps the individual path.
        /// </summary>
        public static ReassignActorPath ResolveReassignActorPath(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            int ticketCompanyId,
            string currentAssigneeCode,
            string actorCode,
            EmployeeAuthRow actor)
        {
            if (!IsActiveEmployeeOfCompany(actor, actorCode, ticketCompanyId))
            {
                return ReassignActorPath.Denied;
            }

            var isAssigned = !string.IsNullOrWhiteSpace(currentAssigneeCode);
            var isAssignee = isAssigned && SameEmployeeCode(currentAssigneeCode, actorCode);
            var isMember = supportGroupId.HasValue
                && IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId);

            if (!isAssigned && isMember)
            {
                return ReassignActorPath.GroupAssign;
            }

            if (isAssigned && !isAssignee && isMember)
            {
                return ReassignActorPath.GroupReassign;
            }

            return isAssignee ? ReassignActorPath.CurrentAssignee : ReassignActorPath.Denied;
        }

        /// <summary>
        /// Reassignment target: active employee, same company as the ticket,
        /// and an active member of the ticket's group when it has one.
        /// Group-less (Decision A): target must hold an established ITSM Agent
        /// assignment role; Active same-company alone is not enough.
        /// </summary>
        public static ReassignTargetCheck CheckReassignTarget(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            int ticketCompanyId,
            string targetCode,
            EmployeeAuthRow target,
            bool targetHoldsItsmAgentAssignmentRole)
        {
            if (target == null
                || !SameEmployeeCode(target.EmployeeCode, targetCode)
                || !IsActiveStatus(target.EmployeeStatus))
            {
                return ReassignTargetCheck.NotActive;
            }

            if (!IsActiveEmployeeOfCompany(target, targetCode, ticketCompanyId))
            {
                return ReassignTargetCheck.OtherCompany;
            }

            if (supportGroupId.HasValue)
            {
                if (!IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId))
                {
                    return ReassignTargetCheck.NotGroupMember;
                }

                return ReassignTargetCheck.Eligible;
            }

            // Gate 1 / L-2: centralized Active + company + ITSM_Agent.
            if (!ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                    target, targetCode, ticketCompanyId, targetHoldsItsmAgentAssignmentRole))
            {
                return ReassignTargetCheck.NotItsmAgent;
            }

            return ReassignTargetCheck.Eligible;
        }

        private static bool SameEmployeeCode(string left, string right)
        {
            var l = NormalizeEmployeeCode(left);
            var r = NormalizeEmployeeCode(right);
            return l != null && r != null && string.Equals(l, r, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsActiveStatus(string employeeStatus)
        {
            return string.Equals(
                employeeStatus == null ? null : employeeStatus.Trim(),
                "Active",
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// TakeOwnership for a group-owned ticket requires group membership.
        /// Mapped-agent alone is insufficient when SupportGroupId is set.
        /// Group-less tickets keep the mapped-agent claim path.
        /// </summary>
        public static bool AllowTakeOwnership(
            int? supportGroupId,
            bool isMappedAgent,
            bool isActiveGroupMember)
        {
            if (supportGroupId.HasValue)
            {
                return isActiveGroupMember;
            }

            return isMappedAgent || isActiveGroupMember;
        }

        /// <summary>
        /// Unassigned group ticket: any active same-company group member may
        /// claim (self-assign). Team Leaders remain eligible because they are
        /// active members with IsTeamLeader.
        /// </summary>
        public static bool CanClaimAsGroupMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId);
        }

        /// <summary>
        /// Kept for call-site clarity: TL claim is a subset of group-member claim.
        /// </summary>
        public static bool CanClaimAsTeamLeader(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            return IsActiveTeamLeader(members, supportGroupId.Value, actorCode, ticketCompanyId);
        }

        /// <summary>
        /// Unassigned group ticket: an active group member may assign to another
        /// (or the same) active member of that group. Cross-group / cross-company
        /// targets fail IsActiveGroupMember.
        /// </summary>
        public static bool CanGroupMemberAssignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        /// <summary>
        /// Already-assigned group ticket: an active group member may reassign
        /// to an active member of the same group and company. Requires a
        /// non-blank currentAssigneeCode; use CanGroupMemberAssignMember for an
        /// unassigned ticket.
        /// </summary>
        public static bool CanGroupMemberReassignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveGroupMember(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        /// <summary>
        /// Kept for call-site clarity: TL assign is a subset of group-member assign.
        /// </summary>
        public static bool CanTeamLeaderAssignMember(
            IEnumerable<GroupMemberRow> members,
            int? supportGroupId,
            string actorCode,
            string targetCode,
            int ticketCompanyId,
            string currentAssigneeCode)
        {
            if (!supportGroupId.HasValue
                || string.IsNullOrWhiteSpace(targetCode)
                || !string.IsNullOrWhiteSpace(currentAssigneeCode))
            {
                return false;
            }

            if (!IsActiveTeamLeader(members, supportGroupId.Value, actorCode, ticketCompanyId))
            {
                return false;
            }

            return IsActiveGroupMember(members, supportGroupId.Value, targetCode, ticketCompanyId);
        }

        public static string ValidateOneActiveLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            string candidateEmployeeCode,
            bool candidateIsLeader,
            bool candidateIsActive)
        {
            if (!candidateIsActive || !candidateIsLeader)
            {
                return null;
            }

            var other = (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && m.IsTeamLeader
                && !string.Equals(m.EmployeeCode, candidateEmployeeCode, StringComparison.OrdinalIgnoreCase));

            return other
                ? "Only one active Team Leader is allowed per support group."
                : null;
        }

        public static string ValidateActiveGroupHasLeader(
            IEnumerable<GroupMemberRow> members,
            int supportGroupId,
            bool groupIsActive)
        {
            if (!groupIsActive)
            {
                return null;
            }

            var hasLeader = (members ?? Enumerable.Empty<GroupMemberRow>()).Any(m =>
                m.SupportGroupId == supportGroupId
                && m.IsActive
                && m.IsTeamLeader
                && string.Equals(m.EmployeeStatus, "Active", StringComparison.OrdinalIgnoreCase));

            return hasLeader
                ? null
                : "An active support group requires one active Team Leader.";
        }

        /// <summary>
        /// Company-scoped conflict check for a new group mapping against the
        /// individual (agent) mappings already present in the company.
        /// Shape: Item when itemId is set; otherwise Category when
        /// isCategoryLevel; otherwise Parent Category.
        /// </summary>
        public static string ValidateNoConflictingIndividual(
            bool isCategoryLevel,
            int categoryId,
            int? subCategoryId,
            IEnumerable<IndividualMappingRow> individualsAtCompany,
            int? itemId = null)
        {
            var rows = individualsAtCompany ?? Enumerable.Empty<IndividualMappingRow>();

            if (itemId.HasValue)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Item-level mapping requires SubCategoryId.";
                }

                var itemConflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);

                return itemConflict
                    ? "An individual support mapping already exists at this Item level."
                    : null;
            }

            if (isCategoryLevel)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Category-level group mapping requires SubCategoryId.";
                }

                var conflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && !m.ItemId.HasValue);

                return conflict
                    ? "An individual support mapping already exists at this Category level."
                    : null;
            }

            var parentConflict = rows.Any(m =>
                m.IsActive
                && m.CategoryId.HasValue && m.CategoryId.Value == categoryId
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue);

            return parentConflict
                ? "An individual support mapping already exists at this Parent Category level."
                : null;
        }

        /// <summary>
        /// Company-scoped conflict check for a new mapping against the group
        /// mappings already present in the company.
        /// Shape: Item when itemId is set; otherwise Category when
        /// isCategoryLevel; otherwise Parent Category.
        /// </summary>
        public static string ValidateNoConflictingGroup(
            bool isCategoryLevel,
            int categoryId,
            int? subCategoryId,
            IEnumerable<GroupMappingRow> groupsAtCompany,
            int? itemId = null)
        {
            var rows = groupsAtCompany ?? Enumerable.Empty<GroupMappingRow>();

            if (itemId.HasValue)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Item-level check requires SubCategoryId.";
                }

                var itemConflict = rows.Any(m =>
                    m.IsActive
                    && m.CategoryId == categoryId
                    && m.SubCategoryId.HasValue && m.SubCategoryId.Value == subCategoryId.Value
                    && m.ItemId.HasValue && m.ItemId.Value == itemId.Value);

                return itemConflict
                    ? "A support group mapping already exists at this Item level."
                    : null;
            }

            if (isCategoryLevel)
            {
                if (!subCategoryId.HasValue)
                {
                    return "Category-level check requires SubCategoryId.";
                }

                var conflict = rows.Any(m =>
                    m.IsActive
                    && m.SubCategoryId.HasValue
                    && m.SubCategoryId.Value == subCategoryId.Value
                    && !m.ItemId.HasValue);

                return conflict
                    ? "A support group mapping already exists at this Category level."
                    : null;
            }

            var parentConflict = rows.Any(m =>
                m.IsActive
                && !m.SubCategoryId.HasValue
                && !m.ItemId.HasValue
                && m.CategoryId == categoryId);

            return parentConflict
                ? "A support group mapping already exists at this Parent Category level."
                : null;
        }

        public static string ValidateDeactivateGroup(bool hasUnresolvedTickets)
        {
            return hasUnresolvedTickets
                ? "Cannot deactivate a support group that still owns unresolved tickets."
                : null;
        }

        private static string NormalizeAgent(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        }
    }
}
