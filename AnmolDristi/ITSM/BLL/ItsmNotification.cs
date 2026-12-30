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
using System.Collections.Generic;
using System.Configuration;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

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
            ItsmNotificationAudience audience,
            string note,
            string eventKey)
        {
            if (context == null || string.IsNullOrWhiteSpace(employeeCode))
            {
                return;
            }

            if (!ItsmNotificationSettingsService.IsEventEnabled(context, ticketId, eventKey))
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

            var facts = ReadFacts(context, ticketId);
            var body = ItsmNotificationMessage.Compose(facts, introText, note, url, null);
            var titled = ItsmNotificationMessage.SubjectWithTitle(
                subject,
                facts == null ? null : facts.Title);
            Enqueue(context, ticketId, user.Email, user.EmployeeName, titled, body, audience, eventKey);
        }

        public static void EnqueueForEmployee(
            ItsmDbContext context,
            int ticketId,
            string employeeCode,
            string subject,
            string introText,
            ItsmNotificationAudience audience,
            string eventKey)
        {
            EnqueueForEmployee(
                context, ticketId, employeeCode, subject, introText, audience, null, eventKey);
        }

        public static void Enqueue(
            ItsmDbContext context,
            int ticketId,
            string recipientEmail,
            string recipientName,
            string subject,
            string body,
            ItsmNotificationAudience audience,
            string eventKey)
        {
            if (context == null)
            {
                return;
            }

            if (!ItsmNotificationSettingsService.IsEventEnabled(context, ticketId, eventKey))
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
        /// Queues one copy of an already stored notice. Returns false when the
        /// delivery rules skip it. Does not rebuild the message. Resend ignores
        /// the company / request-type on/off matrix.
        /// </summary>
        public static bool TryEnqueueStored(
            ItsmDbContext context,
            int ticketId,
            string employeeEmail,
            string recipientName,
            string subject,
            string body,
            ItsmNotificationAudience audience)
        {
            if (context == null || ticketId <= 0)
            {
                return false;
            }

            var delivered = ItsmNotificationRecipientRules.ResolveDeliveryAddress(
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.ModeSettingName],
                audience,
                employeeEmail,
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.TestRequesterSettingName],
                ConfigurationManager.AppSettings[ItsmNotificationRecipientRules.TestExecutorSettingName]);
            if (delivered == null || ReadOrigin() == null)
            {
                return false;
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
            return true;
        }

        internal static string ComposeBody(
            ItsmDbContext context,
            int ticketId,
            string lead,
            string note,
            string ticketUrl,
            DateTime? resolutionDue,
            DateTime? clockStart)
        {
            return ItsmNotificationMessage.Compose(
                ReadFacts(context, ticketId),
                lead,
                note,
                ticketUrl,
                resolutionDue,
                clockStart);
        }

        private static ItsmNoticeFacts ReadFacts(ItsmDbContext context, int ticketId)
        {
            if (context == null || ticketId <= 0)
            {
                return null;
            }

            var ticket = context.Tickets.Local.FirstOrDefault(t => t.Id == ticketId);
            if (ticket == null)
            {
                ticket = context.Tickets.Find(ticketId);
            }

            if (ticket == null)
            {
                return null;
            }

            var facts = new ItsmNoticeFacts
            {
                TicketNumber = ticket.TicketNumber,
                Title = ticket.Title,
                Description = ticket.Description,
                ResolutionText = ticket.ResolutionText,
                RequestTypeCode = LookupName(context.RequestTypes.Where(r => r.Id == ticket.RequestTypeId).Select(r => r.Code)),
                RequestTypeName = LookupName(context.RequestTypes.Where(r => r.Id == ticket.RequestTypeId).Select(r => r.Name)),
                StatusName = LookupName(context.TicketStatuses.Where(s => s.Id == ticket.StatusId).Select(s => s.Name)),
                PriorityName = LookupName(context.Priorities.Where(p => p.Id == ticket.PriorityId).Select(p => p.Name)),
                ImpactName = LookupName(context.Impacts.Where(i => i.Id == ticket.ImpactId).Select(i => i.Name)),
                UrgencyName = LookupName(context.Urgencies.Where(u => u.Id == ticket.UrgencyId).Select(u => u.Name)),
                RequesterCode = ticket.RequesterCode,
                AssigneeCode = ticket.AssigneeCode,
                CategoryPath = CategoryPath(context, ticket.CategoryId, ticket.SubCategoryId, ticket.ItemId),
                BranchName = LookupName(context.Branches.Where(b => b.Id == ticket.BranchId).Select(b => b.Branch_Description)),
                CompanyName = ticket.CompanyId.HasValue
                    ? LookupName(context.Companies.Where(c => c.Company_ID == ticket.CompanyId.Value).Select(c => c.Company_Description))
                    : null,
                QueueName = ticket.SupportGroupId.HasValue
                    ? LookupName(context.SupportGroups.Where(g => g.Id == ticket.SupportGroupId.Value).Select(g => g.Name))
                    : null,
                CreatedOn = ticket.CreatedOn,
                ResolvedOn = ticket.ResolvedOn,
                ClosedOn = ticket.ClosedOn
            };
            FillActivity(context, ticketId, facts);
            return facts;
        }

        private static void FillActivity(ItsmDbContext context, int ticketId, ItsmNoticeFacts facts)
        {
            var comments = context.TicketComments.Where(c => c.TicketId == ticketId).ToList();
            IncludeAdded(context, comments, ticketId, row => row.TicketId);
            var approvals = context.TicketApprovals.Where(a => a.TicketId == ticketId).ToList();
            IncludeAdded(context, approvals, ticketId, row => row.TicketId);
            var audits = context.TicketAuditLogs.Where(a => a.TicketId == ticketId).ToList();
            IncludeAdded(context, audits, ticketId, row => row.TicketId);
            var files = context.TicketAttachments.Where(a => a.TicketId == ticketId).ToList();
            IncludeAdded(context, files, ticketId, row => row.TicketId);
            var clocks = context.TicketSlaClocks.Where(c => c.TicketId == ticketId).ToList();
            IncludeAdded(context, clocks, ticketId, row => row.TicketId);

            var codes = new List<string>
            {
                facts.RequesterCode,
                facts.AssigneeCode
            };
            codes.AddRange(comments.Select(row => row.CreatedByCode));
            codes.AddRange(approvals.Select(row => row.ApproverCode));
            codes.AddRange(audits.Select(row => row.ActorCode));
            codes.AddRange(files.Select(row => row.UploadedByCode));
            var names = EmployeeNames(context, codes);

            facts.RequesterName = Named(names, facts.RequesterCode);
            facts.AssigneeName = Named(names, facts.AssigneeCode);
            facts.Comments = comments
                .Where(row => row != null && !row.IsInternal)
                .OrderByDescending(row => row.CreatedOn)
                .ThenByDescending(row => row.Id)
                .Take(8)
                .Select(row => new ItsmNoticeComment
                {
                    Text = row.CommentText,
                    AuthorName = Named(names, row.CreatedByCode),
                    AuthorCode = row.CreatedByCode,
                    CreatedOn = row.CreatedOn
                })
                .ToList();
            facts.Approvals = ApprovalHistoryDisplay.Order(
                    approvals.Where(row => row != null),
                    row => row.ApprovalLevel,
                    row => row.CreatedOn,
                    row => row.Id)
                .Select(row => new ItsmNoticeApproval
                {
                    Level = MasterDataApprovalRules.DisplayLevel(row.ApprovalLevel),
                    ApproverName = Named(names, row.ApproverCode),
                    ApproverCode = row.ApproverCode,
                    Status = row.ApprovalStatus,
                    Comments = row.Comments,
                    ActionedOn = row.ActionedOn
                })
                .ToList();

            var visibleAudit = audits
                .Where(row => row != null && !IsInternalAudit(row))
                .OrderByDescending(row => row.ActionedOn)
                .ThenByDescending(row => row.Id)
                .ToList();
            const int auditLimit = 16;
            facts.EarlierAuditCount = visibleAudit.Count > auditLimit ? visibleAudit.Count - auditLimit : 0;
            facts.Audit = visibleAudit
                .Take(auditLimit)
                .Select(row => new ItsmNoticeAudit
                {
                    ActionType = row.ActionType,
                    OldValue = row.OldValue,
                    NewValue = row.NewValue,
                    Detail = row.Detail,
                    ActorName = Named(names, row.ActorCode),
                    ActorCode = row.ActorCode,
                    ActionedOn = row.ActionedOn
                })
                .ToList();
            facts.Files = files
                .Where(row => row != null)
                .OrderBy(row => row.UploadedOn)
                .ThenBy(row => row.Id)
                .Take(6)
                .Select(row => new ItsmNoticeFile
                {
                    FileName = row.FileName,
                    Purpose = row.AttachmentPurpose,
                    UploadedBy = AuditTrailDisplay.ActorLabel(Named(names, row.UploadedByCode), row.UploadedByCode),
                    UploadedOn = row.UploadedOn
                })
                .ToList();
            facts.Clocks = clocks
                .Where(row => row != null)
                .Select(row => new ItsmNoticeClock
                {
                    MetricCode = row.MetricCode,
                    ClockStart = row.ClockStart,
                    TargetDue = row.TargetDue,
                    WarningDue = row.WarningDue,
                    PausedAt = row.PausedAt,
                    StoppedAt = row.StoppedAt,
                    BreachState = row.BreachState
                })
                .ToList();
        }

        private static void IncludeAdded<T>(
            ItsmDbContext context,
            List<T> rows,
            int ticketId,
            Func<T, int> ticketOf) where T : class
        {
            foreach (var entry in context.ChangeTracker.Entries<T>())
            {
                if (entry.State == EntityState.Added
                    && entry.Entity != null
                    && ticketOf(entry.Entity) == ticketId
                    && !rows.Contains(entry.Entity))
                {
                    rows.Add(entry.Entity);
                }
            }
        }

        private static bool IsInternalAudit(TicketAuditLog row)
        {
            return row != null
                && string.Equals(row.ActionType, "Comment", StringComparison.OrdinalIgnoreCase)
                && (row.Detail ?? string.Empty).TrimStart().StartsWith("[Internal]", StringComparison.OrdinalIgnoreCase);
        }

        private static Dictionary<string, string> EmployeeNames(ItsmDbContext context, IEnumerable<string> codes)
        {
            var wanted = (codes ?? Enumerable.Empty<string>())
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Select(code => code.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (wanted.Count == 0)
            {
                return names;
            }

            var rows = context.UserMasters.AsNoTracking()
                .Where(user => wanted.Contains(user.EmployeeCode))
                .Select(user => new { user.EmployeeCode, user.EmployeeName })
                .ToList();
            foreach (var row in rows)
            {
                if (!string.IsNullOrWhiteSpace(row.EmployeeCode) && !names.ContainsKey(row.EmployeeCode))
                {
                    names[row.EmployeeCode] = row.EmployeeName;
                }
            }

            return names;
        }

        private static string Named(Dictionary<string, string> names, string code)
        {
            if (names == null || string.IsNullOrWhiteSpace(code))
            {
                return null;
            }

            string name;
            return names.TryGetValue(code.Trim(), out name) && !string.IsNullOrWhiteSpace(name)
                ? name.Trim()
                : null;
        }

        private static string CategoryPath(ItsmDbContext context, int categoryId, int subCategoryId, int? itemId)
        {
            var category = LookupName(context.Categories.Where(c => c.Id == categoryId).Select(c => c.Name));
            var sub = LookupName(context.SubCategories.Where(c => c.Id == subCategoryId).Select(c => c.Name));
            var item = itemId.HasValue
                ? LookupName(context.Items.Where(c => c.Id == itemId.Value).Select(c => c.Name))
                : null;
            var path = category ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(sub))
            {
                path = path.Length == 0 ? sub : path + " > " + sub;
            }

            if (!string.IsNullOrWhiteSpace(item))
            {
                path = path.Length == 0 ? item : path + " > " + item;
            }

            return path.Length == 0 ? null : path;
        }

        private static string LookupName(IQueryable<string> names)
        {
            var name = names.FirstOrDefault();
            return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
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
