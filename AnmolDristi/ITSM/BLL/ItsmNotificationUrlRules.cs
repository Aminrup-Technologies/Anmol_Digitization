using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// When: 2026-12-07
    /// What: Pure validation and URL-building policy for the public origin that
    ///       ITSM e-mail notifications link to.
    /// Why:  An ITSM notification generated on UAT linked to the production
    ///       host because the origin was read from a shared VMS setting. The
    ///       origin must come only from the dedicated ITSM setting and a
    ///       missing or malformed value must produce no link at all, never a
    ///       substituted address. Keeping the policy free of System.Web,
    ///       ConfigurationManager, and VMS code lets it be unit tested and
    ///       prevents any hidden fallback.
    /// </summary>
    public static class ItsmNotificationUrlRules
    {
        /// <summary>Application path of the ticket detail page.</summary>
        public const string TicketDetailPath = "/ITSM/UI/TicketDetail.aspx?id=";

        /// <summary>
        /// Returns the normalized public origin, or null when the configured
        /// value is not an acceptable absolute http or https address. The
        /// result never ends with a slash. Null means "no usable link":
        /// callers must not substitute another address.
        /// </summary>
        /// <remarks>
        /// Rejected: null, empty, or whitespace-only text; the VMS-style
        /// "auto" keyword (case-insensitive); relative or malformed values;
        /// schemes other than http and https; a missing host; embedded
        /// whitespace, control characters, quotes, angle brackets, or
        /// backslashes; user information; and any query string or fragment.
        /// </remarks>
        public static string ResolveOrigin(string configuredOrigin)
        {
            if (string.IsNullOrWhiteSpace(configuredOrigin))
            {
                return null;
            }

            var value = configuredOrigin.Trim();
            if (value.Equals("auto", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (char.IsWhiteSpace(c) || char.IsControl(c)
                    || c == '"' || c == '\'' || c == '`'
                    || c == '<' || c == '>' || c == '\\'
                    || c == '@' || c == '?' || c == '#')
                {
                    return null;
                }
            }

            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri))
            {
                return null;
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (string.IsNullOrEmpty(uri.Host)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !string.IsNullOrEmpty(uri.Query)
                || !string.IsNullOrEmpty(uri.Fragment))
            {
                return null;
            }

            var origin = value.TrimEnd('/');
            return origin.Length == 0 ? null : origin;
        }

        /// <summary>
        /// Returns the absolute ticket detail URL for the configured origin,
        /// or null when the origin is not acceptable.
        /// </summary>
        public static string BuildTicketUrl(string configuredOrigin, int ticketId)
        {
            var origin = ResolveOrigin(configuredOrigin);
            if (origin == null)
            {
                return null;
            }

            return origin + TicketDetailPath + ticketId.ToString(CultureInfo.InvariantCulture);
        }
    }
}
