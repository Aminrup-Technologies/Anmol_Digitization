using System;
using System.Net;
using System.Text.RegularExpressions;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// When: 2026-12-14
    /// What: Decides which dbo.NotificationQueue rows a ticket viewer may see,
    ///       and turns a stored mail body into readable text.
    /// Why:  The ticket page shows lifecycle email status beside Conversation.
    ///       Authorized Ticket Detail viewers see every ITSM notice for the
    ///       ticket (matrix steps). IsAddressedTo remains for Resend and any
    ///       caller that still needs a name match. The queue stores the
    ///       recipient name and the address that was inserted.
    /// </summary>
    public static class ItsmNotificationMailLogRules
    {
        /// <summary>
        /// The current assignee sees the whole log, including on a closed
        /// ticket. Processing actions stay narrower than this view.
        /// </summary>
        public static bool SeesEveryNotice(string actorCode, string assigneeCode)
        {
            return ItsmTicketAccess.CanProcessTicket(actorCode, assigneeCode);
        }

        /// <summary>
        /// True when the queue row's recipient name is the viewer's employee
        /// name. A blank name on either side never matches.
        /// </summary>
        public static bool IsAddressedTo(string recipientName, string viewerName)
        {
            if (string.IsNullOrWhiteSpace(recipientName) || string.IsNullOrWhiteSpace(viewerName))
            {
                return false;
            }

            return string.Equals(
                recipientName.Trim(),
                viewerName.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Plain text for the drawer. Links stay visible as addresses.
        /// Tags are removed so the stored body is not rendered as markup.
        /// </summary>
        public static string ToReadableBody(string body)
        {
            if (string.IsNullOrEmpty(body))
            {
                return string.Empty;
            }

            var text = Regex.Replace(body, @"<br\s*/?>", "\n", RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"</p\s*>", "\n", RegexOptions.IgnoreCase);
            text = Regex.Replace(
                text,
                @"<a\b[^>]*\bhref\s*=\s*(?:""(?<url>[^""]+)""|'(?<url>[^']+)'|(?<url>[^\s>]+))[^>]*>",
                "${url} ",
                RegexOptions.IgnoreCase);
            text = Regex.Replace(text, @"<[^>]+>", string.Empty);
            text = WebUtility.HtmlDecode(text);
            text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            text = Regex.Replace(text, @"[ \t]+\n", "\n");
            text = Regex.Replace(text, @"\n{3,}", "\n\n");
            return text.Trim();
        }
    }
}
