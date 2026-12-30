// ========================================================================
// When: 2026-12-15
// What: Draw a shareable ticket sheet. The two TAT clocks sit in the
//       middle, with the facts, approvals, public comments, and audit
//       around them. The PDF is that same sheet.
// Why:  A plain text list was too thin to hand to someone else. Internal
//       notes and mail addresses stay off the sheet.
// ========================================================================

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AnmolDristi.ITSM.BLL
{
    public static class TicketShareExport
    {
        public static byte[] ToPng(
            TicketDetailDto ticket,
            TicketTatMeasurement tat,
            IList<TicketSlaClockDto> clocks)
        {
            using (var sheet = Sheet.Draw(ticket, tat, clocks))
            using (var stream = new MemoryStream())
            {
                sheet.Save(stream, ImageFormat.Png);
                return stream.ToArray();
            }
        }

        public static byte[] ToPdf(
            TicketDetailDto ticket,
            TicketTatMeasurement tat,
            IList<TicketSlaClockDto> clocks)
        {
            using (var sheet = Sheet.Draw(ticket, tat, clocks))
            using (var jpeg = new MemoryStream())
            {
                SaveJpeg(sheet, jpeg);
                return PdfPage(jpeg.ToArray(), sheet.Width, sheet.Height);
            }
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

        private static void SaveJpeg(Image image, Stream stream)
        {
            var codec = ImageCodecInfo.GetImageEncoders()
                .First(c => c.FormatID == ImageFormat.Jpeg.Guid);
            using (var quality = new EncoderParameters(1))
            {
                quality.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 92L);
                image.Save(stream, codec, quality);
            }
        }

        private static byte[] PdfPage(byte[] jpeg, int pixelWidth, int pixelHeight)
        {
            var pageWidth = 595f;
            var pageHeight = pageWidth * pixelHeight / pixelWidth;
            var content = "q\n" + Format(pageWidth) + " 0 0 " + Format(pageHeight) + " 0 0 cm\n/Im1 Do\nQ\n";
            var objects = new List<byte[]>();
            objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
            objects.Add(Ascii("<< /Type /Pages /Count 1 /Kids [3 0 R] >>"));
            objects.Add(Ascii(
                "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 "
                + Format(pageWidth) + " " + Format(pageHeight)
                + "] /Contents 4 0 R /Resources << /XObject << /Im1 5 0 R >> >> >>"));
            objects.Add(Ascii("<< /Length " + Encoding.ASCII.GetByteCount(content) + " >>\nstream\n" + content + "endstream"));

            var imageHead = Ascii(
                "<< /Type /XObject /Subtype /Image /Width " + pixelWidth
                + " /Height " + pixelHeight
                + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length "
                + jpeg.Length + " >>\nstream\n");
            var imageObject = new byte[imageHead.Length + jpeg.Length + Ascii("\nendstream").Length];
            Buffer.BlockCopy(imageHead, 0, imageObject, 0, imageHead.Length);
            Buffer.BlockCopy(jpeg, 0, imageObject, imageHead.Length, jpeg.Length);
            Buffer.BlockCopy(Ascii("\nendstream"), 0, imageObject, imageHead.Length + jpeg.Length, Ascii("\nendstream").Length);
            objects.Add(imageObject);

            using (var output = new MemoryStream())
            {
                Write(output, "%PDF-1.4\n");
                var offsets = new int[objects.Count + 1];
                for (var i = 0; i < objects.Count; i++)
                {
                    offsets[i + 1] = (int)output.Length;
                    Write(output, (i + 1) + " 0 obj\n");
                    output.Write(objects[i], 0, objects[i].Length);
                    Write(output, "\nendobj\n");
                }

                var xref = (int)output.Length;
                Write(output, "xref\n0 " + (objects.Count + 1) + "\n");
                Write(output, "0000000000 65535 f \n");
                for (var i = 1; i <= objects.Count; i++)
                {
                    Write(output, offsets[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                }

                Write(output, "trailer\n<< /Size " + (objects.Count + 1) + " /Root 1 0 R >>\n");
                Write(output, "startxref\n" + xref.ToString(CultureInfo.InvariantCulture) + "\n%%EOF\n");
                return output.ToArray();
            }
        }

        private sealed class Sheet : IDisposable
        {
            private const int Width = 1240;
            private const int Margin = 36;
            private readonly Bitmap _tall;
            private readonly Graphics _g;
            private readonly Font _numberFont;
            private readonly Font _titleFont;
            private readonly Font _sectionFont;
            private readonly Font _bodyFont;
            private readonly Font _smallFont;
            private readonly Font _kickerFont;
            private readonly Font _figureFont;
            private readonly Font _strongFont;
            private readonly Brush _ink = new SolidBrush(Color.FromArgb(15, 23, 42));
            private readonly Brush _muted = new SolidBrush(Color.FromArgb(100, 116, 139));
            private readonly Brush _slate = new SolidBrush(Color.FromArgb(51, 65, 85));
            private readonly Brush _body = new SolidBrush(Color.FromArgb(30, 41, 59));
            private readonly Brush _teal = new SolidBrush(Color.FromArgb(14, 116, 144));
            private int _y;

            private Sheet()
            {
                _tall = new Bitmap(Width, 7600);
                _g = Graphics.FromImage(_tall);
                _g.SmoothingMode = SmoothingMode.AntiAlias;
                _g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                _g.Clear(Color.FromArgb(232, 238, 245));
                _numberFont = new Font("Segoe UI", 28f, FontStyle.Bold, GraphicsUnit.Point);
                _titleFont = new Font("Segoe UI", 14f, FontStyle.Regular, GraphicsUnit.Point);
                _sectionFont = new Font("Segoe UI", 15f, FontStyle.Bold, GraphicsUnit.Point);
                _bodyFont = new Font("Segoe UI", 11f, FontStyle.Regular, GraphicsUnit.Point);
                _smallFont = new Font("Segoe UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
                _kickerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold, GraphicsUnit.Point);
                _figureFont = new Font("Segoe UI", 26f, FontStyle.Bold, GraphicsUnit.Point);
                _strongFont = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Point);
            }

            public static Bitmap Draw(
                TicketDetailDto ticket,
                TicketTatMeasurement tat,
                IList<TicketSlaClockDto> clocks)
            {
                using (var sheet = new Sheet())
                {
                    sheet.Paint(ticket, tat, clocks);
                    var height = Math.Max(480, Math.Min(sheet._y + 28, sheet._tall.Height));
                    return sheet._tall.Clone(
                        new Rectangle(0, 0, Width, height),
                        PixelFormat.Format24bppRgb);
                }
            }

            private void Paint(
                TicketDetailDto ticket,
                TicketTatMeasurement tat,
                IList<TicketSlaClockDto> clocks)
            {
                if (ticket == null)
                {
                    ticket = new TicketDetailDto { TicketNumber = "Ticket", Title = "Not available" };
                }

                var response = FindClock(clocks, "Response");
                var resolution = FindClock(clocks, "Resolution");
                var closureFace = Face(
                    response,
                    tat == null ? null : tat.ClosureBusinessHours);
                var resolutionFace = Face(
                    resolution,
                    tat == null ? null : tat.ResolutionBusinessHours);

                _y = DrawHeader(ticket);
                _y += 22;
                _y = DrawFacts(ticket);
                _y += 18;
                _y = DrawClocks(ticket, tat, response, resolution, closureFace, resolutionFace);
                _y += 18;
                _y = DrawProse("Description", string.IsNullOrWhiteSpace(ticket.Description)
                    ? "(No description provided)"
                    : ticket.Description.Trim());
                if (!string.IsNullOrWhiteSpace(ticket.ResolutionText))
                {
                    _y += 14;
                    _y = DrawProse("Resolution note", ticket.ResolutionText.Trim());
                }

                _y += 14;
                _y = DrawApprovals(ticket);
                _y += 14;
                _y = DrawComments(ticket);
                _y += 14;
                _y = DrawAudit(ticket);
                if (ticket.Attachments != null && ticket.Attachments.Count > 0)
                {
                    _y += 14;
                    _y = DrawAttachments(ticket);
                }

                _y += 16;
                DrawFooter();
            }

            private int DrawHeader(TicketDetailDto ticket)
            {
                var title = string.IsNullOrWhiteSpace(ticket.Title) ? "Untitled" : ticket.Title.Trim();
                var titleSize = _g.MeasureString(title, _titleFont, Width - 280);
                var height = (int)Math.Ceiling(136 + titleSize.Height);
                using (var ink = new SolidBrush(Color.FromArgb(14, 39, 68)))
                {
                    _g.FillRectangle(ink, 0, 0, Width, height);
                }

                using (var gold = new SolidBrush(Color.FromArgb(228, 177, 90)))
                {
                    _g.FillRectangle(gold, 0, height - 6, Width, 6);
                }

                _g.DrawString(Shown(ticket.TicketNumber, "Ticket"), _numberFont, Brushes.White, Margin, 22);
                var pills = Margin;
                pills = DrawPill(pills, 78, Shown(ticket.StatusName, "Status"), StatusColor(ticket.StatusName), Color.White);
                pills = DrawPill(pills + 8, 78, Shown(ticket.PriorityName, "Priority"), PriorityColor(ticket.PriorityName), Color.White);
                pills = DrawPill(pills + 8, 78, "Impact " + Shown(ticket.ImpactName, "—"), LevelBack(ticket.ImpactName), LevelInk(ticket.ImpactName));
                pills = DrawPill(pills + 8, 78, "Urgency " + Shown(ticket.UrgencyName, "—"), LevelBack(ticket.UrgencyName), LevelInk(ticket.UrgencyName));
                DrawPill(pills + 8, 78, Shown(ticket.RequestTypeName, "Request"), Color.FromArgb(226, 232, 240), Color.FromArgb(15, 23, 42));
                _g.DrawString(title, _titleFont, Brushes.White, new RectangleF(Margin, 112, Width - 280, titleSize.Height));
                var opened = "Opened " + When(ticket.CreatedOn);
                var openedSize = _g.MeasureString(opened, _smallFont);
                _g.DrawString(opened, _smallFont, Brushes.White, Width - Margin - openedSize.Width, 36);
                return height;
            }

            private int DrawFacts(TicketDetailDto ticket)
            {
                var cards = new[]
                {
                    new[] { "Requester", Person(ticket.RequesterName, ticket.RequesterCode) },
                    new[] { "Assignee", string.IsNullOrWhiteSpace(ticket.AssigneeCode)
                        ? MasterDataApprovalRules.AssigneeDisplayFromName(ticket.RequestTypeName, ticket.AssigneeCode, ticket.AssigneeName)
                        : Person(ticket.AssigneeName, ticket.AssigneeCode) },
                    new[] { "Category", Category(ticket) },
                    new[] { "Impact", Shown(ticket.ImpactName, "—") },
                    new[] { "Urgency", Shown(ticket.UrgencyName, "—") },
                    new[] { "Opened", When(ticket.CreatedOn) },
                    new[] { "Resolved", When(ticket.ResolvedOn) },
                    new[] { "Closed", When(ticket.ClosedOn) },
                    new[] { "Branch", Shown(ticket.BranchName, Shown(ticket.CompanyName, "—")) }
                };

                var gap = 14;
                var cardW = (Width - (Margin * 2) - (gap * 3)) / 4;
                var cardH = 84;
                for (var i = 0; i < cards.Length; i++)
                {
                    var col = i % 4;
                    var row = i / 4;
                    var x = Margin + (col * (cardW + gap));
                    var y = _y + (row * (cardH + gap));
                    DrawCard(x, y, cardW, cardH, cards[i][0], cards[i][1]);
                }

                var rows = (cards.Length + 3) / 4;
                return _y + (rows * cardH) + ((rows - 1) * gap);
            }

            private int DrawClocks(
                TicketDetailDto ticket,
                TicketTatMeasurement tat,
                TicketSlaClockDto response,
                TicketSlaClockDto resolution,
                TatClockFace closureFace,
                TatClockFace resolutionFace)
            {
                var panelH = 520;
                var panel = new Rectangle(Margin, _y, Width - (Margin * 2), panelH);
                FillRound(panel, Color.White, 18);
                _g.DrawString("Turnaround", _sectionFont, Brushes.Black, panel.X + 22, panel.Y + 16);
                _g.DrawString(
                    "Business hours, Monday to Friday. Dial numbers are the window. The popped figure is the hours already used.",
                    _smallFont,
                    _muted,
                    panel.X + 22,
                    panel.Y + 44);

                var now = DateTime.Now;
                var agentWork = MasterDataApprovalRules.AgentAssignmentExpectedFromName(ticket == null ? null : ticket.RequestTypeName);
                DrawOneClock(
                    panel.X + 24,
                    panel.Y + 78,
                    (panel.Width / 2) - 36,
                    "Closure",
                    agentWork ? "Assigned to Closed" : "Approval route to Closed",
                    closureFace,
                    ClockFacts(response, tat == null ? null : tat.ClosureBusinessHours, "Assigned", tat == null ? null : tat.AssignmentStart, "Closed", tat == null ? null : tat.ClosedOn),
                    TatMilestoneRail.Closure(
                        tat == null ? null : tat.AssignmentStart,
                        tat == null ? null : tat.ClosedOn,
                        response == null ? null : response.WarningDue,
                        response == null ? null : (DateTime?)response.TargetDue,
                        response != null,
                        response != null && response.StoppedAt.HasValue,
                        response != null && string.Equals(response.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                        now,
                        agentWork));
                DrawOneClock(
                    panel.X + (panel.Width / 2) + 12,
                    panel.Y + 78,
                    (panel.Width / 2) - 36,
                    "Resolution",
                    agentWork ? "In Progress to Resolved" : "Approval route to Resolved",
                    resolutionFace,
                    ClockFacts(resolution, tat == null ? null : tat.ResolutionBusinessHours, "In Progress", tat == null ? null : tat.ProcessingStart, "Resolved", tat == null ? null : tat.ResolvedOn),
                    TatMilestoneRail.Resolution(
                        tat == null ? null : tat.ProcessingStart,
                        tat == null ? null : tat.ResolvedOn,
                        resolution == null ? null : resolution.WarningDue,
                        resolution == null ? null : (DateTime?)resolution.TargetDue,
                        resolution != null,
                        resolution != null && resolution.StoppedAt.HasValue,
                        resolution != null && string.Equals(resolution.BreachState, "Breached", StringComparison.OrdinalIgnoreCase),
                        now,
                        agentWork));

                var journey = TatMilestoneRail.Journey(
                    ticket.CreatedOn,
                    ticket.StatusName,
                    (ticket.AuditHistory ?? new List<TicketAuditLogDto>()).Select(row => new TatMilestoneAudit
                    {
                        ActionType = row.ActionType,
                        OldValue = row.OldValue,
                        NewValue = row.NewValue,
                        ActionedOn = row.ActionedOn
                    }));
                var chipX = panel.X + 22;
                var chipY = panel.Bottom - 46;
                foreach (var mark in journey.Take(8))
                {
                    chipX = DrawChip(chipX, chipY, mark.Label + "  " + mark.WhenText, MarkColor(mark.State)) + 8;
                    if (chipX > panel.Right - 160)
                    {
                        break;
                    }
                }

                return panel.Bottom;
            }

            private void DrawOneClock(
                int x,
                int y,
                int width,
                string title,
                string subtitle,
                TatClockFace face,
                IList<string> facts,
                IList<TatMilestoneMark> marks)
            {
                var box = new Rectangle(x, y, width, 360);
                FillRound(box, Color.FromArgb(248, 250, 252), 16);
                _g.DrawString(title, _sectionFont, _ink, x + 18, y + 12);
                _g.DrawString(subtitle, _smallFont, _muted, x + 18, y + 38);

                var color = FaceColor(face.State);
                var diameter = 156;
                var cx = x + (width / 2);
                var cy = y + 142;
                var arc = new Rectangle(cx - (diameter / 2), cy - (diameter / 2), diameter, diameter);
                using (var track = new Pen(Color.FromArgb(226, 232, 240), 16))
                {
                    track.StartCap = LineCap.Round;
                    track.EndCap = LineCap.Round;
                    _g.DrawArc(track, arc, 0, 360);
                }

                var fraction = Math.Min(1d, Math.Max(0d, face.ConsumedFraction));
                if (face.ShowHand && fraction > 0)
                {
                    using (var pen = new Pen(color, 16))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        var sweep = (float)(fraction * 360d);
                        if (sweep < 10f)
                        {
                            sweep = 10f;
                        }

                        _g.DrawArc(pen, arc, -90, sweep);
                    }
                }

                var radius = diameter / 2f;
                DrawDialMarks(cx, cy, radius, face, color);

                if (face.ShowHand)
                {
                    var theta = (fraction * Math.PI * 2d) - (Math.PI / 2d);
                    var near = radius - 40f;
                    var far = radius - 20f;
                    using (var hand = new Pen(color, 3.5f))
                    {
                        hand.StartCap = LineCap.Round;
                        hand.EndCap = LineCap.Round;
                        _g.DrawLine(
                            hand,
                            cx + (float)(Math.Cos(theta) * near),
                            cy + (float)(Math.Sin(theta) * near),
                            cx + (float)(Math.Cos(theta) * far),
                            cy + (float)(Math.Sin(theta) * far));
                    }
                }

                DrawTraversedPop(cx, cy, radius, face, color);

                using (var ink = new SolidBrush(color))
                {
                    DrawCentered(face.Figure ?? "—", _figureFont, ink, cx, cy - 14);
                    DrawCentered(string.IsNullOrWhiteSpace(face.Unit) ? FaceLabel(face.State) : face.Unit, _kickerFont, ink, cx, cy + 20);
                }

                var factY = y + 236;
                var colW = (width - 36) / 2;
                for (var i = 0; i < facts.Count && i < 4; i++)
                {
                    var fx = x + 16 + ((i % 2) * colW);
                    var fy = factY + ((i / 2) * 32);
                    _g.DrawString(facts[i], _smallFont, _slate, new RectangleF(fx, fy, colW - 8, 30));
                }

                var markX = x + 16;
                var markLimit = x + width - 16;
                foreach (var mark in marks ?? new List<TatMilestoneMark>())
                {
                    var next = DrawChip(markX, y + 308, mark.Label, MarkColor(mark.State));
                    if (next > markLimit)
                    {
                        break;
                    }

                    markX = next + 6;
                }
            }

            private int DrawProse(string heading, string text)
            {
                var inner = Width - (Margin * 2) - 36;
                var size = _g.MeasureString(text ?? string.Empty, _bodyFont, inner);
                var height = (int)Math.Ceiling(58 + Math.Min(size.Height, 220));
                var box = new Rectangle(Margin, _y, Width - (Margin * 2), height);
                FillRound(box, Color.White, 16);
                _g.DrawString(heading, _sectionFont, Brushes.Black, box.X + 18, box.Y + 14);
                _g.DrawString(
                    text ?? string.Empty,
                    _bodyFont,
                    _body,
                    new RectangleF(box.X + 18, box.Y + 46, inner, height - 58));
                return box.Bottom;
            }

            private int DrawApprovals(TicketDetailDto ticket)
            {
                var rows = ticket.Approvals ?? new List<TicketApprovalDto>();
                var height = 58 + (Math.Max(1, rows.Count) * 48);
                var box = new Rectangle(Margin, _y, Width - (Margin * 2), height);
                FillRound(box, Color.White, 16);
                _g.DrawString("Approvals", _sectionFont, Brushes.Black, box.X + 18, box.Y + 14);
                if (rows.Count == 0)
                {
                    _g.DrawString("No approval rows", _bodyFont, _muted, box.X + 18, box.Y + 48);
                    return box.Bottom;
                }

                var y = box.Y + 52;
                foreach (var approval in rows)
                {
                    using (var dot = new SolidBrush(string.Equals(approval.ApprovalStatus, "Approved", StringComparison.OrdinalIgnoreCase)
                        ? Color.FromArgb(21, 128, 61)
                        : Color.FromArgb(180, 83, 9)))
                    {
                        _g.FillEllipse(dot, box.X + 20, y + 6, 10, 10);
                    }

                    var line = Shown(MasterDataApprovalRules.DisplayLevel(approval.ApprovalLevel), "Approval")
                        + "  ·  " + Shown(approval.ApproverName, "—")
                        + "  ·  " + Shown(approval.ApprovalStatus, "—")
                        + "  ·  " + When(approval.ActionedOn);
                    _g.DrawString(line, _bodyFont, _ink, box.X + 40, y);
                    if (!string.IsNullOrWhiteSpace(approval.Comments))
                    {
                        _g.DrawString(approval.Comments.Trim(), _smallFont, _slate, box.X + 40, y + 20);
                    }

                    y += 48;
                }

                return box.Bottom;
            }

            private int DrawComments(TicketDetailDto ticket)
            {
                var comments = new List<TicketCommentDto>();
                if (ticket.Comments != null)
                {
                    foreach (var comment in ticket.Comments)
                    {
                        if (comment != null && !comment.IsInternal)
                        {
                            comments.Add(comment);
                        }
                    }
                }

                var shown = Math.Min(comments.Count, 8);
                var height = 58 + (Math.Max(1, shown) * 52);
                var box = new Rectangle(Margin, _y, Width - (Margin * 2), height);
                FillRound(box, Color.White, 16);
                _g.DrawString("Public comments", _sectionFont, Brushes.Black, box.X + 18, box.Y + 14);
                if (shown == 0)
                {
                    _g.DrawString("No public comments", _bodyFont, _muted, box.X + 18, box.Y + 48);
                    return box.Bottom;
                }

                var y = box.Y + 50;
                for (var i = 0; i < shown; i++)
                {
                    var comment = comments[i];
                    _g.DrawString(
                        When(comment.CreatedOn) + "  ·  " + Person(comment.CreatedByName, comment.CreatedByCode),
                        _kickerFont,
                        _teal,
                        box.X + 18,
                        y);
                    _g.DrawString(
                        Shown(comment.CommentText, "(empty)"),
                        _bodyFont,
                        _body,
                        new RectangleF(box.X + 18, y + 16, box.Width - 36, 32));
                    y += 52;
                }

                return box.Bottom;
            }

            private int DrawAudit(TicketDetailDto ticket)
            {
                int hiddenEarlier;
                var steps = BuildAudit(ticket.AuditHistory, out hiddenEarlier);
                const int rowH = 34;
                const int headH = 30;
                var note = hiddenEarlier > 0 ? 22 : 0;
                var height = 58 + note + headH + (Math.Max(1, steps.Count) * rowH) + 12;
                var box = new Rectangle(Margin, _y, Width - (Margin * 2), height);
                FillRound(box, Color.White, 16);
                _g.DrawString("Audit trail", _sectionFont, Brushes.Black, box.X + 18, box.Y + 12);
                _g.DrawString(
                    "Newest first. The gap is the time since the row below.",
                    _smallFont,
                    _muted,
                    box.X + 150,
                    box.Y + 16);

                var tableX = box.X + 14;
                var tableW = box.Width - 28;
                var y = box.Y + 46;
                if (hiddenEarlier > 0)
                {
                    _g.DrawString(
                        hiddenEarlier + " earlier steps stay on the ticket.",
                        _smallFont,
                        _muted,
                        tableX,
                        y);
                    y += note;
                }

                var columns = AuditColumns(tableW);
                var headers = new[] { "When", "Gap", "Action", "Actor", "From", "To", "Detail" };
                FillRound(new Rectangle(tableX, y, tableW, headH), Color.FromArgb(241, 245, 249), 6);
                var x = tableX;
                for (var c = 0; c < headers.Length; c++)
                {
                    DrawCell(headers[c].ToUpperInvariant(), _kickerFont, _muted, new RectangleF(x + 8, y, columns[c] - 12, headH), false);
                    x += columns[c];
                }

                y += headH;
                if (steps.Count == 0)
                {
                    _g.DrawString("No audit rows", _bodyFont, _muted, tableX + 8, y + 8);
                    return box.Bottom;
                }

                using (var rule = new Pen(Color.FromArgb(226, 232, 240)))
                {
                    for (var i = 0; i < steps.Count; i++)
                    {
                        var step = steps[i];
                        if (i % 2 == 1)
                        {
                            using (var band = new SolidBrush(Color.FromArgb(248, 250, 252)))
                            {
                                _g.FillRectangle(band, tableX, y, tableW, rowH);
                            }
                        }

                        var cells = new[] { step.When, step.Gap, step.Action, step.Actor, step.From, step.To, step.Detail };
                        x = tableX;
                        for (var c = 0; c < cells.Length; c++)
                        {
                            if (c == 1 && step.Gap.Length == 0)
                            {
                                x += columns[c];
                                continue;
                            }
                            Brush ink = _body;
                            if (c == 2)
                            {
                                ink = new SolidBrush(step.Color);
                            }
                            else if (c == 1 && step.Gap.Length > 0)
                            {
                                ink = new SolidBrush(step.LongGap
                                    ? Color.FromArgb(194, 65, 12)
                                    : Color.FromArgb(29, 78, 216));
                            }

                            var owned = !ReferenceEquals(ink, _body);
                            DrawCell(cells[c], c == 2 ? _strongFont : _smallFont, ink, new RectangleF(x + 8, y, columns[c] - 12, rowH), false);
                            if (owned)
                            {
                                ink.Dispose();
                            }

                            x += columns[c];
                        }

                        _g.DrawLine(rule, tableX, y + rowH, tableX + tableW, y + rowH);
                        y += rowH;
                    }
                }

                return box.Bottom;
            }

            private static int[] AuditColumns(int tableWidth)
            {
                var columns = new[] { 156, 112, 96, 250, 150, 150, 0 };
                var used = 0;
                for (var i = 0; i < columns.Length - 1; i++)
                {
                    used += columns[i];
                }

                columns[columns.Length - 1] = Math.Max(120, tableWidth - used);
                return columns;
            }

            private void DrawCell(string text, Font font, Brush brush, RectangleF rect, bool wrap)
            {
                using (var format = new StringFormat())
                {
                    format.Trimming = StringTrimming.EllipsisCharacter;
                    format.LineAlignment = StringAlignment.Center;
                    if (!wrap)
                    {
                        format.FormatFlags = StringFormatFlags.NoWrap;
                    }

                    var shown = string.IsNullOrWhiteSpace(text) ? "—" : text;
                    _g.DrawString(shown, font, brush, rect, format);
                }
            }

            private List<AuditStep> BuildAudit(IList<TicketAuditLogDto> history, out int hiddenEarlier)
            {
                hiddenEarlier = 0;
                var source = new List<TicketAuditLogDto>();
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
                    hiddenEarlier = source.Count - limit;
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
                        Color = AuditColor(row.ActionType, row.NewValue)
                    });
                }

                return steps;
            }

            private int DrawAttachments(TicketDetailDto ticket)
            {
                var rows = ticket.Attachments;
                var shown = Math.Min(rows.Count, 6);
                var height = 58 + (shown * 26);
                var box = new Rectangle(Margin, _y, Width - (Margin * 2), height);
                FillRound(box, Color.White, 16);
                _g.DrawString("Files", _sectionFont, Brushes.Black, box.X + 18, box.Y + 14);
                var y = box.Y + 48;
                for (var i = 0; i < shown; i++)
                {
                    var file = rows[i];
                    if (file == null)
                    {
                        continue;
                    }

                    var line = Shown(file.FileName, "File")
                        + "   " + Shown(file.AttachmentPurpose, string.Empty)
                        + "   " + When(file.UploadedOn)
                        + "   " + Shown(file.UploadedByName, string.Empty);
                    _g.DrawString(line, _smallFont, _body, new RectangleF(box.X + 18, y, box.Width - 36, 22));
                    y += 26;
                }

                return box.Bottom;
            }

            private void DrawFooter()
            {
                _g.DrawString(
                    "Internal notes and mail addresses are not on this sheet.",
                    _smallFont,
                    _muted,
                    Margin,
                    _y);
                _y += 28;
            }

            private void DrawCard(int x, int y, int width, int height, string kicker, string value)
            {
                var box = new Rectangle(x, y, width, height);
                FillRound(box, Color.White, 14);
                _g.DrawString(kicker.ToUpperInvariant(), _kickerFont, _muted, x + 14, y + 12);
                _g.DrawString(Shown(value, "—"), _bodyFont, _ink, new RectangleF(x + 14, y + 34, width - 28, 40));
            }

            private int DrawPill(int x, int y, string text, Color back, Color ink)
            {
                var size = _g.MeasureString(text, _smallFont);
                var width = (int)Math.Ceiling(size.Width) + 22;
                FillRound(new Rectangle(x, y, width, 28), back, 14);
                using (var brush = new SolidBrush(ink))
                {
                    _g.DrawString(text, _smallFont, brush, x + 11, y + 5);
                }
                return x + width;
            }

            private int DrawChip(int x, int y, string text, Color ink)
            {
                var size = _g.MeasureString(text, _kickerFont);
                var width = (int)Math.Ceiling(size.Width) + 18;
                FillRound(new Rectangle(x, y, width, 22), Color.White, 11);
                using (var dot = new SolidBrush(ink))
                {
                    _g.FillEllipse(dot, x + 6, y + 6, 8, 8);
                }

                _g.DrawString(text, _kickerFont, _slate, x + 18, y + 3);
                return x + width;
            }

            private void DrawDialMarks(float cx, float cy, float radius, TatClockFace face, Color hot)
            {
                var hotSlot = face == null ? -1 : face.HotMajor(4);
                using (var tick = new Pen(Color.FromArgb(148, 163, 184), 2f))
                using (var hotPen = new Pen(hot, 3.5f))
                using (var muted = new SolidBrush(Color.FromArgb(100, 116, 139)))
                using (var hotBrush = new SolidBrush(hot))
                {
                    for (var i = 0; i < 12; i++)
                    {
                        var theta = (i / 12d * Math.PI * 2d) - (Math.PI / 2d);
                        var major = i % 3 == 0;
                        var slot = i / 3;
                        var markHot = major && slot == hotSlot;
                        var inner = radius - (major ? 2f : 6f);
                        var outer = radius + (major ? 12f : 7f);
                        _g.DrawLine(
                            markHot ? hotPen : tick,
                            cx + (float)(Math.Cos(theta) * inner),
                            cy + (float)(Math.Sin(theta) * inner),
                            cx + (float)(Math.Cos(theta) * outer),
                            cy + (float)(Math.Sin(theta) * outer));
                        if (!major || face == null || !face.HasScale)
                        {
                            continue;
                        }

                        var labelR = radius - 30f;
                        DrawCentered(
                            face.MarkText(slot, 4),
                            markHot ? _strongFont : _kickerFont,
                            markHot ? hotBrush : muted,
                            (int)(cx + (float)(Math.Cos(theta) * labelR)),
                            (int)(cy + (float)(Math.Sin(theta) * labelR)));
                    }
                }
            }

            private void DrawTraversedPop(float cx, float cy, float radius, TatClockFace face, Color hot)
            {
                if (face == null || !face.HasScale)
                {
                    return;
                }

                var text = face.TraversedText;
                var size = _g.MeasureString(text, _kickerFont);
                var popR = Math.Max(14f, (size.Width / 2f) + 5f);
                var theta = (Math.Min(1d, Math.Max(0d, face.ConsumedFraction)) * Math.PI * 2d) - (Math.PI / 2d);
                var px = cx + (float)(Math.Cos(theta) * radius);
                var py = cy + (float)(Math.Sin(theta) * radius);
                using (var fill = new SolidBrush(hot))
                using (var ink = new SolidBrush(Color.White))
                {
                    _g.FillEllipse(fill, px - popR, py - popR, popR * 2f, popR * 2f);
                    DrawCentered(text, _kickerFont, ink, (int)px, (int)py);
                }
            }

            private void DrawCentered(string text, Font font, Brush brush, int cx, int cy)
            {
                var size = _g.MeasureString(text ?? string.Empty, font);
                _g.DrawString(text ?? string.Empty, font, brush, cx - (size.Width / 2f), cy - (size.Height / 2f));
            }

            private void FillRound(Rectangle box, Color color, int radius)
            {
                using (var path = Round(box, radius))
                using (var brush = new SolidBrush(color))
                {
                    _g.FillPath(brush, path);
                }
            }

            public void Dispose()
            {
                _numberFont.Dispose();
                _titleFont.Dispose();
                _sectionFont.Dispose();
                _bodyFont.Dispose();
                _smallFont.Dispose();
                _kickerFont.Dispose();
                _figureFont.Dispose();
                _strongFont.Dispose();
                _ink.Dispose();
                _muted.Dispose();
                _slate.Dispose();
                _body.Dispose();
                _teal.Dispose();
                _g.Dispose();
                _tall.Dispose();
            }
        }

        private static IList<string> ClockFacts(
            TicketSlaClockDto clock,
            double? measuredHours,
            string startLabel,
            DateTime? started,
            string endLabel,
            DateTime? ended)
        {
            var window = clock != null && clock.WindowBusinessHours.HasValue
                ? clock.WindowBusinessHours.Value.ToString("0.#", CultureInfo.InvariantCulture) + " h window"
                : "No window";
            var due = clock == null ? "Due —" : "Due " + When(clock.TargetDue);
            var measured = measuredHours.HasValue
                ? measuredHours.Value.ToString("0.#", CultureInfo.InvariantCulture) + " h measured"
                : startLabel + " " + When(started);
            var end = endLabel + " " + When(ended);
            return new[] { window, due, measured, end };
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
            public Color Color;
        }

        private static bool IsInternalAudit(TicketAuditLogDto row)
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

        private static Color AuditColor(string actionType, string newValue)
        {
            var next = newValue ?? string.Empty;
            if (string.Equals(actionType, "Rejection", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Rejected", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(185, 28, 28);
            }

            if (string.Equals(actionType, "Approval", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Closed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Resolved", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(21, 128, 61);
            }

            if (string.Equals(next, "Pending Approval", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "On Hold", StringComparison.OrdinalIgnoreCase)
                || string.Equals(next, "Approved (partial)", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(180, 83, 9);
            }

            if (string.Equals(actionType, "Created", StringComparison.OrdinalIgnoreCase)
                || string.Equals(actionType, "StatusChange", StringComparison.OrdinalIgnoreCase)
                || string.Equals(actionType, "Reassignment", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(14, 116, 144);
            }

            return Color.FromArgb(71, 85, 105);
        }

        private static TatClockFace Face(TicketSlaClockDto clock, double? measuredHours)
        {
            if (clock == null)
            {
                return measuredHours.HasValue
                    ? TatClockFace.Measured(measuredHours.Value, null, null)
                    : TatClockFace.NotStarted();
            }

            if (clock.StoppedAt.HasValue)
            {
                return measuredHours.HasValue
                    ? TatClockFace.Measured(measuredHours.Value, clock.BreachState, clock.WindowBusinessHours)
                    : TatClockFace.Stopped(clock.BreachState);
            }

            if (clock.PausedAt.HasValue)
            {
                return TatClockFace.Paused();
            }

            return TatClockFace.Running(clock.BreachState, clock.RemainingBusinessHours, clock.WindowBusinessHours);
        }

        private static TicketSlaClockDto FindClock(IList<TicketSlaClockDto> clocks, string metric)
        {
            if (clocks == null)
            {
                return null;
            }

            foreach (var clock in clocks)
            {
                if (clock != null && string.Equals(clock.MetricCode, metric, StringComparison.OrdinalIgnoreCase))
                {
                    return clock;
                }
            }

            return null;
        }

        private static Color FaceColor(string state)
        {
            if (state == "breached")
            {
                return Color.FromArgb(185, 28, 28);
            }

            if (state == "at-risk")
            {
                return Color.FromArgb(180, 83, 9);
            }

            if (state == "done")
            {
                return Color.FromArgb(21, 128, 61);
            }

            if (state == "paused" || state == "not-started")
            {
                return Color.FromArgb(100, 116, 139);
            }

            return Color.FromArgb(14, 116, 144);
        }

        private static string FaceLabel(string state)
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

        private static Color MarkColor(string state)
        {
            if (state == "missed" || state == "alert")
            {
                return Color.FromArgb(185, 28, 28);
            }

            if (state == "current" || state == "held")
            {
                return Color.FromArgb(180, 83, 9);
            }

            if (state == "reached")
            {
                return Color.FromArgb(21, 128, 61);
            }

            return Color.FromArgb(148, 163, 184);
        }

        private static Color StatusColor(string status)
        {
            if (string.Equals(status, "Closed", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(21, 128, 61);
            }

            if (string.Equals(status, "Resolved", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "In Progress", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(14, 116, 144);
            }

            if (string.Equals(status, "Pending Approval", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(180, 83, 9);
            }

            if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase)
                || string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(185, 28, 28);
            }

            return Color.FromArgb(51, 65, 85);
        }

        private static Color PriorityColor(string priority)
        {
            var text = priority ?? string.Empty;
            if (text.StartsWith("P1", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(185, 28, 28);
            }

            if (text.StartsWith("P2", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(194, 65, 12);
            }

            if (text.StartsWith("P3", StringComparison.OrdinalIgnoreCase))
            {
                return Color.FromArgb(29, 78, 216);
            }

            return Color.FromArgb(71, 85, 105);
        }

        private static GraphicsPath Round(Rectangle box, int radius)
        {
            var path = new GraphicsPath();
            var d = radius * 2;
            path.AddArc(box.X, box.Y, d, d, 180, 90);
            path.AddArc(box.Right - d, box.Y, d, d, 270, 90);
            path.AddArc(box.Right - d, box.Bottom - d, d, d, 0, 90);
            path.AddArc(box.X, box.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static string Category(TicketDetailDto ticket)
        {
            var path = Shown(ticket.CategoryName, string.Empty);
            if (!string.IsNullOrWhiteSpace(ticket.SubCategoryName))
            {
                path = (path.Length == 0 ? string.Empty : path + "  >  ") + ticket.SubCategoryName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(ticket.ItemName))
            {
                path = (path.Length == 0 ? string.Empty : path + "  >  ") + ticket.ItemName.Trim();
            }

            return path.Length == 0 ? "—" : path;
        }

        private static string Person(string name, string code)
        {
            var label = AuditTrailDisplay.ActorLabel(name, code);
            return label.Length == 0 ? "—" : label;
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

        private static bool IsMedium(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && value.IndexOf("medium", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static Color LevelBack(string value)
        {
            if (IsHigh(value))
            {
                return Color.FromArgb(185, 28, 28);
            }

            if (IsMedium(value))
            {
                return Color.FromArgb(180, 83, 9);
            }

            return Color.FromArgb(226, 232, 240);
        }

        private static Color LevelInk(string value)
        {
            return IsHigh(value) || IsMedium(value) ? Color.White : Color.FromArgb(15, 23, 42);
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

        private static string Format(float value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static byte[] Ascii(string text)
        {
            return Encoding.ASCII.GetBytes(text);
        }

        private static void Write(Stream output, string text)
        {
            var bytes = Ascii(text);
            output.Write(bytes, 0, bytes.Length);
        }
    }
}
