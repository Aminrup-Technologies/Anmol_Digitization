using System;
using System.Text.RegularExpressions;
using System.Web;
using AnmolDristi.ITSM.UI;

namespace AnmolDristi.ITSM.InvalidRequestTests
{
    // Drives the real Web Forms pipeline (event validation, ViewState MAC,
    // request validation, Page_Error) through ProbeHost. No IIS, no database.
    internal static class PipelineTests
    {
        internal static void Run(string mode, string httpRuntimeElement)
        {
            string physicalPath;
            var host = ProbeSite.Create(mode, httpRuntimeElement, out physicalPath);
            var tag = " [" + mode + "]";

            var get = host.Send("GET", "id=123", null);
            Program.Expect(get[0] == "200", "Ticket probe GET loads with 200" + tag + " (" + get[0] + ")");
            Program.Expect(get[1].Contains("value=\"AHO523\""), "server-bound agent is rendered" + tag);
            var viewState = Field(get[1], "__VIEWSTATE");
            var generator = Field(get[1], "__VIEWSTATEGENERATOR");
            var validation = Field(get[1], "__EVENTVALIDATION");
            Program.Expect(viewState.Length > 0 && validation.Length > 0,
                "GET issues ViewState and event-validation fields" + tag);

            Func<string, string, string, string, string> form = (vs, ev, agent, extra) =>
                "__VIEWSTATE=" + HttpUtility.UrlEncode(vs)
                + "&__VIEWSTATEGENERATOR=" + HttpUtility.UrlEncode(generator)
                + "&__EVENTVALIDATION=" + HttpUtility.UrlEncode(ev)
                + "&ddlReassignTo=" + HttpUtility.UrlEncode(agent)
                + "&txtComment="
                + extra;

            // Positive control: a server-rendered value reaches the click handler.
            var runsBefore = host.HandlerRuns;
            var valid = host.Send("POST", "id=123", form(viewState, validation, "AHO523", "&btnReassign=Reassign"));
            Program.Expect(valid[0] == "200", "valid reassignment postback returns 200" + tag + " (" + valid[0] + ")");
            Program.Expect(host.HandlerRuns == runsBefore + 1, "valid reassignment postback runs the click handler" + tag);

            ExpectRejected(host, tag, "tampered ddlReassignTo value (A5 N1 replay)", "EventValidation", true,
                host.Send("POST", "id=123", form(viewState, validation, "S522", "&btnReassign=Reassign")));

            ExpectRejected(host, tag, "tampered __VIEWSTATE (MAC failure)", "ViewState", true,
                host.Send("POST", "id=123", form(Tamper(viewState), validation, "AHO523", "&btnReassign=Reassign")));

            ExpectRejected(host, tag, "non-Base64 __VIEWSTATE", "ViewState", true,
                host.Send("POST", "id=123", form("@@not-viewstate@@", validation, "AHO523", "&btnReassign=Reassign")));

            ExpectRejected(host, tag, "tampered __EVENTVALIDATION", null, true,
                host.Send("POST", "id=123", form(viewState, Tamper(validation), "AHO523", "&btnReassign=Reassign")));

            ExpectRejected(host, tag, "request-validation failure in txtComment", "RequestValidation", true,
                host.Send("POST", "id=123", form(viewState, validation, "AHO523",
                    HttpUtility.UrlEncode("<script>alert(1)</script>") + "&btnReassign=Reassign")));

            ExpectRejected(host, tag, "request-validation failure in the ticket id query string", "RequestValidation", false,
                host.Send("GET", "id=" + HttpUtility.UrlEncode("<script>alert(1)</script>"), null));

            // Programming errors are not converted into a controlled 400.
            var traceBefore = host.TraceText;
            runsBefore = host.HandlerRuns;
            var fault = host.Send("POST", "id=123", form(viewState, validation, "AHO523", "&btnFault=Fault"));
            Program.Expect(fault[0] == "500", "programming error still returns 500" + tag + " (" + fault[0] + ")");
            Program.Expect(!fault[1].Contains(ItsmInvalidRequest.Title),
                "programming error is not answered with the controlled page" + tag);
            Program.Expect(host.TraceText == traceBefore, "programming error writes no rejection log entry" + tag);
            Program.Expect(fault[1].Contains("InvalidOperationException"),
                "control: under customErrors Off an unclassified error still shows framework detail" + tag);
            Program.Expect(host.HandlerRuns == runsBefore, "fault probe does not run the reassignment handler" + tag);

            var trace = host.TraceText;
            Program.Expect(trace.IndexOf("__VIEWSTATE", StringComparison.OrdinalIgnoreCase) < 0
                    && trace.IndexOf("<script>", StringComparison.OrdinalIgnoreCase) < 0
                    && trace.IndexOf("S522", StringComparison.OrdinalIgnoreCase) < 0
                    && trace.IndexOf(physicalPath, StringComparison.OrdinalIgnoreCase) < 0,
                "rejection log omits posted state, submitted values and physical paths" + tag);
        }

        private static void ExpectRejected(
            ProbeHost host, string tag, string name, string reason, bool expectReloadLink, string[] response)
        {
            var runsBefore = host.HandlerRuns;
            Program.Expect(response[0] == "400", name + " returns 400" + tag + " (" + response[0] + ")");
            Program.Expect(response[1].Contains(ItsmInvalidRequest.Title) && response[1].Contains("No changes were made."),
                name + " returns the controlled page" + tag);
            Program.Expect(host.HandlerRuns == runsBefore, name + " does not run the click handler" + tag);
            Program.Expect(response[1].Contains("TicketDetail.aspx?id=123") == expectReloadLink,
                name + (expectReloadLink ? " offers" : " omits") + " the reload link" + tag);
            if (reason != null)
            {
                Program.Expect(host.TraceText.Contains("Reason=" + reason),
                    name + " is logged as " + reason + tag);
            }

            foreach (var fragment in new[]
            {
                "System.Web", "Exception", "Stack Trace", " at System.", "Server Error", "Version Information",
                "Invalid postback", "__VIEWSTATE", ":\\", "Data Source", "Password", "S522", "<script>"
            })
            {
                Program.Expect(response[1].IndexOf(fragment, StringComparison.OrdinalIgnoreCase) < 0,
                    name + " body does not contain \"" + fragment + "\"" + tag);
            }
        }

        private static string Field(string html, string name)
        {
            var match = Regex.Match(html, "id=\"" + name + "\" value=\"(?<v>[^\"]*)\"");
            return match.Success ? HttpUtility.HtmlDecode(match.Groups["v"].Value) : string.Empty;
        }

        private static string Tamper(string value)
        {
            if (value.Length < 12)
            {
                return value + "AA";
            }

            var chars = value.ToCharArray();
            var middle = chars.Length / 2;
            chars[middle] = chars[middle] == 'A' ? 'B' : 'A';
            chars[middle + 1] = chars[middle + 1] == 'A' ? 'B' : 'A';
            return new string(chars);
        }
    }
}
