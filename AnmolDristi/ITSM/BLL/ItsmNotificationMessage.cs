// ========================================================================
// When: 2026-12-15
// What: One HTML notice laid out like the share sheet: navy header, fact
//       cards including Impact and Urgency, two turnaround clocks, then the request, resolution,
//       approvals, public comments, audit table, and files.
// Why:  The mail queue stores only the message. The same sections the
//       sheet draws have to live in the body, from the ticket as it stood
//       when the notice was queued. Styles are inline.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace AnmolDristi.ITSM.BLL
{
    public sealed class ItsmNoticeFacts
    {
        public string TicketNumber { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string RequestTypeCode { get; set; }
        public string RequestTypeName { get; set; }
        public string StatusName { get; set; }
        public string PriorityName { get; set; }
        public string ImpactName { get; set; }
        public string UrgencyName { get; set; }
        public string RequesterName { get; set; }
        public string RequesterCode { get; set; }
        public string AssigneeName { get; set; }
        public string AssigneeCode { get; set; }
        public string CategoryPath { get; set; }
        public string BranchName { get; set; }
        public string QueueName { get; set; }
        public string CompanyName { get; set; }
        public string ResolutionText { get; set; }
        public DateTime? CreatedOn { get; set; }
        public DateTime? ResolvedOn { get; set; }
        public DateTime? ClosedOn { get; set; }
        public IList<ItsmNoticeClock> Clocks { get; set; }
        public IList<ItsmNoticeApproval> Approvals { get; set; }
        public IList<ItsmNoticeComment> Comments { get; set; }
        public IList<ItsmNoticeAudit> Audit { get; set; }
        public int EarlierAuditCount { get; set; }
        public IList<ItsmNoticeFile> Files { get; set; }
    }

    public sealed class ItsmNoticeClock
    {
        public string MetricCode { get; set; }
        public DateTime ClockStart { get; set; }
        public DateTime TargetDue { get; set; }
        public DateTime? WarningDue { get; set; }
        public DateTime? PausedAt { get; set; }
        public DateTime? StoppedAt { get; set; }
        public string BreachState { get; set; }
    }

    public sealed class ItsmNoticeApproval
    {
        public string Level { get; set; }
        public string ApproverName { get; set; }
        public string ApproverCode { get; set; }
        public string Status { get; set; }
        public string Comments { get; set; }
        public DateTime? ActionedOn { get; set; }
    }

    public sealed class ItsmNoticeComment
    {
        public string Text { get; set; }
        public string AuthorName { get; set; }
        public string AuthorCode { get; set; }
        public DateTime CreatedOn { get; set; }
    }

    public sealed class ItsmNoticeAudit
    {
        public string ActionType { get; set; }
        public string OldValue { get; set; }
        public string NewValue { get; set; }
        public string Detail { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public DateTime ActionedOn { get; set; }
    }

    public sealed class ItsmNoticeFile
    {
        public string FileName { get; set; }
        public string Purpose { get; set; }
        public string UploadedBy { get; set; }
        public DateTime UploadedOn { get; set; }
    }

    public static class ItsmNotificationMessage
    {
        private const string Font = "Segoe UI,Arial,sans-serif";

        public static string Compose(
            ItsmNoticeFacts facts,
            string lead,
            string note,
            string ticketUrl,
            DateTime? resolutionDue,
            DateTime? clockStart = null)
        {
            var body = new StringBuilder();
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#e8eef5;margin:0;padding:0;\">");
            body.Append("<tr><td align=\"center\" style=\"padding:16px 8px;\">");
            body.Append("<table role=\"presentation\" width=\"720\" cellpadding=\"0\" cellspacing=\"0\" style=\"width:720px;max-width:720px;background-color:#e8eef5;\">");
            AppendHeader(body, facts);
            body.Append("<tr><td style=\"background-color:#e4b15a;height:6px;line-height:6px;font-size:0;\">&nbsp;</td></tr>");
            AppendLead(body, lead);
            AppendFacts(body, facts);
            AppendClocks(body, facts, resolutionDue, clockStart);
            AppendProse(body, "Description", facts == null ? null : facts.Description, 700);
            AppendProse(body, "Resolution note", facts == null ? null : facts.ResolutionText, 400);
            AppendProse(body, "Note", note, 400);
            AppendApprovals(body, facts);
            AppendComments(body, facts);
            AppendAudit(body, facts);
            AppendFiles(body, facts);
            AppendLink(body, ticketUrl);
            body.Append("<tr><td style=\"padding:12px 18px 4px;font-family:").Append(Font).Append(";font-size:12px;line-height:1.4;color:#64748b;\">");
            body.Append("This card is the ticket as it stood when the notice was sent. Internal notes and mail addresses are not on it.");
            body.Append("</td></tr>");
            body.Append("<tr><td style=\"padding:8px 18px 16px;font-family:").Append(Font).Append(";font-size:12px;line-height:1.4;color:#64748b;\">");
            body.Append("This message was sent by ITSM. Do not reply to it. Use the button above to read or update the ticket.");
            body.Append("</td></tr>");
            body.Append("</table></td></tr></table>");
            return body.ToString();
        }

        public static string SubjectWithTitle(string subject, string title)
        {
            var head = (subject ?? string.Empty).Trim();
            var clean = (title ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (clean.Length == 0)
            {
                return head;
            }

            if (clean.Length > 80)
            {
                clean = clean.Substring(0, 77) + "...";
            }

            return head.Length == 0 ? clean : head + " — " + clean;
        }

        private static void AppendHeader(StringBuilder body, ItsmNoticeFacts facts)
        {
            var number = Shown(facts == null ? null : facts.TicketNumber, "Ticket");
            var title = Shown(facts == null ? null : facts.Title, "Untitled");
            body.Append("<tr><td style=\"background-color:#0e2744;padding:18px 22px 16px;font-family:").Append(Font).Append(";\">");
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr>");
            body.Append("<td style=\"color:#ffffff;font-size:22px;font-weight:bold;font-family:").Append(Font).Append(";\">").Append(Encode(number)).Append("</td>");
            if (facts != null && facts.CreatedOn.HasValue)
            {
                body.Append("<td align=\"right\" style=\"color:#ffffff;font-size:12px;font-family:").Append(Font).Append(";\">Opened ").Append(Encode(When(facts.CreatedOn))).Append("</td>");
            }

            body.Append("</tr></table>");
            body.Append("<p style=\"margin:10px 0 0;\">");
            AppendPill(body, Shown(facts == null ? null : facts.StatusName, "Status"), StatusColor(facts == null ? null : facts.StatusName), "#ffffff");
            body.Append("&nbsp;");
            AppendPill(body, Shown(facts == null ? null : facts.PriorityName, "Priority"), PriorityColor(facts == null ? null : facts.PriorityName), "#ffffff");
            body.Append("&nbsp;");
            AppendPill(body, "Impact " + Shown(facts == null ? null : facts.ImpactName, "—"), LevelBack(facts == null ? null : facts.ImpactName), LevelInk(facts == null ? null : facts.ImpactName));
            body.Append("&nbsp;");
            AppendPill(body, "Urgency " + Shown(facts == null ? null : facts.UrgencyName, "—"), LevelBack(facts == null ? null : facts.UrgencyName), LevelInk(facts == null ? null : facts.UrgencyName));
            body.Append("&nbsp;");
            AppendPill(body, Shown(facts == null ? null : facts.RequestTypeName, "Request"), "#e2e8f0", "#0f172a");
            body.Append("</p>");
            body.Append("<p style=\"margin:12px 0 0;color:#ffffff;font-size:16px;line-height:1.35;\">").Append(Encode(title)).Append("</p>");
            body.Append("</td></tr>");
        }

        private static void AppendLead(StringBuilder body, string lead)
        {
            body.Append("<tr><td style=\"padding:14px 18px 4px;font-family:").Append(Font).Append(";font-size:15px;line-height:1.45;color:#0f172a;\">");
            body.Append(Encode(string.IsNullOrWhiteSpace(lead) ? "A ticket was updated." : lead.Trim()));
            body.Append("</td></tr>");
        }

        private static void AppendFacts(StringBuilder body, ItsmNoticeFacts facts)
        {
            var cards = new[]
            {
                new[] { "Requester", Person(facts == null ? null : facts.RequesterName, facts == null ? null : facts.RequesterCode) },
                new[] { "Assignee", facts != null && string.IsNullOrWhiteSpace(facts.AssigneeCode)
                    ? MasterDataApprovalRules.AssigneeDisplay(facts.RequestTypeCode, facts.AssigneeCode, facts.AssigneeName)
                    : Person(facts == null ? null : facts.AssigneeName, facts == null ? null : facts.AssigneeCode) },
                new[] { "Category", Shown(facts == null ? null : facts.CategoryPath, "—") },
                new[] { "Impact", Shown(facts == null ? null : facts.ImpactName, "—") },
                new[] { "Urgency", Shown(facts == null ? null : facts.UrgencyName, "—") },
                new[] { "Opened", When(facts == null ? null : facts.CreatedOn) },
                new[] { "Resolved", When(facts == null ? null : facts.ResolvedOn) },
                new[] { "Closed", When(facts == null ? null : facts.ClosedOn) },
                new[] { "Branch", Shown(facts == null ? null : facts.BranchName, Shown(facts == null ? null : facts.CompanyName, "—")) }
            };

            body.Append("<tr><td style=\"padding:8px 12px 0;\"><table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\">");
            for (var i = 0; i < cards.Length; i += 4)
            {
                body.Append("<tr>");
                for (var col = 0; col < 4 && i + col < cards.Length; col++)
                {
                    var card = cards[i + col];
                    body.Append("<td width=\"25%\" valign=\"top\" style=\"padding:6px;\">");
                    body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#ffffff;border:1px solid #e2e8f0;\"><tr><td style=\"padding:10px 12px;font-family:").Append(Font).Append(";\">");
                    body.Append("<p style=\"margin:0;color:#64748b;font-size:10px;font-weight:bold;letter-spacing:0.04em;\">").Append(Encode(card[0].ToUpperInvariant())).Append("</p>");
                    body.Append("<p style=\"margin:4px 0 0;color:#0f172a;font-size:13px;line-height:1.35;\">").Append(Encode(card[1])).Append("</p>");
                    body.Append("</td></tr></table></td>");
                }

                body.Append("</tr>");
            }

            body.Append("</table></td></tr>");
        }

        private static void AppendClocks(
            StringBuilder body,
            ItsmNoticeFacts facts,
            DateTime? resolutionDue,
            DateTime? clockStart)
        {
            var response = FindClock(facts, "Response");
            var resolution = FindClock(facts, "Resolution");
            var now = DateTime.Now;
            var agentWork = MasterDataApprovalRules.AgentAssignmentExpected(facts == null ? null : facts.RequestTypeCode);
            body.Append("<tr><td style=\"padding:10px 18px 0;\">");
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#ffffff;border:1px solid #e2e8f0;\"><tr><td style=\"padding:16px 16px 12px;font-family:").Append(Font).Append(";\">");
            body.Append("<p style=\"margin:0;font-size:16px;font-weight:bold;color:#0f172a;\">Turnaround</p>");
            body.Append("<p style=\"margin:4px 0 12px;font-size:12px;color:#64748b;\">Business hours, Monday to Friday. Closure is assigned to closed. Resolution is in progress to resolved. The dial numbers are the window, and the highlighted figure is the hours already used.</p>");
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\"><tr>");
            AppendOneClock(
                body,
                "Closure",
                agentWork ? "Assigned to Closed" : "Approval route to Closed",
                Face(response),
                response,
                "Assigned",
                "Closed",
                facts == null ? null : facts.ClosedOn,
                null,
                null,
                TatMilestoneRail.Closure(
                    null,
                    facts == null ? null : facts.ClosedOn,
                    response == null ? null : response.WarningDue,
                    response == null ? null : (DateTime?)response.TargetDue,
                    response != null,
                    response != null && response.StoppedAt.HasValue,
                    response != null && string.Equals(response.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                    now,
                    agentWork));
            AppendOneClock(
                body,
                "Resolution",
                agentWork ? "In Progress to Resolved" : "Approval route to Resolved",
                Face(resolution),
                resolution,
                "In Progress",
                "Resolved",
                facts == null ? null : facts.ResolvedOn,
                resolution == null ? resolutionDue : null,
                resolution == null ? clockStart : null,
                TatMilestoneRail.Resolution(
                    null,
                    facts == null ? null : facts.ResolvedOn,
                    resolution == null ? null : resolution.WarningDue,
                    resolution == null ? null : (DateTime?)resolution.TargetDue,
                    resolution != null,
                    resolution != null && resolution.StoppedAt.HasValue,
                    resolution != null && string.Equals(resolution.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                    now,
                    agentWork));
            body.Append("</tr></table>");
            AppendJourney(body, facts);
            body.Append("</td></tr></table></td></tr>");
        }

        private static void AppendOneClock(
            StringBuilder body,
            string title,
            string subtitle,
            TatClockFace face,
            ItsmNoticeClock clock,
            string startLabel,
            string endLabel,
            DateTime? ended,
            DateTime? fallbackDue,
            DateTime? fallbackStart,
            IList<TatMilestoneMark> marks)
        {
            var ink = FaceHex(face.State);
            var ring = face.ShowHand && face.ConsumedFraction >= 0.99 ? ink : "#e2e8f0";
            var figure = face.Figure ?? "—";
            var unit = string.IsNullOrWhiteSpace(face.Unit) ? FaceWords(face.State) : face.Unit;
            if (figure == "—" && clock != null && !clock.StoppedAt.HasValue && !clock.PausedAt.HasValue)
            {
                figure = clock.TargetDue.ToString("dd-MMM", CultureInfo.InvariantCulture);
                unit = "due";
            }

            body.Append("<td width=\"50%\" valign=\"top\" style=\"padding:6px;\">");
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#f8fafc;border:1px solid #e2e8f0;\"><tr><td style=\"padding:12px;font-family:").Append(Font).Append(";\">");
            body.Append("<p style=\"margin:0;font-size:16px;font-weight:bold;color:#0f172a;\">").Append(Encode(title)).Append("</p>");
            body.Append("<p style=\"margin:2px 0 10px;font-size:12px;color:#64748b;\">").Append(Encode(subtitle)).Append("</p>");
            body.Append("<table role=\"presentation\" align=\"center\" cellpadding=\"0\" cellspacing=\"0\"><tr>");
            body.Append("<td align=\"center\" valign=\"middle\" width=\"108\" height=\"108\" style=\"width:108px;height:108px;border:10px solid ").Append(ring).Append(";border-radius:54px;color:").Append(ink).Append(";font-family:").Append(Font).Append(";font-size:18px;font-weight:bold;line-height:1.15;text-align:center;\">");
            body.Append(Encode(figure)).Append("<br/><span style=\"font-size:10px;font-weight:bold;letter-spacing:0.04em;\">").Append(Encode(unit.ToUpperInvariant())).Append("</span>");
            body.Append("</td></tr></table>");
            AppendScale(body, face, ink);
            var windowLine = clock == null ? "No window" : "Clock " + When(clock.ClockStart);
            var dueLine = clock != null
                ? "Due " + When(clock.TargetDue)
                : (fallbackDue.HasValue ? "Due " + When(fallbackDue) : "Due —");
            var startLine = fallbackStart.HasValue && clock == null
                ? "Clock " + When(fallbackStart)
                : startLabel + " —";
            var lines = new[]
            {
                windowLine,
                dueLine,
                startLine,
                endLabel + " " + When(ended)
            };
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"margin-top:10px;\">");
            for (var i = 0; i < lines.Length; i += 2)
            {
                body.Append("<tr>");
                body.Append("<td width=\"50%\" style=\"padding:3px 4px 3px 0;font-size:12px;color:#334155;font-family:").Append(Font).Append(";\">").Append(Encode(lines[i])).Append("</td>");
                body.Append("<td width=\"50%\" style=\"padding:3px 0 3px 4px;font-size:12px;color:#334155;font-family:").Append(Font).Append(";\">").Append(Encode(lines[i + 1])).Append("</td>");
                body.Append("</tr>");
            }

            body.Append("</table>");
            body.Append("<p style=\"margin:8px 0 0;\">");
            foreach (var mark in marks ?? new List<TatMilestoneMark>())
            {
                AppendChip(body, mark.Label, MarkHex(mark.State));
            }

            body.Append("</p></td></tr></table></td>");
        }

        private static void AppendJourney(StringBuilder body, ItsmNoticeFacts facts)
        {
            if (facts == null || !facts.CreatedOn.HasValue)
            {
                return;
            }

            var journey = TatMilestoneRail.Journey(
                facts.CreatedOn.Value,
                facts.StatusName,
                (facts.Audit ?? new List<ItsmNoticeAudit>()).Select(row => new TatMilestoneAudit
                {
                    ActionType = row.ActionType,
                    OldValue = row.OldValue,
                    NewValue = row.NewValue,
                    ActionedOn = row.ActionedOn
                }));
            var shown = journey.Take(8).ToList();
            if (shown.Count == 0)
            {
                return;
            }

            body.Append("<p style=\"margin:12px 0 0;\">");
            foreach (var mark in shown)
            {
                var text = string.IsNullOrWhiteSpace(mark.WhenText) ? mark.Label : mark.Label + "  " + mark.WhenText;
                AppendChip(body, text, MarkHex(mark.State));
            }

            body.Append("</p>");
        }

        private static void AppendProse(StringBuilder body, string heading, string text, int max)
        {
            var value = (text ?? string.Empty).Trim();
            if (value.Length == 0)
            {
                return;
            }

            if (value.Length > max)
            {
                value = value.Substring(0, max - 3) + "...";
            }

            OpenPanel(body, heading, null);
            body.Append("<p style=\"margin:0;color:#1e293b;font-size:14px;line-height:1.45;\">");
            body.Append(Encode(value).Replace("\r\n", "\n").Replace("\n", "<br/>"));
            body.Append("</p>");
            ClosePanel(body);
        }

        private static void AppendApprovals(StringBuilder body, ItsmNoticeFacts facts)
        {
            var rows = facts == null || facts.Approvals == null ? new List<ItsmNoticeApproval>() : facts.Approvals.Where(row => row != null).ToList();
            OpenPanel(body, "Approvals", null);
            if (rows.Count == 0)
            {
                body.Append("<p style=\"margin:0;color:#64748b;font-size:14px;\">No approval rows</p>");
            }
            else
            {
                foreach (var approval in rows)
                {
                    var color = string.Equals(approval.Status, "Approved", StringComparison.OrdinalIgnoreCase) ? "#15803d" : "#b45309";
                    body.Append("<p style=\"margin:0 0 4px;color:#0f172a;font-size:14px;\"><span style=\"color:").Append(color).Append(";\">&#9679;</span> ");
                    body.Append(Encode(Shown(approval.Level, "Approval")));
                    body.Append(" &middot; ").Append(Encode(Person(approval.ApproverName, approval.ApproverCode)));
                    body.Append(" &middot; ").Append(Encode(Shown(approval.Status, "—")));
                    body.Append(" &middot; ").Append(Encode(When(approval.ActionedOn)));
                    body.Append("</p>");
                    if (!string.IsNullOrWhiteSpace(approval.Comments))
                    {
                        body.Append("<p style=\"margin:0 0 10px;padding-left:16px;color:#334155;font-size:12px;\">").Append(Encode(Trim(approval.Comments, 200))).Append("</p>");
                    }
                }
            }

            ClosePanel(body);
        }

        private static void AppendComments(StringBuilder body, ItsmNoticeFacts facts)
        {
            var rows = new List<ItsmNoticeComment>();
            if (facts != null && facts.Comments != null)
            {
                foreach (var comment in facts.Comments)
                {
                    if (comment != null)
                    {
                        rows.Add(comment);
                    }
                }
            }

            var shown = Math.Min(rows.Count, 8);
            OpenPanel(body, "Public comments", null);
            if (shown == 0)
            {
                body.Append("<p style=\"margin:0;color:#64748b;font-size:14px;\">No public comments</p>");
            }
            else
            {
                for (var i = 0; i < shown; i++)
                {
                    var comment = rows[i];
                    body.Append("<p style=\"margin:0;color:#0e7490;font-size:12px;font-weight:bold;\">");
                    body.Append(Encode(When(comment.CreatedOn))).Append(" &middot; ").Append(Encode(Person(comment.AuthorName, comment.AuthorCode)));
                    body.Append("</p>");
                    body.Append("<p style=\"margin:2px 0 10px;color:#1e293b;font-size:14px;\">").Append(Encode(Trim(Shown(comment.Text, "(empty)"), 240))).Append("</p>");
                }
            }

            ClosePanel(body);
        }

        private static void AppendAudit(StringBuilder body, ItsmNoticeFacts facts)
        {
            var steps = BuildAudit(facts == null ? null : facts.Audit);
            var hidden = facts == null ? 0 : facts.EarlierAuditCount;
            OpenPanel(body, "Audit trail", "Newest first. The gap is the time since the row below.");
            if (hidden > 0)
            {
                body.Append("<p style=\"margin:0 0 8px;color:#64748b;font-size:12px;\">").Append(hidden.ToString(CultureInfo.InvariantCulture)).Append(" earlier steps stay on the ticket.</p>");
            }

            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-collapse:collapse;\">");
            body.Append("<tr style=\"background-color:#f1f5f9;\">");
            foreach (var header in new[] { "When", "Gap", "Action", "Actor", "From", "To", "Detail" })
            {
                body.Append("<th align=\"left\" style=\"padding:6px 4px;color:#64748b;font-size:10px;font-weight:bold;font-family:").Append(Font).Append(";\">").Append(Encode(header.ToUpperInvariant())).Append("</th>");
            }

            body.Append("</tr>");
            if (steps.Count == 0)
            {
                body.Append("<tr><td colspan=\"7\" style=\"padding:8px 4px;color:#64748b;font-size:13px;font-family:").Append(Font).Append(";\">No audit rows</td></tr>");
            }
            else
            {
                for (var i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    var band = i % 2 == 1 ? "background-color:#f8fafc;" : string.Empty;
                    var cells = new[] { step.When, step.Gap, step.Action, step.Actor, step.From, step.To, step.Detail };
                    body.Append("<tr>");
                    for (var c = 0; c < cells.Length; c++)
                    {
                        var color = "#0f172a";
                        if (c == 2)
                        {
                            color = step.Color;
                        }
                        else if (c == 1 && step.LongGap)
                        {
                            color = "#b45309";
                        }

                        var text = c == 1 && cells[c].Length == 0 ? string.Empty : Shown(cells[c], "—");
                        body.Append("<td valign=\"top\" style=\"padding:6px 4px;border-top:1px solid #e2e8f0;").Append(band).Append("color:").Append(color).Append(";font-size:11px;font-family:").Append(Font).Append(";\">").Append(Encode(text)).Append("</td>");
                    }

                    body.Append("</tr>");
                }
            }

            body.Append("</table>");
            ClosePanel(body);
        }

        private static void AppendFiles(StringBuilder body, ItsmNoticeFacts facts)
        {
            var rows = facts == null || facts.Files == null ? new List<ItsmNoticeFile>() : facts.Files.Where(file => file != null).Take(6).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            OpenPanel(body, "Files", null);
            foreach (var file in rows)
            {
                var line = Shown(file.FileName, "File")
                    + "   " + Shown(file.Purpose, string.Empty)
                    + "   " + When(file.UploadedOn)
                    + "   " + Shown(file.UploadedBy, string.Empty);
                body.Append("<p style=\"margin:0 0 4px;color:#1e293b;font-size:12px;\">").Append(Encode(line.Trim())).Append("</p>");
            }

            ClosePanel(body);
        }

        private static void AppendScale(StringBuilder body, TatClockFace face, string ink)
        {
            if (face == null || !face.HasScale)
            {
                return;
            }

            var hot = face.HotMajor(4);
            body.Append("<p style=\"margin:8px 0 0;text-align:center;font-size:12px;line-height:1.6;color:#64748b;font-family:").Append(Font).Append(";\">");
            for (var i = 0; i < 4; i++)
            {
                if (i > 0)
                {
                    body.Append(" &middot; ");
                }

                if (i == hot)
                {
                    body.Append("<span style=\"color:").Append(ink).Append(";font-size:15px;font-weight:bold;\">")
                        .Append(Encode(face.MarkText(i, 4)))
                        .Append("</span>");
                }
                else
                {
                    body.Append(Encode(face.MarkText(i, 4)));
                }
            }

            body.Append("<br/><span style=\"display:inline-block;margin-top:4px;padding:3px 10px;border-radius:12px;background-color:")
                .Append(ink)
                .Append(";color:#ffffff;font-size:13px;font-weight:bold;\">")
                .Append(Encode(face.TraversedText))
                .Append(" used</span></p>");
        }

        private static void AppendLink(StringBuilder body, string ticketUrl)
        {
            if (string.IsNullOrWhiteSpace(ticketUrl))
            {
                return;
            }

            body.Append("<tr><td style=\"padding:14px 18px 0;\">");
            body.Append("<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\"><tr>");
            body.Append("<td style=\"background-color:#0e7490;border-radius:4px;\">");
            body.Append("<a href=\"").Append(Encode(ticketUrl.Trim())).Append("\" style=\"display:inline-block;padding:10px 16px;color:#ffffff;font-family:").Append(Font).Append(";font-size:14px;font-weight:bold;text-decoration:none;\">Open the ticket</a>");
            body.Append("</td></tr></table></td></tr>");
        }

        private static void OpenPanel(StringBuilder body, string title, string aside)
        {
            body.Append("<tr><td style=\"padding:10px 18px 0;\">");
            body.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background-color:#ffffff;border:1px solid #e2e8f0;\"><tr><td style=\"padding:14px 16px;font-family:").Append(Font).Append(";\">");
            body.Append("<p style=\"margin:0 0 10px;font-size:16px;font-weight:bold;color:#0f172a;\">").Append(Encode(title));
            if (!string.IsNullOrWhiteSpace(aside))
            {
                body.Append("<span style=\"font-size:12px;font-weight:normal;color:#64748b;\"> &nbsp; ").Append(Encode(aside)).Append("</span>");
            }

            body.Append("</p>");
        }

        private static void ClosePanel(StringBuilder body)
        {
            body.Append("</td></tr></table></td></tr>");
        }

        private static void AppendPill(StringBuilder body, string text, string background, string color)
        {
            body.Append("<span style=\"display:inline-block;padding:4px 10px;background-color:");
            body.Append(background);
            body.Append(";color:").Append(color);
            body.Append(";font-family:").Append(Font);
            body.Append(";font-size:12px;font-weight:bold;\">");
            body.Append(Encode(text));
            body.Append("</span>");
        }

        private static void AppendChip(StringBuilder body, string text, string color)
        {
            body.Append("<span style=\"display:inline-block;margin:0 6px 6px 0;padding:3px 8px;background-color:#ffffff;border:1px solid #e2e8f0;font-family:").Append(Font).Append(";font-size:11px;color:#334155;\">");
            body.Append("<span style=\"color:").Append(color).Append(";\">&#9679;</span> ").Append(Encode(text));
            body.Append("</span>");
        }

        private static List<AuditStep> BuildAudit(IList<ItsmNoticeAudit> history)
        {
            var source = new List<ItsmNoticeAudit>();
            if (history != null)
            {
                foreach (var row in history)
                {
                    if (row != null && !IsInternalAudit(row))
                    {
                        source.Add(row);
                    }
                }
            }

            const int limit = 16;
            if (source.Count > limit)
            {
                source = source.Take(limit).ToList();
            }

            var steps = new List<AuditStep>();
            for (var i = 0; i < source.Count; i++)
            {
                var row = source[i];
                var from = Shown(row.OldValue, string.Empty);
                var to = Shown(row.NewValue, string.Empty);
                var detail = Shown(row.Detail, string.Empty);
                if (detail.StartsWith("[Internal]", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(detail, from, StringComparison.Ordinal)
                    || string.Equals(detail, to, StringComparison.Ordinal))
                {
                    detail = string.Empty;
                }

                var gap = string.Empty;
                var longGap = false;
                if (i + 1 < source.Count)
                {
                    gap = AuditTrailDisplay.GapLabel(row.ActionedOn, source[i + 1].ActionedOn);
                    longGap = gap.IndexOf("hour", StringComparison.OrdinalIgnoreCase) >= 0
                        || gap.IndexOf(" h", StringComparison.OrdinalIgnoreCase) >= 0;
                }

                steps.Add(new AuditStep
                {
                    Action = AuditAction(row.ActionType),
                    When = When(row.ActionedOn),
                    Actor = Person(row.ActorName, row.ActorCode),
                    From = from,
                    To = to,
                    Detail = detail,
                    Gap = gap,
                    LongGap = longGap,
                    Color = AuditHex(row.ActionType, row.NewValue)
                });
            }

            return steps;
        }

        private static ItsmNoticeClock FindClock(ItsmNoticeFacts facts, string metric)
        {
            if (facts == null || facts.Clocks == null)
            {
                return null;
            }

            foreach (var clock in facts.Clocks)
            {
                if (clock != null && string.Equals(clock.MetricCode, metric, StringComparison.OrdinalIgnoreCase))
                {
                    return clock;
                }
            }

            return null;
        }

        private static TatClockFace Face(ItsmNoticeClock clock)
        {
            if (clock == null)
            {
                return TatClockFace.NotStarted();
            }

            if (clock.StoppedAt.HasValue)
            {
                return TatClockFace.Stopped(clock.BreachState);
            }

            if (clock.PausedAt.HasValue)
            {
                return TatClockFace.Paused();
            }

            var remaining = string.Equals(clock.BreachState, "Breached", StringComparison.OrdinalIgnoreCase)
                ? (double?)0
                : null;
            return TatClockFace.Running(clock.BreachState, remaining, null);
        }

        private static bool IsInternalAudit(ItsmNoticeAudit row)
        {
            return row != null
                && string.Equals(row.ActionType, "Comment", StringComparison.OrdinalIgnoreCase)
                && Shown(row.Detail, string.Empty).StartsWith("[Internal]", StringComparison.OrdinalIgnoreCase);
        }

        private static string AuditAction(string actionType)
        {
            if (string.Equals(actionType, "Created", StringComparison.OrdinalIgnoreCase))
            {
                return "Opened";
            }

            if (string.Equals(actionType, "StatusChange", StringComparison.OrdinalIgnoreCase))
            {
                return "Status";
            }

            if (string.Equals(actionType, "Reassignment", StringComparison.OrdinalIgnoreCase))
            {
                return "Assigned";
            }

            if (string.Equals(actionType, "Approval", StringComparison.OrdinalIgnoreCase))
            {
                return "Approval";
            }

            if (string.Equals(actionType, "Rejection", StringComparison.OrdinalIgnoreCase))
            {
                return "Rejected";
            }

            if (string.Equals(actionType, "Comment", StringComparison.OrdinalIgnoreCase))
            {
                return "Comment";
            }

            if (string.Equals(actionType, "PriorityOverride", StringComparison.OrdinalIgnoreCase))
            {
                return "Priority";
            }

            if (string.Equals(actionType, "Resolution", StringComparison.OrdinalIgnoreCase))
            {
                return "Resolution";
            }

            if (string.Equals(actionType, "ResolutionAttachment", StringComparison.OrdinalIgnoreCase))
            {
                return "File";
            }

            if (string.Equals(actionType, "AutoClose", StringComparison.OrdinalIgnoreCase))
            {
                return "Auto-closed";
            }

            if (string.Equals(actionType, "SlaNoPolicy", StringComparison.OrdinalIgnoreCase))
            {
                return "No SLA";
            }

            if (string.Equals(actionType, TicketUpdateService.ServiceBranchChangeAction, StringComparison.OrdinalIgnoreCase))
            {
                return "Service branch";
            }

            if (string.Equals(actionType, WorkflowRetriggerRules.RestartAuditAction, StringComparison.OrdinalIgnoreCase))
            {
                return "Workflow restarted";
            }

            if (string.Equals(actionType, WorkflowRetriggerRules.RerouteAuditAction, StringComparison.OrdinalIgnoreCase))
            {
                return "Approver changed";
            }

            return Shown(actionType, "Step");
        }

        private static string AuditHex(string actionType, string newValue)
        {
            var next = newValue ?? string.Empty;
            if (string.Equals(actionType, "Rejection", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Rejected", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "#b91c1c";
            }

            if (string.Equals(actionType, "Approval", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Closed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Resolved", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                return "#15803d";
            }

            if (string.Equals(next, "Pending Approval", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "On Hold", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Approved (partial)", StringComparison.OrdinalIgnoreCase))
            {
                return "#b45309";
            }

            if (string.Equals(actionType, "Created", StringComparison.OrdinalIgnoreCase)
                || string.Equals(actionType, "StatusChange", StringComparison.OrdinalIgnoreCase)
                || string.Equals(actionType, "Reassignment", StringComparison.OrdinalIgnoreCase))
            {
                return "#0e7490";
            }

            return "#475569";
        }

        private static string StatusColor(string status)
        {
            if (string.Equals(status, "Closed", StringComparison.OrdinalIgnoreCase))
            {
                return "#15803d";
            }

            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "In Progress", StringComparison.OrdinalIgnoreCase))
            {
                return "#0e7490";
            }

            if (string.Equals(status, "Pending Approval", StringComparison.OrdinalIgnoreCase))
            {
                return "#b45309";
            }

            if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "#b91c1c";
            }

            return "#334155";
        }

        private static string PriorityColor(string priority)
        {
            var text = priority ?? string.Empty;
            if (text.StartsWith("P1", StringComparison.OrdinalIgnoreCase))
            {
                return "#b91c1c";
            }

            if (text.StartsWith("P2", StringComparison.OrdinalIgnoreCase))
            {
                return "#c2410c";
            }

            if (text.StartsWith("P3", StringComparison.OrdinalIgnoreCase))
            {
                return "#1d4ed8";
            }

            return "#475569";
        }

        private static string FaceHex(string state)
        {
            if (state == "breached")
            {
                return "#b91c1c";
            }

            if (state == "at-risk")
            {
                return "#b45309";
            }

            if (state == "done")
            {
                return "#15803d";
            }

            if (state == "paused" || state == "not-started")
            {
                return "#64748b";
            }

            return "#0e7490";
        }

        private static string FaceWords(string state)
        {
            if (state == "breached")
            {
                return "BREACHED";
            }

            if (state == "at-risk")
            {
                return "AT RISK";
            }

            if (state == "done")
            {
                return "ON TIME";
            }

            if (state == "paused")
            {
                return "PAUSED";
            }

            if (state == "not-started")
            {
                return "NOT STARTED";
            }

            return "ON TRACK";
        }

        private static string MarkHex(string state)
        {
            if (state == "missed" || state == "alert")
            {
                return "#b91c1c";
            }

            if (state == "current" || state == "held")
            {
                return "#b45309";
            }

            if (state == "reached")
            {
                return "#15803d";
            }

            return "#94a3b8";
        }

        private static bool IsHigh(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            return value.IndexOf("high", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("critical", StringComparison.OrdinalIgnoreCase) >= 0
                || value.IndexOf("halted", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string LevelBack(string value)
        {
            if (IsHigh(value))
            {
                return "#b91c1c";
            }

            if (!string.IsNullOrWhiteSpace(value)
                && value.IndexOf("medium", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "#b45309";
            }

            return "#e2e8f0";
        }

        private static string LevelInk(string value)
        {
            return LevelBack(value) == "#e2e8f0" ? "#0f172a" : "#ffffff";
        }

        private static string Person(string name, string code)
        {
            var label = AuditTrailDisplay.ActorLabel(name, code);
            return label.Length == 0 ? "—" : label;
        }

        private static string When(DateTime value)
        {
            return value.ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private static string When(DateTime? value)
        {
            return value.HasValue ? When(value.Value) : "—";
        }

        private static string Shown(string value, string fallback)
        {
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private static string Trim(string value, int max)
        {
            var text = (value ?? string.Empty).Trim();
            if (text.Length <= max)
            {
                return text;
            }

            return text.Substring(0, max - 3) + "...";
        }

        private static string Encode(string value)
        {
            return WebUtility.HtmlEncode(value ?? string.Empty);
        }

        private sealed class AuditStep
        {
            public string Action;
            public string When;
            public string Actor;
            public string From;
            public string To;
            public string Detail;
            public string Gap;
            public bool LongGap;
            public string Color;
        }
    }
}
