using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class ReportsController(PlantNurseryDbContext db) : Controller
{
    // تقرير إجمالي ليوم محدد مع عزل العمليات السرية.
    [HttpGet]
    public async Task<IActionResult> Daily(DateTime? date)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.DailyReport))
        {
            return Forbid();
        }
        var selectedDate = date?.Date ?? DateTime.Today;
        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == selectedDate)
            .Where(x => canViewConfidential || !x.IsConfidential)
            .ToListAsync();

        ViewBag.SelectedDate = selectedDate;
        ViewBag.Sales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.Purchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Expenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Cash = operations.Sum(x => x.CashAmount);
        ViewBag.Bank = operations.Sum(x => x.BankAmount);
        ViewBag.Credit = operations.Sum(x => x.CreditAmount);
        ViewBag.Tabby = operations.Sum(x => x.TabbyAmount);
        ViewBag.Tamara = operations.Sum(x => x.TamaraAmount);
        ViewBag.Net = (decimal)ViewBag.Sales - (decimal)ViewBag.Purchases - (decimal)ViewBag.Expenses;

        return View(operations);
    }

    // تقرير شهري بالإجماليات حسب المشتريات والمبيعات والمصروفات والسحوبات والتسديدات.
    [HttpGet]
    public async Task<IActionResult> Monthly(int? year, int? month)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.MonthlyReport))
        {
            return Forbid();
        }
        var selectedYear = year is >= 2020 and <= 2100 ? year.Value : DateTime.Today.Year;
        var selectedMonth = month is >= 1 and <= 12 ? month.Value : DateTime.Today.Month;
        var from = new DateTime(selectedYear, selectedMonth, 1);
        var to = from.AddMonths(1);
        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);

        var operations = await db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate >= from && x.OperationDate < to)
            .Where(x => canViewConfidential || !x.IsConfidential)
            .ToListAsync();

        ViewBag.SelectedYear = selectedYear;
        ViewBag.SelectedMonth = selectedMonth;
        ViewBag.Sales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount + x.TabbyAmount + x.TamaraAmount);
        ViewBag.Purchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Expenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Withdrawals = operations.Where(x => x.Type == Models.OperationType.Withdrawal).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Repayments = operations.Where(x => x.Type == Models.OperationType.Repayment).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.Cash = operations.Sum(x => x.CashAmount);
        ViewBag.Bank = operations.Sum(x => x.BankAmount);
        ViewBag.Credit = operations.Sum(x => x.CreditAmount);
        ViewBag.Tabby = operations.Sum(x => x.TabbyAmount);
        ViewBag.Tamara = operations.Sum(x => x.TamaraAmount);
        ViewBag.Net = (decimal)ViewBag.Sales - (decimal)ViewBag.Purchases - (decimal)ViewBag.Expenses;

        return View(operations);
    }
}
