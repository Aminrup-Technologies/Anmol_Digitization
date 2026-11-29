using System;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.ApprovalRulesTests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval(ApprovalAuthorityRules.ManagerRoleKey),
                "ITSM_Manager does not grant approval");
            Expect(!ApprovalAuthorityRules.RoleGrantsApproval("ITSM_Agent")
                && !ApprovalAuthorityRules.RoleGrantsApproval("ITSMAdmin")
                && !ApprovalAuthorityRules.RoleGrantsApproval(null),
                "Agent and Admin roles do not gain a new approval grant");
            Expect(ApprovalAuthorityRules.IsOwnRequest("REQ1", "req1"),
                "the requester cannot approve the requester's own ticket");
            Expect(!ApprovalAuthorityRules.IsOwnRequest("MGR1", "REQ1"),
                "a different employee is not treated as the requester");
            Expect(!ApprovalAuthorityRules.IsOwnRequest("1", "REQ1"),
                "the literal code 1 is not an approver by itself");

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM approval-rule tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM approval-rule test(s) failed.");
            return 1;
        }

        private static void Expect(bool condition, string message)
        {
            if (condition)
            {
                Console.WriteLine("PASS " + message);
                return;
            }

            _failures++;
            Console.WriteLine("FAIL " + message);
        }
    }
}
