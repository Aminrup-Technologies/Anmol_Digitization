// ========================================================================
// When: 2026-12-14
// What: QUEUE-1 and C3 runtime seeding decisions on top of ResolveSeedingFlags.
//       Pure rules — no EF, no System.Web. TicketService applies the outcomes.
// Why:  Confirmed owner decisions: invalid RM → IT Head-only for normal
//       requesters (QUEUE-1); Global IT Head SR is Manager-only and fails
//       closed on invalid RM; Global IT Head cannot create CR (C3).
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Reporting Manager validity for create-time approval seeding.
    /// </summary>
    public enum ReportingManagerValidity
    {
        Valid = 0,
        Missing = 1,
        Inactive = 2,
        CrossCompany = 3,
        Self = 4
    }

    /// <summary>
    /// QUEUE-1 / C3 adjustments after <see cref="ApprovalAuthorityRules.ResolveSeedingFlags"/>.
    /// </summary>
    public static class ApprovalSeedingRules
    {
        public const string GlobalItHeadCrProhibitedMessage =
            "The Global IT Head cannot create Change Requests.";

        public const string GlobalItHeadSrRequiresManagerMessage =
            "A Global IT Head Service Request requires an active same-company "
            + "Reporting Manager who is not the requester.";

        public const string IrManagerMissingMessage =
            "Manager approval is enabled for this request type, "
            + "but the requester has no valid Reporting Manager on MST_UserMaster.";

        /// <summary>
        /// Classifies the requester's Reporting Manager for QUEUE-1 / C3.
        /// </summary>
        public static ReportingManagerValidity ClassifyReportingManager(
            string requesterCode,
            int requesterCompanyId,
            string reportingManagerCode,
            string reportingManagerStatus,
            int? reportingManagerCompanyId)
        {
            if (string.IsNullOrWhiteSpace(reportingManagerCode))
            {
                return ReportingManagerValidity.Missing;
            }

            if (string.Equals(
                requesterCode == null ? null : requesterCode.Trim(),
                reportingManagerCode.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                return ReportingManagerValidity.Self;
            }

            if (!string.Equals(
                reportingManagerStatus == null ? null : reportingManagerStatus.Trim(),
                "Active",
                StringComparison.OrdinalIgnoreCase))
            {
                return ReportingManagerValidity.Inactive;
            }

            if (!reportingManagerCompanyId.HasValue
                || reportingManagerCompanyId.Value <= 0
                || reportingManagerCompanyId.Value != requesterCompanyId)
            {
                return ReportingManagerValidity.CrossCompany;
            }

            return ReportingManagerValidity.Valid;
        }

        /// <summary>
        /// Resolves which approval rows to seed. When <paramref name="failClosedMessage"/>
        /// is non-null, create must roll back and throw that message.
        /// </summary>
        public static void ResolveRuntimeSeeds(
            string requestTypeCode,
            bool requiresManagerApproval,
            bool requiresItHeadApproval,
            bool requesterIsGlobalItHead,
            ReportingManagerValidity managerValidity,
            out bool seedManager,
            out bool seedItHead,
            out string failClosedMessage)
        {
            failClosedMessage = null;

            bool baseManager;
            bool baseItHead;
            ApprovalAuthorityRules.ResolveSeedingFlags(
                requestTypeCode,
                requiresManagerApproval,
                requiresItHeadApproval,
                out baseManager,
                out baseItHead);

            if (ApprovalAuthorityRules.IsChangeRequest(requestTypeCode)
                && requesterIsGlobalItHead)
            {
                seedManager = false;
                seedItHead = false;
                failClosedMessage = GlobalItHeadCrProhibitedMessage;
                return;
            }

            if (ApprovalAuthorityRules.IsServiceRequest(requestTypeCode)
                && requesterIsGlobalItHead)
            {
                if (managerValidity == ReportingManagerValidity.Valid)
                {
                    seedManager = true;
                    seedItHead = false;
                    return;
                }

                seedManager = false;
                seedItHead = false;
                failClosedMessage = GlobalItHeadSrRequiresManagerMessage;
                return;
            }

            if (baseManager && managerValidity != ReportingManagerValidity.Valid)
            {
                if (ApprovalAuthorityRules.IsServiceRequest(requestTypeCode))
                {
                    // QUEUE-1: IT Head-only; no Manager row.
                    seedManager = false;
                    seedItHead = true;
                    return;
                }

                // IR / other flag-driven Manager seed: fail closed (not QUEUE-1).
                seedManager = false;
                seedItHead = false;
                failClosedMessage = IrManagerMissingMessage;
                return;
            }

            seedManager = baseManager;
            seedItHead = baseItHead;
        }

        public static bool IsItHeadApprovalLevel(string approvalLevel)
        {
            return string.Equals(
                approvalLevel == null ? null : approvalLevel.Trim(),
                "ItHead",
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
