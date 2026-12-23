// ========================================================================
// When: 2026-12-14
// What: C2/C6 CR eligibility predicates — Company-Wide IT Team membership.
//       Pure rules; no EF, no System.Web, no role-key grants.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// CR create eligibility from Company-Wide IT Team membership rows.
    /// </summary>
    public static class CompanyItTeamRules
    {
        public const string CrNotEligibleMessage =
            "Change Request creation requires active Company-Wide IT Team membership.";

        /// <summary>
        /// Membership is required, except for the configured Global IT Head, whose
        /// Change Request is approved by their Reporting Manager instead.
        /// </summary>
        public static string ChangeRequestBlockReason(bool isGlobalItHead, bool membershipEligible)
        {
            if (isGlobalItHead)
            {
                return null;
            }

            if (!membershipEligible)
            {
                return CrNotEligibleMessage;
            }

            return null;
        }

        /// <summary>
        /// True when the membership row is active, the employee is Active, and
        /// the employee company matches the membership company.
        /// </summary>
        public static bool IsEligibleCrCreator(
            bool membershipIsActive,
            string employeeStatus,
            int? employeeCompanyId,
            int membershipCompanyId)
        {
            if (!membershipIsActive || membershipCompanyId <= 0)
            {
                return false;
            }

            if (!string.Equals(
                employeeStatus == null ? null : employeeStatus.Trim(),
                "Active",
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return employeeCompanyId.HasValue
                && employeeCompanyId.Value == membershipCompanyId;
        }
    }
}
