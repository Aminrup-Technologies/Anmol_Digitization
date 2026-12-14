using System;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>Pure tests of ItsmNotificationMailLogRules. No database.</summary>
    internal static class MailLogRulesTests
    {
        public static void Run(Action<bool, string> expect, Action<string> block)
        {
            expect(ItsmNotificationMailLogRules.SeesEveryNotice("AHO523", "AHO523"),
                "L-1 the assignee sees every notice");
            expect(ItsmNotificationMailLogRules.SeesEveryNotice("AHO523", "  aho523 "),
                "L-2 assignee comparison ignores case and surrounding space");
            expect(!ItsmNotificationMailLogRules.SeesEveryNotice("AHO445", "AHO523"),
                "L-3 the requester does not see every notice");
            expect(!ItsmNotificationMailLogRules.SeesEveryNotice("AHO523", null),
                "L-4 a ticket with no assignee has no full-log viewer");

            expect(ItsmNotificationMailLogRules.IsAddressedTo("Dinabandhu Adhikary", "dinabandhu adhikary"),
                "L-5 a matching employee name is addressed to the viewer");
            expect(ItsmNotificationMailLogRules.IsAddressedTo("  Kaushik Kumar Majhi  ", "Kaushik Kumar Majhi"),
                "L-6 surrounding space still matches the employee name");
            expect(!ItsmNotificationMailLogRules.IsAddressedTo("Dinabandhu Adhikary", "Kaushik Kumar Majhi"),
                "L-7 a different employee name is hidden");
            expect(!ItsmNotificationMailLogRules.IsAddressedTo(" ", "Kaushik Kumar Majhi"),
                "L-8 a blank recipient name is hidden");
            expect(!ItsmNotificationMailLogRules.IsAddressedTo("Kaushik Kumar Majhi", null),
                "L-9 a viewer with no employee name sees no named row");

            var readable = ItsmNotificationMailLogRules.ToReadableBody(
                "<p>A new ITSM ticket has been created.</p>"
                + "<p><strong>Ticket:</strong> IR26120036<br/>"
                + "<a href=\"http://localhost:53713/ITSM/UI/TicketDetail.aspx?id=159\">View ticket</a></p>");
            expect(readable.Contains("IR26120036")
                    && readable.Contains("http://localhost:53713/ITSM/UI/TicketDetail.aspx?id=159")
                    && readable.IndexOf('<') < 0,
                "L-10 an HTML body keeps the ticket link as text");
            expect(ItsmNotificationMailLogRules.ToReadableBody("Ticket IR1 was resolved.") == "Ticket IR1 was resolved.",
                "L-11 a plain body stays as written");
            var stripped = ItsmNotificationMailLogRules.ToReadableBody("<script>alert(1)</script>Hello &amp; welcome");
            expect(stripped == "alert(1)Hello & welcome" && stripped.IndexOf('<') < 0,
                "L-12 tags are removed and encoded text is decoded");
        }
    }
}
