// ========================================================================
// When: 2026-12-05 (Phase E remediation)
// What: Pure reopen ownership decision — retain eligible assignee, clear to
//       existing support group, or move group-less tickets to the company
//       default group. Fail closed when no valid default exists.
// Why:  Owner-approved reopen eligibility; ChangeStatus must call this so
//       tests exercise the same predicates as production.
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
        /// Blank assignee is treated as nothing to retain (caller skips).
        /// </summary>
        public static bool IsPreviousAssigneeEligible(
            string assigneeCode,
            string employeeStatus,
            int? employeeCompanyId,
            int ticketCompanyId,
            int? supportGroupId,
            bool isActiveGroupMember)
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

            if (supportGroupId.HasValue && !isActiveGroupMember)
            {
                return false;
            }

            return true;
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
