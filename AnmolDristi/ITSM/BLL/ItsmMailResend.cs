using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using AnmolDristi.ITSM.DAL;
using AnmolDristi.ITSM.DAL.Entities;

namespace AnmolDristi.ITSM.BLL
{
    /// <summary>
    /// Queues another copy of a stored ITSM notice's subject and body.
    /// Recipients are chosen fresh (To / CC / BCC); the original log's
    /// addresses are not reused. The shared queue has one recipient per row,
    /// so each address is its own notice. A hidden copy is not named on the
    /// other notices. Tokens may be employee codes or names; the UI confirms
    /// resolved addresses before the final queue.
    /// </summary>
    public static class ItsmMailResend
    {
        public const int MaxCopies = 10;

        public sealed class Person
        {
            public string Code { get; set; }
            public string Name { get; set; }
            public string Email { get; set; }

            public string Line
            {
                get
                {
                    var code = (Code ?? string.Empty).Trim();
                    var name = (Name ?? string.Empty).Trim();
                    var email = (Email ?? string.Empty).Trim();
                    if (name.Length == 0)
                    {
                        name = code;
                    }

                    if (email.Length == 0)
                    {
                        return name + " · " + code + " · no email";
                    }

                    return name + " · " + code + " · " + email;
                }
            }
        }

        public sealed class Preview
        {
            public string Subject { get; set; }
        }

        public sealed class Draft
        {
            public string Subject { get; set; }
            public IList<Person> To { get; set; }
            public IList<Person> Cc { get; set; }
            public IList<Person> Bcc { get; set; }
            public string ToLine { get; set; }
            public string ToCodes { get; set; }
            public string CcCodes { get; set; }
            public string BccCodes { get; set; }
        }

        public static IList<string> ParseTokens(string text, out string error)
        {
            error = null;
            var tokens = new List<string>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return tokens;
            }

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parts = text.Split(new[] { ',', ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < parts.Length; i++)
            {
                var token = parts[i].Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (token.Length > 80)
                {
                    error = "Each employee code or name must be 80 characters or fewer.";
                    return null;
                }

                if (seen.Add(token))
                {
                    tokens.Add(token);
                }
            }

            if (tokens.Count > MaxCopies)
            {
                return FailTokenLimit(out error);
            }

            return tokens;
        }

        /// <summary>
        /// Kept for callers that still enter codes only.
        /// </summary>
        public static IList<string> ParseCodes(string text, out string error)
        {
            var tokens = ParseTokens(text, out error);
            if (tokens == null)
            {
                return null;
            }

            for (var i = 0; i < tokens.Count; i++)
            {
                if (!IsEmployeeCode(tokens[i]))
                {
                    error = "Use employee codes or names separated by commas.";
                    return null;
                }
            }

            return tokens;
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

        public static Preview Describe(
            int ticketId,
            int queueId,
            string actorCode,
            bool hasTicketViewPermission)
        {
            using (var context = new ItsmDbContext())
            {
                StoredNotice notice;
                string error;
                if (!TryLoad(context, ticketId, queueId, actorCode, hasTicketViewPermission, out notice, out error))
                {
                    return null;
                }

                return new Preview
                {
                    Subject = notice.Subject
                };
            }
        }

        /// <summary>
        /// Keyword search of active company employees by code or name.
        /// Used by the resend recipient popup. Empty when the term is short.
        /// </summary>
        public static IList<Person> SearchPeople(int companyId, string keyword, int maxResults = 20)
        {
            var results = new List<Person>();
            if (companyId <= 0 || maxResults <= 0)
            {
                return results;
            }

            var term = (keyword ?? string.Empty).Trim();
            if (term.Length < 2)
            {
                return results;
            }

            if (maxResults > 50)
            {
                maxResults = 50;
            }

            using (var context = new ItsmDbContext())
            {
                var people = ActivePeople(context, companyId);
                for (var i = 0; i < people.Count; i++)
                {
                    var person = people[i];
                    if (person == null)
                    {
                        continue;
                    }

                    var code = (person.Code ?? string.Empty).Trim();
                    var name = (person.Name ?? string.Empty).Trim();
                    if (code.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0
                        && name.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }

                    results.Add(person);
                }
            }

            return results
                .OrderBy(person => person.Code ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ThenBy(person => person.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Take(maxResults)
                .ToList();
        }

        /// <summary>
        /// Resolves To/CC/BCC tokens (codes or names) to current emails for the
        /// confirm step. Returns null and sets draft when successful. Only the
        /// stored subject and body are taken from the original notice.
        /// </summary>
        public static string BuildDraft(
            int ticketId,
            int queueId,
            string actorCode,
            bool hasTicketViewPermission,
            string toText,
            string ccText,
            string bccText,
            out Draft draft)
        {
            draft = null;
            string toError;
            var toTokens = ParseTokens(toText, out toError);
            if (toTokens == null)
            {
                return toError;
            }

            if (toTokens.Count == 0)
            {
                return "Enter at least one To recipient.";
            }

            string ccError;
            var ccTokens = ParseTokens(ccText, out ccError);
            if (ccTokens == null)
            {
                return ccError;
            }

            string bccError;
            var bccTokens = ParseTokens(bccText, out bccError);
            if (bccTokens == null)
            {
                return bccError;
            }

            var overlap = FindTokenOverlap(toTokens, ccTokens, bccTokens);
            if (overlap != null)
            {
                return overlap;
            }

            using (var context = new ItsmDbContext())
            {
                StoredNotice notice;
                string error;
                if (!TryLoad(context, ticketId, queueId, actorCode, hasTicketViewPermission, out notice, out error))
                {
                    return error ?? "That notice is not on this ticket.";
                }

                var people = ActivePeople(context, notice.CompanyId);
                var usedCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var to = new List<Person>();
                var cc = new List<Person>();
                var bcc = new List<Person>();

                var resolveError = ResolveTokens(people, toTokens, usedCodes, to);
                if (resolveError != null)
                {
                    return resolveError;
                }

                resolveError = ResolveTokens(people, ccTokens, usedCodes, cc);
                if (resolveError != null)
                {
                    return resolveError;
                }

                resolveError = ResolveTokens(people, bccTokens, usedCodes, bcc);
                if (resolveError != null)
                {
                    return resolveError;
                }

                draft = new Draft
                {
                    Subject = notice.Subject,
                    To = to,
                    Cc = cc,
                    Bcc = bcc,
                    ToLine = JoinLines(to),
                    ToCodes = JoinCodes(to),
                    CcCodes = JoinCodes(cc),
                    BccCodes = JoinCodes(bcc)
                };
                return null;
            }
        }

        /// <summary>
        /// Queues the stored notice subject and body to the chosen recipients.
        /// After Review, pass the confirmed codes.
        /// Returns null when the rows were written.
        /// </summary>
        public static string Queue(
            int ticketId,
            int queueId,
            string actorCode,
            bool hasTicketViewPermission,
            string toText,
            string ccText,
            string bccText)
        {
            Draft draft;
            var error = BuildDraft(
                ticketId,
                queueId,
                actorCode,
                hasTicketViewPermission,
                toText,
                ccText,
                bccText,
                out draft);
            if (error != null)
            {
                return error;
            }

            using (var context = new ItsmDbContext())
            using (var transaction = context.Database.BeginTransaction())
            {
                StoredNotice notice;
                if (!TryLoad(context, ticketId, queueId, actorCode, hasTicketViewPermission, out notice, out error))
                {
                    return error ?? "That notice is not on this ticket.";
                }

                var audience = AudienceFor(draft.To, notice.RequesterCode);

                for (var i = 0; i < draft.To.Count; i++)
                {
                    if (!ItsmNotification.TryEnqueueStored(
                        context,
                        ticketId,
                        draft.To[i].Email,
                        draft.To[i].Name,
                        notice.Subject,
                        notice.Body,
                        audience))
                    {
                        return "The notice was not queued. This site did not provide a delivery address.";
                    }
                }

                for (var i = 0; i < draft.Cc.Count; i++)
                {
                    if (!ItsmNotification.TryEnqueueStored(
                        context,
                        ticketId,
                        draft.Cc[i].Email,
                        draft.Cc[i].Name,
                        notice.Subject,
                        notice.Body,
                        audience))
                    {
                        return "The notice was not queued. This site did not provide a delivery address.";
                    }
                }

                for (var i = 0; i < draft.Bcc.Count; i++)
                {
                    if (!ItsmNotification.TryEnqueueStored(
                        context,
                        ticketId,
                        draft.Bcc[i].Email,
                        draft.Bcc[i].Name,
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
                        + ". To: " + draft.To.Count
                        + ". Visible copies: " + draft.Cc.Count
                        + ". Hidden copies: " + draft.Bcc.Count + ".",
                    ActorCode = actorCode.Trim(),
                    ActionedOn = DateTime.Now
                });
                context.SaveChanges();
                transaction.Commit();
                return null;
            }
        }

        private static ItsmNotificationAudience AudienceFor(IList<Person> to, string requesterCode)
        {
            if (to == null || string.IsNullOrWhiteSpace(requesterCode))
            {
                return ItsmNotificationAudience.Executor;
            }

            for (var i = 0; i < to.Count; i++)
            {
                if (TicketActionPolicy.SameCode(to[i].Code, requesterCode))
                {
                    return ItsmNotificationAudience.Requester;
                }
            }

            return ItsmNotificationAudience.Executor;
        }

        private static string FindTokenOverlap(
            IList<string> toTokens,
            IList<string> ccTokens,
            IList<string> bccTokens)
        {
            for (var i = 0; i < toTokens.Count; i++)
            {
                for (var j = 0; j < ccTokens.Count; j++)
                {
                    if (string.Equals(toTokens[i], ccTokens[j], StringComparison.OrdinalIgnoreCase))
                    {
                        return "The same person cannot be both To and a copy.";
                    }
                }

                for (var j = 0; j < bccTokens.Count; j++)
                {
                    if (string.Equals(toTokens[i], bccTokens[j], StringComparison.OrdinalIgnoreCase))
                    {
                        return "The same person cannot be both To and a hidden copy.";
                    }
                }
            }

            for (var i = 0; i < ccTokens.Count; i++)
            {
                for (var j = 0; j < bccTokens.Count; j++)
                {
                    if (string.Equals(ccTokens[i], bccTokens[j], StringComparison.OrdinalIgnoreCase))
                    {
                        return "The same person cannot be both a copy and a hidden copy.";
                    }
                }
            }

            return null;
        }

        private static IList<string> FailTokenLimit(out string error)
        {
            error = "Enter at most " + MaxCopies + " people.";
            return null;
        }

        private static string JoinCodes(IList<Person> people)
        {
            if (people == null || people.Count == 0)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            for (var i = 0; i < people.Count; i++)
            {
                parts.Add(people[i].Code);
            }

            return string.Join(", ", parts);
        }

        private static string JoinLines(IList<Person> people)
        {
            if (people == null || people.Count == 0)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            for (var i = 0; i < people.Count; i++)
            {
                parts.Add(people[i].Line);
            }

            return string.Join("; ", parts);
        }

        private static string ResolveTokens(
            IList<Person> people,
            IList<string> tokens,
            HashSet<string> usedCodes,
            IList<Person> destination)
        {
            for (var i = 0; i < tokens.Count; i++)
            {
                Person found;
                var error = ResolveToken(people, tokens[i], out found);
                if (error != null)
                {
                    return error;
                }

                if (string.IsNullOrWhiteSpace(found.Email))
                {
                    return found.Code + " has no email address.";
                }

                if (!usedCodes.Add(found.Code))
                {
                    return found.Code + " is listed more than once.";
                }

                destination.Add(found);
            }

            return null;
        }

        private static string ResolveToken(IList<Person> people, string token, out Person person)
        {
            person = null;
            if (string.IsNullOrWhiteSpace(token))
            {
                return "Enter an employee code or name.";
            }

            var text = token.Trim();
            if (IsEmployeeCode(text))
            {
                for (var p = 0; p < people.Count; p++)
                {
                    if (string.Equals(people[p].Code, text, StringComparison.OrdinalIgnoreCase))
                    {
                        person = people[p];
                        return null;
                    }
                }

                return text + " is not an active employee of this company.";
            }

            Person exact = null;
            var exactCount = 0;
            Person partial = null;
            var partialCount = 0;
            for (var p = 0; p < people.Count; p++)
            {
                var candidate = people[p];
                if (candidate == null || string.IsNullOrWhiteSpace(candidate.Name))
                {
                    continue;
                }

                var name = candidate.Name.Trim();
                if (string.Equals(name, text, StringComparison.OrdinalIgnoreCase))
                {
                    exactCount++;
                    exact = candidate;
                    continue;
                }

                if (name.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    partialCount++;
                    partial = candidate;
                }
            }

            if (exactCount == 1)
            {
                person = exact;
                return null;
            }

            if (exactCount > 1)
            {
                return "More than one active employee is named \"" + text + "\". Use an employee code.";
            }

            if (partialCount == 1)
            {
                person = partial;
                return null;
            }

            if (partialCount > 1)
            {
                return "More than one active employee matches \"" + text + "\". Use an employee code.";
            }

            return "No active employee matches \"" + text + "\".";
        }

        private static bool TryLoad(
            ItsmDbContext context,
            int ticketId,
            int queueId,
            string actorCode,
            bool hasTicketViewPermission,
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
                && !addressedToActor
                && !hasTicketViewPermission)
            {
                error = "You can resend a notice that was sent to you.";
                return false;
            }

            row.CompanyId = ticket.CompanyId.Value;
            row.RequesterCode = ticket.RequesterCode ?? string.Empty;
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
            public string RequesterCode { get; set; }
        }
    }
}
