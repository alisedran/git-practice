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
        var operationTypes = await db.OperationTypes.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ToListAsync();
        ViewBag.OperationTypes = operationTypes;
        ViewBag.OperationTypeNames = operationTypes.ToDictionary(x => x.Code, x => x.Name);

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

        ViewBag.TodayTotals = operationTypes.ToDictionary(
            x => x.Code,
            x => CalculateTotal(operations, x.Code, canViewBank2));
        ViewBag.MonthTotals = operationTypes.ToDictionary(
            x => x.Code,
            x => CalculateTotal(monthlyOperations, x.Code, canViewBank2));
        ViewBag.CanViewBank2 = canViewBank2;
        ViewBag.CanOperations = PermissionNames.HasPermission(User, PermissionNames.Operations);
        ViewBag.CanPurchase = PermissionNames.HasPermission(User, PermissionNames.Purchase);
        ViewBag.CanSale = PermissionNames.HasPermission(User, PermissionNames.Sale);
        ViewBag.CanExpense = PermissionNames.HasPermission(User, PermissionNames.Expense);
        ViewBag.CanWithdrawal = PermissionNames.HasPermission(User, PermissionNames.Withdrawal);
        ViewBag.CanRepayment = PermissionNames.HasPermission(User, PermissionNames.Repayment);
        ViewBag.CanCustomerCollection = PermissionNames.HasPermission(User, PermissionNames.CustomerCollection);
        ViewBag.CanManageFinancialPeriods = PermissionNames.HasPermission(User, PermissionNames.FinancialPeriodsManage);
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

    private static decimal CalculateTotal(
        IEnumerable<Operation> operations,
        string typeCode,
        bool canViewBank2)
    {
        return operations
            .Where(x => x.TypeCode == typeCode)
            .Sum(operation => typeCode switch
            {
                OperationTypeCodes.Sale => operation.CashAmount + operation.BankAmount
                    + (canViewBank2 ? operation.Bank2Amount : 0)
                    + operation.CreditAmount + operation.TabbyAmount + operation.TamaraAmount,
                OperationTypeCodes.Purchase or OperationTypeCodes.Expense =>
                    operation.CashAmount + operation.BankAmount + operation.CreditAmount
                        + operation.TabbyAmount + operation.TamaraAmount,
                OperationTypeCodes.Withdrawal => operation.CashAmount + operation.BankAmount + operation.CreditAmount,
                OperationTypeCodes.Repayment => operation.CashAmount + operation.BankAmount + operation.CreditAmount
                    + operation.TabbyAmount + operation.TamaraAmount,
                OperationTypeCodes.CustomerCollection => operation.CashAmount + operation.BankAmount
                    + operation.TabbyAmount + operation.TamaraAmount,
                _ => throw new InvalidOperationException($"نوع العملية غير مدعوم في ملخص الصفحة الرئيسية: {typeCode}")
            });
    }

    [AllowAnonymous]
    /// <summary>يعرض مسار الخطأ العام الذي تستدعيه معالجة الاستثناءات في بيئة الإنتاج.</summary>
    public IActionResult Error() => View();
}
