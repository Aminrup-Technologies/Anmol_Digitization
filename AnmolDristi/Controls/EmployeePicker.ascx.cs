using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using AnmolDristi.DAL;

namespace AnmolDristi.Controls
{
    /// <summary>
    /// Select2-backed employee search (name or code) bound to a hidden field of comma-separated codes.
    /// Single mode keeps at most one code; Multiple mode keeps an ordered, de-duplicated list.
    /// </summary>
    public partial class EmployeePicker : UserControl
    {
        private const string StyleRenderedKey = "AnmolDristi.Controls.EmployeePicker.StyleRendered";

        public bool Multiple { get; set; }
        public bool ActiveOnly { get; set; } = true;
        public bool RequireEmail { get; set; }

        /// <summary>MST_Branch.Branch_ID to scope the search; 0 searches all branches.</summary>
        public int BranchId { get; set; }

        public string Placeholder { get; set; } = "Search by name or employee code";

        public List<string> SelectedCodes
        {
            get
            {
                List<string> codes = EmployeeLookupRepository.ParseCodeList(hfSelectedCodes.Value);
                return Multiple ? codes : codes.Take(1).ToList();
            }
        }

        public string SelectedCode
        {
            get { return SelectedCodes.FirstOrDefault() ?? string.Empty; }
        }

        public void SetSelectedCodes(IEnumerable<string> codes)
        {
            List<string> parsed = EmployeeLookupRepository.ParseCodeList(
                string.Join(",", codes ?? Enumerable.Empty<string>()));
            if (!Multiple)
                parsed = parsed.Take(1).ToList();
            hfSelectedCodes.Value = string.Join(",", parsed);
        }

        public void SetSelectedCode(string code)
        {
            SetSelectedCodes(string.IsNullOrWhiteSpace(code) ? new string[0] : new[] { code });
        }

        public void Clear()
        {
            hfSelectedCodes.Value = string.Empty;
        }

        /// <summary>Selected codes that do not exist in MST_UserMaster (any status).</summary>
        public List<string> GetUnknownSelectedCodes()
        {
            List<string> codes = SelectedCodes;
            if (codes.Count == 0)
                return codes;

            var known = new HashSet<string>(
                new EmployeeLookupRepository().GetByCodes(codes).Select(i => i.EmployeeCode),
                StringComparer.OrdinalIgnoreCase);
            return codes.Where(c => !known.Contains(c)).ToList();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);

            Page.ClientScript.RegisterClientScriptInclude(
                typeof(EmployeePicker),
                "AnmolEmployeePicker",
                ResolveUrl("~/Scripts/employee-picker.js"));

            if (Context.Items[StyleRenderedKey] == null)
            {
                Context.Items[StyleRenderedKey] = true;
                litStyle.Text =
                    "<style type=\"text/css\">" +
                    ".employee-picker .select2-container .select2-selection--single{height:34px;border-color:#ccc;}" +
                    ".employee-picker .select2-container .select2-selection--single .select2-selection__rendered{line-height:32px;}" +
                    ".employee-picker .select2-container .select2-selection--single .select2-selection__arrow{height:32px;}" +
                    ".employee-picker .select2-container .select2-selection--multiple{min-height:34px;border-color:#ccc;}" +
                    ".employee-picker-meta{font-size:11px;opacity:.75;}" +
                    "</style>";
            }

            litPicker.Text = BuildSelectMarkup();
        }

        private string BuildSelectMarkup()
        {
            var html = new StringBuilder();
            html.Append("<select id=\"").Append(Attr(ClientID + "_select")).Append("\"");
            html.Append(" class=\"form-control\" data-employee-picker=\"1\"");
            html.Append(" data-lookup-url=\"").Append(Attr(ResolveUrl("~/EmployeeLookup.ashx"))).Append("\"");
            html.Append(" data-select2-js=\"").Append(Attr(ResolveUrl("~/Resources/select2/dist/js/select2.min.js"))).Append("\"");
            html.Append(" data-select2-css=\"").Append(Attr(ResolveUrl("~/Resources/select2/dist/css/select2.min.css"))).Append("\"");
            html.Append(" data-target=\"").Append(Attr(hfSelectedCodes.ClientID)).Append("\"");
            html.Append(" data-active-only=\"").Append(ActiveOnly ? "1" : "0").Append("\"");
            html.Append(" data-require-email=\"").Append(RequireEmail ? "1" : "0").Append("\"");
            html.Append(" data-branch-id=\"").Append(BranchId > 0 ? BranchId : 0).Append("\"");
            html.Append(" data-placeholder=\"").Append(Attr(Placeholder)).Append("\"");
            if (Multiple)
                html.Append(" multiple=\"multiple\"");
            html.Append(">");

            if (!Multiple)
                html.Append("<option value=\"\"></option>");

            foreach (KeyValuePair<string, string> option in ResolveSelectedOptions())
            {
                html.Append("<option value=\"").Append(Attr(option.Key)).Append("\" selected=\"selected\">")
                    .Append(HttpUtility.HtmlEncode(option.Value))
                    .Append("</option>");
            }

            html.Append("</select>");
            return html.ToString();
        }

        private List<KeyValuePair<string, string>> ResolveSelectedOptions()
        {
            List<string> codes = SelectedCodes;
            var options = new List<KeyValuePair<string, string>>();
            if (codes.Count == 0)
                return options;

            Dictionary<string, EmployeeLookupItem> byCode;
            try
            {
                byCode = new EmployeeLookupRepository().GetByCodes(codes)
                    .ToDictionary(i => i.EmployeeCode, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("EmployeePicker prefill failed: " + ex);
                byCode = new Dictionary<string, EmployeeLookupItem>(StringComparer.OrdinalIgnoreCase);
            }

            foreach (string code in codes)
            {
                EmployeeLookupItem item;
                options.Add(new KeyValuePair<string, string>(
                    code,
                    byCode.TryGetValue(code, out item) ? item.DisplayText : code + " [Not found]"));
            }

            return options;
        }

        private static string Attr(string value)
        {
            return HttpUtility.HtmlAttributeEncode(value ?? string.Empty);
        }
    }
}
