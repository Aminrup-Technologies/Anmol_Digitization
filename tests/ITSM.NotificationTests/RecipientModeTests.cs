using System;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>Pure tests of ItsmNotificationRecipientRules. No configuration file, no database.</summary>
    internal static class RecipientModeTests
    {
        private const string Employee = "person@anmolindustries.com";
        private const string RequesterBox = "dgtlautomation@anmolindustries.com";
        private const string ExecutorBox = "apps.support@anmolindustries.com";

        public static void Run(Action<bool, string> expect, Action<string> block)
        {
            Address(expect, "M-1 a missing mode keeps the employee address",
                null, ItsmNotificationAudience.Requester, Employee, RequesterBox, ExecutorBox, Employee);
            Address(expect, "M-2 Live keeps the employee address",
                "Live", ItsmNotificationAudience.Executor, Employee, RequesterBox, ExecutorBox, Employee);
            Address(expect, "M-3 Live with surrounding space keeps the employee address",
                "  live  ", ItsmNotificationAudience.Requester, Employee, RequesterBox, ExecutorBox, Employee);
            Address(expect, "M-4 an unknown mode keeps the employee address",
                "Staging", ItsmNotificationAudience.Requester, Employee, RequesterBox, ExecutorBox, Employee);
            Address(expect, "M-5 Test requester mail uses the requester mailbox",
                "Test", ItsmNotificationAudience.Requester, Employee, RequesterBox, ExecutorBox, RequesterBox);
            Address(expect, "M-6 Test executor mail uses the executor mailbox",
                " test ", ItsmNotificationAudience.Executor, Employee, RequesterBox, ExecutorBox, ExecutorBox);
            Address(expect, "M-7 Test ignores a blank employee address",
                "Test", ItsmNotificationAudience.Requester, "  ", RequesterBox, ExecutorBox, RequesterBox);
            Address(expect, "M-8 Test with a blank requester mailbox skips the notice",
                "Test", ItsmNotificationAudience.Requester, Employee, " ", ExecutorBox, null);
            Address(expect, "M-9 Test with a blank executor mailbox skips the notice",
                "Test", ItsmNotificationAudience.Executor, Employee, RequesterBox, null, null);
            Address(expect, "M-10 Live with a blank employee address uses the support mailbox",
                "Live", ItsmNotificationAudience.Requester, null, RequesterBox, ExecutorBox,
                ItsmNotificationRecipientRules.SupportFallbackEmail);
            Address(expect, "M-11 Live with a whitespace employee address uses the support mailbox",
                "Live", ItsmNotificationAudience.Executor, "  ", RequesterBox, ExecutorBox,
                ItsmNotificationRecipientRules.SupportFallbackEmail);
            Address(expect, "M-12 a missing mode with a blank employee address uses the support mailbox",
                null, ItsmNotificationAudience.Requester, null, RequesterBox, ExecutorBox,
                ItsmNotificationRecipientRules.SupportFallbackEmail);
        }

        private static void Address(
            Action<bool, string> expect,
            string name,
            string mode,
            ItsmNotificationAudience audience,
            string employeeEmail,
            string requesterBox,
            string executorBox,
            string expected)
        {
            string actual;
            try
            {
                actual = ItsmNotificationRecipientRules.ResolveDeliveryAddress(
                    mode, audience, employeeEmail, requesterBox, executorBox);
            }
            catch (Exception ex)
            {
                expect(false, name + " threw " + ex.GetType().Name);
                return;
            }

            expect(string.Equals(actual, expected, StringComparison.Ordinal), name);
        }
    }
}
