using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class HomeController(PlantNurseryDbContext db) : Controller
{
    // تعرض الصفحة الرئيسية موجزا لعمليات اليوم دون كشف العمليات السرية لغير المخولين.
    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var canViewConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");

        var operations = await db.Operations
            .Where(x => !x.IsDeleted)
            .Where(x => x.OperationDate == today)
            .Where(x => canViewConfidential || !x.IsConfidential)
            .ToListAsync();

        ViewBag.TodaySales = operations.Where(x => x.Type == Models.OperationType.Sale).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.TodayExpenses = operations.Where(x => x.Type == Models.OperationType.Expense).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.TodayPurchases = operations.Where(x => x.Type == Models.OperationType.Purchase).Sum(x => x.CashAmount + x.BankAmount + x.CreditAmount);
        ViewBag.CanViewConfidential = canViewConfidential;
        ViewBag.IsManager = User.IsInRole("مدير");
        ViewBag.IsConfidentialWorker = User.IsInRole("عامل سري");
        ViewBag.UserRole = User.IsInRole("مدير")
            ? "مدير"
            : User.IsInRole("عامل سري")
                ? "عامل سري"
                : "عامل";

        return View();
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
