// ========================================================================
// When: 2026-11-30
// What: Pure validation for the mandatory resolution summary on Resolved.
// Why: Keep ChangeStatus and pure tests aligned; attachment stays optional
//      and is a separate post-resolve step (R8 option b behaviour).
// ========================================================================

namespace AnmolDristi.ITSM.BLL
{
    public static class ResolutionSummaryRules
    {
        public const string RequiredMessage =
            "Resolution text is required when marking a ticket as Resolved.";

        public const string TooLongMessage =
            "Resolution summary must be 1000 characters or fewer.";

        public static string Validate(string resolutionText)
        {
            var text = resolutionText == null ? string.Empty : resolutionText.Trim();
            if (text.Length == 0)
            {
                return RequiredMessage;
            }

            if (text.Length > ResolutionAttachmentRules.AuditDetailMax)
            {
                return TooLongMessage;
            }

            return null;
        }
    }
}
