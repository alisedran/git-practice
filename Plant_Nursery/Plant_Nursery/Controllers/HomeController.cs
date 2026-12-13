using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// يوفر بيانات ملخص اليوم والشهر وبطاقات الشاشة الرئيسية مع مراعاة صلاحية بنك 2.
/// </summary>
public sealed class HomeController(PlantNurseryDbContext db) : Controller
{
    /// <summary>
    /// يحسب ملخص اليوم والشهر ويخفي مبالغ بنك 2 عن المستخدم غير المخول.
    /// </summary>
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var canViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);

        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == today)
            .ToListAsync();
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var monthEnd = monthStart.AddMonths(1);
        var monthlyOperations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate >= monthStart && x.OperationDate < monthEnd)
            .ToListAsync();

        ViewBag.TodaySales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + (canViewBank2 ? x.Bank2Amount : 0) + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayExpenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayPurchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.TodayWithdrawals = operations.Where(x => x.Type == Models.OperationType.Withdrawal).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.TodayRepayments = operations.Where(x => x.Type == Models.OperationType.Repayment).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthSales = monthlyOperations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + (canViewBank2 ? x.Bank2Amount : 0) + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthPurchases = monthlyOperations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthExpenses = monthlyOperations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.MonthWithdrawals = monthlyOperations.Where(x => x.Type == Models.OperationType.Withdrawal).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.MonthRepayments = monthlyOperations.Where(x => x.Type == Models.OperationType.Repayment).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.CanViewBank2 = canViewBank2;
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
        ViewBag.UserRole = User.IsInRole("مدير")
            ? "مدير"
            : "عامل";

        return View();
    }

    [AllowAnonymous]
    /// <summary>يعرض مسار الخطأ العام الذي تستدعيه معالجة الاستثناءات في بيئة الإنتاج.</summary>
    public IActionResult Error() => View();
}
