using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AnmolDristi.DAL;

namespace AnmolDristi
{
    /// <summary>
    /// JSON employee search for signed-in users, shaped for Select2 AJAX:
    /// GET ~/EmployeeLookup.ashx?q=term[&amp;activeOnly=1][&amp;requireEmail=0][&amp;branchId=0][&amp;max=20]
    /// → { "results": [ { "id", "text", "name", "email", "department", "branch", "active" } ] }
    /// </summary>
    public class EmployeeLookup : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable
        {
            get { return false; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();

            if (context.Session == null || context.Session["USERID"] == null)
            {
                context.Response.StatusCode = 401;
                WriteJson(context, new { results = new object[0], error = "Session expired. Please sign in again." });
                return;
            }

            if (!string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 405;
                WriteJson(context, new { results = new object[0], error = "Method not allowed." });
                return;
            }

            var query = context.Request.QueryString;
            var options = new EmployeeLookupOptions
            {
                ActiveOnly = ReadFlag(query["activeOnly"], true),
                RequireEmail = ReadFlag(query["requireEmail"], false),
                BranchId = ReadInt(query["branchId"]),
                MaxResults = ReadInt(query["max"]) ?? EmployeeLookupOptions.DefaultMaxResults
            };

            List<EmployeeLookupItem> items;
            try
            {
                items = new EmployeeLookupRepository().Search(query["q"], options);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EmployeeLookup failed: " + ex);
                context.Response.StatusCode = 500;
                WriteJson(context, new { results = new object[0], error = "Employee search failed." });
                return;
            }

            WriteJson(context, new
            {
                results = items.Select(i => new
                {
                    id = i.EmployeeCode,
                    text = i.DisplayText,
                    name = i.EmployeeName,
                    email = i.Email,
                    department = i.DepartmentName,
                    branch = i.BranchName,
                    active = i.IsActive
                }).ToList()
            });
        }

        private static void WriteJson(HttpContext context, object payload)
        {
            context.Response.Write(new JavaScriptSerializer().Serialize(payload));
        }

        private static bool ReadFlag(string value, bool fallback)
        {
            if (string.IsNullOrWhiteSpace(value))
                return fallback;
            value = value.Trim();
            return value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        private static int? ReadInt(string value)
        {
            int parsed;
            return int.TryParse(value, out parsed) ? parsed : (int?)null;
        }
    }
}
