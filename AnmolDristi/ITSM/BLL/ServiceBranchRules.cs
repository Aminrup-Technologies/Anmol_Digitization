// ========================================================================
// When: 2026-12-21
// What: Service branch rules for the branch routing layer: what Create
//       Ticket offers and defaults to, validation of the requester's choice,
//       and whether a reassignment moves the ticket's service branch.
// Why:  Decisions O-1, O-6, O-8, O-9 (docs/itsm_branch_routing_layer_design.md
//       §1.1, §3.1, §3.4). Branches come from the company's active enrolled
//       branches (itsm.MST_CompanyBranch). With none enrolled the feature is
//       off and the ticket's ServiceBranchId stays null. Only reassignment
//       moves the service branch; Take Ownership never does.
// Pure: no EF, no System.Web. C# 5 compatible. Unit tests compile this file.
// ========================================================================

using System.Collections.Generic;
using System.Linq;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class ServiceBranchChoice
    {
        /// <summary>True when the choice is acceptable.</summary>
        public bool IsValid { get; set; }

        /// <summary>The value to store on the ticket (null = no service branch).</summary>
        public int? ServiceBranchId { get; set; }

        /// <summary>Set when <see cref="IsValid"/> is false.</summary>
        public string Error { get; set; }
    }

    public sealed class ServiceBranchReassignDecision
    {
        public bool Changes { get; set; }

        public int? OldServiceBranchId { get; set; }

        public int? NewServiceBranchId { get; set; }
    }

    public static class ServiceBranchRules
    {
        public const string SelectBranchMessage = "Select the service branch for this ticket.";
        public const string BranchNotOfferedMessage =
            "The selected service branch is not available for your company.";

        /// <summary>True when Create Ticket shows the service branch dropdown.</summary>
        public static bool IsOffered(IEnumerable<int> enrolledActiveBranchIds)
        {
            return enrolledActiveBranchIds != null && enrolledActiveBranchIds.Any();
        }

        /// <summary>
        /// The pre-selected branch: the requester's home branch when it is
        /// enrolled, otherwise none (the requester must choose).
        /// </summary>
        public static int? DefaultServiceBranch(int? homeBranchId, IEnumerable<int> enrolledActiveBranchIds)
        {
            if (!homeBranchId.HasValue || enrolledActiveBranchIds == null)
            {
                return null;
            }

            return enrolledActiveBranchIds.Contains(homeBranchId.Value)
                ? homeBranchId
                : null;
        }

        /// <summary>
        /// Validates the submitted branch. With no enrolled branch the choice
        /// is ignored and null is stored (decision O-8). Otherwise a branch is
        /// required and must be one of the enrolled branches.
        /// </summary>
        public static ServiceBranchChoice ValidateChoice(
            int? chosenBranchId,
            IEnumerable<int> enrolledActiveBranchIds)
        {
            var enrolled = (enrolledActiveBranchIds ?? Enumerable.Empty<int>()).ToList();
            if (enrolled.Count == 0)
            {
                return new ServiceBranchChoice { IsValid = true, ServiceBranchId = null };
            }

            if (!chosenBranchId.HasValue || chosenBranchId.Value <= 0)
            {
                return new ServiceBranchChoice { IsValid = false, Error = SelectBranchMessage };
            }

            if (!enrolled.Contains(chosenBranchId.Value))
            {
                return new ServiceBranchChoice { IsValid = false, Error = BranchNotOfferedMessage };
            }

            return new ServiceBranchChoice { IsValid = true, ServiceBranchId = chosenBranchId };
        }

        /// <summary>
        /// Decision O-6: a reassignment to an agent whose home branch differs
        /// moves the service branch to that branch. Unchanged when the ticket
        /// has no service branch (created before the layer or with the
        /// feature off), when the new assignee has no resolvable home branch,
        /// when it is the same branch, or when that branch is not an active
        /// enrolled branch of the company.
        /// </summary>
        public static ServiceBranchReassignDecision OnReassign(
            int? currentServiceBranchId,
            int? newAssigneeHomeBranchId,
            IEnumerable<int> enrolledActiveBranchIds)
        {
            var decision = new ServiceBranchReassignDecision
            {
                Changes = false,
                OldServiceBranchId = currentServiceBranchId,
                NewServiceBranchId = currentServiceBranchId
            };

            if (!currentServiceBranchId.HasValue
                || !newAssigneeHomeBranchId.HasValue
                || newAssigneeHomeBranchId.Value == currentServiceBranchId.Value
                || enrolledActiveBranchIds == null
                || !enrolledActiveBranchIds.Contains(newAssigneeHomeBranchId.Value))
            {
                return decision;
            }

            decision.Changes = true;
            decision.NewServiceBranchId = newAssigneeHomeBranchId;
            return decision;
        }
    }
}
