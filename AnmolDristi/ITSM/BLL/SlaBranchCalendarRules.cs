// ========================================================================
// When: 2026-12-30
// What: Pure SLA branch and calendar selection for ticket bind.
// Why:  New clocks use ServiceBranchId when set, otherwise home BranchId.
//       A usable branch calendar wins over the policy fallback calendar.
//       No EF, no System.Web. C# 5 compatible.
// ========================================================================

namespace AnmolDristi.ITSM.BLL
{
    public static class SlaBranchCalendarRules
    {
        /// <summary>
        /// Service branch when the ticket has one; otherwise the home branch.
        /// </summary>
        public static int ResolveSlaBranchId(int? serviceBranchId, int homeBranchId)
        {
            if (serviceBranchId.HasValue && serviceBranchId.Value > 0)
            {
                return serviceBranchId.Value;
            }

            return homeBranchId;
        }

        /// <summary>
        /// Branch calendar when it is present and usable; otherwise the policy calendar.
        /// </summary>
        public static int ResolveBindCalendarId(int? branchCalendarId, int policyCalendarId)
        {
            if (branchCalendarId.HasValue && branchCalendarId.Value > 0)
            {
                return branchCalendarId.Value;
            }

            return policyCalendarId;
        }
    }
}
