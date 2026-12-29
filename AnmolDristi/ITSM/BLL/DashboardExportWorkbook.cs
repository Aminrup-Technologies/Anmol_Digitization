// ========================================================================
// When: 2026-12-29
// What: Writes DashboardExportRules sheets to .xlsx with ClosedXML.
// Why: Text is always stored as text, never parsed, and formula-like text
//      also gets the quote prefix. Numbers and dates stay typed.
// ========================================================================

using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;

namespace AnmolDristi.ITSM.BLL
{
    public static class DashboardExportWorkbook
    {
        public static byte[] Write(IList<DashboardExportSheet> sheets)
        {
            using (var workbook = new XLWorkbook())
            using (var stream = new MemoryStream())
            {
                foreach (var sheet in sheets)
                {
                    WriteSheet(workbook.Worksheets.Add(DashboardExportRules.SheetName(sheet.Name)), sheet);
                }

                workbook.SaveAs(stream);
                return stream.ToArray();
            }
        }

        private static void WriteSheet(IXLWorksheet ws, DashboardExportSheet sheet)
        {
            var columns = sheet.Headers.Count;
            var widths = new int[columns];
            for (var c = 0; c < columns; c++)
            {
                ws.Cell(1, c + 1).SetValue(sheet.Headers[c]);
                widths[c] = sheet.Headers[c].Length;
            }

            var header = ws.Range(1, 1, 1, columns);
            header.Style.Font.Bold = true;
            header.Style.Font.FontColor = XLColor.FromHtml("#0F2A4D");
            header.Style.Fill.BackgroundColor = XLColor.FromHtml("#DFE8F5");

            for (var r = 0; r < sheet.Rows.Count; r++)
            {
                var row = sheet.Rows[r];
                for (var c = 0; c < columns && c < row.Length; c++)
                {
                    widths[c] = Math.Max(widths[c], WriteCell(ws.Cell(r + 2, c + 1), row[c]));
                }

                if (row.Length > 0 && ("Total".Equals(row[0]) || "Scope total".Equals(row[0])))
                {
                    ws.Range(r + 2, 1, r + 2, columns).Style.Font.Bold = true;
                }
            }

            if (sheet.Rows.Count == 0)
            {
                ws.Cell(2, 1).SetValue("No rows");
            }

            for (var c = 0; c < columns; c++)
            {
                ws.Column(c + 1).Width = Math.Min(60, Math.Max(10, widths[c] + 3));
            }

            ws.SheetView.FreezeRows(1);
        }

        private static int WriteCell(IXLCell cell, object value)
        {
            if (value == null)
            {
                return 0;
            }

            if (value is int)
            {
                cell.SetValue((int)value);
                return 8;
            }

            var number = value as DashboardExportNumber;
            if (number != null)
            {
                cell.SetValue(number.Value);
                cell.Style.NumberFormat.Format = number.Format;
                return 8;
            }

            if (value is DateTime)
            {
                var date = (DateTime)value;
                cell.SetValue(date);
                cell.Style.DateFormat.Format = date.TimeOfDay == TimeSpan.Zero
                    ? DashboardExportRules.DateFormat
                    : DashboardExportRules.DateTimeFormat;
                return 18;
            }

            var text = DashboardExportRules.CleanText(Convert.ToString(value));
            if (text.Length == 0)
            {
                return 0;
            }

            cell.SetValue(text);
            if (DashboardExportRules.IsFormulaLike(text))
            {
                cell.Style.IncludeQuotePrefix = true;
            }

            return text.Length;
        }
    }
}
