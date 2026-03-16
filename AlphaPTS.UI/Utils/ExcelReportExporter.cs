using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using ClosedXML.Excel;

namespace AlphaPTS.UI.Utils
{
    internal sealed class ExcelCardField
    {
        public ExcelCardField(string label, string value)
        {
            Label = label ?? string.Empty;
            Value = value ?? string.Empty;
        }

        public string Label { get; }
        public string Value { get; }
    }

    internal sealed class ExcelImageCard
    {
        public string Title { get; set; }
        public List<ExcelCardField> Fields { get; } = new List<ExcelCardField>();
        public string ImagePath { get; set; }
    }

    internal static class ExcelReportExporter
    {
        private const int DefaultFontSize = 9;
        private const int TitleFontSize = 13;

        public static void ExportTable(string filePath, string sheetName, string reportTitle, IList<string> headers, IList<IList<string>> rows)
        {
            if (headers == null) throw new ArgumentNullException(nameof(headers));
            if (rows == null) throw new ArgumentNullException(nameof(rows));

            filePath = EnsureXlsxExtension(filePath);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(sheetName) ? "Rapor" : sheetName);
                ws.Style.Font.FontName = "Calibri";
                ws.Style.Font.FontSize = DefaultFontSize;
                ws.SheetView.ZoomScale = 90;

                int colCount = Math.Max(1, headers.Count);

                // Title
                ws.Cell(1, 1).Value = reportTitle ?? "Rapor";
                ws.Range(1, 1, 1, colCount).Merge();
                ws.Range(1, 1, 1, colCount).Style.Font.Bold = true;
                ws.Range(1, 1, 1, colCount).Style.Font.FontSize = TitleFontSize;
                ws.Range(1, 1, 1, colCount).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(1, 1, 1, colCount).Style.Fill.BackgroundColor = XLColor.FromHtml("#0B5394");
                ws.Range(1, 1, 1, colCount).Style.Font.FontColor = XLColor.White;

                ws.Cell(2, 1).Value = "Oluşturulma: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
                ws.Range(2, 1, 2, colCount).Merge();
                ws.Range(2, 1, 2, colCount).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                // Header row
                for (int c = 0; c < headers.Count; c++)
                {
                    ws.Cell(4, c + 1).Value = headers[c] ?? string.Empty;
                }

                var headerRange = ws.Range(4, 1, 4, colCount);
                headerRange.Style.Font.Bold = true;
                headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9E1F2");
                headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

                // Data rows
                int rowIndex = 5;
                foreach (var row in rows)
                {
                    for (int c = 0; c < headers.Count; c++)
                    {
                        var value = (row != null && c < row.Count) ? row[c] : string.Empty;
                        ws.Cell(rowIndex, c + 1).Value = value ?? string.Empty;
                    }
                    rowIndex++;
                }

                var dataRange = ws.Range(5, 1, Math.Max(5, rowIndex - 1), colCount);
                dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
                dataRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
                ws.Columns(1, colCount).AdjustToContents(2, 60);
                ws.Columns(1, colCount).Style.Alignment.WrapText = false;

                workbook.SaveAs(filePath);
            }
        }

        public static void ExportImageCardsTwoPerRow(string filePath, string sheetName, string reportTitle, string systemName, IList<ExcelImageCard> cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));

            filePath = EnsureXlsxExtension(filePath);

            using (var workbook = new XLWorkbook())
            {
                var ws = workbook.Worksheets.Add(string.IsNullOrWhiteSpace(sheetName) ? "Rapor" : sheetName);
                ws.Style.Font.FontName = "Calibri";
                ws.Style.Font.FontSize = DefaultFontSize;
                ws.SheetView.ZoomScale = 90;

                // Layout: 2 cards per row.
                // Left: cols 1..8, Right: cols 10..17 (col 9 is gap)
                ws.Column(1).Width = 9; // label
                ws.Column(2).Width = 14; // value
                ws.Column(3).Width = 2;  // spacer
                ws.Column(4).Width = 14; // value 2 (optional)
                ws.Columns(5, 8).Width = 11; // image area

                ws.Column(9).Width = 2; // gap

                ws.Column(10).Width = 9;
                ws.Column(11).Width = 14;
                ws.Column(12).Width = 2;
                ws.Column(13).Width = 14;
                ws.Columns(14, 17).Width = 11;

                // Title row
                ws.Cell(1, 1).Value = reportTitle ?? "Rapor (Resimli)";
                ws.Range(1, 1, 1, 17).Merge();
                ws.Range(1, 1, 1, 17).Style.Font.Bold = true;
                ws.Range(1, 1, 1, 17).Style.Font.FontSize = TitleFontSize;
                ws.Range(1, 1, 1, 17).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Range(1, 1, 1, 17).Style.Fill.BackgroundColor = XLColor.FromHtml("#0B5394");
                ws.Range(1, 1, 1, 17).Style.Font.FontColor = XLColor.White;

                ws.Cell(3, 1).Value = "İşletme Adı: " + (systemName ?? "Plaka Tanıma Sistemi");
                ws.Range(3, 1, 3, 8).Merge();
                ws.Cell(3, 10).Value = DateTime.Now.ToString("dd MMMM yyyy dddd HH:mm:ss", new CultureInfo("tr-TR"));
                ws.Range(3, 10, 3, 17).Merge();
                ws.Range(3, 10, 3, 17).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                int startRow = 5;
                int cardHeight = 9; // rows per card block (more compact)
                int gapRows = 1;

                for (int i = 0; i < cards.Count; i += 2)
                {
                    var left = cards[i];
                    var right = (i + 1 < cards.Count) ? cards[i + 1] : null;

                    WriteCard(ws, startRow, 1, left, cardHeight);
                    if (right != null)
                        WriteCard(ws, startRow, 10, right, cardHeight);

                    // Set row heights for image
                    for (int r = 0; r < cardHeight; r++)
                    {
                        ws.Row(startRow + r).Height = 15;
                    }
                    ws.Row(startRow + 2).Height = 20;
                    ws.Row(startRow + 3).Height = 20;
                    ws.Row(startRow + 4).Height = 20;
                    ws.Row(startRow + 5).Height = 20;

                    startRow += cardHeight + gapRows;
                }

                ws.PageSetup.PageOrientation = XLPageOrientation.Landscape;
                ws.PageSetup.FitToPages(1, 0);

                workbook.SaveAs(filePath);
            }
        }

        private static void WriteCard(IXLWorksheet ws, int row, int startCol, ExcelImageCard card, int cardHeight)
        {
            if (card == null)
                return;

            int endCol = startCol + 7;
            int endRow = row + cardHeight - 1;

            var outer = ws.Range(row, startCol, endRow, endCol);
            outer.Style.Border.OutsideBorder = XLBorderStyleValues.Thick;
            outer.Style.Border.OutsideBorderColor = XLColor.FromHtml("#5B9BD5");
            outer.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            outer.Style.Border.InsideBorderColor = XLColor.FromHtml("#B4C6E7");
            outer.Style.Fill.BackgroundColor = XLColor.White;

            ws.Cell(row, startCol).Value = card.Title ?? string.Empty;
            ws.Range(row, startCol, row, endCol).Merge();
            ws.Range(row, startCol, row, endCol).Style.Font.Bold = true;
            ws.Range(row, startCol, row, endCol).Style.Fill.BackgroundColor = XLColor.FromHtml("#E7EFFA");

            int textRow = row + 1;
            foreach (var field in card.Fields)
            {
                if (textRow > endRow)
                    break;

                ws.Cell(textRow, startCol).Value = field.Label;
                ws.Cell(textRow, startCol).Style.Font.Bold = true;

                ws.Cell(textRow, startCol + 1).Value = field.Value;
                ws.Range(textRow, startCol + 1, textRow, startCol + 3).Merge();
                ws.Range(textRow, startCol + 1, textRow, startCol + 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                if (ShouldBoldValue(field.Label))
                    ws.Range(textRow, startCol + 1, textRow, startCol + 3).Style.Font.Bold = true;

                textRow++;
            }

            // Image area
            int imgStartCol = startCol + 4;
            int imgEndCol = startCol + 7;
            int imgStartRow = row + 1;
            int imgEndRow = row + cardHeight - 2;

            var imgArea = ws.Range(imgStartRow, imgStartCol, imgEndRow, imgEndCol);
            imgArea.Merge();
            imgArea.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            imgArea.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            imgArea.Style.Fill.BackgroundColor = XLColor.FromHtml("#F7F7F7");

            var resolvedPath = ImagePathHelper.ResolveExistingPath(card.ImagePath);
            if (string.IsNullOrWhiteSpace(resolvedPath) || !File.Exists(resolvedPath))
            {
                imgArea.Value = "Resim yok";
                imgArea.Style.Font.Italic = true;
                return;
            }

            try
            {
                var picture = ws.AddPicture(resolvedPath);
                picture.MoveTo(ws.Cell(imgStartRow, imgStartCol), new Point(4, 4));
                picture.WithSize(260, 150);
            }
            catch
            {
                imgArea.Value = "Resim okunamadı";
                imgArea.Style.Font.Italic = true;
            }
        }

        private static bool ShouldBoldValue(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return false;

            var l = label.Trim();
            return ContainsIgnoreCase(l, "Plaka") ||
                   ContainsIgnoreCase(l, "Tarih") ||
                   ContainsIgnoreCase(l, "Saat") ||
                   ContainsIgnoreCase(l, "Kapı Adı") ||
                   ContainsIgnoreCase(l, "Kapı Tipi") ||
                   ContainsIgnoreCase(l, "Giriş") ||
                   ContainsIgnoreCase(l, "Çıkış") ||
                   ContainsIgnoreCase(l, "Durumu") ||
                   ContainsIgnoreCase(l, "İşlem") ||
                   ContainsIgnoreCase(l, "Renk") ||
                   ContainsIgnoreCase(l, "Marka") ||
                   ContainsIgnoreCase(l, "Model");
        }

        private static bool ContainsIgnoreCase(string source, string term)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(term))
                return false;

            return source.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string EnsureXlsxExtension(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                return filePath;

            var ext = Path.GetExtension(filePath);
            if (string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
                return filePath;

            return Path.ChangeExtension(filePath, ".xlsx");
        }
    }
}
