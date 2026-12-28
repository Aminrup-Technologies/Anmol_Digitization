// ========================================================================
// When: 2026-12-24
// What: Pure rules for the ITSM Admin approval-workflow re-trigger:
//       restart the approval flow from step one with today's employee
//       master, or re-route one pending approval step to another approver.
//       Allowed only while the ticket is New or Pending Approval and no
//       approval has been granted. Replaced rows are kept as "Superseded".
// Why:  A ticket raised while the requester's reporting manager was not
//       mapped (QUEUE-1 sent it to the IT Head only) or had a wrong email
//       could not be corrected after creation. No EF, no System.Web.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public static class WorkflowRetriggerRules
    {
        /// <summary>dbo.Permission key; granted to RoleKey ITSMAdmin.</summary>
        public const string ManagePermission = "ITSM.Workflow.Retrigger";

        public const string PendingStatus = "Pending";
        public const string ApprovedStatus = "Approved";

        /// <summary>TicketApprovals.ApprovalStatus of a row replaced by a re-trigger.</summary>
        public const string SupersededStatus = "Superseded";

        public const string RestartAuditAction = "WorkflowRestart";
        public const string RerouteAuditAction = "ApproverReroute";

        public const string NewStatusName = "New";
        public const string PendingApprovalStatusName = "Pending Approval";

        /// <summary>The reason is copied into TicketApprovals.Comments (500).</summary>
        public const int ReasonMax = 400;

        public const string ManagerLevel = "Manager";
        public const string ItHeadLevel = "ItHead";

        public static bool IsSuperseded(string approvalStatus)
        {
            return string.Equals(
                approvalStatus == null ? null : approvalStatus.Trim(),
                SupersededStatus,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsPending(string approvalStatus)
        {
            return string.Equals(
                approvalStatus == null ? null : approvalStatus.Trim(),
                PendingStatus,
                StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsItHeadLevel(string approvalLevel)
        {
            return string.Equals(
                approvalLevel == null ? null : approvalLevel.Trim(),
                ItHeadLevel,
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Null when the ticket may be re-triggered; otherwise the refusal shown
        /// to the administrator. <paramref name="allowGranted"/> is for
        /// re-routing a pending QA owner step (2026-12-28): the Reporting Manager
        /// has normally approved by then, and the owner may have changed.
        /// </summary>
        public static string EligibilityRefusal(
            string statusName,
            bool statusIsTerminal,
            IEnumerable<string> approvalStatuses,
            bool allowGranted = false)
        {
            if (statusIsTerminal)
            {
                return "A " + (statusName ?? "closed") + " ticket cannot be re-triggered.";
            }

            var name = statusName == null ? string.Empty : statusName.Trim();
            if (!string.Equals(name, NewStatusName, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(name, PendingApprovalStatusName, StringComparison.OrdinalIgnoreCase))
            {
                return "Only a ticket in New or Pending Approval can be re-triggered. This ticket is "
                    + (name.Length == 0 ? "in an unknown status" : name) + ".";
            }

            var granted = (approvalStatuses ?? Enumerable.Empty<string>())
                .Any(s => string.Equals(
                    s == null ? null : s.Trim(),
                    ApprovedStatus,
                    StringComparison.OrdinalIgnoreCase));
            if (granted && !allowGranted)
            {
                return "An approval has already been granted on this ticket, so its workflow cannot be re-triggered.";
            }

            return null;
        }

        public static string ReasonRefusal(string reason)
        {
            var text = reason == null ? string.Empty : reason.Trim();
            if (text.Length == 0)
            {
                return "A reason is required to re-trigger the workflow.";
            }

            if (text.Length > ReasonMax)
            {
                return "The reason must be " + ReasonMax + " characters or fewer.";
            }

            return null;
        }

        /// <summary>
        /// Null when <paramref name="newApproverCode"/> may take over the pending
        /// step. A Manager step needs an active employee of the ticket company;
        /// an IT Head step also accepts the configured active IT Head.
        /// </summary>
        public static string RerouteTargetRefusal(
            string approvalLevel,
            string newApproverCode,
            bool newApproverFound,
            string newApproverStatus,
            int? newApproverCompanyId,
            bool newApproverHasEmail,
            string requesterCode,
            string currentApproverCode,
            int ticketCompanyId,
            string configuredItHeadCode,
            IEnumerable<string> otherPendingApproverCodes)
        {
            var code = newApproverCode == null ? string.Empty : newApproverCode.Trim();
            if (code.Length == 0)
            {
                return "Choose the new approver.";
            }

            if (!newApproverFound)
            {
                return "Employee " + code + " was not found in the employee master.";
            }

            if (SameCode(code, requesterCode))
            {
                return "The requester cannot approve their own ticket.";
            }

            if (SameCode(code, currentApproverCode))
            {
                return "That employee is already the approver for this step. Use Restart full flow to send the request again.";
            }

            if (!string.Equals(
                newApproverStatus == null ? null : newApproverStatus.Trim(),
                "Active",
                StringComparison.OrdinalIgnoreCase))
            {
                return "The new approver must be an active employee.";
            }

            var sameCompany = newApproverCompanyId.HasValue
                && newApproverCompanyId.Value > 0
                && newApproverCompanyId.Value == ticketCompanyId;
            var isConfiguredItHead = IsItHeadLevel(approvalLevel)
                && SameCode(code, configuredItHeadCode);
            if (!sameCompany && !isConfiguredItHead)
            {
                return "The new approver must be an employee of the ticket's company.";
            }

            if ((otherPendingApproverCodes ?? Enumerable.Empty<string>()).Any(c => SameCode(c, code)))
            {
                return "That employee already holds another pending approval step on this ticket.";
            }

            if (!newApproverHasEmail)
            {
                return "The new approver has no email address in the employee master, so the approval request cannot be sent. Correct the email first.";
            }

            return null;
        }

        /// <summary>"Manager: Name (CODE); IT Head: ..." clipped to the audit value width (200).</summary>
        public static string StepSummary(IEnumerable<KeyValuePair<string, string>> levelAndApprover)
        {
            var parts = (levelAndApprover ?? Enumerable.Empty<KeyValuePair<string, string>>())
                .Select(p => LevelLabel(p.Key) + ": " + (p.Value ?? string.Empty).Trim())
                .ToList();
            var text = parts.Count == 0 ? "None" : string.Join("; ", parts);
            return text.Length <= 200 ? text : text.Substring(0, 197) + "...";
        }

        public static string LevelLabel(string approvalLevel)
        {
            return IsItHeadLevel(approvalLevel)
                ? "IT Head"
                : MasterDataApprovalRules.IsMasterOwnerLevel(approvalLevel)
                    ? MasterDataApprovalRules.MasterOwnerLabel
                    : "Manager";
        }

        private static bool SameCode(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
            {
                return false;
            }

            return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
