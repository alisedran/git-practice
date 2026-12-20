using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using Plant_Nursery.Services;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// ينشئ تقارير يومية وشهرية ويخفي مبلغ بنك 2 عن المستخدم غير المخول.
/// </summary>
public sealed class ReportsController(
    PlantNurseryDbContext db,
    ReportPdfService pdfService) : Controller
{
    [HttpGet]
    /// <summary>
    /// يعرض التقرير اليومي المحدد ويخفي مبلغ بنك 2 عن المستخدم غير المخول.
    /// </summary>
    public async Task<IActionResult> Daily(DateTime? date)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.DailyReport))
        {
            return Forbid();
        }
        var selectedDate = date?.Date ?? DateTime.Today;
        var canViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        var operationTypes = await db.OperationTypes.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ToListAsync();
        var typeNames = operationTypes.ToDictionary(x => x.Code, x => x.Name);
        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == selectedDate)
            .Include(x => x.OperationTypeDefinition)
            .Include(x => x.ProductCategory)
            .Include(x => x.ExpenseCategory)
            .Include(x => x.OperationCategory)
            .ToListAsync();

        ViewBag.SelectedDate = selectedDate;
        ViewBag.OperationTypes = operationTypes;
        ViewBag.OperationTypeNames = typeNames;
        ViewBag.CanViewBank2 = canViewBank2;
        ViewBag.Sales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + (canViewBank2 ? x.Bank2Amount : 0) + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.CustomerCollections = operations.Where(x => x.Type == Models.OperationType.CustomerCollection).Sum(x => x.CashAmount + x.BankAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.OwnerSupport = operations.Where(x => x.Type == Models.OperationType.OwnerSupport).Sum(x => x.CashAmount + x.BankAmount);
        ViewBag.Purchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.Expenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.Cash = operations.Sum(x => x.CashAmount);
        ViewBag.Bank = operations.Sum(x => x.BankAmount);
        ViewBag.Credit = operations.Sum(x => x.CreditAmount);
        ViewBag.Tabby = operations.Sum(x => x.TabbyAmount);
        ViewBag.Tamara = operations.Sum(x => x.TamaraAmount);
        ViewBag.Net = (decimal)ViewBag.Sales - (decimal)ViewBag.Purchases - (decimal)ViewBag.Expenses;

        return View(operations);
    }

    [HttpGet]
    /// <summary>
    /// يعرض إجماليات الشهر والمبيعات والمشتريات والمصروفات وجميع وسائل التحصيل.
    /// </summary>
    public async Task<IActionResult> Monthly(int? year, int? month)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.MonthlyReport))
        {
            return Forbid();
        }
        var selectedYear = year is >= 2020 and <= 2100 ? year.Value : DateTime.Today.Year;
        var selectedMonth = month is >= 1 and <= 12 ? month.Value : DateTime.Today.Month;
        var canViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        return View(await GetMonthlyReportAsync(selectedYear, selectedMonth, canViewBank2));
    }

    /// <summary>
    /// يصدر تقريرًا يوميًا من نفس العمليات المرئية في الشاشة بصيغة PDF.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ExportDailyPdf(DateTime? date)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.DailyReport))
        {
            return Forbid();
        }

        var selectedDate = date?.Date ?? DateTime.Today;
        var canViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        var typeNames = await GetOperationTypeNamesAsync();
        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == selectedDate)
            .Include(x => x.OperationTypeDefinition)
            .Include(x => x.ProductCategory)
            .Include(x => x.ExpenseCategory)
            .Include(x => x.OperationCategory)
            .OrderByDescending(x => x.Id)
            .ToListAsync();

        try
        {
            var pdf = pdfService.GenerateDaily(
                selectedDate,
                operations,
                User.Identity?.Name ?? "غير معروف",
                canViewBank2,
                typeNames);

            return File(pdf, "application/pdf", $"Daily-Report-{selectedDate:yyyy-MM-dd}.pdf");
        }
        catch (QuestPDF.Drawing.Exceptions.DocumentDrawingException)
        {
            TempData["Error"] = "تعذر إنشاء ملف PDF؛ يرجى المحاولة مرة أخرى أو التحقق من إعداد الخطوط.";
            return RedirectToAction(nameof(Daily), new { date = selectedDate });
        }
    }

    /// <summary>
    /// يصدر تقريرًا شهريًا من البيانات المرئية للمستخدم بصيغة PDF.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> ExportMonthlyPdf(int? year, int? month)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.MonthlyReport))
        {
            return Forbid();
        }

        var selectedYear = year is >= 2020 and <= 2100 ? year.Value : DateTime.Today.Year;
        var selectedMonth = month is >= 1 and <= 12 ? month.Value : DateTime.Today.Month;
        var canViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        var report = await GetMonthlyReportAsync(selectedYear, selectedMonth, canViewBank2);

        try
        {
            var pdf = pdfService.GenerateMonthly(report, User.Identity?.Name ?? "غير معروف");

            return File(pdf, "application/pdf", $"Monthly-Report-{selectedYear}-{selectedMonth:00}.pdf");
        }
        catch (QuestPDF.Drawing.Exceptions.DocumentDrawingException)
        {
            TempData["Error"] = "تعذر إنشاء ملف PDF؛ يرجى المحاولة مرة أخرى أو التحقق من إعداد الخطوط.";
            return RedirectToAction(nameof(Monthly), new { year = selectedYear, month = selectedMonth });
        }
    }

    private async Task<MonthlyReportViewModel> GetMonthlyReportAsync(int year, int month, bool canViewBank2)
    {
        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);
        var groups = await MonthlyGroupsQuery(db.Operations.AsNoTracking(), from, to, canViewBank2)
            .ToListAsync();

        MonthlyPaymentTotals PaymentTotals(string type) => new()
        {
            Cash = groups.Where(x => x.TypeCode == type).Sum(x => x.Cash),
            Bank = groups.Where(x => x.TypeCode == type).Sum(x => x.Bank),
            Bank2 = type == OperationTypeCodes.Sale ? groups.Where(x => x.TypeCode == type).Sum(x => x.Bank2) : 0,
            Credit = groups.Where(x => x.TypeCode == type).Sum(x => x.Credit),
            Tabby = groups.Where(x => x.TypeCode == type).Sum(x => x.Tabby),
            Tamara = groups.Where(x => x.TypeCode == type).Sum(x => x.Tamara)
        };
        List<MonthlyCategoryTotal> CategoryTotals(string type) => groups
            .Where(x => x.TypeCode == type)
            .Select(x => new MonthlyCategoryTotal(
                string.IsNullOrWhiteSpace(x.Category) ? "غير مصنف" : x.Category,
                x.Cash + x.Bank + x.Credit
                    + (type == OperationTypeCodes.Withdrawal ? 0 : x.Tabby + x.Tamara)))
            .OrderBy(x => x.Name)
            .ToList();

        return new MonthlyReportViewModel
        {
            Year = year,
            Month = month,
            CanViewBank2 = canViewBank2,
            Sales = PaymentTotals(OperationTypeCodes.Sale),
            Purchases = PaymentTotals(OperationTypeCodes.Purchase),
            Expenses = CategoryTotals(OperationTypeCodes.Expense),
            Withdrawals = CategoryTotals(OperationTypeCodes.Withdrawal),
            Repayments = CategoryTotals(OperationTypeCodes.Repayment),
            OwnerSupport = groups.Where(x => x.TypeCode == OperationTypeCodes.OwnerSupport).Sum(x => x.Cash + x.Bank)
        };
    }

    private static IQueryable<MonthlyOperationGroup> MonthlyGroupsQuery(
        IQueryable<Operation> operations, DateTime from, DateTime to, bool canViewBank2)
    {
        return operations
            .Where(x => !x.IsDeleted && x.OperationDate >= from && x.OperationDate < to)
            .Where(x => x.TypeCode == OperationTypeCodes.Sale || x.TypeCode == OperationTypeCodes.Purchase
                || x.TypeCode == OperationTypeCodes.Expense || x.TypeCode == OperationTypeCodes.Withdrawal
                || x.TypeCode == OperationTypeCodes.Repayment || x.TypeCode == OperationTypeCodes.OwnerSupport)
            .GroupBy(x => new
            {
                x.TypeCode,
                Category = x.TypeCode == OperationTypeCodes.Expense
                    ? (x.ExpenseCategory != null ? x.ExpenseCategory.Name : x.Category)
                    : x.TypeCode == OperationTypeCodes.Withdrawal || x.TypeCode == OperationTypeCodes.Repayment
                        ? (x.OperationCategory != null ? x.OperationCategory.Name : x.Category)
                        : ""
            })
            .Select(g => new MonthlyOperationGroup
            {
                TypeCode = g.Key.TypeCode,
                Category = g.Key.Category,
                Cash = g.Sum(x => x.CashAmount),
                Bank = g.Sum(x => x.BankAmount),
                Bank2 = canViewBank2 ? g.Sum(x => x.Bank2Amount) : 0m,
                Credit = g.Sum(x => x.CreditAmount),
                Tabby = g.Sum(x => x.TabbyAmount),
                Tamara = g.Sum(x => x.TamaraAmount)
            });
    }

    private sealed class MonthlyOperationGroup
    {
        public string TypeCode { get; init; } = "";
        public string Category { get; init; } = "";
        public decimal Cash { get; init; }
        public decimal Bank { get; init; }
        public decimal Bank2 { get; init; }
        public decimal Credit { get; init; }
        public decimal Tabby { get; init; }
        public decimal Tamara { get; init; }
    }

    private Task<Dictionary<string, string>> GetOperationTypeNamesAsync()
    {
        return db.OperationTypes.AsNoTracking()
            .ToDictionaryAsync(x => x.Code, x => x.Name);
    }
}
