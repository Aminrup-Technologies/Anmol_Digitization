// ========================================================================
// When: 2026-12-05 (Phase E remediation)
// What: Pure reopen ownership decision — retain eligible assignee, clear to
//       existing support group, or move group-less tickets to the company
//       default group. Fail closed when no valid default exists.
// Why:  Owner-approved reopen eligibility; ChangeStatus must call this so
//       tests exercise the same predicates as production.
//       2026-12-07: Decide returns the post-reopen assignee, support group,
//       and Reassignment audit tuple that ApplyReopenOwnership writes.
//       2026-12-08 (Gate 1 / M-1): group-less reopen retain also requires
//       ITSM_Agent eligibility; revoked agent role fails closed to the
//       established clear / company-default path.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class ReopenOwnershipRules
    {
        public const string FailClosedNoCompanyDefaultMessage =
            "Cannot reopen: no active company-default support group is configured for this company.";

        public const string ReassignmentDetailClearIneligible =
            "ReopenIneligibleAssignee";

        public enum Outcome
        {
            RetainAssignee = 0,
            ClearToExistingSupportGroup = 1,
            MoveToCompanyDefaultGroup = 2,
            FailClosedNoCompanyDefault = 3
        }

        /// <summary>
        /// Eligible when Active, same company as the ticket, and — for
        /// group-owned tickets — still an active member of that support group.
        /// Group-less (Gate 1): also requires ITSM_Agent role capability
        /// (<paramref name="holdsItsmAgentRole"/>). Blank assignee is treated
        /// as nothing to retain (caller skips).
        /// </summary>
        public static bool IsPreviousAssigneeEligible(
            string assigneeCode,
            string employeeStatus,
            int? employeeCompanyId,
            int ticketCompanyId,
            int? supportGroupId,
            bool isActiveGroupMember,
            bool holdsItsmAgentRole)
        {
            if (string.IsNullOrWhiteSpace(assigneeCode) || ticketCompanyId <= 0)
            {
                return false;
            }

            if (!string.Equals(employeeStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!employeeCompanyId.HasValue || employeeCompanyId.Value != ticketCompanyId)
            {
                return false;
            }

            if (supportGroupId.HasValue)
            {
                return isActiveGroupMember;
            }

            // Gate 1 / M-1: agent-path retain uses the same Active + company +
            // ITSM_Agent predicate shape as assignment (role alone insufficient).
            var employee = new EmployeeAuthRow
            {
                EmployeeCode = assigneeCode.Trim(),
                EmployeeStatus = employeeStatus,
                CompanyId = employeeCompanyId
            };
            return ItsmAgentEligibilityRules.IsEligibleAgentPathAssignee(
                employee, assigneeCode, ticketCompanyId, holdsItsmAgentRole);
        }

        /// <summary>
        /// companyDefaultGroupId must already be validated (active, same company,
        /// IsCompanyDefault) by the caller using DispatchService selection rules.
        /// </summary>
        public static Outcome Resolve(
            bool previousAssigneeEligible,
            int? supportGroupId,
            int? companyDefaultGroupId)
        {
            if (previousAssigneeEligible)
            {
                return Outcome.RetainAssignee;
            }

            if (supportGroupId.HasValue)
            {
                return Outcome.ClearToExistingSupportGroup;
            }

            if (companyDefaultGroupId.HasValue && companyDefaultGroupId.Value > 0)
            {
                return Outcome.MoveToCompanyDefaultGroup;
            }

            return Outcome.FailClosedNoCompanyDefault;
        }

        public sealed class Decision
        {
            public Outcome Outcome { get; internal set; }

            /// <summary>Set only when the reopen fails closed; nothing may then be persisted.</summary>
            public string Error { get; internal set; }

            /// <summary>Assignee after reopen. Null when the prior assignee is cleared.</summary>
            public string AssigneeCode { get; internal set; }

            public int? SupportGroupId { get; internal set; }

            public bool WritesReassignmentAudit { get; internal set; }

            public string AuditActionType { get; internal set; }

            public string AuditOldValue { get; internal set; }

            public string AuditNewValue { get; internal set; }

            public string AuditDetail { get; internal set; }
        }

        /// <summary>
        /// priorAssigneeCode must be the trimmed, non-blank current assignee;
        /// the caller skips ownership when the ticket has no assignee.
        /// </summary>
        public static Decision Decide(
            string priorAssigneeCode,
            bool previousAssigneeEligible,
            int? supportGroupId,
            int? companyDefaultGroupId)
        {
            var decision = new Decision
            {
                Outcome = Resolve(previousAssigneeEligible, supportGroupId, companyDefaultGroupId),
                AssigneeCode = priorAssigneeCode,
                SupportGroupId = supportGroupId
            };

            if (decision.Outcome == Outcome.RetainAssignee)
            {
                return decision;
            }

            if (decision.Outcome == Outcome.FailClosedNoCompanyDefault)
            {
                decision.Error = FailClosedNoCompanyDefaultMessage;
                return decision;
            }

            decision.AuditDetail = ReassignmentDetailClearIneligible;
            if (decision.Outcome == Outcome.MoveToCompanyDefaultGroup)
            {
                decision.SupportGroupId = companyDefaultGroupId.Value;
                decision.AuditDetail = SupportGroupChangeDetail(
                    supportGroupId, companyDefaultGroupId.Value);
            }

            decision.AssigneeCode = null;
            decision.WritesReassignmentAudit = true;
            decision.AuditActionType = TicketTatRules.ActionReassignment;
            decision.AuditOldValue = priorAssigneeCode;
            decision.AuditNewValue = TicketTatRules.UnassignedValue;
            return decision;
        }

        public static string SupportGroupChangeDetail(int? oldSupportGroupId, int newSupportGroupId)
        {
            var oldText = oldSupportGroupId.HasValue
                ? oldSupportGroupId.Value.ToString()
                : "none";
            return ReassignmentDetailClearIneligible
                + ";SupportGroupId:"
                + oldText
                + "->"
                + newSupportGroupId;
        }
    }
}
