// ========================================================================
// When: 2026-12-31
// What: Default remains O-3: a branch mapping names an agent based in
//       that branch. A Category Config admin may override one mapping
//       when the override columns exist, the override is requested, and
//       a reason is given. A matching home branch clears the override.
// Why:  Stainless Head Office and similar branch maps can name a
//       same-company agent based elsewhere, without changing the default.
// Language: C# 5 compatible.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class SupportMappingHomeBranchOverrideRules
    {
        public const int ReasonMax = 1000;

        public const string AgentNotInBranchMessage =
            "A branch mapping must name an agent based in that branch. Choose an agent of that branch, or map the agent company-wide.";

        public const string OverrideRequiresReasonMessage =
            "Overriding the home-branch rule requires a reason.";

        public const string OverrideReasonTooLongMessage =
            "Home-branch override reason must be 1000 characters or fewer.";

        public static bool HomeBranchMatches(int? agentHomeBranchId, int mappingBranchId)
        {
            return agentHomeBranchId.HasValue && agentHomeBranchId.Value == mappingBranchId;
        }

        /// <summary>
        /// Decides whether a branch mapping may be saved and whether the
        /// override flag and reason should be stored. Company-wide rows
        /// do not call this method.
        /// </summary>
        public static bool TryDecide(
            bool columnsInstalled,
            bool homeBranchMatches,
            bool overrideRequested,
            string reason,
            out bool persistOverride,
            out string persistReason,
            out string error)
        {
            persistOverride = false;
            persistReason = null;
            error = null;

            if (homeBranchMatches)
            {
                return true;
            }

            if (!columnsInstalled || !overrideRequested)
            {
                error = AgentNotInBranchMessage;
                return false;
            }

            var trimmed = reason == null ? string.Empty : reason.Trim();
            if (trimmed.Length == 0)
            {
                error = OverrideRequiresReasonMessage;
                return false;
            }

            if (trimmed.Length > ReasonMax)
            {
                error = OverrideReasonTooLongMessage;
                return false;
            }

            persistOverride = true;
            persistReason = trimmed;
            return true;
        }

        /// <summary>
        /// Branch-step skip reason. Override allows a mismatch or an
        /// unknown home branch. Without override, O-3 still skips.
        /// </summary>
        public static string BranchHomeSkipReason(
            bool allowOtherHomeBranch,
            int? agentHomeBranchId,
            int serviceBranchId)
        {
            if (allowOtherHomeBranch)
            {
                return null;
            }

            if (HomeBranchMatches(agentHomeBranchId, serviceBranchId))
            {
                return null;
            }

            return "the employee is not based in the service branch";
        }

        public static bool OverrideAllowedMismatch(
            bool allowOtherHomeBranch,
            int? agentHomeBranchId,
            int serviceBranchId)
        {
            return allowOtherHomeBranch
                && !HomeBranchMatches(agentHomeBranchId, serviceBranchId);
        }
    }
}
