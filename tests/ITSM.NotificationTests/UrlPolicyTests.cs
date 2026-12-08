using System;
using System.Collections.Generic;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.ITSM.NotificationTests
{
    /// <summary>Pure tests of ItsmNotificationUrlRules. No configuration, no database.</summary>
    internal static class UrlPolicyTests
    {
        private const string Uat = "https://appsuat.anmolindustries.com";
        private const string Live = "https://apps.anmolindustries.com";

        public static void Run(Action<bool, string> expect, Action<string> block)
        {
            // ---- accepted origins and normalization ----
            Same(expect, "U-1 UAT origin is accepted unchanged", Uat, Uat);
            Same(expect, "U-2 LIVE origin is accepted unchanged", Live, Live);
            Same(expect, "U-3 surrounding whitespace is trimmed", "   " + Uat + "\t ", Uat);
            Same(expect, "U-4 one trailing slash is removed", Uat + "/", Uat);
            Same(expect, "U-5 several trailing slashes are removed", "  " + Live + "///  ", Live);
            Same(expect, "U-6 localhost over http with port is accepted", "http://localhost:53713", "http://localhost:53713");
            Same(expect, "U-7 localhost over https with port and slash is accepted", "https://localhost:44300/", "https://localhost:44300");
            Same(expect, "U-8 IPv4 development origin is accepted", "http://127.0.0.1:8080", "http://127.0.0.1:8080");
            Same(expect, "U-9 IPv6 loopback development origin is accepted", "http://[::1]:8080", "http://[::1]:8080");
            Same(expect, "U-10 upper-case scheme and host are accepted and preserved", "HTTPS://Apps.AnmolIndustries.com", "HTTPS://Apps.AnmolIndustries.com");
            Same(expect, "U-11 a virtual-directory path prefix is kept without its trailing slash", "https://host.example/portal/", "https://host.example/portal");

            // ---- rejected configuration ----
            var rejected = new List<string[]>();
            rejected.Add(new string[] { "null", null });
            rejected.Add(new string[] { "empty", string.Empty });
            rejected.Add(new string[] { "spaces only", "     " });
            rejected.Add(new string[] { "tabs and newlines only", "\t\r\n " });
            rejected.Add(new string[] { "auto lower case", "auto" });
            rejected.Add(new string[] { "auto upper case", "AUTO" });
            rejected.Add(new string[] { "auto mixed case with spaces", "  Auto  " });
            rejected.Add(new string[] { "relative path", "/ITSM/UI/TicketDetail.aspx" });
            rejected.Add(new string[] { "application-relative path", "~/ITSM" });
            rejected.Add(new string[] { "host without scheme", "appsuat.anmolindustries.com" });
            rejected.Add(new string[] { "scheme-relative", "//appsuat.anmolindustries.com" });
            rejected.Add(new string[] { "ftp scheme", "ftp://files.example" });
            rejected.Add(new string[] { "file scheme", "file:///C:/inetpub" });
            rejected.Add(new string[] { "mailto scheme", "mailto:it@example.invalid" });
            rejected.Add(new string[] { "javascript scheme", "javascript:alert(1)" });
            rejected.Add(new string[] { "scheme only", "https://" });
            rejected.Add(new string[] { "port without host", "http://:80" });
            rejected.Add(new string[] { "empty host with path", "https:///ITSM" });
            rejected.Add(new string[] { "port out of range", "https://host.example:99999" });
            rejected.Add(new string[] { "space inside host", "https://bad host.example" });
            rejected.Add(new string[] { "newline inside host", "https://bad\nhost.example" });
            rejected.Add(new string[] { "double quote inside", "https://host.example/\"onmouseover=\"x" });
            rejected.Add(new string[] { "wrapped in double quotes", "\"" + Uat + "\"" });
            rejected.Add(new string[] { "wrapped in single quotes", "'" + Uat + "'" });
            rejected.Add(new string[] { "backtick inside", "https://host.example/`x" });
            rejected.Add(new string[] { "angle brackets", "https://host.example/<script>" });
            rejected.Add(new string[] { "backslash", "https://host.example\\portal" });
            rejected.Add(new string[] { "query string", "https://host.example?x=1" });
            rejected.Add(new string[] { "empty query marker", "https://host.example/?" });
            rejected.Add(new string[] { "fragment", "https://host.example#top" });
            rejected.Add(new string[] { "empty fragment marker", "https://host.example/#" });
            rejected.Add(new string[] { "user name", "https://user@host.example" });
            rejected.Add(new string[] { "user and password", "https://user:secret@host.example" });
            rejected.Add(new string[] { "empty user info", "https://@host.example" });

            foreach (var item in rejected)
            {
                var name = "U-R " + item[0] + " is rejected (null)";
                string origin;
                string url;
                try
                {
                    origin = ItsmNotificationUrlRules.ResolveOrigin(item[1]);
                    url = ItsmNotificationUrlRules.BuildTicketUrl(item[1], 7);
                }
                catch (Exception ex)
                {
                    expect(false, name + " threw " + ex.GetType().Name);
                    continue;
                }

                expect(origin == null && url == null, name);
            }

            // ---- ticket URL ----
            expect(
                ItsmNotificationUrlRules.BuildTicketUrl(Uat, 128) == Uat + "/ITSM/UI/TicketDetail.aspx?id=128",
                "U-T1 UAT ticket URL is origin + ticket detail path + id");
            expect(
                ItsmNotificationUrlRules.BuildTicketUrl(" " + Live + "/ ", 1) == Live + "/ITSM/UI/TicketDetail.aspx?id=1",
                "U-T2 LIVE ticket URL from a padded value with a trailing slash has exactly one slash before the path");
            expect(
                ItsmNotificationUrlRules.BuildTicketUrl("http://localhost:53713", int.MaxValue)
                    == "http://localhost:53713/ITSM/UI/TicketDetail.aspx?id=2147483647",
                "U-T3 localhost ticket URL with the largest id");
            expect(
                ItsmNotificationUrlRules.BuildTicketUrl("auto", 5) == null
                && ItsmNotificationUrlRules.BuildTicketUrl(null, 5) == null,
                "U-T4 ticket URL is null (never substituted) for auto or null configuration");
            expect(
                ItsmNotificationUrlRules.TicketDetailPath == "/ITSM/UI/TicketDetail.aspx?id=",
                "U-T5 ticket detail path is the ITSM ticket page");
        }

        private static void Same(Action<bool, string> expect, string name, string input, string expected)
        {
            var actual = ItsmNotificationUrlRules.ResolveOrigin(input);
            expect(actual == expected, name + (actual == expected ? string.Empty : " [actual=" + (actual ?? "(null)") + "]"));
        }
    }
}
