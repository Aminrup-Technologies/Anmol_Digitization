using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// HIGH-1 / LOW-1: when the same ApproverCode holds more than one pending
    /// approval row, Manager is the actionable level first. Used by both
    /// TicketDetailService visibility and TicketUpdateService.ApproveTicket
    /// so UI and mutation stay consistent.
    /// </summary>
    public static class ApprovalPendingSelectionRules
    {
        public const string ManagerLevel = "Manager";

        /// <summary>
        /// Picks the pending row the actor may act on now. Prefers Manager
        /// when present; otherwise the first remaining pending row.
        /// </summary>
        public static T SelectPendingRow<T>(
            IList<T> pendingForApprover,
            Func<T, string> approvalLevelSelector)
            where T : class
        {
            if (pendingForApprover == null || pendingForApprover.Count == 0
                || approvalLevelSelector == null)
            {
                return null;
            }

            for (var i = 0; i < pendingForApprover.Count; i++)
            {
                var row = pendingForApprover[i];
                if (row == null)
                {
                    continue;
                }

                if (string.Equals(
                    approvalLevelSelector(row),
                    ManagerLevel,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return row;
                }
            }

            for (var i = 0; i < pendingForApprover.Count; i++)
            {
                if (pendingForApprover[i] != null)
                {
                    return pendingForApprover[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Detail-page / UI helper: Manager-first pending level for the actor.
        /// </summary>
        public static string SelectPendingLevel(IList<string> pendingLevelsForApprover)
        {
            var selected = SelectPendingRow(
                pendingLevelsForApprover,
                level => level);
            return selected;
        }

        /// <summary>
        /// True when the selected pending level may be approved now.
        /// ItHead remains blocked while any Manager row is still Pending.
        /// </summary>
        public static bool CanApproveSelectedLevel(
            string selectedPendingLevel,
            bool managerStillPendingOnTicket)
        {
            if (string.IsNullOrWhiteSpace(selectedPendingLevel))
            {
                return false;
            }

            if ((string.Equals(
                    selectedPendingLevel,
                    "ITHead",
                    StringComparison.OrdinalIgnoreCase)
                    || MasterDataApprovalRules.IsMasterOwnerLevel(selectedPendingLevel))
                && managerStillPendingOnTicket)
            {
                return false;
            }

            return true;
        }
    }
}
