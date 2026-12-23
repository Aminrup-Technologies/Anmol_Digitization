using System;
using System.Web;

namespace AnmolDristi
{
    /// <summary>
    /// Resolves the shared login page look from the apps icon or ReturnUrl.
    /// The login form skeleton stays the same; only branding and background change.
    /// </summary>
    public sealed class LoginTheme
    {
        public string Key { get; private set; }
        public string CssClass { get; private set; }
        public string Title { get; private set; }
        public string Subtitle { get; private set; }
        public string ShowcaseTitle { get; private set; }
        public string ShowcaseSubtitle { get; private set; }
        public string IconCssClass { get; private set; }
        public string IconImageUrl { get; private set; }
        public bool UseArtworkBackground { get; private set; }

        public static LoginTheme Resolve(HttpRequest request, string storedKey)
        {
            string key = Normalize(request == null ? null : request.QueryString["app"]);
            if (string.IsNullOrEmpty(key))
                key = Normalize(storedKey);
            if (string.IsNullOrEmpty(key))
                key = InferFromReturnUrl(request == null ? null : request.QueryString["ReturnUrl"]);
            if (string.IsNullOrEmpty(key))
                key = "portal";
            return ForKey(key);
        }

        public static string KeyFromPath(string path)
        {
            return InferFromReturnUrl(path);
        }

        public static string LoginUrlForPath(string path)
        {
            string key = KeyFromPath(path);
            if (string.IsNullOrEmpty(key) || key == "portal")
                return "~/login.aspx";
            return "~/login.aspx?app=" + HttpUtility.UrlEncode(key);
        }

        public static LoginTheme ForKey(string key)
        {
            switch (Normalize(key))
            {
                case "itsm":
                    return new LoginTheme
                    {
                        Key = "itsm",
                        CssClass = "theme-itsm",
                        Title = "ITSM Portal",
                        Subtitle = "Sign in to access IT Services",
                        ShowcaseTitle = "IT Service Management",
                        ShowcaseSubtitle = "Smarter IT. Stronger Business.",
                        IconCssClass = "fa fa-headphones",
                        UseArtworkBackground = true
                    };
                case "dristi":
                    return new LoginTheme
                    {
                        Key = "dristi",
                        CssClass = "theme-dristi",
                        Title = "Anmol Dristi",
                        Subtitle = "Sign in to the Quality Reporting Portal",
                        ShowcaseTitle = "Anmol Dristi",
                        ShowcaseSubtitle = "Quality reporting for plants and labs.",
                        IconCssClass = "fa fa-eye",
                        IconImageUrl = "WebData/Anmol_QaQc.png"
                    };
                case "tada":
                    return new LoginTheme
                    {
                        Key = "tada",
                        CssClass = "theme-tada",
                        Title = "SO-TA/DA",
                        Subtitle = "Sign in to travel and expense claims",
                        ShowcaseTitle = "SO-TA/DA",
                        ShowcaseSubtitle = "Sales officer travel and daily allowance.",
                        IconCssClass = "fa fa-suitcase",
                        IconImageUrl = "WebData/tada.jpg"
                    };
                case "vault":
                    return new LoginTheme
                    {
                        Key = "vault",
                        CssClass = "theme-vault",
                        Title = "Digital Vault",
                        Subtitle = "Sign in to stored credentials",
                        ShowcaseTitle = "Digital Vault",
                        ShowcaseSubtitle = "Secure access to approved credentials.",
                        IconCssClass = "fa fa-lock",
                        IconImageUrl = "WebData/vault.jpg"
                    };
                case "vms":
                    return new LoginTheme
                    {
                        Key = "vms",
                        CssClass = "theme-vms",
                        Title = "VMS Portal",
                        Subtitle = "Sign in to visitor management",
                        ShowcaseTitle = "Visitor Management",
                        ShowcaseSubtitle = "Digital passes, hosts, and gate checks.",
                        IconCssClass = "fa fa-users",
                        IconImageUrl = "WebData/anmol_vms.png"
                    };
                default:
                    return new LoginTheme
                    {
                        Key = "portal",
                        CssClass = "theme-portal",
                        Title = "Anmol Portal",
                        Subtitle = "Sign in to access your applications",
                        ShowcaseTitle = "Anmol Industries",
                        ShowcaseSubtitle = "One sign-in for Dristi, ITSM, TA/DA, Vault, and VMS.",
                        IconCssClass = "fa fa-th",
                        IconImageUrl = "WebData/Anmol_Logo.png"
                    };
            }
        }

        private static string InferFromReturnUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
                return null;

            string path = returnUrl;
            try
            {
                path = HttpUtility.UrlDecode(returnUrl) ?? returnUrl;
            }
            catch (Exception)
            {
                path = returnUrl;
            }

            path = path.Replace('\\', '/').ToLowerInvariant();
            int query = path.IndexOf('?');
            if (query >= 0)
                path = path.Substring(0, query);

            if (path.Contains("/itsm/") || path.Contains("itsm/"))
                return "itsm";
            if (path.Contains("vms_") || path.Contains("/vms"))
                return "vms";
            if (path.Contains("websitecredentials") || path.Contains("vault"))
                return "vault";
            if (path.Contains("claim") || path.Contains("tada") || path.Contains("travel")
                || path.Contains("salesapproval") || path.Contains("routedistance")
                || path.Contains("monthlyreview"))
                return "tada";
            if (path.Contains("qaqc") || path.Contains("quality") || path.Contains("dristi")
                || path.Contains("ccp_") || path.Contains("bopp_") || path.Contains("overwrap")
                || path.Contains("predispatch") || path.Contains("vm_") || path.Contains("packet_weight")
                || path.Contains("leak_test"))
                return "dristi";

            return null;
        }

        private static string Normalize(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return null;

            key = key.Trim().ToLowerInvariant();
            if (key == "qaqc" || key == "quality")
                return "dristi";
            if (key == "tada" || key == "ta" || key == "claims" || key == "so-ta/da" || key == "sotada")
                return "tada";
            if (key == "itsm" || key == "dristi" || key == "vault" || key == "vms" || key == "portal")
                return key;
            return null;
        }
    }
}
