using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Resolution-file rules that do not touch the database.
    /// One Resolution row per ticket. A later resolution updates that row.
    /// A file is current when it was stored on or after the ticket's current ResolvedOn.
    /// </summary>
    public static class ResolutionAttachmentRules
    {
        public const string PurposeCreate = "Create";

        public const string PurposeResolution = "Resolution";

        public const string ResolvedStatus = "Resolved";

        public const string AuditActionType = "ResolutionAttachment";

        public const int AuditDetailMax = 1000;

        public const string ShortenedNamePrefix = "Name shortened. ";

        public const string AlreadyStored = "A resolution file is already stored.";

        public const string NotFound = "Ticket not found or access denied.";

        public const string NotAssignee = "Only the current assignee can store a resolution file.";

        public const string NotResolved = "A resolution file can be stored only while the ticket is Resolved.";

        public enum WriteKind
        {
            Insert,
            Update,
            RefuseAlreadyStored
        }

        /// <summary>
        /// Same assignee comparison as ItsmTicketAccess.CanProcessTicket.
        /// </summary>
        public static bool IsAssignee(string actorCode, string assigneeCode)
        {
            if (string.IsNullOrWhiteSpace(actorCode) || string.IsNullOrWhiteSpace(assigneeCode))
            {
                return false;
            }

            return string.Equals(
                assigneeCode.Trim(),
                actorCode.Trim(),
                StringComparison.OrdinalIgnoreCase);
        }

        public static string AuthorizeCompany(int? actorCompanyId)
        {
            if (!actorCompanyId.HasValue || actorCompanyId.Value <= 0)
            {
                return NotFound;
            }

            return null;
        }

        public static string AuthorizeActor(string actorCode, string assigneeCode, string statusName)
        {
            if (!string.Equals(statusName, ResolvedStatus, StringComparison.Ordinal))
            {
                return NotResolved;
            }

            if (!IsAssignee(actorCode, assigneeCode))
            {
                return NotAssignee;
            }

            return null;
        }

        public static bool IsCurrent(DateTime uploadedOn, DateTime? resolvedOn)
        {
            return resolvedOn.HasValue && uploadedOn >= resolvedOn.Value;
        }

        /// <summary>
        /// No existing row inserts. A current row is refused. A row from an
        /// earlier resolution is updated and keeps its id.
        /// </summary>
        public static WriteKind Decide(int? existingId, DateTime? existingUploadedOn, DateTime? resolvedOn)
        {
            if (!existingId.HasValue)
            {
                return WriteKind.Insert;
            }

            if (existingUploadedOn.HasValue && IsCurrent(existingUploadedOn.Value, resolvedOn))
            {
                return WriteKind.RefuseAlreadyStored;
            }

            return WriteKind.Update;
        }

        public static int? RetainedId(int? existingId, DateTime? existingUploadedOn, DateTime? resolvedOn)
        {
            if (Decide(existingId, existingUploadedOn, resolvedOn) != WriteKind.Update)
            {
                return null;
            }

            return existingId;
        }

        public static string AuditNewValue(int attachmentId)
        {
            return attachmentId.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Detail holds the display name. A name longer than 1000 is shortened
        /// with the prefix and an ellipsis, and the result is at most 1000 characters.
        /// </summary>
        public static string AuditDetail(string displayName)
        {
            if (displayName == null || displayName.Length <= AuditDetailMax)
            {
                return displayName;
            }

            const string ellipsis = "...";
            var budget = AuditDetailMax - ShortenedNamePrefix.Length - ellipsis.Length;
            if (budget < 0)
            {
                budget = 0;
            }

            return ShortenedNamePrefix + displayName.Substring(0, budget) + ellipsis;
        }

        public static bool CanShowUploadPanel(
            string statusName,
            bool actorIsAssignee,
            bool hasCurrentResolutionFile)
        {
            return string.Equals(statusName, ResolvedStatus, StringComparison.Ordinal)
                && actorIsAssignee
                && !hasCurrentResolutionFile;
        }
    }
}
