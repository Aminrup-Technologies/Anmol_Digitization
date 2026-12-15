// ========================================================================
// When: 2026-11-25
// What: Queue ITSM mail through dbo.NotificationQueue and build the ticket
//       link from deployment configuration. No host name is compiled in.
//       A missing or non-HTTP origin does not write a relative link.
// Why: Section 14 notices share one insert. A blank employee address in
//      Live mode is queued to the support mailbox. Test mode with a blank
//      test mailbox, or no absolute origin, skips that notice and still
//      lets the ticket commit.
//      A SQL failure is the caller's transaction to roll back.
//
// When: 2026-12-07
// What: The public origin is read only from ItsmPublicBaseUrl and validated by
//       ItsmNotificationUrlRules. The fallback to the VMS origin setting is
//       removed.
// Why: On UAT the missing ITSM setting fell through to the VMS value, which a
//      Release build sets to the production host, so UAT notices linked to
//      production. Now a missing, "auto", or invalid ITSM origin writes no
//      queue row (fail closed) and never substitutes another address.
// ========================================================================

using System;
using System.Configuration;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Net;
using AnmolDristi.ITSM.DAL;

namespace AnmolDristi.ITSM.BLL
{
    internal static class ItsmNotification
    {
        /// <summary>Application setting that holds the public origin of this deployment.</summary>
        internal const string OriginSettingName = "ItsmPublicBaseUrl";

        /// <summary>
        /// Absolute ticket URL, or null when the ITSM origin setting is missing or invalid.
        /// Callers skip the notice. This method does not invent a host or a ~/ path.
        /// </summary>
        public static string TicketUrl(int ticketId)
        {
            return ItsmNotificationUrlRules.BuildTicketUrl(
                ConfigurationManager.AppSettings[OriginSettingName],
                ticketId);
        }

        public static void EnqueueForEmployee(
            ItsmDbContext context,
            int ticketId,
            string employeeCode,
            string subject,
            string introText,
            ItsmNotificationAudience audience)
        {
            if (context == null || string.IsNullOrWhiteSpace(employeeCode))
            {
                return;
            }

            var user = context.UserMasters
                .AsNoTracking()
                .FirstOrDefault(u => u.EmployeeCode == employeeCode);
            if (user == null)
            {
                return;
            }

            var url = TicketUrl(ticketId);
            if (url == null)
            {
                Trace.TraceWarning(OriginWarning(ticketId));
                return;
            }

            var body = "<p>" + WebUtility.HtmlEncode(introText ?? string.Empty) + "</p>"
                + "<p><a href=\"" + url + "\">View ticket</a></p>";
            Enqueue(context, ticketId, user.Email, user.EmployeeName, subject, body, audience);
        }

        public static void Enqueue(
            ItsmDbContext context,
            int ticketId,
            string recipientEmail,
            string recipientName,
            string subject,
            string body,
            ItsmNotificationAudience audience)
        {
            if (context == null)
            {
                return;
            }

            var delivered = ItsmNotificationRecipientRules.ResolveDeliveryAddress(
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.ModeSettingName],
                audience,
                recipientEmail,
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.TestRequesterSettingName],
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.TestExecutorSettingName]);
            if (delivered == null)
            {
                if (ItsmNotificationRecipientRules.IsTestMode(
                    ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.ModeSettingName]))
                {
                    Trace.TraceWarning(TestMailboxWarning(ticketId, audience));
                }

                return;
            }

            if (ReadOrigin() == null)
            {
                Trace.TraceWarning(OriginWarning(ticketId));
                return;
            }

            const string sql = @"
INSERT INTO dbo.NotificationQueue
    (FormSubmissionId, EscalationLevel, RecipientEmail, RecipientName, Subject, Body, NotificationType, Status, SourceModule)
VALUES
    (@FormSubmissionId, 0, @RecipientEmail, @RecipientName, @Subject, @Body, 'Email', 'Pending', 'ITSM')";

            context.Database.ExecuteSqlCommand(
                sql,
                new SqlParameter("@FormSubmissionId", ticketId),
                new SqlParameter("@RecipientEmail", delivered),
                new SqlParameter("@RecipientName", (object)recipientName ?? DBNull.Value),
                new SqlParameter("@Subject", subject ?? string.Empty),
                new SqlParameter("@Body", body ?? string.Empty));
        }

        /// <summary>
        /// The only source of the public origin is the ItsmPublicBaseUrl
        /// application setting. No other setting is consulted, so an ITSM link
        /// can never point at an address chosen for another module. A missing,
        /// "auto", or otherwise invalid value yields null (fail closed) because
        /// this layer cannot read the browser request. Validation lives in
        /// <see cref="ItsmNotificationUrlRules"/>.
        /// </summary>
        private static string ReadOrigin()
        {
            return ItsmNotificationUrlRules.ResolveOrigin(
                ConfigurationManager.AppSettings[OriginSettingName]);
        }

        /// <summary>
        /// Diagnostic for a skipped notice. Names the setting and the ticket
        /// only; the configured value is never written to the trace.
        /// </summary>
        internal static string OriginWarning(int ticketId)
        {
            return "ITSM notification skipped for ticket " + ticketId
                + ". " + OriginSettingName
                + " is missing or is not a valid absolute http or https origin.";
        }

        /// <summary>
        /// Diagnostic for a Test-mode notice whose mailbox key is blank.
        /// Names the side and the ticket only; neither address is written.
        /// </summary>
        internal static string TestMailboxWarning(int ticketId, ItsmNotificationAudience audience)
        {
            var side = audience == ItsmNotificationAudience.Requester ? "requester" : "executor";
            return "ITSM notification skipped for ticket " + ticketId
                + ". " + ItsmNotificationRecipientRules.ModeSettingName
                + " is Test and the " + side + " test mailbox is missing.";
        }
    }
}
