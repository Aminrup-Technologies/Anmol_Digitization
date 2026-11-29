using System;
using System.IO;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Same view decision as <see cref="ItsmTicketAccess.CanViewTicket"/>.
    /// Pending-approval lookup stays in ItsmTicketAccess so this type does
    /// not touch the database. A missing attachment and a denied actor are
    /// both concealed: the handler returns one 404 for either case.
    /// </summary>
    public static class AttachmentAccessRules
    {
        public static bool IsRequesterOrAssignee(
            string actorCode,
            string requesterCode,
            string assigneeCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode))
            {
                return false;
            }

            if (string.Equals(requesterCode, actorCode, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return !string.IsNullOrWhiteSpace(assigneeCode)
                && string.Equals(assigneeCode, actorCode, StringComparison.OrdinalIgnoreCase);
        }

        public static bool AllowsTicketView(
            string actorCode,
            string requesterCode,
            string assigneeCode,
            bool hasPendingApproval,
            bool hasTicketViewPermission,
            int authorizedCompanyId,
            int? ticketCompanyId)
        {
            if (IsRequesterOrAssignee(actorCode, requesterCode, assigneeCode))
            {
                return true;
            }

            if (hasPendingApproval)
            {
                return true;
            }

            return hasTicketViewPermission
                && ticketCompanyId.HasValue
                && ticketCompanyId.Value == authorizedCompanyId;
        }

        public static bool ConcealDownload(bool attachmentExists, bool canViewTicket)
        {
            return !attachmentExists || !canViewTicket;
        }

        public static int DownloadStatusCode(bool sendFile)
        {
            return sendFile ? 200 : 404;
        }

        /// <summary>
        /// Images and PDF may be shown inside the portal. HTML, SVG, and
        /// other types stay as downloads so the handler does not execute them.
        /// </summary>
        public static bool CanPreviewInline(string fileName)
        {
            return IsImageFile(fileName) || IsPdfFile(fileName);
        }

        public static bool IsImageFile(string fileName)
        {
            var extension = Extension(fileName);
            return extension == ".png"
                || extension == ".jpg"
                || extension == ".jpeg"
                || extension == ".gif"
                || extension == ".webp"
                || extension == ".bmp";
        }

        public static bool IsPdfFile(string fileName)
        {
            return Extension(fileName) == ".pdf";
        }

        public static string ContentDisposition(bool inline)
        {
            return inline ? "inline" : "attachment";
        }

        private static string Extension(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return string.Empty;
            }

            return Path.GetExtension(fileName).ToLowerInvariant();
        }
    }
}
