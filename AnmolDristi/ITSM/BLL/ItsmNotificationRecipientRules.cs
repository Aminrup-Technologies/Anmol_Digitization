using System;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// When: 2026-12-14
    /// What: Chooses the mailbox for one ITSM notice from ItsmNotificationMode.
    /// Why:  A test of one Incident Request must not send to the employee
    ///       address on MST_UserMaster. Test mode delivers requester-side mail
    ///       and executor-side mail to the two configured mailboxes. Live mode
    ///       keeps the employee address, and a blank employee address is
    ///       delivered to the support mailbox. A missing mode is Live, so a
    ///       publish that drops the key does not redirect mail.
    /// </summary>
    public enum ItsmNotificationAudience
    {
        Requester = 0,
        Executor = 1
    }

    public static class ItsmNotificationRecipientRules
    {
        public const string ModeSettingName = "ItsmNotificationMode";
        public const string TestRequesterSettingName = "ItsmNotificationTestRequesterEmail";
        public const string TestExecutorSettingName = "ItsmNotificationTestExecutorEmail";
        public const string LiveMode = "Live";
        public const string TestMode = "Test";

        /// <summary>
        /// Mailbox used when Live mode has no employee address. Test mode
        /// never uses this address.
        /// </summary>
        public const string SupportFallbackEmail = "apps.support@anmolindustries.com";

        /// <summary>
        /// True only for the word Test, ignoring case and surrounding space.
        /// Anything else, including a missing value, is Live.
        /// </summary>
        public static bool IsTestMode(string mode)
        {
            return string.Equals(Normalize(mode), TestMode, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// The address to insert, or null when that notice must be skipped.
        /// Live returns the employee address, or the support mailbox when
        /// that address is blank. Test returns the mailbox for the audience
        /// and never the employee address or the support mailbox, even when
        /// the test mailbox is missing.
        /// </summary>
        public static string ResolveDeliveryAddress(
            string mode,
            ItsmNotificationAudience audience,
            string employeeEmail,
            string testRequesterEmail,
            string testExecutorEmail)
        {
            if (!IsTestMode(mode))
            {
                return BlankToNull(employeeEmail) ?? SupportFallbackEmail;
            }

            var testAddress = audience == ItsmNotificationAudience.Requester
                ? testRequesterEmail
                : testExecutorEmail;
            return BlankToNull(testAddress);
        }

        private static string Normalize(string value)
        {
            return value == null ? string.Empty : value.Trim();
        }

        private static string BlankToNull(string value)
        {
            var text = Normalize(value);
            return text.Length == 0 ? null : text;
        }
    }
}
