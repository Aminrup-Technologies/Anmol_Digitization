// ========================================================================
// When: 2026-12-07 (G-18)
// What: Recognizes ASP.NET rejections of tampered or corrupt ITSM requests
//       (event validation, ViewState, request validation) and builds the
//       controlled employee response and a sanitized log entry.
// Why:  These rejections happen before any ITSM handler runs, so no ticket
//       state or audit row is written. The framework error page must not
//       reach the employee. Every other exception is left unclassified so
//       programming errors are not masked.
// ========================================================================

using System;
using System.Diagnostics;
using System.Text;
using System.Web;
using System.Web.UI;

namespace AnmolDristi.ITSM.UI
{
    internal enum ItsmInvalidRequestKind
    {
        None,
        EventValidation,
        ViewState,
        RequestValidation
    }

    internal static class ItsmInvalidRequest
    {
        internal const string Title = "Request not accepted";

        internal const string UserMessage =
            "This request could not be processed because the page data was not valid. "
            + "No changes were made. Reload the ticket and try again.";

        // Call from Page_Error. Returns false, leaving the error untouched,
        // for anything that is not a framework request rejection.
        internal static bool TryWriteRejection(HttpContext context, string pageName, string actorCode)
        {
            var error = context.Server.GetLastError();
            var kind = Classify(error);
            if (kind == ItsmInvalidRequestKind.None)
            {
                return false;
            }

            // Validated collections would rethrow a request-validation error.
            var ticketId = ParseTicketId(context.Request.Unvalidated.QueryString["id"]);
            Trace.TraceWarning(BuildLogEntry(
                pageName, kind, error, context.Request.HttpMethod, ticketId, actorCode));

            context.Server.ClearError();
            var response = context.Response;
            response.ClearContent();
            response.StatusCode = 400;
            response.TrySkipIisCustomErrors = true;
            response.ContentType = "text/html";
            response.Cache.SetCacheability(HttpCacheability.NoCache);
            response.Write(BuildResponseHtml(ticketId));
            context.ApplicationInstance.CompleteRequest();
            return true;
        }

        internal static ItsmInvalidRequestKind Classify(Exception error)
        {
            for (var current = error; current != null; current = current.InnerException)
            {
                if (current is HttpRequestValidationException)
                {
                    return ItsmInvalidRequestKind.RequestValidation;
                }

                if (current is ViewStateException)
                {
                    return ItsmInvalidRequestKind.ViewState;
                }

                // Event validation throws a plain ArgumentException, so the
                // throwing type identifies it; message text is localized.
                if (current is ArgumentException
                    && current.TargetSite != null
                    && current.TargetSite.DeclaringType == typeof(ClientScriptManager))
                {
                    return ItsmInvalidRequestKind.EventValidation;
                }
            }

            return ItsmInvalidRequestKind.None;
        }

        internal static int? ParseTicketId(string raw)
        {
            int ticketId;
            if (int.TryParse(raw, out ticketId) && ticketId > 0)
            {
                return ticketId;
            }

            return null;
        }

        internal static string BuildResponseHtml(int? ticketId)
        {
            var html = new StringBuilder();
            html.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\" />");
            html.Append("<title>ITSM | ").Append(Title).Append("</title></head>");
            html.Append("<body style=\"font-family:Segoe UI, Arial, sans-serif; padding:24px;\">");
            html.Append("<h2>").Append(Title).Append("</h2>");
            html.Append("<p>").Append(HttpUtility.HtmlEncode(UserMessage)).Append("</p><p>");
            if (ticketId.HasValue)
            {
                html.Append("<a href=\"TicketDetail.aspx?id=")
                    .Append(ticketId.Value)
                    .Append("\">Reload ticket</a> &nbsp; ");
            }

            html.Append("<a href=\"TicketList.aspx\">Back to Queue</a></p></body></html>");
            return html.ToString();
        }

        // Exception messages are excluded: ViewState errors embed the posted
        // state and request validation errors embed the submitted value.
        internal static string BuildLogEntry(
            string pageName,
            ItsmInvalidRequestKind kind,
            Exception error,
            string httpMethod,
            int? ticketId,
            string actorCode)
        {
            return "ITSM " + SingleLine(pageName) + " rejected an invalid request."
                + " Reason=" + kind
                + "; Method=" + SingleLine(httpMethod)
                + "; TicketId=" + (ticketId.HasValue ? ticketId.Value.ToString() : "(none)")
                + "; Actor=" + (string.IsNullOrWhiteSpace(actorCode) ? "(none)" : SingleLine(actorCode))
                + "; Exception=" + (error == null ? "(none)" : error.GetType().FullName);
        }

        private static string SingleLine(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Replace("\r", " ").Replace("\n", " ");
        }
    }
}
