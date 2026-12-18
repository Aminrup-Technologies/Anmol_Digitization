using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.SessionState;
using AnmolDristi.DAL;
using Newtonsoft.Json;

namespace AnmolDristi
{
    /// <summary>
    /// JSON endpoints behind the announcement / survey modal in Dristi.Master.
    ///   GET  ?action=pending   next item to show for the signed-in user
    ///   POST ?action=ack       acknowledge an announcement     body: { id }
    ///   POST ?action=snooze    remind later (non-mandatory)    body: { id }
    ///   POST ?action=submit    submit survey answers           body: { id, answers: [...] }
    /// The employee is always taken from the server session, never from the request.
    /// </summary>
    public class AnnouncementHandler : IHttpHandler, IRequiresSessionState
    {
        private const int MaxBodyBytes = 256 * 1024;

        private class ActionRequest
        {
            public int Id { get; set; }
            public List<AnnouncementAnswer> Answers { get; set; }
        }

        public bool IsReusable
        {
            get { return false; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();

            string employeeCode = context.Session != null ? Convert.ToString(context.Session["WORKMAN"]) : null;
            if (string.IsNullOrWhiteSpace(employeeCode) || context.Session["USERID"] == null)
            {
                Write(context, 401, new { ok = false, msg = "not signed in" });
                return;
            }

            // An admin viewing the portal as someone else must not answer on their behalf.
            if (SwitchUserHelper.IsCurrentlyImpersonating(context.Session))
            {
                Write(context, 200, new { ok = true, pendingCount = 0, item = (object)null });
                return;
            }

            string action = (context.Request.QueryString["action"] ?? string.Empty).Trim().ToLowerInvariant();
            var repository = new AnnouncementRepository();

            try
            {
                if (action == "pending" && context.Request.HttpMethod == "GET")
                {
                    int pendingCount;
                    var item = repository.GetNextPending(employeeCode, out pendingCount);
                    Write(context, 200, new { ok = true, pendingCount, item = item == null ? null : ToClient(item) });
                    return;
                }

                if (context.Request.HttpMethod != "POST")
                {
                    Write(context, 405, new { ok = false, msg = "method not allowed" });
                    return;
                }

                // Cross-site forms cannot set this header, so it blocks CSRF on the session cookie.
                if (!string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.Ordinal))
                {
                    Write(context, 403, new { ok = false, msg = "forbidden" });
                    return;
                }

                var request = ReadBody(context);
                if (request == null || request.Id <= 0)
                {
                    Write(context, 400, new { ok = false, msg = "invalid request" });
                    return;
                }

                switch (action)
                {
                    case "ack":
                        Write(context, 200, repository.Acknowledge(request.Id, employeeCode)
                            ? (object)new { ok = true }
                            : new { ok = false, msg = "This announcement is no longer open for you." });
                        return;

                    case "snooze":
                        Write(context, 200, repository.Snooze(request.Id, employeeCode)
                            ? (object)new { ok = true }
                            : new { ok = false, msg = "This item cannot be postponed." });
                        return;

                    case "submit":
                        string error = repository.SubmitSurvey(request.Id, employeeCode, request.Answers);
                        Write(context, 200, error == null ? (object)new { ok = true } : new { ok = false, msg = error });
                        return;

                    default:
                        Write(context, 400, new { ok = false, msg = "unknown action" });
                        return;
                }
            }
            catch (Exception)
            {
                Write(context, 500, new { ok = false, msg = "Something went wrong. Please try again." });
            }
        }

        private static object ToClient(AnnouncementItem item)
        {
            return new
            {
                id = item.Id,
                title = item.Title,
                body = item.Body,
                type = item.ItemType,
                mandatory = item.IsMandatory,
                from = item.CreatedByName ?? item.CreatedBy,
                postedOn = item.CreatedOn.ToString("dd-MMM-yyyy HH:mm"),
                questions = item.Questions.Select(q => new
                {
                    id = q.Id,
                    text = q.Text,
                    type = q.Type,
                    required = q.Required,
                    options = q.Options.Select(o => new { id = o.Id, text = o.Text })
                })
            };
        }

        private static ActionRequest ReadBody(HttpContext context)
        {
            if (context.Request.ContentLength > MaxBodyBytes) return null;

            string json;
            using (var reader = new StreamReader(context.Request.InputStream))
            {
                json = reader.ReadToEnd();
            }

            try
            {
                return JsonConvert.DeserializeObject<ActionRequest>(json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static void Write(HttpContext context, int status, object payload)
        {
            context.Response.StatusCode = status;
            context.Response.Write(JsonConvert.SerializeObject(payload));
        }
    }
}
