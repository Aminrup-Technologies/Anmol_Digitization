using System;
using System.Web;
using System.Web.UI;
using AnmolDristi.ITSM.UI;

namespace AnmolDristi.ITSM.InvalidRequestTests
{
    internal static class Program
    {
        private static int _failures;

        private static int Main()
        {
            // Real framework rejections.
            var eventValidation = Capture(() =>
                new Page().ClientScript.ValidateEvent("ctl00$ContentPlaceHolder1$ddlReassignTo", "S522"));
            Expect(eventValidation is ArgumentException,
                "tampered dropdown value raises ArgumentException from event validation");
            Expect(ItsmInvalidRequest.Classify(eventValidation) == ItsmInvalidRequestKind.EventValidation,
                "event-validation rejection is classified as EventValidation");

            // The page state persister wraps every ViewState load failure this
            // way; PipelineTests exercises the real persister.
            Expect(ItsmInvalidRequest.Classify(new HttpException("state", new ViewStateException()))
                    == ItsmInvalidRequestKind.ViewState,
                "HttpException wrapping ViewStateException is classified as ViewState");
            var bareFormatter = Capture(() => new ObjectStateFormatter().Deserialize("not-a-viewstate"));
            Expect(ItsmInvalidRequest.Classify(bareFormatter) == ItsmInvalidRequestKind.None,
                "formatter error outside the page persister is not classified (" + Chain(bareFormatter) + ")");
            Expect(ItsmInvalidRequest.Classify(new FormatException("bad")) == ItsmInvalidRequestKind.None,
                "bare FormatException is not classified");

            var requestValidation = Capture(() =>
            {
                throw new HttpRequestValidationException(
                    "A potentially dangerous Request.Form value was detected.");
            });
            Expect(ItsmInvalidRequest.Classify(requestValidation) == ItsmInvalidRequestKind.RequestValidation,
                "request-validation failure is classified as RequestValidation");

            // Programming errors and HTTP errors must not be absorbed.
            Expect(ItsmInvalidRequest.Classify(null) == ItsmInvalidRequestKind.None,
                "no exception is not classified");
            Expect(ItsmInvalidRequest.Classify(Capture(() =>
                {
                    throw new ArgumentException("Invalid postback or callback argument.");
                })) == ItsmInvalidRequestKind.None,
                "application ArgumentException with the same text is not classified");
            Expect(ItsmInvalidRequest.Classify(Capture(() =>
                {
                    throw new InvalidOperationException("SLA clock missing.");
                })) == ItsmInvalidRequestKind.None,
                "InvalidOperationException is not classified");
            Expect(ItsmInvalidRequest.Classify(Capture(() =>
                {
                    object value = null;
                    value.ToString();
                })) == ItsmInvalidRequestKind.None,
                "NullReferenceException is not classified");
            Expect(ItsmInvalidRequest.Classify(new HttpException(404, "Not found")) == ItsmInvalidRequestKind.None,
                "404 HttpException is not classified (404 handling preserved)");
            Expect(ItsmInvalidRequest.Classify(new HttpException(500, "Server error")) == ItsmInvalidRequestKind.None,
                "500 HttpException is not classified");
            Expect(ItsmInvalidRequest.Classify(
                    new HttpUnhandledException("wrapped", new InvalidOperationException("x")))
                == ItsmInvalidRequestKind.None,
                "wrapped programming error is not classified");

            // Ticket identifier parsing.
            Expect(ItsmInvalidRequest.ParseTicketId("123") == 123, "numeric ticket id is accepted");
            Expect(ItsmInvalidRequest.ParseTicketId("abc") == null, "non-numeric ticket id is rejected");
            Expect(ItsmInvalidRequest.ParseTicketId("0") == null, "zero ticket id is rejected");
            Expect(ItsmInvalidRequest.ParseTicketId("-5") == null, "negative ticket id is rejected");
            Expect(ItsmInvalidRequest.ParseTicketId("<script>alert(1)</script>") == null,
                "script ticket id is rejected");
            Expect(ItsmInvalidRequest.ParseTicketId("99999999999") == null, "overflowing ticket id is rejected");
            Expect(ItsmInvalidRequest.ParseTicketId(null) == null, "missing ticket id is rejected");

            // Employee-facing response body.
            foreach (var ticketId in new int?[] { 123, null })
            {
                var body = ItsmInvalidRequest.BuildResponseHtml(ticketId);
                var label = ticketId.HasValue ? " (ticket id present)" : " (no ticket id)";
                Expect(body.Contains(ItsmInvalidRequest.Title), "response shows the controlled title" + label);
                Expect(body.Contains("No changes were made."), "response states no changes were made" + label);
                Expect(body.Contains("href=\"TicketList.aspx\""), "response links back to the queue" + label);
                ExpectAbsent(body, label,
                    "System.", "Exception", "Stack", " at ", "Server Error", "ASP.NET", "Version",
                    ":\\", "Data Source", "Initial Catalog", "Password", "User ID", "Integrated Security",
                    "__VIEWSTATE", "Invalid postback");
            }

            Expect(ItsmInvalidRequest.BuildResponseHtml(123).Contains("href=\"TicketDetail.aspx?id=123\""),
                "response offers a reload link for a valid ticket id");
            Expect(!ItsmInvalidRequest.BuildResponseHtml(null).Contains("TicketDetail.aspx"),
                "response omits the reload link without a valid ticket id");

            // Log entry is single-line and excludes exception messages.
            var secretBearing = new HttpException(
                "Data Source=db;Password=secret; __VIEWSTATE=abc",
                new ViewStateException());
            var log = ItsmInvalidRequest.BuildLogEntry(
                "TicketDetail",
                ItsmInvalidRequest.Classify(secretBearing),
                secretBearing,
                "POST",
                123,
                "AHO445\r\nForged=1");
            Expect(log.Contains("Reason=ViewState"), "log records the rejection reason");
            Expect(log.Contains("TicketId=123"), "log records the ticket id");
            Expect(log.Contains("Exception=System.Web.HttpException"), "log records the exception type");
            Expect(log.IndexOf('\r') < 0 && log.IndexOf('\n') < 0, "log entry cannot be split by the actor code");
            ExpectAbsent(log, " (log)", "Password", "secret", "Data Source", "__VIEWSTATE");

            PipelineTests.Run("default-validation", string.Empty);
            PipelineTests.Run("granular-validation-4.5", "<httpRuntime targetFramework=\"4.8\" />");

            if (_failures == 0)
            {
                Console.WriteLine("All ITSM invalid-request tests passed.");
                return 0;
            }

            Console.WriteLine(_failures + " ITSM invalid-request test(s) failed.");
            return 1;
        }

        private static Exception Capture(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                return ex;
            }

            return null;
        }

        private static string Chain(Exception error)
        {
            var names = new System.Collections.Generic.List<string>();
            for (var current = error; current != null; current = current.InnerException)
            {
                names.Add(current.GetType().FullName);
            }

            return names.Count == 0 ? "no exception" : string.Join(" <- ", names);
        }

        private static void ExpectAbsent(string text, string label, params string[] fragments)
        {
            foreach (var fragment in fragments)
            {
                Expect(text.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) < 0,
                    "output does not contain \"" + fragment + "\"" + label);
            }
        }

        internal static void Expect(bool condition, string message)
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
