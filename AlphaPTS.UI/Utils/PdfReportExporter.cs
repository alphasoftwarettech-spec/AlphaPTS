using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace AlphaPTS.UI.Utils
{
    internal static class PdfReportExporter
    {
        public static void ExportTable(string filePath, string reportTitle, IList<string> headers, IList<IList<string>> rows)
        {
            if (headers == null) throw new ArgumentNullException(nameof(headers));
            if (rows == null) throw new ArgumentNullException(nameof(rows));

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var document = new Document(PageSize.A4.Rotate(), 20, 20, 20, 20))
                {
                    PdfWriter.GetInstance(document, fs);
                    document.Open();

                    var titleFont = CreateFont(14, true);
                    var headerFont = CreateFont(8, true);
                    var cellFont = CreateFont(7, false);

                    document.Add(new Paragraph(reportTitle ?? "Rapor", titleFont));
                    document.Add(new Paragraph("Oluşturulma: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture), cellFont));
                    document.Add(new Paragraph(" "));

                    var table = new PdfPTable(Math.Max(1, headers.Count));
                    table.WidthPercentage = 100;

                    foreach (var header in headers)
                    {
                        var cell = new PdfPCell(new Phrase(header ?? string.Empty, headerFont))
                        {
                            BackgroundColor = new BaseColor(217, 225, 242),
                            HorizontalAlignment = Element.ALIGN_CENTER,
                            VerticalAlignment = Element.ALIGN_MIDDLE,
                            Padding = 4
                        };
                        table.AddCell(cell);
                    }

                    foreach (var row in rows)
                    {
                        for (int c = 0; c < headers.Count; c++)
                        {
                            var value = (row != null && c < row.Count) ? (row[c] ?? string.Empty) : string.Empty;
                            var cell = new PdfPCell(new Phrase(value, cellFont))
                            {
                                HorizontalAlignment = Element.ALIGN_LEFT,
                                VerticalAlignment = Element.ALIGN_MIDDLE,
                                Padding = 3
                            };
                            table.AddCell(cell);
                        }
                    }

                    document.Add(table);
                    document.Close();
                }
            }
        }

        public static void ExportImageCardsTwoPerRow(string filePath, string reportTitle, string systemName, IList<ExcelImageCard> cards)
        {
            if (cards == null) throw new ArgumentNullException(nameof(cards));

            using (var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                using (var document = new Document(PageSize.A4.Rotate(), 18, 18, 18, 18))
                {
                    PdfWriter.GetInstance(document, fs);
                    document.Open();

                    var titleFont = CreateFont(14, true);
                    var metaFont = CreateFont(9, false);
                    var labelFont = CreateFont(9, true);
                    var valueFont = CreateFont(9, false);
                    var valueBoldFont = CreateFont(9, true);

                    document.Add(new Paragraph(reportTitle ?? "Rapor (Resimli)", titleFont));
                    document.Add(new Paragraph("İşletme Adı: " + (systemName ?? "Plaka Tanıma Sistemi"), metaFont));
                    document.Add(new Paragraph(DateTime.Now.ToString("dd MMMM yyyy dddd HH:mm:ss", new CultureInfo("tr-TR")), metaFont));
                    document.Add(new Paragraph(" "));

                    // Build per-row tables to prevent "half-row" page splits (which cause empty gaps).
                    for (int i = 0; i < cards.Count; i += 2)
                    {
                        var rowTable = new PdfPTable(2) { WidthPercentage = 100, SplitLate = false, SplitRows = false, KeepTogether = true };
                        rowTable.SetWidths(new float[] { 1f, 1f });

                        var left = cards[i];
                        var leftCell = new PdfPCell(BuildCardTable(left, labelFont, valueFont, valueBoldFont))
                        {
                            Padding = 6,
                            BorderWidth = 1.5f,
                            BorderColor = new BaseColor(91, 155, 213)
                        };

                        if (i + 1 >= cards.Count)
                        {
                            leftCell.Colspan = 2;
                            rowTable.AddCell(leftCell);
                        }
                        else
                        {
                            var right = cards[i + 1];
                            var rightCell = new PdfPCell(BuildCardTable(right, labelFont, valueFont, valueBoldFont))
                            {
                                Padding = 6,
                                BorderWidth = 1.5f,
                                BorderColor = new BaseColor(91, 155, 213)
                            };

                            rowTable.AddCell(leftCell);
                            rowTable.AddCell(rightCell);
                        }

                        rowTable.SpacingBefore = 4f;
                        rowTable.SpacingAfter = 8f;
                        document.Add(rowTable);
                    }

                    document.Close();
                }
            }
        }

        private static PdfPTable BuildCardTable(ExcelImageCard card, iTextSharp.text.Font labelFont, iTextSharp.text.Font valueFont, iTextSharp.text.Font valueBoldFont)
        {
            var table = new PdfPTable(2) { WidthPercentage = 100 };
            // Give image a bit more room to avoid overflow into text.
            table.SetWidths(new float[] { 0.58f, 0.42f });
            table.SplitLate = false;
            table.SplitRows = true;

            var headerCell = new PdfPCell(new Phrase(card?.Title ?? "Kayıt", CreateFont(10, true)))
            {
                Colspan = 2,
                BackgroundColor = new BaseColor(231, 239, 250),
                Padding = 5
            };
            table.AddCell(headerCell);

            // Left: fields
            var fieldsTable = new PdfPTable(2) { WidthPercentage = 100 };
            fieldsTable.SetWidths(new float[] { 0.38f, 0.62f });

            if (card != null)
            {
                foreach (var field in card.Fields)
                {
                    fieldsTable.AddCell(new PdfPCell(new Phrase(field.Label ?? "", labelFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                    var bold = ShouldBoldValue(field.Label);
                    var displayValue = TranslateValueByLabel(field.Label, field.Value);
                    fieldsTable.AddCell(new PdfPCell(new Phrase(displayValue ?? "", bold ? valueBoldFont : valueFont)) { Border = Rectangle.NO_BORDER, Padding = 2 });
                }
            }

            table.AddCell(new PdfPCell(fieldsTable)
            {
                Border = Rectangle.NO_BORDER,
                PaddingRight = 6,
                VerticalAlignment = Element.ALIGN_TOP
            });

            // Right: image
            var resolved = ImagePathHelper.ResolveExistingPath(card?.ImagePath);
            if (!string.IsNullOrWhiteSpace(resolved) && File.Exists(resolved))
            {
                try
                {
                    var img = iTextSharp.text.Image.GetInstance(resolved);
                    // Keep the image smaller than the column width to avoid overlay.
                    img.ScaleToFit(200, 130);
                    img.Alignment = Element.ALIGN_CENTER;

                    var imgCell = new PdfPCell(img, true)
                    {
                        Border = Rectangle.NO_BORDER,
                        PaddingLeft = 6,
                        PaddingRight = 2,
                        PaddingTop = 2,
                        PaddingBottom = 2,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        VerticalAlignment = Element.ALIGN_MIDDLE,
                        MinimumHeight = 150
                    };
                    table.AddCell(imgCell);
                    return table;
                }
                catch
                {
                    var imgCell = new PdfPCell(new Phrase("Resim okunamadı", valueFont))
                    {
                        Border = Rectangle.NO_BORDER,
                        PaddingLeft = 6,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        VerticalAlignment = Element.ALIGN_MIDDLE,
                        MinimumHeight = 150
                    };
                    table.AddCell(imgCell);
                    return table;
                }
            }
            var noImgCell = new PdfPCell(new Phrase("Resim yok", valueFont))
            {
                Border = Rectangle.NO_BORDER,
                PaddingLeft = 6,
                HorizontalAlignment = Element.ALIGN_CENTER,
                VerticalAlignment = Element.ALIGN_MIDDLE,
                MinimumHeight = 150
            };
            table.AddCell(noImgCell);
            return table;
        }

        private static string TranslateValueByLabel(string label, string value)
        {
            if (string.IsNullOrWhiteSpace(label) || string.IsNullOrWhiteSpace(value))
                return value;

            var l = label.Trim();
            if (ContainsIgnoreCase(l, "Renk"))
                return VehicleLocalizationHelper.TranslateColor(value);

            if (ContainsIgnoreCase(l, "Marka") && !ContainsIgnoreCase(l, "Model"))
                return VehicleLocalizationHelper.TranslateVehicleType(value);

            if (ContainsIgnoreCase(l, "Marka") && ContainsIgnoreCase(l, "Model"))
            {
                // Try to translate the first token as vehicle type (e.g., "SaloonCar Corolla").
                var parts = value.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    return value;

                var translatedFirst = VehicleLocalizationHelper.TranslateVehicleType(parts[0]);
                return parts.Length == 1 ? translatedFirst : (translatedFirst + " " + parts[1]);
            }

            return value;
        }

        private static iTextSharp.text.Font CreateFont(float size, bool bold)
        {
            try
            {
                var arialPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf");
                if (File.Exists(arialPath))
                {
                    var baseFont = BaseFont.CreateFont(arialPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                    return new iTextSharp.text.Font(baseFont, size, bold ? iTextSharp.text.Font.BOLD : iTextSharp.text.Font.NORMAL, BaseColor.BLACK);
                }
            }
            catch
            {
                // fallback below
            }

            return FontFactory.GetFont(bold ? FontFactory.HELVETICA_BOLD : FontFactory.HELVETICA, size);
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
    }
}
