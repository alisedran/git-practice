using System.Globalization;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace FleetRental.Services;

/// <summary>توليد سند القبض وكشف الحساب بصيغة PDF عربي RTL (الخط مسجّل من wwwroot/fonts عند الإقلاع).</summary>
public class PdfReportService
{
    private const string FontFamily = "Noto Naskh Arabic";

    private static string Money(decimal amount) => amount.ToString("N0", CultureInfo.InvariantCulture);

    private static string Date(DateTime date) => date.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);

    public byte[] GenerateReport(ReportResult report)
    {
        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(10));
                page.ContentFromRightToLeft();
                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text(report.Title).FontSize(19).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().AlignCenter().Text(report.IsSnapshot
                        ? $"الحالة الحالية | تاريخ الطباعة {Date(DateTime.Today)}"
                        : $"من {Date(report.From)} إلى {Date(report.To)} | تاريخ الطباعة {Date(DateTime.Today)}");
                    if (!string.IsNullOrEmpty(report.Note))
                        col.Item().PaddingTop(4).Text(report.Note).FontSize(9);
                });
                page.Content().PaddingVertical(10).Column(col =>
                {
                    foreach (var detail in report.Details)
                        InfoRow(col, detail.Label, detail.Value);
                    foreach (var summary in report.Summaries)
                        col.Item().PaddingBottom(4).Text($"{summary.Label}: {Money(summary.Amount)} ريال").Bold();

                    if (report.Headers.Count > 0)
                        ReportTable(col, report.Headers, report.Rows);
                    foreach (var section in report.Sections)
                    {
                        col.Item().PaddingTop(10).Text(section.Title).Bold().FontSize(12);
                        ReportTable(col, section.Headers, section.Rows);
                    }
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("صفحة ");
                    text.CurrentPageNumber();
                    text.Span(" من ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void ReportTable(ColumnDescriptor col, IReadOnlyCollection<string> headers, IReadOnlyCollection<ReportRow> rows)
    {
        if (rows.Count == 0)
        {
            col.Item().Text("لا توجد سجلات.");
            return;
        }
        col.Item().Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var _ in headers)
                    columns.RelativeColumn();
            });
            table.Header(header =>
            {
                foreach (var title in headers)
                    header.Cell().Element(HeaderCell).Text(title);
            });
            foreach (var row in rows)
            {
                foreach (var cell in row.Cells)
                    table.Cell().Element(container =>
                    {
                        var background = row.Severity == "expired" ? Colors.Red.Lighten4 :
                            row.Severity == "warning" ? Colors.Yellow.Lighten4 : Colors.White;
                        return BodyCell(container.Background(background));
                    }).Text(cell);
            }
        });
    }

    /// <summary>سند قبض لدفعة سداد؛ remainingAfter هو المتبقي للتمليك بعد هذه الدفعة.</summary>
    public byte[] GenerateReceipt(ContractPayment payment, decimal remainingAfter)
    {
        var contract = payment.Contract!;
        var customer = contract.Customer!;
        var vehicles = contract.Vehicles.Select(v => v.Vehicle!).ToList();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A5.Landscape());
                page.Margin(25);
                page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(13));
                page.ContentFromRightToLeft();

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("سند قبض").FontSize(24).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().PaddingTop(4).Row(row =>
                    {
                        row.RelativeItem().Text($"رقم السند: {payment.Id:D6}").Bold();
                        row.RelativeItem().AlignLeft().Text($"التاريخ: {Date(payment.PaymentDate)}");
                    });
                    col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(6);
                    InfoRow(col, "استلمنا من المستأجر", customer.FullName);
                    var plateSummary = string.Join("، ", vehicles.Take(3).Select(v => PlateNumberHelper.Display(v.PlateNumber)));
                    if (vehicles.Count > 3) plateSummary += $"، و{vehicles.Count - 3} مركبات أخرى";
                    InfoRow(col, "المركبات", plateSummary);
                    InfoRow(col, "رقم العقد", contract.Id.ToString());
                    InfoRow(col, "طريقة الدفع", payment.Method.GetDisplayName());
                    if (!string.IsNullOrWhiteSpace(payment.Notes))
                    {
                        InfoRow(col, "ملاحظات", payment.Notes);
                    }

                    col.Item().PaddingTop(6).Border(1).BorderColor(Colors.Grey.Medium).Padding(8).Row(row =>
                    {
                        row.RelativeItem().Text("المبلغ المستلم").Bold().FontSize(15);
                        row.RelativeItem().AlignLeft().Text(Money(payment.Amount)).Bold().FontSize(18).FontColor(Colors.Green.Darken3);
                    });

                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Text("المتبقي للتمليك بعد هذه الدفعة").Bold();
                        row.RelativeItem().AlignLeft().Text(Money(remainingAfter)).Bold();
                    });
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text($"المستلم: {payment.ReceivedBy ?? "—"}");
                    row.RelativeItem().AlignLeft().Text("التوقيع: ....................");
                });
            });
        }).GeneratePdf();
    }

    /// <summary>كشف حساب تفصيلي للعقد: مسار التمليك ومسار المخالفات والرسوم المستقل.</summary>
    public byte[] GenerateStatement(ContractDetailsViewModel data)
    {
        var contract = data.Contract;
        var customer = contract.Customer!;
        var vehicles = contract.Vehicles.OrderBy(v => v.Id).ToList();
        var payments = data.Payments.OrderBy(p => p.PaymentDate).ThenBy(p => p.Id).ToList();
        var obligations = data.Obligations.OrderBy(o => o.ObligationDate).ThenBy(o => o.Id).ToList();

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(11));
                page.ContentFromRightToLeft();

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("كشف حساب العقد").FontSize(22).Bold().FontColor(Colors.Blue.Darken3);
                    col.Item().AlignCenter().Text($"عقد رقم {contract.Id} - تاريخ الطباعة {Date(DateTime.Today)}").FontSize(10).FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(4).LineHorizontal(1).LineColor(Colors.Grey.Medium);
                });

                page.Content().PaddingVertical(8).Column(col =>
                {
                    col.Spacing(10);

                    col.Item().Column(info =>
                    {
                        info.Spacing(3);
                        InfoRow(info, "المستأجر", $"{customer.FullName} - {customer.Phone}");
                        foreach (var item in vehicles)
                            InfoRow(info, "المركبة", $"{item.Vehicle!.Make} {item.Vehicle.Model} - لوحة {PlateNumberHelper.Display(item.Vehicle.PlateNumber)} ({item.Status.GetDisplayName()})");
                        InfoRow(info, "تاريخ البدء / المدة", $"{Date(contract.StartDate)} / {contract.DurationMonths} شهراً");
                        InfoRow(info, "حالة العقد", contract.Status.GetDisplayName());
                    });

                    col.Item().Text("أولاً: مسار تملك المركبة").FontSize(14).Bold();
                    col.Item().Border(1).BorderColor(Colors.Grey.Medium).Padding(6).Column(sum =>
                    {
                        sum.Spacing(3);
                        SummaryRow(sum, "القيمة الإجمالية المتفق عليها", contract.AgreedPrice);
                        SummaryRow(sum, "الدفعة المقدمة", contract.DownPayment);
                        SummaryRow(sum, "إجمالي المسدد", data.TotalPaid);
                        SummaryRow(sum, "إجمالي الخصومات التفاوضية", data.TotalDiscounts);
                        sum.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten1);
                        SummaryRow(sum, "المتبقي للتمليك", data.RemainingForOwnership, bold: true);
                    });

                    col.Item().Text("حركات السداد والخصومات").FontSize(12).Bold();
                    if (payments.Count == 0)
                    {
                        col.Item().Text("لا توجد حركات مسجّلة.").FontColor(Colors.Grey.Darken1);
                    }
                    else
                    {
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(40);
                                c.ConstantColumn(70);
                                c.ConstantColumn(80);
                                c.ConstantColumn(70);
                                c.ConstantColumn(80);
                                c.RelativeColumn();
                            });

                            table.Header(h =>
                            {
                                foreach (var title in new[] { "رقم", "التاريخ", "النوع", "الطريقة", "المبلغ", "ملاحظات" })
                                {
                                    h.Cell().Element(HeaderCell).Text(title);
                                }
                            });

                            foreach (var p in payments)
                            {
                                table.Cell().Element(BodyCell).Text(p.Id.ToString());
                                table.Cell().Element(BodyCell).Text(Date(p.PaymentDate));
                                table.Cell().Element(BodyCell).Text(p.Type.GetDisplayName());
                                table.Cell().Element(BodyCell).Text(p.Type == PaymentType.Payment ? p.Method.GetDisplayName() : "—");
                                table.Cell().Element(BodyCell).Text(Money(p.Amount));
                                table.Cell().Element(BodyCell).Text(p.Notes ?? string.Empty);
                            }
                        });
                    }

                    col.Item().PaddingTop(6).Text("ثانياً: المخالفات والرسوم (مسار مستقل عن الأقساط)").FontSize(14).Bold();
                    if (obligations.Count == 0)
                    {
                        col.Item().Text("لا توجد مخالفات أو رسوم على هذا العقد.").FontColor(Colors.Grey.Darken1);
                    }
                    else
                    {
                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(c =>
                            {
                                c.ConstantColumn(70);
                                c.ConstantColumn(80);
                                c.RelativeColumn();
                                c.ConstantColumn(70);
                                c.ConstantColumn(110);
                            });

                            table.Header(h =>
                            {
                                foreach (var title in new[] { "التاريخ", "النوع", "الوصف", "المبلغ", "الحالة" })
                                {
                                    h.Cell().Element(HeaderCell).Text(title);
                                }
                            });

                            foreach (var o in obligations)
                            {
                                table.Cell().Element(BodyCell).Text(Date(o.ObligationDate));
                                table.Cell().Element(BodyCell).Text(o.Type.GetDisplayName());
                                table.Cell().Element(BodyCell).Text(o.Description);
                                table.Cell().Element(BodyCell).Text(Money(o.Amount));
                                table.Cell().Element(BodyCell).Text(o.Status.GetDisplayName());
                            }
                        });
                    }

                    col.Item().Border(1).BorderColor(Colors.Grey.Medium).Padding(6).Column(sum =>
                    {
                        sum.Spacing(3);
                        SummaryRow(sum, "مستحقات سددها المالك نيابة عن المستأجر ولم تُسدَّد بعد", data.OwnerPaidUnsettledTotal, bold: true);
                        SummaryRow(sum, "مخالفات/رسوم بانتظار سداد المستأجر للجهة الحكومية", data.PendingCustomerTotal, bold: true);
                    });
                });

                page.Footer().AlignCenter().DefaultTextStyle(x => x.FontSize(9)).Text(t =>
                {
                    t.Span("صفحة ");
                    t.CurrentPageNumber();
                    t.Span(" من ");
                    t.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static void InfoRow(ColumnDescriptor col, string label, string value)
    {
        col.Item().Row(row =>
        {
            row.ConstantItem(140).Text(label).Bold();
            row.RelativeItem().Text(value);
        });
    }

    private static void SummaryRow(ColumnDescriptor col, string label, decimal amount, bool bold = false)
    {
        col.Item().Row(row =>
        {
            var labelText = row.RelativeItem().Text(label);
            var amountText = row.ConstantItem(110).AlignLeft().Text(Money(amount));
            if (bold)
            {
                labelText.Bold();
                amountText.Bold();
            }
        });
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Colors.Grey.Lighten3).BorderBottom(1).BorderColor(Colors.Grey.Medium).Padding(4).DefaultTextStyle(x => x.Bold());

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);
}
