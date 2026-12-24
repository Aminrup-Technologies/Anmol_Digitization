using System;
using System.Globalization;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Resolution-file rules that do not touch the database.
    /// Multiple Resolution rows per ticket are allowed while the ticket is
    /// Resolved. Upload stops when the ticket leaves Resolved (including Closed).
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

        /// <summary>
        /// Residual message when a filtered unique index still blocks a second
        /// Resolution row (index not yet dropped in that environment).
        /// </summary>
        public const string AlreadyStored = "A resolution file is already stored.";

        public const string NotFound = "Ticket not found or access denied.";

        public const string NotAssignee = "Only the current assignee can store a resolution file.";

        public const string NotResolved = "A resolution file can be stored only while the ticket is Resolved.";

        /// <summary>
        /// Audit action for a follow-up resolution note added while Resolved.
        /// The audit row is the note's only store, so the note is capped at
        /// AuditDetailMax and the audit copy is always complete.
        /// </summary>
        public const string NoteAuditActionType = "ResolutionNote";

        public const string NoteRequired = "Enter a resolution note.";

        public const string NoteTooLong =
            "A resolution note must be 1000 characters or fewer so the audit copy is complete.";

        public const string NoteNotAssignee = "Only the current assignee can add a resolution note.";

        public const string NoteNotResolved = "A resolution note can be added only while the ticket is Resolved.";

        /// <summary>
        /// Browsers count a line break as one character against maxlength but
        /// post it as CRLF. Notes are measured and stored with LF so a note that
        /// fits the 1000-character box is never rejected by the server.
        /// </summary>
        public static string NormalizeNote(string noteText)
        {
            return noteText == null
                ? string.Empty
                : noteText.Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        }

        public static string ValidateNote(string noteText)
        {
            var text = NormalizeNote(noteText);
            if (text.Length == 0)
            {
                return NoteRequired;
            }

            if (text.Length > AuditDetailMax)
            {
                return NoteTooLong;
            }

            return null;
        }

        public static string AuthorizeNote(string actorCode, string assigneeCode, string statusName)
        {
            if (!string.Equals(statusName, ResolvedStatus, StringComparison.Ordinal))
            {
                return NoteNotResolved;
            }

            if (!IsAssignee(actorCode, assigneeCode))
            {
                return NoteNotAssignee;
            }

            return null;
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

        /// <summary>
        /// Upload panel stays available for the assignee while Resolved, including
        /// after one or more resolution files are already stored, until Closed.
        /// </summary>
        public static bool CanShowUploadPanel(string statusName, bool actorIsAssignee)
        {
            return string.Equals(statusName, ResolvedStatus, StringComparison.Ordinal)
                && actorIsAssignee;
        }
    }
}
