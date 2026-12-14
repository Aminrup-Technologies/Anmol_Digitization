// When: 2026-12-07
// What: ITSM notification URL remediation tests. Four groups:
//       1. URL policy (ItsmNotificationUrlRules) - pure.
//       2. Source guards, publish profiles, project registration, and web.config
//          transforms (real Web.Release/UAT/LIVE.config applied with the
//          Microsoft.Web.XmlTransform engine to synthetic base XML only).
//       3. No-fallback and fail-closed behavior of ItsmNotification, and all
//          eleven notification paths through the real TicketService and
//          TicketUpdateService, against a disposable LocalDB database.
// Why:  UAT notices linked to the production host because the origin fell back
//       to a shared VMS setting. These tests pin the dedicated ITSM setting, the
//       fail-closed behavior, and the per-environment transforms.
//       The protected AnmolDristi/Web.config is never read.
//       Exit 2 = BLOCKED (a prerequisite such as LocalDB or the XDT engine is missing).
// Style mirrors other ITSM console test projects under tests/.

using System;
using System.Collections.Generic;

namespace AnmolDristi.ITSM.NotificationTests
{
    internal static class Program
    {
        private static int _passes;
        private static int _failures;
        private static readonly List<string> Blocked = new List<string>();

        private static int Main()
        {
            RunGroup("URL policy", UrlPolicyTests.Run);
            RunGroup("Recipient mode", RecipientModeTests.Run);
            RunGroup("Mail log", MailLogRulesTests.Run);
            RunGroup("Source, profile and registration", ConfigurationTests.RunStatic);
            RunGroup("Config transforms", ConfigurationTests.RunTransforms);
            RunGroup("Notification scenarios", ScenarioRunner.RunAllDomains);

            Console.WriteLine(_passes + " passed, " + _failures + " failed, " + Blocked.Count + " blocked.");
            foreach (var reason in Blocked)
            {
                Console.WriteLine("BLOCKED " + reason);
            }

            if (_failures > 0)
            {
                Console.WriteLine(_failures + " ITSM notification test(s) failed.");
                return 1;
            }

            if (Blocked.Count > 0)
            {
                return 2;
            }

            Console.WriteLine("All ITSM notification tests passed.");
            return 0;
        }

        /// <summary>Records one result; also usable as the sink for a group.</summary>
        internal static void Expect(bool condition, string name)
        {
            if (condition)
            {
                _passes++;
                Console.WriteLine("PASS " + name);
            }
            else
            {
                _failures++;
                Console.WriteLine("FAIL " + name);
            }
        }

        internal static void Block(string reason)
        {
            Blocked.Add(reason);
        }

        private static void RunGroup(string title, Action<Action<bool, string>, Action<string>> group)
        {
            Console.WriteLine("== " + title + " ==");
            try
            {
                group(Expect, Block);
            }
            catch (Exception ex)
            {
                Expect(false, title + " group threw " + ex.GetType().FullName + ": " + ex.Message);
            }
        }
    }
}
