// ========================================================================
// When: 2026-12-28
// What: Pure rules for Master Data (MD) tickets: the fixed approval route
//       (Reporting Manager, then QA owner), who may be the QA owner, and who
//       may approve on the owner's behalf. No EF, no System.Web.
// Why:  SKU and tare weight requests raised from the QA forms. The IR / SR /
//       CR rules in ApprovalSeedingRules are not changed.
// When: 2026-12-30
// What: MD tickets are completed by that approval route. A blank assignee is
//       shown as "No agent required", not as agent work waiting to be claimed.
// Route (requester decisions, 2026-12-28):
//       - Manager and QA owner, in that order.
//       - Same person at both steps: one approval (the QA owner row).
//       - Reporting manager not valid: QA owner only, with the reason kept.
//       - Requester is the QA owner: Reporting Manager alone; refused when
//         that manager is not valid.
// Language level: C# 5 compatible.
// ========================================================================

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class MasterDataSeeds
    {
        public bool SeedManager { get; set; }

        public bool SeedMasterOwner { get; set; }

        /// <summary>Why the route differs from Manager then QA owner; null when it does not.</summary>
        public string Note { get; set; }

        /// <summary>When set, the request must not be created.</summary>
        public string Failure { get; set; }
    }

    public static class MasterDataApprovalRules
    {
        /// <summary>itsm.MST_RequestType.Code of a Master Data Request.</summary>
        public const string RequestTypeCode = "MD";

        /// <summary>TicketApprovals.ApprovalLevel of the QA owner step.</summary>
        public const string MasterOwnerLevel = "MasterOwner";

        public const string MasterOwnerLabel = "QA Owner";

        public const int ReasonMax = 400;

        public const string OwnerNotSetMessage =
            "SKU requests are not available yet: no QA owner is set for your company. "
            + "Please contact an ITSM administrator.";

        public const string OwnerNotUsableMessage =
            "SKU requests are not available: the QA owner set for your company is not an active employee of the company. "
            + "Please contact an ITSM administrator.";

        public const string OwnerNeedsManagerMessage =
            "You are the QA owner, so your Reporting Manager must approve this request, "
            + "but no active Reporting Manager of your company is mapped to you. Please contact HR or an ITSM administrator.";

        /// <summary>Assignee text when an MD ticket has no employee assignee.</summary>
        public const string NoAgentRequiredLabel = "No agent required";

        public const string UnassignedLabel = "Unassigned";

        public const string ClosureNoAgentText = "No agent assignment on this request";

        public const string ResolutionNoAgentText = "No agent processing on this request";

        public const string MilestoneNotRequired = "Not required";

        public const string AgentWorkDeniedMessage =
            "This Master Data request is completed by the approval route. No agent is assigned.";

        public static bool IsMasterData(string requestTypeCode)
        {
            return Same(requestTypeCode, RequestTypeCode);
        }

        /// <summary>
        /// True for the list and dashboard label "MD - …", and for the code MD.
        /// </summary>
        public static bool IsMasterDataRequestTypeName(string requestTypeName)
        {
            if (string.IsNullOrWhiteSpace(requestTypeName))
            {
                return false;
            }

            var name = requestTypeName.Trim();
            return IsMasterData(name)
                || name.StartsWith(RequestTypeCode + " -", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(RequestTypeCode + "-", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>False for MD: the approval route finishes the request.</summary>
        public static bool AgentAssignmentExpected(string requestTypeCode)
        {
            return !IsMasterData(requestTypeCode);
        }

        public static bool AgentAssignmentExpectedFromName(string requestTypeName)
        {
            return !IsMasterDataRequestTypeName(requestTypeName);
        }

        /// <summary>
        /// Employee name when an assignee is set. Otherwise Unassigned, or
        /// No agent required on an MD ticket.
        /// </summary>
        public static string AssigneeDisplay(bool masterData, string assigneeCode, string assigneeName)
        {
            if (!string.IsNullOrWhiteSpace(assigneeCode))
            {
                return string.IsNullOrWhiteSpace(assigneeName) ? assigneeCode.Trim() : assigneeName.Trim();
            }

            return masterData ? NoAgentRequiredLabel : UnassignedLabel;
        }

        public static string AssigneeDisplay(string requestTypeCode, string assigneeCode, string assigneeName)
        {
            return AssigneeDisplay(IsMasterData(requestTypeCode), assigneeCode, assigneeName);
        }

        public static string AssigneeDisplayFromName(string requestTypeName, string assigneeCode, string assigneeName)
        {
            var name = assigneeName;
            if (string.Equals(name, UnassignedLabel, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, NoAgentRequiredLabel, StringComparison.OrdinalIgnoreCase))
            {
                name = null;
            }

            return AssigneeDisplay(IsMasterDataRequestTypeName(requestTypeName), assigneeCode, name);
        }

        public static bool IsMasterOwnerLevel(string approvalLevel)
        {
            return Same(approvalLevel, MasterOwnerLevel);
        }

        /// <summary>"QA Owner" for the QA owner step; every other level unchanged.</summary>
        public static string DisplayLevel(string approvalLevel)
        {
            return IsMasterOwnerLevel(approvalLevel) ? MasterOwnerLabel : approvalLevel;
        }

        /// <param name="ownerIsUsable">The owner is an active employee of the ticket company.</param>
        public static MasterDataSeeds ResolveSeeds(
            string requesterCode,
            string managerCode,
            ReportingManagerValidity managerValidity,
            string ownerCode,
            bool ownerIsUsable)
        {
            var seeds = new MasterDataSeeds();
            if (string.IsNullOrWhiteSpace(ownerCode))
            {
                seeds.Failure = OwnerNotSetMessage;
                return seeds;
            }

            if (!ownerIsUsable)
            {
                seeds.Failure = OwnerNotUsableMessage;
                return seeds;
            }

            var managerIsValid = managerValidity == ReportingManagerValidity.Valid;
            if (Same(requesterCode, ownerCode))
            {
                if (!managerIsValid)
                {
                    seeds.Failure = OwnerNeedsManagerMessage;
                    return seeds;
                }

                seeds.SeedManager = true;
                seeds.Note = "QA owner step not needed: the requester is the QA owner, so the Reporting Manager approves alone.";
                return seeds;
            }

            seeds.SeedMasterOwner = true;
            if (!managerIsValid)
            {
                seeds.Note = "Reporting Manager step omitted: the reporting manager is "
                    + ValidityText(managerValidity) + ". The QA owner approves alone.";
                return seeds;
            }

            if (Same(managerCode, ownerCode))
            {
                seeds.Note = "One approval step: the Reporting Manager is also the QA owner.";
                return seeds;
            }

            seeds.SeedManager = true;
            return seeds;
        }

        /// <summary>Null when the employee may be set as the QA owner of the company.</summary>
        public static string OwnerRefusal(
            string ownerCode, bool found, string status, int? ownerCompanyId, bool hasEmail, int companyId)
        {
            if (string.IsNullOrWhiteSpace(ownerCode))
            {
                return "Choose the QA owner.";
            }

            return PersonRefusal("The QA owner", ownerCode, found, status, ownerCompanyId, hasEmail, companyId);
        }

        /// <summary>Null when the delegation may be saved.</summary>
        public static string DelegationRefusal(
            string ownerCode,
            string delegateCode,
            bool found,
            string status,
            int? delegateCompanyId,
            bool hasEmail,
            int companyId,
            DateTime? fromDate,
            DateTime? toDate,
            string reason,
            DateTime today)
        {
            if (string.IsNullOrWhiteSpace(ownerCode))
            {
                return "No QA owner is set for your company, so there is nothing to delegate.";
            }

            if (string.IsNullOrWhiteSpace(delegateCode))
            {
                return "Choose the employee who will approve on the QA owner's behalf.";
            }

            if (Same(ownerCode, delegateCode))
            {
                return "The QA owner cannot be their own delegate.";
            }

            var person = PersonRefusal("The delegate", delegateCode, found, status, delegateCompanyId, hasEmail, companyId);
            if (person != null)
            {
                return person;
            }

            if (!fromDate.HasValue || !toDate.HasValue)
            {
                return "Enter the first and last day of the delegation.";
            }

            if (toDate.Value.Date < fromDate.Value.Date)
            {
                return "The last day cannot be before the first day.";
            }

            if (toDate.Value.Date < today.Date)
            {
                return "The last day is already in the past.";
            }

            return ReasonRefusal(reason);
        }

        public static string ReasonRefusal(string reason)
        {
            var text = reason == null ? string.Empty : reason.Trim();
            if (text.Length == 0)
            {
                return "A reason is required.";
            }

            return text.Length > ReasonMax
                ? "The reason must be " + ReasonMax + " characters or fewer."
                : null;
        }

        /// <summary>True on every day from the first to the last day, both included.</summary>
        public static bool DelegationIsActive(DateTime fromDate, DateTime toDate, DateTime? endedOn, DateTime today)
        {
            return !endedOn.HasValue
                && fromDate.Date <= today.Date
                && toDate.Date >= today.Date;
        }

        /// <summary>
        /// True when a delegate may act on one request. They cannot decide
        /// their own request, or one they already approved as Reporting Manager.
        /// </summary>
        public static bool DelegateMayAct(
            string delegateCode, string requesterCode, IEnumerable<string> managersWhoApproved)
        {
            if (string.IsNullOrWhiteSpace(delegateCode) || Same(delegateCode, requesterCode))
            {
                return false;
            }

            foreach (var code in managersWhoApproved ?? new string[0])
            {
                if (Same(delegateCode, code))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>"Approved by B on behalf of A." followed by the comment, for the audit detail.</summary>
        public static string OnBehalfDetail(string verb, string actorText, string ownerText, string comments)
        {
            var text = verb + " by " + actorText + " on behalf of " + ownerText + ".";
            var comment = comments == null ? string.Empty : comments.Trim();
            text = comment.Length == 0 ? text : text + " " + comment;
            return text.Length <= 1000 ? text : text.Substring(0, 1000);
        }

        public static string ValidityText(ReportingManagerValidity validity)
        {
            switch (validity)
            {
                case ReportingManagerValidity.Missing:
                    return "not mapped";
                case ReportingManagerValidity.Inactive:
                    return "inactive or not found";
                case ReportingManagerValidity.CrossCompany:
                    return "in another company";
                case ReportingManagerValidity.Self:
                    return "the requester themselves";
                default:
                    return "valid";
            }
        }

        private static string PersonRefusal(
            string who, string code, bool found, string status, int? personCompanyId, bool hasEmail, int companyId)
        {
            if (!found)
            {
                return "Employee " + code.Trim() + " was not found in the employee master.";
            }

            if (!Same(status, "Active"))
            {
                return who + " must be an active employee.";
            }

            if (companyId <= 0 || !personCompanyId.HasValue || personCompanyId.Value != companyId)
            {
                return who + " must be an employee of your company.";
            }

            return hasEmail
                ? null
                : who + " has no email address in the employee master, so approval requests cannot be sent. Correct the email first.";
        }

        private static bool Same(string left, string right)
        {
            return !string.IsNullOrWhiteSpace(left)
                && !string.IsNullOrWhiteSpace(right)
                && string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);
        }
    }
}
