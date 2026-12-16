using System.Globalization;
using Plant_Nursery.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Plant_Nursery.Services;

public sealed class BusinessDocumentPdfService
{
    private static readonly Color Green = Color.FromHex("#285935");
    private static readonly Color LightGreen = Color.FromHex("#EDF4EA");
    private static readonly Color Border = Color.FromHex("#CBD8C6");
    private static readonly Color Text = Color.FromHex("#263229");
    private static readonly CultureInfo NumberCulture = new("ar-SA");

    public byte[] Generate(BusinessDocument document)
    {
        var title = document.Type == BusinessDocumentType.Invoice ? "فاتورة" : "عرض سعر";
        var hijriDate = FormatHijriDate(document.IssueDate);
        var gregorianDate = document.IssueDate.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(style => style
                    .FontFamily("Tahoma")
                    .FontSize(10)
                    .FontColor(Text));

                page.Header().Column(header =>
                {
                    header.Item().Row(row =>
                    {
                        row.RelativeItem().AlignLeft().Column(brand =>
                        {
                            brand.Item().Text("مشتل حقول الجنوب")
                                .FontSize(20)
                                .SemiBold()
                                .FontColor(Green);
                        });
                        row.RelativeItem().AlignRight().Column(details =>
                        {
                            details.Spacing(3);
                            details.Item().AlignRight().Text($"نوع المستند: {title}").SemiBold();
                            details.Item().AlignRight().Text($"رقم المستند: {document.Number}");
                            details.Item().AlignRight().Text($"التاريخ الهجري: {hijriDate}");
                            details.Item().AlignRight().Text($"التاريخ الميلادي: {gregorianDate}");
                        });
                    });
                    header.Item().PaddingTop(10).BorderBottom(2).BorderColor(Green);
                });

                page.Content().PaddingTop(14).Column(content =>
                {
                    content.Spacing(12);
                    content.Item().Border(1).BorderColor(Border).Background(LightGreen)
                        .Padding(10).AlignRight()
                        .Text($"السادة / {document.CustomerName} المحترمين");

                    content.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.35f);
                            columns.RelativeColumn(1.4f);
                            columns.RelativeColumn(0.8f);
                            columns.RelativeColumn(4f);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(HeaderCell).AlignCenter().Text("القيمة الإجمالية").FontColor(Colors.White).SemiBold();
                            header.Cell().Element(HeaderCell).AlignCenter().Text("السعر الإفرادي").FontColor(Colors.White).SemiBold();
                            header.Cell().Element(HeaderCell).AlignCenter().Text("الكمية").FontColor(Colors.White).SemiBold();
                            header.Cell().Element(HeaderCell).AlignRight().Text("البيان").FontColor(Colors.White).SemiBold();
                        });

                        foreach (var line in document.Lines.OrderBy(x => x.SortOrder))
                        {
                            table.Cell().Element(BodyCell).AlignCenter().Text(FormatAmount(line.LineTotal));
                            table.Cell().Element(BodyCell).AlignCenter().Text(FormatAmount(line.UnitPrice));
                            table.Cell().Element(BodyCell).AlignCenter().Text(FormatQuantity(line.Quantity));
                            table.Cell().Element(BodyCell).AlignRight().Text(line.Description);
                        }
                    });

                    if (!string.IsNullOrWhiteSpace(document.TotalInWords))
                    {
                        content.Item().AlignRight().Text($"المبلغ كتابة: {document.TotalInWords}");
                    }

                    if (!string.IsNullOrWhiteSpace(document.Notes))
                    {
                        content.Item().AlignRight().Text($"ملاحظات: {document.Notes}");
                    }

                    content.Item().PaddingTop(12).Row(row =>
                    {
                        row.Spacing(10);
                        row.AutoItem().AlignMiddle().Border(1).BorderColor(Border).Background(LightGreen)
                            .Padding(10).Text(FormatAmount(document.TotalAmount))
                                .FontSize(14)
                                .SemiBold()
                                .FontColor(Green);
                        row.AutoItem().AlignMiddle().Text("المجموع:").SemiBold();
                        row.RelativeItem();
                        row.ConstantItem(100).AlignCenter().Column(signature =>
                        {
                            signature.Item().AlignCenter().Text("توقيع المستلم");
                            signature.Item().PaddingTop(25).BorderBottom(1).BorderColor(Border);
                        });
                        row.ConstantItem(100).AlignCenter().Column(signature =>
                        {
                            signature.Item().AlignCenter().Text("الختم والتوقيع");
                            signature.Item().PaddingTop(25).BorderBottom(1).BorderColor(Border);
                        });
                    });
                });

                page.Footer().PaddingTop(8).AlignCenter().Text(text =>
                {
                    text.Span("صفحة ");
                    text.CurrentPageNumber();
                    text.Span(" من ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static string FormatHijriDate(DateTime date)
    {
        var calendar = new UmAlQuraCalendar();
        if (date < calendar.MinSupportedDateTime || date > calendar.MaxSupportedDateTime)
        {
            return "غير متاح";
        }

        var culture = (CultureInfo)new CultureInfo("ar-SA").Clone();
        culture.DateTimeFormat.Calendar = calendar;
        return date.ToString("yyyy/MM/dd", culture);
    }

    private static string FormatAmount(decimal amount) => amount.ToString("N2", NumberCulture);

    private static string FormatQuantity(decimal quantity) => quantity.ToString("N3", NumberCulture)
        .TrimEnd('0')
        .TrimEnd(NumberCulture.NumberFormat.NumberDecimalSeparator.ToCharArray());

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Green).Border(1).BorderColor(Colors.White)
            .PaddingVertical(8).PaddingHorizontal(6);

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Border).PaddingVertical(8).PaddingHorizontal(6);
}
