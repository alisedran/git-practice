using Plant_Nursery.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Plant_Nursery.Services;

/// <summary>
/// مولّد تقرير PDF رسمي للتقارير اليومية والشهرية، ويعتمد تصميمًا ثابتًا RTL عربيًا.
/// </summary>
public sealed class ReportPdfService
{
    private static readonly CultureInfo NumberCulture = new("ar-SA");
    private static readonly Color Green = Color.FromHex("#285935");
    private static readonly Color LightGreen = Color.FromHex("#EDF4EA");
    private static readonly Color Border = Color.FromHex("#CBD8C6");
    private static readonly Color Text = Color.FromHex("#263229");

    /// <summary>
    /// ينشئ ملف PDF لتقرير يوم محدد من العمليات المفلترة مسبقًا بصلاحيات المستخدم.
    /// </summary>
    public byte[] GenerateDaily(
        DateTime date,
        IReadOnlyCollection<Operation> operations,
        string preparedBy,
        bool canViewBank2,
        IReadOnlyDictionary<string, string> operationTypeNames)
    {
        var sales = operations
            .Where(x => x.Type == OperationType.Sale)
            .Sum(x => x.CashAmount + x.BankAmount + (canViewBank2 ? x.Bank2Amount : 0) + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var purchases = operations
            .Where(x => x.Type == OperationType.Purchase)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var customerCollections = operations
            .Where(x => x.Type == OperationType.CustomerCollection)
            .Sum(TotalPayment);
        var expenses = operations
            .Where(x => x.Type == OperationType.Expense)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var ownerSupport = operations
            .Where(x => x.Type == OperationType.OwnerSupport)
            .Sum(x => x.CashAmount + x.BankAmount);
        var net = sales - purchases - expenses;

        var totals = new Dictionary<string, decimal>
        {
            [operationTypeNames[OperationTypeCodes.Sale]] = sales,
            [operationTypeNames[OperationTypeCodes.Purchase]] = purchases,
            [operationTypeNames[OperationTypeCodes.Expense]] = expenses,
            [operationTypeNames[OperationTypeCodes.CustomerCollection]] = customerCollections,
            [operationTypeNames[OperationTypeCodes.OwnerSupport]] = ownerSupport,
            ["النتيجة"] = net,
            ["النقد"] = operations.Sum(x => x.CashAmount),
            ["البنك"] = operations.Sum(x => x.BankAmount),
            ["آجل"] = operations.Sum(x => x.CreditAmount),
            ["تابي"] = operations.Sum(x => x.TabbyAmount),
            ["تمارا"] = operations.Sum(x => x.TamaraAmount)
        };
        if (canViewBank2)
        {
            totals["بنك 2"] = operations.Where(x => x.Type == OperationType.Sale).Sum(x => x.Bank2Amount);
        }

        return GenerateDocument(
            "التقرير اليومي",
            date.ToString("dddd، dd MMMM yyyy", NumberCulture),
            operations,
            totals,
            preparedBy,
            canViewBank2,
            operationTypeNames,
            includeOperationDetails: true);
    }

    /// <summary>
    /// ينشئ ملف PDF لتقرير شهر وسنة محددين من العمليات المفلترة بحسب صلاحيات المستخدم.
    /// </summary>
    public byte[] GenerateMonthly(
        int year,
        int month,
        IReadOnlyCollection<Operation> operations,
        string preparedBy,
        bool canViewBank2,
        IReadOnlyDictionary<string, string> operationTypeNames)
    {
        var sales = operations
            .Where(x => x.Type == OperationType.Sale)
            .Sum(x => x.CashAmount + x.BankAmount + (canViewBank2 ? x.Bank2Amount : 0) + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var purchases = operations
            .Where(x => x.Type == OperationType.Purchase)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var expenses = operations
            .Where(x => x.Type == OperationType.Expense)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var ownerSupport = operations
            .Where(x => x.Type == OperationType.OwnerSupport)
            .Sum(x => x.CashAmount + x.BankAmount);
        var withdrawals = operations
            .Where(x => x.Type == OperationType.Withdrawal)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount) - ownerSupport;
        var repayments = operations
            .Where(x => x.Type == OperationType.Repayment)
            .Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        var customerCollections = operations
            .Where(x => x.Type == OperationType.CustomerCollection)
            .Sum(TotalPayment);
        var net = sales - purchases - expenses;

        var monthName = new DateTime(year, month, 1)
            .ToString("MMMM yyyy", NumberCulture);

        var totals = new Dictionary<string, decimal>
        {
            [operationTypeNames[OperationTypeCodes.Sale]] = sales,
            [operationTypeNames[OperationTypeCodes.Purchase]] = purchases,
            [operationTypeNames[OperationTypeCodes.Expense]] = expenses,
            [operationTypeNames[OperationTypeCodes.Withdrawal]] = withdrawals,
            [operationTypeNames[OperationTypeCodes.Repayment]] = repayments,
            [operationTypeNames[OperationTypeCodes.CustomerCollection]] = customerCollections,
            [operationTypeNames[OperationTypeCodes.OwnerSupport]] = ownerSupport,
            ["النتيجة"] = net,
            ["النقد"] = operations.Sum(x => x.CashAmount),
            ["البنك"] = operations.Sum(x => x.BankAmount),
            ["آجل"] = operations.Sum(x => x.CreditAmount),
            ["تابي"] = operations.Sum(x => x.TabbyAmount),
            ["تمارا"] = operations.Sum(x => x.TamaraAmount)
        };
        if (canViewBank2)
        {
            totals["بنك 2"] = operations.Where(x => x.Type == OperationType.Sale).Sum(x => x.Bank2Amount);
        }

        return GenerateDocument(
            "التقرير الشهري",
            monthName,
            operations,
            totals,
            preparedBy,
            canViewBank2,
            operationTypeNames,
            includeOperationDetails: false);
    }

    private static byte[] GenerateDocument(
        string title,
        string period,
        IReadOnlyCollection<Operation> operations,
        IReadOnlyDictionary<string, decimal> totals,
        string preparedBy,
        bool includeBank2,
        IReadOnlyDictionary<string, string> operationTypeNames,
        bool includeOperationDetails)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(style => style
                    .FontFamily("Tahoma")
                    .FontSize(9)
                    .FontColor(Text));

                page.Header().Element(header =>
                {
                    header.Column(column =>
                    {
                        column.Item().Row(row =>
                        {
                            row.RelativeItem().AlignRight().Text("مشتل حقول الجنوب")
                                .FontSize(20)
                                .SemiBold()
                                .FontColor(Green);
                            row.RelativeItem().AlignLeft().Column(info =>
                            {
                                info.Item().Text(title).FontSize(16).SemiBold().FontColor(Green);
                                info.Item().Text(period).FontSize(10).FontColor(Colors.Grey.Darken2);
                            });
                        });
                        column.Item().PaddingTop(8).BorderBottom(2).BorderColor(Green);
                    });
                });

                page.Content().Column(column =>
                {
                    column.Item().PaddingBottom(10).Element(content =>
                    {
                        content.Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                for (var i = 0; i < 3; i++)
                                {
                                    columns.RelativeColumn();
                                }
                            });

                            var index = 0;
                            foreach (var total in totals)
                            {
                                table.Cell().Row((uint)(index / 3 + 1))
                                    .Column((uint)(index % 3 + 1))
                                    .Element(SummaryCell)
                                    .Column(summary =>
                                    {
                                        summary.Item().AlignRight().Text(total.Key)
                                            .FontSize(9)
                                            .FontColor(Colors.Grey.Darken2);
                                        summary.Item().AlignRight().Text(FormatAmount(total.Value))
                                            .FontSize(13)
                                            .SemiBold()
                                            .FontColor(Green);
                                    });
                                index++;
                            }
                        });
                    });

                    if (includeOperationDetails)
                    {
                        column.Item().Text("تفاصيل العمليات")
                            .FontSize(12)
                            .SemiBold()
                            .FontColor(Green)
                            .AlignRight();

                        column.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.2f);
                                if (includeBank2)
                                {
                                    columns.RelativeColumn(1.2f);
                                }
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.2f);
                                columns.RelativeColumn(1.2f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell).AlignRight().Text("التاريخ").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("النوع").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("التصنيف").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("الطرف").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignLeft().Text("نقدا").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignLeft().Text("بنك").FontColor(Colors.White).SemiBold();
                                if (includeBank2)
                                {
                                    header.Cell().Element(HeaderCell).AlignLeft().Text("بنك 2").FontColor(Colors.White).SemiBold();
                                }
                                header.Cell().Element(HeaderCell).AlignLeft().Text("آجل").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignLeft().Text("تابي").FontColor(Colors.White).SemiBold();
                                header.Cell().Element(HeaderCell).AlignLeft().Text("تمارا").FontColor(Colors.White).SemiBold();
                            });

                            foreach (var operation in operations)
                            {
                                table.Cell().Element(BodyCell).AlignRight().Text(operation.OperationDate.ToString("yyyy-MM-dd"));
                                table.Cell().Element(BodyCell).AlignRight().Text(operationTypeNames[operation.TypeCode]);
                                table.Cell().Element(BodyCell).AlignRight().Text(
                                    operation.OperationCategory?.Name
                                        ?? operation.ProductCategory?.Name
                                        ?? operation.ExpenseCategory?.Name
                                        ?? operation.Category);
                                table.Cell().Element(BodyCell).AlignRight().Text(operation.Party ?? "");
                                table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.CashAmount));
                                table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.BankAmount));
                                if (includeBank2)
                                {
                                    table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.Bank2Amount));
                                }
                                table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.CreditAmount));
                                table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.TabbyAmount));
                                table.Cell().Element(BodyCell).AlignLeft().Text(FormatAmount(operation.TamaraAmount));
                            }
                        });
                    }
                });

                page.Footer().BorderTop(1).BorderColor(Border).PaddingTop(7).Row(row =>
                {
                    row.RelativeItem().AlignRight().Text($"أعد التقرير: {preparedBy}")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken2);
                    row.RelativeItem().AlignCenter().Text(text =>
                    {
                        text.Span("صفحة ").FontSize(8);
                        text.CurrentPageNumber();
                        text.Span(" من ").FontSize(8);
                        text.TotalPages();
                    });
                    row.RelativeItem().AlignLeft().Text($"تاريخ الطباعة: {DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}")
                        .FontSize(8)
                        .FontColor(Colors.Grey.Darken2);
                });
            });
        }).GeneratePdf();
    }

    private static IContainer SummaryCell(IContainer container)
    {
        return container
            .Border(1)
            .BorderColor(Border)
            .Background(Colors.White)
            .Padding(7);
    }

    private static IContainer HeaderCell(IContainer container)
    {
        return container
            .Border(1)
            .BorderColor(Green)
            .Background(Green)
            .Padding(5)
            .AlignMiddle();
    }

    private static IContainer BodyCell(IContainer container)
    {
        return container
            .BorderBottom(1)
            .BorderColor(Colors.Grey.Lighten2)
            .PaddingVertical(4)
            .PaddingHorizontal(3)
            .AlignMiddle();
    }

    private static string FormatAmount(decimal amount)
    {
        return amount.ToString("N2", CultureInfo.InvariantCulture);
    }

    private static decimal TotalPayment(Operation operation) =>
        operation.CashAmount + operation.BankAmount + operation.TabbyAmount + operation.TamaraAmount;

}
