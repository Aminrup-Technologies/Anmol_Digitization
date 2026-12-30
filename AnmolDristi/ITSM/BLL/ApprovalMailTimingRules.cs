// ========================================================================
// When: 2026-12-30
// What: Pure decisions for later-approver (L2) approval mail timing.
//       No EF and no System.Web. A missing stored flag is sequential.
// Why:  Create, Manager approval, restart, and reroute must share one rule.
//       Approval order is unchanged: L2 still cannot approve while L1 is
//       pending. Language level: C# 5 compatible.
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    public static class ApprovalMailTimingRules
    {
        public const string ManagerLevel = "Manager";
        public const string ItHeadLevel = "ItHead";
        public const string ApprovalRequestedSubjectPrefix = "ITSM Approval Requested:";

        /// <summary>
        /// A missing row, or a missing table, is sequential.
        /// </summary>
        public static bool ResolveParallel(bool? storedNotifyInParallel)
        {
            return storedNotifyInParallel.HasValue && storedNotifyInParallel.Value;
        }

        /// <summary>
        /// Mail the later approver at create (or restart) when there is no
        /// pending Manager step, or when the company chose parallel mail.
        /// </summary>
        public static bool ShouldNotifyLaterApproverAtCreate(
            bool managerStepPending,
            bool notifyInParallel)
        {
            return !managerStepPending || notifyInParallel;
        }

        /// <summary>
        /// After Manager approval, mail the later approver when that step is
        /// still pending and that person was not already queued for this
        /// Approval Requested notice.
        /// </summary>
        public static bool ShouldNotifyLaterApproverAfterManagerApproval(
            bool laterStepStillPending,
            bool alreadyQueued)
        {
            return laterStepStillPending && !alreadyQueued;
        }

        /// <summary>
        /// Restart mails Manager always. A later step follows the create rule.
        /// </summary>
        public static bool ShouldNotifyOnRestart(
            string approvalLevel,
            bool managerStepSeeded,
            bool notifyInParallel)
        {
            if (IsManagerLevel(approvalLevel))
            {
                return true;
            }

            if (!IsLaterApproverLevel(approvalLevel))
            {
                return true;
            }

            return ShouldNotifyLaterApproverAtCreate(managerStepSeeded, notifyInParallel);
        }

        /// <summary>
        /// Reroute mails the new Manager always. A later step is mailed only
        /// when that step is currently due: Manager is not still pending, or
        /// the company chose parallel mail.
        /// </summary>
        public static bool ShouldNotifyOnReroute(
            string approvalLevel,
            bool managerStillPending,
            bool notifyInParallel)
        {
            if (IsManagerLevel(approvalLevel))
            {
                return true;
            }

            if (!IsLaterApproverLevel(approvalLevel))
            {
                return true;
            }

            return ShouldNotifyLaterApproverAtCreate(managerStillPending, notifyInParallel);
        }

        public static bool IsManagerLevel(string approvalLevel)
        {
            return string.Equals(
                approvalLevel == null ? null : approvalLevel.Trim(),
                ManagerLevel,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsItHeadLevel(string approvalLevel)
        {
            return string.Equals(
                approvalLevel == null ? null : approvalLevel.Trim(),
                ItHeadLevel,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsLaterApproverLevel(string approvalLevel)
        {
            return IsItHeadLevel(approvalLevel)
                || MasterDataApprovalRules.IsMasterOwnerLevel(approvalLevel);
        }

        public static bool IsApprovalRequestedSubject(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject))
            {
                return false;
            }

            return subject.Trim().StartsWith(
                ApprovalRequestedSubjectPrefix,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// True when a queued Approval Requested row belongs to this employee.
        /// Test mode delivers executor mail to one mailbox, so the employee
        /// name is the discriminator when the address is the test mailbox.
        /// </summary>
        public static bool QueueRowMatchesEmployee(
            string recipientEmail,
            string recipientName,
            string employeeEmail,
            string employeeName,
            string testExecutorEmail)
        {
            if (SameText(recipientEmail, employeeEmail) && !string.IsNullOrWhiteSpace(employeeEmail))
            {
                return true;
            }

            if (SameText(recipientName, employeeName) && !string.IsNullOrWhiteSpace(employeeName))
            {
                return true;
            }

            return SameText(recipientEmail, testExecutorEmail)
                && SameText(recipientName, employeeName)
                && !string.IsNullOrWhiteSpace(employeeName);
        }

        private static bool SameText(string left, string right)
        {
            return string.Equals(
                left == null ? null : left.Trim(),
                right == null ? null : right.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }
    }
}
