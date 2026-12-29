using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi
{
    /// <summary>
    /// When: 2026-12-28. JSON endpoint of the SKU request window (Scripts/sku-request.js).
    /// GET  describes the selection: names, current tare weight, SKUs already on this brand, open requests, and why a request cannot be raised.
    /// POST raises the ITSM request.
    /// The requester is always the signed-in employee, never a posted value.
    /// </summary>
    public class SkuRequest : IHttpHandler, IReadOnlySessionState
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
            context.Response.TrySkipIisCustomErrors = true;

            var requesterCode = context.Session == null || context.Session["USERID"] == null
                ? null
                : Convert.ToString(context.Session["WORKMAN"]);
            if (string.IsNullOrWhiteSpace(requesterCode))
            {
                Error(context, 401, "Session expired. Please sign in again.");
                return;
            }

            var isPost = string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase);
            if (!isPost && !string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                Error(context, 405, "Method not allowed.");
                return;
            }

            // A form on another site cannot send this header, so it cannot
            // raise a request with the user's session.
            if (isPost && context.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
            {
                Error(context, 403, "The request was refused.");
                return;
            }

            try
            {
                var values = isPost ? context.Request.Form : context.Request.QueryString;
                var input = new SkuRequestInput
                {
                    Kind = values["kind"],
                    SourcePage = values["source"],
                    PlantId = ReadInt(values["plant"]),
                    LineId = ReadInt(values["line"]),
                    ProductCategoryId = ReadInt(values["category"]),
                    BrandId = ReadInt(values["brand"]),
                    SkuId = values["sku"],
                    SkuName = values["skuName"],
                    TareWeight = values["tare"],
                    Orientation = values["orientation"],
                    Reason = values["reason"]
                };
                if (isPost)
                {
                    Submit(context, requesterCode, input);
                }
                else
                {
                    Describe(context, requesterCode, input);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("SKU request failed: " + ex);
                Error(context, 500, isPost
                    ? "The request could not be raised. Please try again."
                    : "The SKU details could not be loaded. Please try again.");
            }
        }

        private static void Describe(HttpContext context, string requesterCode, SkuRequestInput input)
        {
            var info = new SkuRequestService().Describe(requesterCode, input);
            WriteJson(context, new
            {
                refusal = info.Refusal,
                plant = info.PlantName,
                line = info.LineName,
                category = info.ProductCategoryName,
                brand = info.BrandName,
                skuName = info.SkuName,
                currentTare = info.CurrentTare.HasValue ? SkuRequestRules.Grams(info.CurrentTare) : null,
                existingSkus = info.ExistingSkus.Select(s => new
                {
                    sku = s.SkuId,
                    skuName = s.SkuName,
                    tare = s.Tare
                }).ToList(),
                openRequests = info.OpenRequests.Select(r => new
                {
                    ticketNumber = r.TicketNumber,
                    kind = r.Kind,
                    sku = r.TargetSkuId,
                    skuName = r.SkuName,
                    tare = SkuRequestRules.Grams(r.NewTareWeight),
                    requestedBy = r.RequestedBy,
                    requestedOn = r.RequestedOn.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                    waitingFor = r.WaitingFor
                }).ToList()
            });
        }

        private static void Submit(HttpContext context, string requesterCode, SkuRequestInput input)
        {
            var result = new SkuRequestService().Submit(requesterCode, input);
            WriteJson(context, new
            {
                success = result.Success,
                error = result.Error,
                ticketNumber = result.TicketNumber,
                ticketUrl = result.Success
                    ? VirtualPathUtility.ToAbsolute("~/ITSM/UI/TicketDetail.aspx") + "?id="
                        + result.TicketId.ToString(CultureInfo.InvariantCulture)
                    : null
            });
        }

        private static void Error(HttpContext context, int status, string message)
        {
            context.Response.StatusCode = status;
            WriteJson(context, new { success = false, error = message });
        }

        private static void WriteJson(HttpContext context, object payload)
        {
            context.Response.Write(new JavaScriptSerializer().Serialize(payload));
        }

        private static int ReadInt(string value)
        {
            int parsed;
            return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out parsed) ? parsed : 0;
        }
    }
}
