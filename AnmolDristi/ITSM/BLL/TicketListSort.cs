using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// When: 2026-12-14
    /// What: Sorts an already authorized ticket-queue list by one column.
    /// Why:  The queue page fetches the rows the actor may see, then pages
    ///       that list. Sorting here keeps the service order until the user
    ///       chooses a column, and never widens the list.
    /// </summary>
    public static class TicketListSort
    {
        public const string TicketNumber = "TicketNumber";
        public const string Title = "Title";
        public const string RequestType = "RequestTypeName";
        public const string Priority = "Priority";
        public const string Status = "StatusName";
        public const string Requester = "RequesterName";
        public const string Assignee = "AssigneeName";
        public const string Category = "CategoryName";
        public const string Branch = "BranchName";
        public const string Created = "CreatedOn";
        public const string SlaDue = "SlaResolutionDue";

        public static bool IsKnown(string expression)
        {
            return expression == TicketNumber
                || expression == Title
                || expression == RequestType
                || expression == Priority
                || expression == Status
                || expression == Requester
                || expression == Assignee
                || expression == Category
                || expression == Branch
                || expression == Created
                || expression == SlaDue;
        }

        /// <summary>
        /// First click on a date shows the newest ticket. First click on the
        /// SLA column shows the soonest due date. Other columns start A to Z,
        /// and Priority starts at the tightest resolution window.
        /// </summary>
        public static bool FirstClickDescending(string expression)
        {
            return expression == Created;
        }

        /// <summary>
        /// Returns the service order when the expression is empty or unknown.
        /// </summary>
        public static List<TicketListItemDto> Apply(
            List<TicketListItemDto> rows,
            string expression,
            bool descending)
        {
            if (rows == null)
            {
                return new List<TicketListItemDto>();
            }

            if (!IsKnown(expression))
            {
                return rows;
            }

            var sorted = new List<TicketListItemDto>(rows);
            sorted.Sort((left, right) => Compare(left, right, expression, descending));
            return sorted;
        }

        public static int Compare(
            TicketListItemDto left,
            TicketListItemDto right,
            string expression,
            bool descending)
        {
            if (left == null && right == null)
            {
                return 0;
            }

            if (left == null)
            {
                return 1;
            }

            if (right == null)
            {
                return -1;
            }

            int result;
            if (expression == SlaDue)
            {
                result = CompareDue(left.SlaResolutionDue, right.SlaResolutionDue, descending);
            }
            else
            {
                result = CompareValue(left, right, expression);
                if (descending)
                {
                    result = -result;
                }
            }

            if (result != 0)
            {
                return result;
            }

            return right.Id.CompareTo(left.Id);
        }

        private static int CompareValue(
            TicketListItemDto left,
            TicketListItemDto right,
            string expression)
        {
            switch (expression)
            {
                case Priority:
                    return left.PrioritySortOrder.CompareTo(right.PrioritySortOrder);
                case Created:
                    return left.CreatedOn.CompareTo(right.CreatedOn);
                case TicketNumber:
                    return CompareText(left.TicketNumber, right.TicketNumber);
                case Title:
                    return CompareText(left.Title, right.Title);
                case RequestType:
                    return CompareText(left.RequestTypeName, right.RequestTypeName);
                case Status:
                    return CompareText(left.StatusName, right.StatusName);
                case Requester:
                    return CompareText(left.RequesterName, right.RequesterName);
                case Assignee:
                    return CompareText(left.AssigneeName, right.AssigneeName);
                case Category:
                    return CompareText(left.CategoryName, right.CategoryName);
                case Branch:
                    return CompareText(left.BranchName, right.BranchName);
                default:
                    return 0;
            }
        }

        private static int CompareDue(DateTime? left, DateTime? right, bool descending)
        {
            if (!left.HasValue && !right.HasValue)
            {
                return 0;
            }

            if (!left.HasValue)
            {
                return 1;
            }

            if (!right.HasValue)
            {
                return -1;
            }

            var result = left.Value.CompareTo(right.Value);
            return descending ? -result : result;
        }

        private static int CompareText(string left, string right)
        {
            return string.Compare(left ?? string.Empty, right ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        }
    }
}
