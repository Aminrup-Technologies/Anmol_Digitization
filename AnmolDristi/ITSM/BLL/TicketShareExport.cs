// ========================================================================
// When: 2026-12-15
// What: Build a shareable PNG and PDF of one ticket from the detail the
//       viewer is allowed to open. Internal notes and the mail log stay out.
// Why:  An agent needs a file to pass on, without a new library and without
//       copying addresses or notes that were not meant to be forwarded.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Text;

namespace AnmolDristi.ITSM.BLL
{
    public static class TicketShareExport
    {
        public static IList<string> BuildLines(TicketDetailDto ticket)
        {
            var lines = new List<string>();
            if (ticket == null)
            {
                lines.Add("Ticket is not available.");
                return lines;
            }

            lines.Add(Text(ticket.TicketNumber));
            lines.Add(JoinPair("Status", ticket.StatusName));
            lines.Add(JoinPair("Priority", ticket.PriorityName));
            lines.Add(JoinPair("Request type", ticket.RequestTypeName));
            lines.Add(JoinPair("Category", CategoryPath(ticket)));
            lines.Add(JoinPair("Impact / Urgency", JoinSlash(ticket.ImpactName, ticket.UrgencyName)));
            lines.Add(JoinPair("Requester", AuditTrailDisplay.ActorLabel(ticket.RequesterName, ticket.RequesterCode)));
            lines.Add(JoinPair(
                "Assignee",
                string.IsNullOrWhiteSpace(ticket.AssigneeCode)
                    ? "Unassigned"
                    : AuditTrailDisplay.ActorLabel(ticket.AssigneeName, ticket.AssigneeCode)));
            lines.Add(JoinPair("Branch", ticket.BranchName));
            lines.Add(JoinPair("Company", ticket.CompanyName));
            lines.Add(JoinPair("Opened", When(ticket.CreatedOn)));
            lines.Add(JoinPair("Resolved", When(ticket.ResolvedOn)));
            lines.Add(JoinPair("Closed", When(ticket.ClosedOn)));
            lines.Add(string.Empty);
            lines.Add("Title");
            lines.Add(Text(ticket.Title));
            lines.Add(string.Empty);
            lines.Add("Description");
            lines.Add(string.IsNullOrWhiteSpace(ticket.Description)
                ? "(No description provided)"
                : ticket.Description.Trim());
            if (!string.IsNullOrWhiteSpace(ticket.ResolutionText))
            {
                lines.Add(string.Empty);
                lines.Add("Resolution");
                lines.Add(ticket.ResolutionText.Trim());
            }

            lines.Add(string.Empty);
            lines.Add("Approvals");
            if (ticket.Approvals == null || ticket.Approvals.Count == 0)
            {
                lines.Add("None");
            }
            else
            {
                foreach (var approval in ticket.Approvals)
                {
                    lines.Add(
                        Text(approval.ApprovalLevel)
                        + " — "
                        + Text(approval.ApproverName)
                        + " — "
                        + Text(approval.ApprovalStatus)
                        + " — "
                        + When(approval.ActionedOn));
                    if (!string.IsNullOrWhiteSpace(approval.Comments))
                    {
                        lines.Add(approval.Comments.Trim());
                    }
                }
            }

            lines.Add(string.Empty);
            lines.Add("Comments");
            var anyPublic = false;
            if (ticket.Comments != null)
            {
                foreach (var comment in ticket.Comments)
                {
                    if (comment == null || comment.IsInternal)
                    {
                        continue;
                    }

                    anyPublic = true;
                    lines.Add(
                        When(comment.CreatedOn)
                        + " — "
                        + AuditTrailDisplay.ActorLabel(comment.CreatedByName, comment.CreatedByCode));
                    lines.Add(string.IsNullOrWhiteSpace(comment.CommentText)
                        ? "(empty)"
                        : comment.CommentText.Trim());
                }
            }

            if (!anyPublic)
            {
                lines.Add("No public comments");
            }

            lines.Add(string.Empty);
            lines.Add("Audit");
            if (ticket.AuditHistory == null || ticket.AuditHistory.Count == 0)
            {
                lines.Add("None");
            }
            else
            {
                foreach (var row in ticket.AuditHistory)
                {
                    if (row == null)
                    {
                        continue;
                    }

                    var change = Text(row.OldValue);
                    if (change.Length > 0 || !string.IsNullOrWhiteSpace(row.NewValue))
                    {
                        change = (change.Length == 0 ? "—" : change) + " → " + Text(row.NewValue);
                    }

                    lines.Add(
                        When(row.ActionedOn)
                        + " — "
                        + Text(row.ActionType)
                        + (change.Length == 0 ? string.Empty : " — " + change)
                        + " — "
                        + AuditTrailDisplay.ActorLabel(row.ActorName, row.ActorCode));
                    if (!string.IsNullOrWhiteSpace(row.Detail))
                    {
                        lines.Add(row.Detail.Trim());
                    }
                }
            }

            return lines;
        }

        public static string FileName(string ticketNumber, string extension)
        {
            var safe = new StringBuilder();
            foreach (var ch in ticketNumber ?? string.Empty)
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')
                {
                    safe.Append(ch);
                }
            }

            if (safe.Length == 0)
            {
                safe.Append("ticket");
            }

            return safe + "." + extension;
        }

        public static byte[] ToPng(IList<string> lines)
        {
            const int width = 1000;
            const int margin = 36;
            var wrapped = WrapForPng(lines, width - (margin * 2));
            var height = 88 + (wrapped.Count * 22);
            if (height < 200)
            {
                height = 200;
            }

            using (var bitmap = new Bitmap(width, height))
            using (var canvas = Graphics.FromImage(bitmap))
            using (var titleFont = new Font("Arial", 16f, FontStyle.Bold, GraphicsUnit.Point))
            using (var bodyFont = new Font("Arial", 11f, FontStyle.Regular, GraphicsUnit.Point))
            using (var headingFont = new Font("Arial", 12f, FontStyle.Bold, GraphicsUnit.Point))
            {
                canvas.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                canvas.Clear(Color.White);
                using (var header = new SolidBrush(Color.FromArgb(30, 58, 95)))
                {
                    canvas.FillRectangle(header, 0, 0, width, 48);
                }
                canvas.DrawString("ITSM ticket", titleFont, Brushes.White, margin, 12);

                var y = 64f;
                foreach (var line in wrapped)
                {
                    var font = IsHeading(line) ? headingFont : bodyFont;
                    var brush = IsHeading(line) ? Brushes.Black : new SolidBrush(Color.FromArgb(30, 41, 59));
                    canvas.DrawString(line, font, brush, margin, y);
                    if (!IsHeading(line))
                    {
                        brush.Dispose();
                    }

                    y += 22f;
                }

                using (var stream = new MemoryStream())
                {
                    bitmap.Save(stream, ImageFormat.Png);
                    return stream.ToArray();
                }
            }
        }

        public static byte[] ToPdf(IList<string> lines)
        {
            var wrapped = new List<string>();
            foreach (var line in lines ?? new List<string>())
            {
                wrapped.AddRange(WrapChars(line, 92));
            }

            if (wrapped.Count == 0)
            {
                wrapped.Add("Ticket is not available.");
            }

            const int linesPerPage = 46;
            var pageCount = (wrapped.Count + linesPerPage - 1) / linesPerPage;
            var pageStreams = new List<string>();
            for (var page = 0; page < pageCount; page++)
            {
                var stream = new StringBuilder();
                stream.Append("BT\n/F2 14 Tf\n40 800 Td\n(ITSM ticket) Tj\n/F1 9 Tf\n0 -16 Td\n(Page ");
                stream.Append(page + 1).Append(" of ").Append(pageCount).Append(") Tj\n/F1 11 Tf\n0 -22 Td\n");
                var start = page * linesPerPage;
                var end = Math.Min(start + linesPerPage, wrapped.Count);
                for (var i = start; i < end; i++)
                {
                    if (i > start)
                    {
                        stream.Append("0 -14 Td\n");
                    }

                    stream.Append('(').Append(PdfEscape(wrapped[i])).Append(") Tj\n");
                }

                stream.Append("ET\n");
                pageStreams.Add(stream.ToString());
            }

            // Objects: 1 catalog, 2 pages, 3 Helvetica, 4 Helvetica-Bold,
            // then each page is a pair (page, contents).
            var objects = new List<string>();
            objects.Add(string.Empty);
            objects.Add(string.Empty);
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
            objects.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>");

            var kids = new StringBuilder();
            for (var page = 0; page < pageStreams.Count; page++)
            {
                var pageObject = objects.Count + 1;
                var contentsObject = pageObject + 1;
                if (kids.Length > 0)
                {
                    kids.Append(' ');
                }

                kids.Append(pageObject).Append(" 0 R");
                objects.Add(
                    "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents "
                    + contentsObject + " 0 R /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> >>");
                objects.Add(
                    "<< /Length " + Encoding.ASCII.GetByteCount(pageStreams[page]) + " >>\nstream\n"
                    + pageStreams[page] + "endstream");
            }

            objects[0] = "<< /Type /Catalog /Pages 2 0 R >>";
            objects[1] = "<< /Type /Pages /Count " + pageCount + " /Kids [" + kids + "] >>";

            using (var output = new MemoryStream())
            {
                WriteAscii(output, "%PDF-1.4\n");
                var offsets = new int[objects.Count + 1];
                for (var i = 0; i < objects.Count; i++)
                {
                    offsets[i + 1] = (int)output.Length;
                    WriteAscii(output, (i + 1) + " 0 obj\n");
                    WriteAscii(output, objects[i]);
                    WriteAscii(output, "\nendobj\n");
                }

                var xref = (int)output.Length;
                WriteAscii(output, "xref\n0 " + (objects.Count + 1) + "\n");
                WriteAscii(output, "0000000000 65535 f \n");
                for (var i = 1; i <= objects.Count; i++)
                {
                    WriteAscii(output, offsets[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                }

                WriteAscii(output, "trailer\n<< /Size " + (objects.Count + 1) + " /Root 1 0 R >>\n");
                WriteAscii(output, "startxref\n" + xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
                return output.ToArray();
            }
        }

        private static bool IsHeading(string line)
        {
            return line == "Title"
                || line == "Description"
                || line == "Resolution"
                || line == "Approvals"
                || line == "Comments"
                || line == "Audit";
        }

        private static List<string> WrapForPng(IList<string> lines, int width)
        {
            var wrapped = new List<string>();
            using (var bitmap = new Bitmap(1, 1))
            using (var canvas = Graphics.FromImage(bitmap))
            using (var font = new Font("Arial", 12f, FontStyle.Bold, GraphicsUnit.Point))
            {
                foreach (var line in lines ?? new List<string>())
                {
                    wrapped.AddRange(WrapMeasured(canvas, font, line ?? string.Empty, width));
                }
            }

            if (wrapped.Count == 0)
            {
                wrapped.Add("Ticket is not available.");
            }

            if (wrapped.Count > 400)
            {
                wrapped.RemoveRange(400, wrapped.Count - 400);
                wrapped.Add("Further lines are in the PDF export.");
            }

            return wrapped;
        }

        private static List<string> WrapMeasured(Graphics canvas, Font font, string text, int width)
        {
            var result = new List<string>();
            var source = (text ?? string.Empty).Replace("\r", string.Empty);
            var paragraphs = source.Split('\n');
            foreach (var paragraph in paragraphs)
            {
                if (paragraph.Length == 0)
                {
                    result.Add(string.Empty);
                    continue;
                }

                var current = new StringBuilder();
                foreach (var word in BreakLongWords(paragraph, 40))
                {
                    var candidate = current.Length == 0 ? word : current + " " + word;
                    if (canvas.MeasureString(candidate, font).Width <= width)
                    {
                        current.Clear();
                        current.Append(candidate);
                        continue;
                    }

                    if (current.Length > 0)
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }

                    current.Append(word);
                }

                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                }
            }

            return result;
        }

        private static List<string> WrapChars(string text, int maxChars)
        {
            var result = new List<string>();
            var source = (text ?? string.Empty).Replace("\r", string.Empty);
            foreach (var paragraph in source.Split('\n'))
            {
                if (paragraph.Length == 0)
                {
                    result.Add(string.Empty);
                    continue;
                }

                var current = new StringBuilder();
                foreach (var word in BreakLongWords(paragraph, 40))
                {
                    if (current.Length == 0)
                    {
                        current.Append(word);
                        continue;
                    }

                    if (current.Length + 1 + word.Length <= maxChars)
                    {
                        current.Append(' ').Append(word);
                        continue;
                    }

                    result.Add(current.ToString());
                    current.Clear();
                    current.Append(word);
                }

                if (current.Length > 0)
                {
                    result.Add(current.ToString());
                }
            }

            if (result.Count == 0)
            {
                result.Add(string.Empty);
            }

            return result;
        }

        private static IEnumerable<string> BreakLongWords(string paragraph, int maxWord)
        {
            var word = new StringBuilder();
            foreach (var ch in paragraph)
            {
                if (ch == ' ' || ch == '\t')
                {
                    if (word.Length > 0)
                    {
                        foreach (var piece in SplitWord(word.ToString(), maxWord))
                        {
                            yield return piece;
                        }

                        word.Clear();
                    }

                    continue;
                }

                word.Append(ch);
            }

            if (word.Length > 0)
            {
                foreach (var piece in SplitWord(word.ToString(), maxWord))
                {
                    yield return piece;
                }
            }
        }

        private static IEnumerable<string> SplitWord(string word, int maxWord)
        {
            if (word.Length <= maxWord)
            {
                yield return word;
                yield break;
            }

            for (var i = 0; i < word.Length; i += maxWord)
            {
                var take = Math.Min(maxWord, word.Length - i);
                yield return word.Substring(i, take);
            }
        }

        private static string PdfEscape(string text)
        {
            var escaped = new StringBuilder();
            foreach (var ch in text ?? string.Empty)
            {
                if (ch == '\\' || ch == '(' || ch == ')')
                {
                    escaped.Append('\\').Append(ch);
                }
                else if (ch >= 32 && ch <= 126)
                {
                    escaped.Append(ch);
                }
                else
                {
                    escaped.Append('?');
                }
            }

            return escaped.ToString();
        }

        private static string CategoryPath(TicketDetailDto ticket)
        {
            var path = Text(ticket.CategoryName);
            if (!string.IsNullOrWhiteSpace(ticket.SubCategoryName))
            {
                path = path + " > " + ticket.SubCategoryName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(ticket.ItemName))
            {
                path = path + " > " + ticket.ItemName.Trim();
            }

            return path;
        }

        private static string JoinPair(string label, string value)
        {
            var shown = Text(value);
            return label + ": " + (shown.Length == 0 ? "—" : shown);
        }

        private static string JoinSlash(string left, string right)
        {
            return Text(left) + " / " + Text(right);
        }

        private static string When(DateTime value)
        {
            return value.ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture);
        }

        private static string When(DateTime? value)
        {
            return value.HasValue ? When(value.Value) : "—";
        }

        private static string Text(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private static void WriteAscii(Stream output, string text)
        {
            var bytes = Encoding.ASCII.GetBytes(text);
            output.Write(bytes, 0, bytes.Length);
        }
    }
}
