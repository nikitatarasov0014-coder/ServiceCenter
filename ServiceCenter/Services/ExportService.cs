using System.Diagnostics;
using System.Globalization;
using ClosedXML.Excel;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServiceCenter.Models;
using PdfDocument = QuestPDF.Fluent.Document;

namespace ServiceCenter.Services;

public static class ExportService
{
    public const string Organization = "Сервисный центр «ТехноСервис»";
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");
    private static bool _pdfReady;

    static ExportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static void EnsurePdfFonts()
    {
        if (_pdfReady) return;
        _pdfReady = true;
        try
        {
            var dir = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
            foreach (var f in new[] { "times.ttf", "timesbd.ttf", "timesi.ttf", "arial.ttf", "arialbd.ttf" })
            {
                var p = Path.Combine(dir, f);
                if (File.Exists(p))
                {
                    using var s = File.OpenRead(p);
                    FontManager.RegisterFont(s);
                }
            }
        }
        catch { }
    }

    private static string OutPath(string baseName, string ext)
    {
        AppPaths.EnsureDirectories();
        var invalid = Path.GetInvalidFileNameChars();
        var clean = new string(baseName.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return Path.Combine(AppPaths.BaseDir, clean + ext);
    }

    public static void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { AuditService.LogError(ex, "Открытие файла " + path); }
    }

    // ===================== Квитанция с QR-кодом =====================

    public static string ExportReceiptPdf(RepairOrder order)
    {
        EnsurePdfFonts();
        var path = OutPath($"Квитанция_{order.Number}", ".pdf");
        var org = Organization;

        string qrContent = $"КВ-НОМЕР:{order.Number}|ДАТА:{order.Date:dd.MM.yyyy}|КЛИЕНТ:{order.ClientName}";
        using var qrGenerator = new QRCoder.QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(qrContent, QRCoder.QRCodeGenerator.ECCLevel.M);
        using var qrCode = new QRCoder.PngByteQRCode(qrData);
        byte[] qrImageBytes = qrCode.GetGraphic(5);

        PdfDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(25);
                page.DefaultTextStyle(t => t.FontFamily("Times New Roman").FontSize(10).FontColor(Colors.Black));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(org).FontSize(12).Bold();
                    col.Item().AlignCenter().Text("г. Барнаул, ул. Эмилии Алексеевой, 84").FontSize(9);
                    col.Item().PaddingTop(8).AlignCenter().Text("АКТ ПРИЁМА-ПЕРЕДАЧИ № " + order.Number)
                        .FontSize(13).Bold();
                    col.Item().AlignCenter().Text($"от {order.DateText}").FontSize(11);
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Table(info =>
                        {
                            info.ColumnsDefinition(c => { c.ConstantColumn(140); c.RelativeColumn(); });
                            void Row(string label, string value)
                            {
                                info.Cell().PaddingVertical(1.5f).Text(label + ":").Bold();
                                info.Cell().PaddingVertical(1.5f).Text(value);
                            }
                            Row("Клиент (ФИО)", order.ClientName);
                            Row("Телефон", order.ClientPhone);
                            Row("Устройство", order.DeviceInfo);
                            Row("Серийный номер", string.IsNullOrWhiteSpace(order.SerialNumber) ? "—" : order.SerialNumber!);
                            Row("Заявленный дефект", order.Defect);
                            Row("Комплектация", string.IsNullOrWhiteSpace(order.Complectation) ? "—" : order.Complectation!);
                            Row("Статус", order.StatusName);
                        });
                        row.ConstantItem(80).Image(qrImageBytes).FitWidth();
                    });

                    col.Item().PaddingTop(10).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(26);
                            c.ConstantColumn(60);
                            c.RelativeColumn();
                            c.ConstantColumn(50);
                            c.ConstantColumn(60);
                            c.ConstantColumn(64);
                            c.ConstantColumn(74);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Element(Head).AlignCenter().Text("№");
                            h.Cell().Element(Head).AlignCenter().Text("Тип");
                            h.Cell().Element(Head).Text("Наименование");
                            h.Cell().Element(Head).AlignCenter().Text("Ед.");
                            h.Cell().Element(Head).AlignRight().Text("Кол-во");
                            h.Cell().Element(Head).AlignRight().Text("Цена, руб.");
                            h.Cell().Element(Head).AlignRight().Text("Сумма, руб.");
                        });
                        var n = 0;
                        foreach (var item in order.Items)
                        {
                            n++;
                            var unit = item.ItemType == LineKinds.Service ? "усл" : "шт";
                            table.Cell().Element(Body).AlignCenter().Text(n.ToString());
                            table.Cell().Element(Body).AlignCenter().Text(item.TypeName);
                            table.Cell().Element(Body).Text(item.ItemName);
                            table.Cell().Element(Body).AlignCenter().Text(unit);
                            table.Cell().Element(Body).AlignRight().Text(Fmt.QtyText(item.Quantity));
                            table.Cell().Element(Body).AlignRight().Text(Fmt.MoneyText(item.Price));
                            table.Cell().Element(Body).AlignRight().Text(Fmt.MoneyText(item.Sum));
                        }
                        table.Cell().ColumnSpan(6).Element(Total).AlignRight().Text("ИТОГО:").Bold();
                        table.Cell().Element(Total).AlignRight().Text(Fmt.MoneyText(order.TotalSum)).Bold();
                    });

                    col.Item().PaddingTop(8).Text($"Всего позиций: {order.Items.Count}, на сумму {Fmt.MoneyText(order.TotalSum)} руб.");
                    col.Item().PaddingTop(3).Text(AmountInWords(order.TotalSum));

                    col.Item().PaddingTop(10).Table(g =>
                    {
                        g.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                        g.Cell().Border(0.5f).Padding(5).Text($"Гарантийный срок: {order.WarrantyMonths} мес.").Bold();
                        g.Cell().Border(0.5f).Padding(5).Text($"Гарантия действует до: {order.Date.AddMonths(order.WarrantyMonths):dd.MM.yyyy}").Bold();
                    });

                    col.Item().PaddingTop(10).Text("Условия:");
                    col.Item().Text("— Диагностика проводится в течение 1–3 рабочих дней.");
                    col.Item().Text("— Хранение устройства после готовности — 30 дней бесплатно.");
                    col.Item().Text("— По истечении срока хранения взимается плата 50 руб./день.");

                    col.Item().PaddingTop(20).Row(row =>
                    {
                        row.RelativeItem().Text(t =>
                        {
                            t.Span("Приёмщик: ").FontSize(10);
                            t.Span("____________________ / ____________________ /").FontSize(10);
                        });
                        row.RelativeItem().PaddingLeft(20).Text(t =>
                        {
                            t.Span("Клиент: ").FontSize(10);
                            t.Span("____________________ / ____________________ /").FontSize(10);
                        });
                    });
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                    t.Span("Страница "); t.CurrentPageNumber(); t.Span(" из "); t.TotalPages();
                });
            });
        }).GeneratePdf(path);
        return path;
    }

    // ===================== Акт выполненных работ =====================

    public static string ExportActPdf(RepairOrder order)
    {
        EnsurePdfFonts();
        var path = OutPath($"Акт_{order.Number}", ".pdf");
        var org = Organization;

        PdfDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(25);
                page.DefaultTextStyle(t => t.FontFamily("Times New Roman").FontSize(10).FontColor(Colors.Black));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(org).FontSize(12).Bold();
                    col.Item().PaddingTop(8).AlignCenter().Text("АКТ ВЫПОЛНЕННЫХ РАБОТ № " + order.Number)
                        .FontSize(13).Bold();
                    col.Item().AlignCenter().Text($"от {DateTime.Now:dd.MM.yyyy}").FontSize(11);
                });

                page.Content().PaddingTop(10).Column(col =>
                {
                    col.Item().Table(info =>
                    {
                        info.ColumnsDefinition(c => { c.ConstantColumn(140); c.RelativeColumn(); });
                        void Row(string label, string value)
                        {
                            info.Cell().PaddingVertical(1.5f).Text(label + ":").Bold();
                            info.Cell().PaddingVertical(1.5f).Text(value);
                        }
                        Row("Клиент", order.ClientName);
                        Row("Телефон", order.ClientPhone);
                        Row("Устройство", order.DeviceInfo);
                        Row("Серийный номер", string.IsNullOrWhiteSpace(order.SerialNumber) ? "—" : order.SerialNumber!);
                    });

                    col.Item().PaddingTop(10).Text("Выполненные работы и установленные запчасти:").Bold();
                    col.Item().PaddingTop(5).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(26);
                            c.ConstantColumn(60);
                            c.RelativeColumn();
                            c.ConstantColumn(50);
                            c.ConstantColumn(60);
                            c.ConstantColumn(64);
                            c.ConstantColumn(74);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Element(Head).AlignCenter().Text("№");
                            h.Cell().Element(Head).AlignCenter().Text("Тип");
                            h.Cell().Element(Head).Text("Наименование");
                            h.Cell().Element(Head).AlignCenter().Text("Ед.");
                            h.Cell().Element(Head).AlignRight().Text("Кол-во");
                            h.Cell().Element(Head).AlignRight().Text("Цена, руб.");
                            h.Cell().Element(Head).AlignRight().Text("Сумма, руб.");
                        });
                        var n = 0;
                        foreach (var item in order.Items)
                        {
                            n++;
                            var unit = item.ItemType == LineKinds.Service ? "усл" : "шт";
                            table.Cell().Element(Body).AlignCenter().Text(n.ToString());
                            table.Cell().Element(Body).AlignCenter().Text(item.TypeName);
                            table.Cell().Element(Body).Text(item.ItemName);
                            table.Cell().Element(Body).AlignCenter().Text(unit);
                            table.Cell().Element(Body).AlignRight().Text(Fmt.QtyText(item.Quantity));
                            table.Cell().Element(Body).AlignRight().Text(Fmt.MoneyText(item.Price));
                            table.Cell().Element(Body).AlignRight().Text(Fmt.MoneyText(item.Sum));
                        }
                        table.Cell().ColumnSpan(6).Element(Total).AlignRight().Text("ИТОГО:").Bold();
                        table.Cell().Element(Total).AlignRight().Text(Fmt.MoneyText(order.TotalSum)).Bold();
                    });

                    col.Item().PaddingTop(10).Text($"Всего позиций: {order.Items.Count}, на сумму {Fmt.MoneyText(order.TotalSum)} руб.");
                    col.Item().PaddingTop(3).Text(AmountInWords(order.TotalSum));
                    col.Item().PaddingTop(20).Text("Работы выполнены полностью и в срок. Клиент претензий по объёму, качеству и срокам не имеет.");
                    col.Item().PaddingTop(30).Row(row =>
                    {
                        row.RelativeItem().Text("Исполнитель: ____________________ / ____________________ /");
                        row.RelativeItem().PaddingLeft(20).Text("Клиент: ____________________ / ____________________ /");
                    });
                    col.Item().PaddingTop(14).Text("М.П.").FontSize(10);
                });

                page.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                    t.Span("Страница "); t.CurrentPageNumber(); t.Span(" из "); t.TotalPages();
                });
            });
        }).GeneratePdf(path);
        return path;
    }

    // ===================== Остатки =====================

    public static string ExportStockPdf(List<StockRow> rows, DateTime date, string filterText)
    {
        EnsurePdfFonts();
        var path = OutPath($"Остатки_{date:yyyy-MM-dd}", ".pdf");
        PdfDocument.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(22);
                page.DefaultTextStyle(t => t.FontFamily("Times New Roman").FontSize(9).FontColor(Colors.Black));
                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(Organization).FontSize(10).Bold();
                    col.Item().PaddingTop(4).AlignCenter().Text($"ВЕДОМОСТЬ ОСТАТКОВ ЗАПЧАСТЕЙ на {date:dd.MM.yyyy}").FontSize(13).Bold();
                    col.Item().AlignCenter().Text(filterText).FontSize(9).FontColor(Colors.Grey.Darken2);
                });
                page.Content().PaddingTop(8).Column(col =>
                {
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(95); c.ConstantColumn(62); c.RelativeColumn();
                            c.ConstantColumn(45); c.ConstantColumn(62); c.ConstantColumn(62); c.ConstantColumn(66); c.ConstantColumn(48);
                        });
                        table.Header(h =>
                        {
                            h.Cell().Element(Head).Text("Артикул"); h.Cell().Element(Head).Text("Запчасть");
                            h.Cell().Element(Head).Text("Категория"); h.Cell().Element(Head).AlignCenter().Text("Остаток");
                            h.Cell().Element(Head).AlignRight().Text("Мин. запас"); h.Cell().Element(Head).AlignRight().Text("Отклонение");
                            h.Cell().Element(Head).AlignCenter().Text("Ниже нормы");
                        });
                        foreach (var r in rows)
                        {
                            var low = r.IsLow;
                            table.Cell().Element(Body).Text(r.Sku);
                            table.Cell().Element(Body).Text(r.SparePartName);
                            table.Cell().Element(Body).Text(r.Category);
                            table.Cell().Element(Body).AlignRight().Text(Fmt.QtyText(r.Quantity));
                            table.Cell().Element(Body).AlignRight().Text(Fmt.QtyText(r.MinStock));
                            table.Cell().Element(Body).AlignRight().Text((r.Deviation > 0 ? "+" : "") + Fmt.QtyText(r.Deviation))
                                .FontColor(low ? Colors.Red.Darken2 : Colors.Green.Darken2);
                            table.Cell().Element(Body).AlignCenter().Text(low ? "Да" : "Нет")
                                .FontColor(low ? Colors.Red.Darken2 : Colors.Black).Bold();
                        }
                    });
                    col.Item().PaddingTop(6).Text($"Позиций в ведомости: {rows.Count}, из них ниже минимального запаса: {rows.Count(x => x.IsLow)}.");
                });
                page.Footer().AlignCenter().Text(t => { t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1)); t.Span("Страница "); t.CurrentPageNumber(); t.Span(" из "); t.TotalPages(); });
            });
        }).GeneratePdf(path);
        return path;
    }

    public static string ExportStockXlsx(List<StockRow> rows, DateTime date, string filterText)
    {
        var path = OutPath($"Остатки_{date:yyyy-MM-dd}", ".xlsx");
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Остатки");
        ws.Cell(1, 1).Value = Organization;
        ws.Range(1, 1, 1, 7).Merge().Style.Font.SetBold().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        ws.Cell(2, 1).Value = $"Ведомость остатков запчастей на {date:dd.MM.yyyy}";
        ws.Range(2, 1, 2, 7).Merge().Style.Font.SetBold().Font.SetFontSize(13).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var headers = new[] { "Артикул", "Запчасть", "Категория", "Остаток", "Мин. запас", "Отклонение", "Ниже нормы" };
        const int hr = 4;
        for (var i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(hr, i + 1); c.Value = headers[i];
            c.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E2E8F0")).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
        var r = hr + 1;
        foreach (var x in rows)
        {
            ws.Cell(r, 1).Value = x.Sku; ws.Cell(r, 2).Value = x.SparePartName; ws.Cell(r, 3).Value = x.Category;
            ws.Cell(r, 4).Value = (double)x.Quantity; ws.Cell(r, 5).Value = (double)x.MinStock; ws.Cell(r, 6).Value = (double)x.Deviation;
            ws.Cell(r, 7).Value = x.IsLow ? "Да" : "Нет";
            if (x.IsLow) { ws.Cell(r, 6).Style.Font.FontColor = XLColor.FromHtml("#B91C1C"); ws.Cell(r, 7).Style.Font.FontColor = XLColor.FromHtml("#B91C1C"); ws.Cell(r, 7).Style.Font.SetBold(); }
            r++;
        }
        ws.Cell(r + 1, 1).Value = $"Позиций: {rows.Count}, ниже минимального запаса: {rows.Count(x => x.IsLow)}";
        ws.Range(r + 1, 1, r + 1, 7).Merge().Style.Font.SetBold();
        ws.Column(1).Width = 13; ws.Column(2).Width = 42; ws.Column(3).Width = 22;
        ws.Column(4).Width = 11; ws.Column(5).Width = 11; ws.Column(6).Width = 12; ws.Column(7).Width = 12;
        wb.SaveAs(path);
        return path;
    }

    // ===================== Отчёт по выручке =====================

    public static string ExportRevenueXlsx(List<RevenueRow> rows, DateTime from, DateTime to)
    {
        var path = OutPath($"Выручка_{from:yyyy-MM-dd}_{to:yyyy-MM-dd}", ".xlsx");
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Выручка");
        ws.Cell(1, 1).Value = Organization;
        ws.Range(1, 1, 1, 5).Merge().Style.Font.SetBold().Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        ws.Cell(2, 1).Value = $"Отчёт по выручке с {from:dd.MM.yyyy} по {to:dd.MM.yyyy}";
        ws.Range(2, 1, 2, 5).Merge().Style.Font.SetBold().Font.SetFontSize(13).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var headers = new[] { "Мастер", "Кол-во заказов", "Сумма работ", "Сумма запчастей", "Итого" };
        const int hr = 4;
        for (var i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(hr, i + 1); c.Value = headers[i];
            c.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E2E8F0")).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
        var r = hr + 1;
        foreach (var x in rows)
        {
            ws.Cell(r, 1).Value = x.MasterName; ws.Cell(r, 2).Value = x.OrderCount;
            ws.Cell(r, 3).Value = (double)x.ServicesSum; ws.Cell(r, 4).Value = (double)x.PartsSum; ws.Cell(r, 5).Value = (double)x.Total;
            ws.Range(r, 3, r, 5).Style.NumberFormat.Format = "#,##0.00";
            r++;
        }
        ws.Cell(r + 1, 1).Value = $"Всего заказов: {rows.Sum(x => x.OrderCount)}, выручка: {rows.Sum(x => x.Total):N2} руб.";
        ws.Range(r + 1, 1, r + 1, 5).Merge().Style.Font.SetBold();
        ws.Column(1).Width = 22; ws.Column(2).Width = 15; ws.Column(3).Width = 14; ws.Column(4).Width = 16; ws.Column(5).Width = 14;
        wb.SaveAs(path);
        return path;
    }

    // ===================== Журнал операций =====================

    public static string ExportAuditXlsx(List<AuditEntry> entries)
    {
        AppPaths.EnsureDirectories();
        var path = Path.Combine(AppPaths.BaseDir, $"Журнал_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx");
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Журнал");
        ws.Cell(1, 1).Value = "Журнал действий пользователей";
        ws.Range(1, 1, 1, 7).Merge().Style.Font.SetBold().Font.SetFontSize(13).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);

        var headers = new[] { "№", "Дата и время", "Пользователь", "Роль", "Операция", "Объект", "Результат" };
        const int hr = 3;
        for (var i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(hr, i + 1); c.Value = headers[i];
            c.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.FromHtml("#E2E8F0")).Alignment.SetHorizontal(XLAlignmentHorizontalValues.Center);
        }
        var r = hr + 1;
        foreach (var e in entries)
        {
            ws.Cell(r, 1).Value = e.Number; ws.Cell(r, 2).Value = e.DateText; ws.Cell(r, 3).Value = e.Login;
            ws.Cell(r, 4).Value = e.Role; ws.Cell(r, 5).Value = e.Action; ws.Cell(r, 6).Value = e.Object; ws.Cell(r, 7).Value = e.Result;
            r++;
        }
        ws.Column(1).Width = 6; ws.Column(2).Width = 20; ws.Column(3).Width = 14; ws.Column(4).Width = 18;
        ws.Column(5).Width = 34; ws.Column(6).Width = 40; ws.Column(7).Width = 40;
        wb.SaveAs(path);
        return path;
    }

    // ===================== Вспомогательные методы =====================

    private static IContainer Head(IContainer c) =>
        c.Background(Colors.Grey.Lighten2).Border(0.5f).BorderColor(Colors.Grey.Darken1)
            .PaddingVertical(4).PaddingHorizontal(3);

    private static IContainer Body(IContainer c) =>
        c.Border(0.5f).BorderColor(Colors.Grey.Darken1).PaddingVertical(3).PaddingHorizontal(3);

    private static IContainer Total(IContainer c) =>
        c.Border(0.5f).BorderColor(Colors.Grey.Darken1).PaddingVertical(4).PaddingHorizontal(3).Background(Colors.Grey.Lighten4);

    public static string AmountInWords(decimal amount)
    {
        var rub = (long)Math.Floor(Math.Abs(amount));
        var kop = (int)Math.Round((Math.Abs(amount) - rub) * 100);
        static string Plural(long n, string one, string few, string many)
        {
            var n10 = n % 10; var n100 = n % 100;
            if (n10 == 1 && n100 != 11) return one;
            if (n10 >= 2 && n10 <= 4 && (n100 < 12 || n100 > 14)) return few;
            return many;
        }
        var triads = new (long Div, string[] Forms)[]
        {
            (1_000_000_000, new[] { "миллиард", "миллиарда", "миллиардов" }),
            (1_000_000, new[] { "миллион", "миллиона", "миллионов" }),
            (1_000, new[] { "тысяча", "тысячи", "тысяч" }),
        };
        var words = new List<string>();
        var rest = rub;
        foreach (var (div, forms) in triads)
        {
            var part = rest / div;
            if (part == 0) continue;
            rest %= div;
            words.Add(NumberToWords(part, div == 1000 ? "f" : "m"));
            words.Add(Plural(part, forms[0], forms[1], forms[2]));
        }
        if (rub == 0) words.Add("ноль");
        else if (rest > 0) words.Add(NumberToWords(rest, "m"));
        var text = string.Join(" ", words).Trim();
        text = text.Length > 0 ? char.ToUpper(text[0], Ru) + text[1..] : text;
        var rubWord = Plural(rub, "рубль", "рубля", "рублей");
        var kopWord = Plural(kop, "копейка", "копейки", "копеек");
        return $"{text} {rubWord} {kop:00} {kopWord}";
    }

    private static string NumberToWords(long n, string gender)
    {
        var onesM = new[] { "", "один", "два", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };
        var onesF = new[] { "", "одна", "две", "три", "четыре", "пять", "шесть", "семь", "восемь", "девять" };
        var teens = new[] { "десять", "одиннадцать", "двенадцать", "тринадцать", "четырнадцать", "пятнадцать", "шестнадцать", "семнадцать", "восемнадцать", "девятнадцать" };
        var tens = new[] { "", "", "двадцать", "тридцать", "сорок", "пятьдесят", "шестьдесят", "семьдесят", "восемьдесят", "девяносто" };
        var hunds = new[] { "", "сто", "двести", "триста", "четыреста", "пятьсот", "шестьсот", "семьсот", "восемьсот", "девятьсот" };
        var parts = new List<string>();
        var h = (int)(n / 100); n %= 100;
        if (h > 0) parts.Add(hunds[h]);
        if (n >= 20)
        {
            parts.Add(tens[n / 10]);
            var o = (int)(n % 10);
            if (o > 0) parts.Add(gender == "f" ? onesF[o] : onesM[o]);
        }
        else if (n >= 10) parts.Add(teens[n - 10]);
        else if (n > 0) parts.Add(gender == "f" ? onesF[n] : onesM[n]);
        return string.Join(" ", parts);
    }
}