// ========================================================================
// When: 2026-12-14
// What: IMP-1 dual-identity audit Detail composition without new columns
//       and without System.Web. ActorCode stays the effective employee.
// Why:  R10-7 declined role names; IMP-1 requires administrator + impersonated
//       identities in the existing TicketAuditLog shape (Detail max 1000).
// ========================================================================

using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Formats Switch User dual-identity information into audit Detail.
    /// </summary>
    public static class ImpersonationAuditRules
    {
        public const string ActingAdminPrefix = "Acting admin: ";

        /// <summary>
        /// Appends the acting administrator when impersonating. Returns the
        /// original detail when <paramref name="actingAdministratorCode"/> is
        /// blank or equals the effective actor. Truncates to fit AuditDetailMax.
        /// </summary>
        public static string AppendActingAdministrator(
            string detail,
            string effectiveActorCode,
            string actingAdministratorCode)
        {
            if (string.IsNullOrWhiteSpace(actingAdministratorCode))
            {
                return detail;
            }

            var admin = actingAdministratorCode.Trim();
            if (!string.IsNullOrWhiteSpace(effectiveActorCode)
                && string.Equals(
                    effectiveActorCode.Trim(),
                    admin,
                    StringComparison.OrdinalIgnoreCase))
            {
                return detail;
            }

            var suffix = ActingAdminPrefix + admin;
            if (string.IsNullOrEmpty(detail))
            {
                return Truncate(suffix);
            }

            var separator = " | ";
            var combined = detail + separator + suffix;
            if (combined.Length <= ResolutionAttachmentRules.AuditDetailMax)
            {
                return combined;
            }

            var budget = ResolutionAttachmentRules.AuditDetailMax
                - separator.Length
                - suffix.Length;
            if (budget <= 0)
            {
                return Truncate(suffix);
            }

            return detail.Substring(0, budget) + separator + suffix;
        }

        private static string Truncate(string value)
        {
            if (value == null)
            {
                return null;
            }

            if (value.Length <= ResolutionAttachmentRules.AuditDetailMax)
            {
                return value;
            }

            return value.Substring(0, ResolutionAttachmentRules.AuditDetailMax);
        }
    }
}
