using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// WHO-1 dated 2026-11-30. Role membership alone does not approve.
    /// Approval remains TicketApprovals.ApproverCode plus CanApproveTicket.
    /// SR Manager path uses the requester's ReportingManagerCode.
    /// CR approval authority is IT Head / HOD (never Reporting Manager).
    /// This type does not treat the literal code "1" as an approver.
    /// </summary>
    public static class ApprovalAuthorityRules
    {
        public const string ManagerRoleKey = "ITSM_Manager";

        public const string ServiceRequestCode = "SR";

        public const string ChangeRequestCode = "CR";

        public static bool RoleGrantsApproval(string roleKey)
        {
            return false;
        }

        public static bool IsOwnRequest(string actorCode, string requesterCode)
        {
            return string.Equals(requesterCode, actorCode, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsChangeRequest(string requestTypeCode)
        {
            return string.Equals(
                requestTypeCode,
                ChangeRequestCode,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsServiceRequest(string requestTypeCode)
        {
            return string.Equals(
                requestTypeCode,
                ServiceRequestCode,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Maps request-type approval flags to create-time seeding.
        /// CR never seeds a Reporting Manager row; a CR with only the Manager
        /// flag still requires the active IT Head (misconfigured flag redirect).
        /// IR and other codes remain flag-driven.
        /// </summary>
        public static void ResolveSeedingFlags(
            string requestTypeCode,
            bool requiresManagerApproval,
            bool requiresItHeadApproval,
            out bool seedManagerFromReportingManager,
            out bool seedItHead)
        {
            if (IsChangeRequest(requestTypeCode))
            {
                seedManagerFromReportingManager = false;
                seedItHead = requiresItHeadApproval || requiresManagerApproval;
                return;
            }

            seedManagerFromReportingManager = requiresManagerApproval;
            seedItHead = requiresItHeadApproval;
        }

        /// <summary>
        /// Approval Config save: CR Manager Approval is coerced off and IT Head
        /// on so stored flags match WHO-1. Returns true when flags changed.
        /// </summary>
        public static bool NormalizeConfigFlags(
            string requestTypeCode,
            ref bool requiresManagerApproval,
            ref bool requiresItHeadApproval)
        {
            if (!IsChangeRequest(requestTypeCode) || !requiresManagerApproval)
            {
                return false;
            }

            requiresManagerApproval = false;
            requiresItHeadApproval = true;
            return true;
        }
    }
}
