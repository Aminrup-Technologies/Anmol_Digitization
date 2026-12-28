using System;
using System.IO;
using System.Text;
using System.Web;
using System.Web.UI;
using AnmolDristi.ITSM.BLL;

namespace AnmolDristi.Controls
{
    /// <summary>
    /// Link and settings for the SKU request window. See SkuRequestPopup.ascx.
    /// </summary>
    public partial class SkuRequestPopup : UserControl
    {
        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);

            Page.ClientScript.RegisterClientScriptInclude(
                typeof(SkuRequestPopup),
                "AnmolSkuRequest",
                ResolveUrl("~/Scripts/sku-request.js"));

            var html = new StringBuilder();
            html.Append("<a href=\"#\" data-sku-request=\"").Append(SkuRequestRules.KindNewSku).Append("\"");
            html.Append(" data-sku-config=\"1\" style=\"font-size:12px;\"");
            Data(html, "url", ResolveUrl("~/SkuRequest.ashx"));
            Data(html, "source", Path.GetFileName(Request.Path));
            Data(html, "plant", ListId("DDL_Plant"));
            Data(html, "line", ListId("DDL_PlantLine"));
            Data(html, "category", ListId("DDL_ProductCategory"));
            Data(html, "brand", ListId("DDL_ProductBrand"));
            Data(html, "sku", ListId("DDL_BrandSKU"));
            html.Append("><i class=\"fa fa-plus-circle\" aria-hidden=\"true\"></i> SKU not listed? Request it</a>");
            litLink.Text = html.ToString();
        }

        private string ListId(string id)
        {
            var list = NamingContainer.FindControl(id);
            return list == null ? string.Empty : list.ClientID;
        }

        private static void Data(StringBuilder html, string name, string value)
        {
            html.Append(" data-").Append(name).Append("=\"")
                .Append(HttpUtility.HtmlAttributeEncode(value)).Append("\"");
        }
    }
}
