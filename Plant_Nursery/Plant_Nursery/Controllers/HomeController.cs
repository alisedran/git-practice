using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// يوفر بيانات ملخص اليوم والشهر وبطاقات الشاشة الرئيسية بعد تطبيق صلاحيات العمليات الخاصة.
/// </summary>
public sealed class HomeController(PlantNurseryDbContext db) : Controller
{
    /// <summary>
    /// يحسب ملخص اليوم والشهر ويمنع ظهور أي سجل خاص أو إجمالي خاص لغير المصرح له.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);

        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == today)
            .Where(x => canViewConfidential || !x.IsConfidential)
            .ToListAsync();
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var monthlyOperations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate >= monthStart && x.OperationDate < monthEnd)
            .Where(x => canViewConfidential || !x.IsConfidential)
            .ToListAsync();

        ViewBag.TodaySales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayExpenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayPurchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayWithdrawals = operations.Where(x => x.Type == Models.OperationType.Withdrawal).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.TodayRepayments = operations.Where(x => x.Type == Models.OperationType.Repayment).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthSales = monthlyOperations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthPurchases = monthlyOperations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthExpenses = monthlyOperations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthWithdrawals = monthlyOperations.Where(x => x.Type == Models.OperationType.Withdrawal).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.MonthRepayments = monthlyOperations.Where(x => x.Type == Models.OperationType.Repayment).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.CanViewConfidential = canViewConfidential;
        ViewBag.CanOperations = PermissionNames.HasPermission(User, PermissionNames.Operations);
        ViewBag.CanPurchase = PermissionNames.HasPermission(User, PermissionNames.Purchase);
        ViewBag.CanSale = PermissionNames.HasPermission(User, PermissionNames.Sale);
        ViewBag.CanExpense = PermissionNames.HasPermission(User, PermissionNames.Expense);
        ViewBag.CanWithdrawal = PermissionNames.HasPermission(User, PermissionNames.Withdrawal);
        ViewBag.CanRepayment = PermissionNames.HasPermission(User, PermissionNames.Repayment);
        ViewBag.CanDailyOperations = PermissionNames.HasPermission(User, PermissionNames.DailyOperations);
        ViewBag.CanProducts = PermissionNames.HasPermission(User, PermissionNames.Products);
        ViewBag.CanDailyReport = PermissionNames.HasPermission(User, PermissionNames.DailyReport);
        ViewBag.CanMonthlyReport = PermissionNames.HasPermission(User, PermissionNames.MonthlyReport);
        ViewBag.CanUsers = PermissionNames.HasPermission(User, PermissionNames.Users);
        ViewBag.IsManager = User.IsInRole("مدير");
        ViewBag.IsConfidentialWorker = User.IsInRole("عامل خاص");
        ViewBag.UserRole = User.IsInRole("مدير")
            ? "مدير"
            : User.IsInRole("عامل خاص")
                ? "عامل خاص"
                : "عامل";

        return View();
    }

    [AllowAnonymous]
    /// <summary>يعرض مسار الخطأ العام الذي تستدعيه معالجة الاستثناءات في بيئة الإنتاج.</summary>
    public IActionResult Error() => View();
}
