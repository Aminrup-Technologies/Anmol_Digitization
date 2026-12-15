using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Queues another copy of a stored ITSM notice to the recipient's current
    /// address. The shared queue has one recipient per row, so each CC and
    /// each BCC is its own notice. The stored message is not rewritten, and
    /// a hidden copy is not named on the other notices.
    /// </summary>
    public static class ItsmMailResend
    {
        public const int MaxCopies = 10;

        public sealed class Person
        {
            public string Code { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }
        }

        public sealed class Preview
        {
            public string Subject { get; set; }
            public string RecipientName { get; set; }
            public string CurrentAddress { get; set; }
            public string ToLine { get; set; }
        }

        public static IList<string> ParseCodes(string text, out string error)
        {
            error = null;
            var codes = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return codes;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parts = text.Split(new[] { ',', ';', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
            {
                var code = parts[i].Trim();
                if (code.Length == 0)
                {
                    continue;
                }

                if (!IsEmployeeCode(code))
                {
                    error = "Use employee codes separated by commas.";
                    return null;
                }

                if (seen.Add(code))
                {
                    codes.Add(code);
                }
            }

            if (codes.Count > MaxCopies)
            {
                error = "Enter at most " + MaxCopies + " employee codes.";
                return null;
            }

            return codes;
        }

        public static int MatchByName(IList<Person> people, string recipientName, out Person person)
        {
            person = null;
            if (people == null || string.IsNullOrWhiteSpace(recipientName))
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < people.Count; i++)
            {
                var candidate = people[i];
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.Name))
                {
                    continue;
                }

                if (!string.Equals(candidate.Name.Trim(), recipientName.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                count++;
                person = candidate;
            }

            if (count != 1)
            {
                person = null;
            }

            return count;
        }

        public static Preview Describe(int ticketId, int queueId, string actorCode)
        {
            using (var context = new ItsmDbContext())
            {
                StoredNotice notice;
                string error;
                if (!TryLoad(context, ticketId, queueId, actorCode, out notice, out error))
                {
                    return null;
                }

                Person person;
                var matches = MatchByName(ActivePeople(context, notice.CompanyId), notice.RecipientName, out person);
                var address = person == null ? string.Empty : (person.Email ?? string.Empty).Trim();
                string line;
                if (matches > 1)
                {
                    line = "More than one active employee is named " + notice.RecipientName + ".";
                }
                else if (address.Length == 0)
                {
                    line = "No current email address is stored for " + notice.RecipientName + ".";
                }
                else
                {
                    line = notice.RecipientName + " · " + address;
                }

                return new Preview
                {
                    Subject = notice.Subject,
                    RecipientName = notice.RecipientName,
                    CurrentAddress = address,
                    ToLine = line
                };
            }
        }

        /// <summary>
        /// Queues the stored notice. Returns null when the rows were written.
        /// </summary>
        public static string Queue(int ticketId, int queueId, string actorCode, string ccText, string bccText)
        {
            string ccError;
            var cc = ParseCodes(ccText, out ccError);
            if (cc == null)
            {
                return ccError;
            }

            string bccError;
            var bcc = ParseCodes(bccText, out bccError);
            if (bcc == null)
            {
                return bccError;
            }

            for (var i = 0; i < cc.Count; i++)
            {
                for (var j = 0; j < bcc.Count; j++)
                {
                    if (string.Equals(cc[i], bcc[j], StringComparison.OrdinalIgnoreCase))
                    {
                        return "An employee code cannot be both a copy and a hidden copy.";
                    }
                }
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                StoredNotice notice;
                string error;
                if (!TryLoad(context, ticketId, queueId, actorCode, out notice, out error))
                {
                    return error ?? "That notice is not on this ticket.";
                }

                var people = ActivePeople(context, notice.CompanyId);
                Person primary;
                var matches = MatchByName(people, notice.RecipientName, out primary);
                if (matches > 1)
                {
                    return "More than one active employee is named " + notice.RecipientName + ".";
                }

                if (primary == null || string.IsNullOrWhiteSpace(primary.Email))
                {
                    return "No current email address is stored for " + notice.RecipientName + ".";
                }

                for (var i = 0; i < cc.Count; i++)
                {
                    if (string.Equals(cc[i], primary.Code, StringComparison.OrdinalIgnoreCase))
                    {
                        return "The recipient is already the To address.";
                    }
                }

                for (var i = 0; i < bcc.Count; i++)
                {
                    if (string.Equals(bcc[i], primary.Code, StringComparison.OrdinalIgnoreCase))
                    {
                        return "The recipient is already the To address.";
                    }
                }

                var copies = new List<Person>();
                var copyError = AddCopies(people, cc, copies);
                if (copyError != null)
                {
                    return copyError;
                }

                copyError = AddCopies(people, bcc, copies);
                if (copyError != null)
                {
                    return copyError;
                }

                var audience = string.Equals(
                    notice.RecipientName,
                    notice.RequesterName,
                    StringComparison.OrdinalIgnoreCase)
                    ? ItsmNotificationAudience.Requester
                    : ItsmNotificationAudience.Executor;

                if (!ItsmNotification.TryEnqueueStored(
                    context,
                    ticketId,
                    primary.Email,
                    primary.Name,
                    notice.Subject,
                    notice.Body,
                    audience))
                {
                    return "The notice was not queued. This site did not provide a delivery address.";
                }

                for (var i = 0; i < copies.Count; i++)
                {
                    if (!ItsmNotification.TryEnqueueStored(
                        context,
                        ticketId,
                        copies[i].Email,
                        copies[i].Name,
                        notice.Subject,
                        notice.Body,
                        audience))
                    {
                        return "The notice was not queued. This site did not provide a delivery address.";
                    }
                }

                context.TicketAuditLogs.Add(new TicketAuditLog
                {
                    TicketId = ticketId,
                    CompanyId = notice.CompanyId,
                    ActionType = "MailResent",
                    OldValue = queueId.ToString(),
                    NewValue = "Queued",
                    Detail = "Resent notice " + queueId
                        + ". Visible copies: " + cc.Count
                        + ". Hidden copies: " + bcc.Count + ".",
                    ActorCode = actorCode.Trim(),
                    ActionedOn = DateTime.Now
                });
                context.SaveChanges();
                transaction.Commit();
                return null;
            }
        }

        private static string AddCopies(IList<Person> people, IList<string> codes, IList<Person> copies)
        {
            for (var i = 0; i < codes.Count; i++)
            {
                Person found = null;
                for (var p = 0; p < people.Count; p++)
                {
                    if (string.Equals(people[p].Code, codes[i], StringComparison.OrdinalIgnoreCase))
                    {
                        found = people[p];
                        break;
                    }
                }

                if (found == null)
                {
                    return codes[i] + " is not an active employee of this company.";
                }

                if (string.IsNullOrWhiteSpace(found.Email))
                {
                    return codes[i] + " has no email address.";
                }

                copies.Add(found);
            }

            return null;
        }

        private static bool TryLoad(
            ItsmDbContext context,
            int ticketId,
            int queueId,
            string actorCode,
            out StoredNotice notice,
            out string error)
        {
            notice = null;
            error = null;
            if (ticketId <= 0 || queueId <= 0 || string.IsNullOrWhiteSpace(actorCode))
            {
                error = "That notice is not on this ticket.";
                return false;
            }

            var ticket = context.Tickets.AsNoTracking().FirstOrDefault(item => item.Id == ticketId);
            if (ticket == null || !ticket.CompanyId.HasValue || ticket.CompanyId.Value <= 0)
            {
                error = "That notice is not on this ticket.";
                return false;
            }

            var row = context.Database.SqlQuery<StoredNotice>(
                "SELECT Id, RecipientName, Subject, Body "
                + "FROM dbo.NotificationQueue "
                + "WHERE Id = @id AND FormSubmissionId = @ticketId AND SourceModule = 'ITSM'",
                new SqlParameter("@id", queueId),
                new SqlParameter("@ticketId", ticketId)).FirstOrDefault();
            if (row == null || string.IsNullOrWhiteSpace(row.RecipientName))
            {
                error = "That notice is not on this ticket.";
                return false;
            }

            var actorName = context.UserMasters.AsNoTracking()
                .Where(user => user.EmployeeCode == actorCode.Trim())
                .Select(user => user.EmployeeName)
                .FirstOrDefault();
            var addressedToActor = ItsmNotificationMailLogRules.IsAddressedTo(row.RecipientName, actorName);
            var isRequester = TicketActionPolicy.SameCode(actorCode, ticket.RequesterCode);
            if (!ItsmTicketAccess.CanProcessTicket(actorCode, ticket.AssigneeCode)
                && !isRequester
                && !addressedToActor)
            {
                error = "You can resend a notice that was sent to you.";
                return false;
            }

            var requester = context.UserMasters.AsNoTracking()
                .Where(user => user.EmployeeCode == ticket.RequesterCode)
                .Select(user => user.EmployeeName)
                .FirstOrDefault();
            row.CompanyId = ticket.CompanyId.Value;
            row.RequesterName = requester ?? string.Empty;
            row.Subject = row.Subject ?? string.Empty;
            row.Body = row.Body ?? string.Empty;
            row.RecipientName = row.RecipientName.Trim();
            notice = row;
            return true;
        }

        private static List<Person> ActivePeople(ItsmDbContext context, int companyId)
        {
            return context.UserMasters.AsNoTracking()
                .Where(user => user.CompanyId == companyId && user.EmployeeStatus == "Active")
                .Select(user => new { user.EmployeeCode, user.EmployeeName, user.Email })
                .ToList()
                .Select(user => new Person
                {
                    Code = user.EmployeeCode,
                    Name = user.EmployeeName,
                    Email = user.Email
                })
                .ToList();
        }

        private static bool IsEmployeeCode(string code)
        {
            if (code.Length < 2 || code.Length > 20)
            {
                return false;
            }

            for (var i = 0; i < code.Length; i++)
            {
                if (!char.IsLetterOrDigit(code[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private sealed class StoredNotice
        {
            public int Id { get; set; }
            public string RecipientName { get; set; }
            public string Subject { get; set; }
            public string Body { get; set; }
            public int CompanyId { get; set; }
            public string RequesterName { get; set; }
        }
    }
}
