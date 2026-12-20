using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class FinancialPeriodsController(PlantNurseryDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? year)
    {
        if (!CanManage())
        {
            return Forbid();
        }

        var years = await db.FinancialYears.AsNoTracking()
            .Include(x => x.Periods)
            .OrderByDescending(x => x.Year)
            .ToListAsync();
        var selectedYear = year ?? years.FirstOrDefault(x => x.IsOpen)?.Year ?? years.FirstOrDefault()?.Year;

        return View(new FinancialPeriodOverviewViewModel
        {
            Years = years,
            SelectedYear = selectedYear,
            Periods = years.FirstOrDefault(x => x.Year == selectedYear)?.Periods
                .OrderBy(x => x.PeriodNumber)
                .ToList() ?? [],
            CanManage = true
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateYear(FinancialYearCreateViewModel model)
    {
        if (!CanManage())
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "أدخل سنة ميلادية صحيحة";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.FinancialYears.AnyAsync(x => x.IsOpen))
        {
            TempData["Error"] = "أغلق السنة المالية الحالية قبل إنشاء سنة جديدة";
            return RedirectToAction(nameof(Index));
        }
        if (await db.FinancialYears.AnyAsync(x => x.Year == model.Year))
        {
            TempData["Error"] = "السنة المالية موجودة مسبقًا";
            return RedirectToAction(nameof(Index), new { year = model.Year });
        }

        var lastYear = await db.FinancialYears.MaxAsync(x => (int?)x.Year);
        if (lastYear.HasValue && model.Year != lastYear.Value + 1)
        {
            TempData["Error"] = "يجب إنشاء السنة التالية مباشرة دون تجاوز السنوات";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;
        var financialYear = new FinancialYear
        {
            Year = model.Year,
            IsOpen = true,
            OpenedBy = User.Identity?.Name ?? "غير معروف",
            OpenedAt = now
        };
        for (var month = 1; month <= 12; month++)
        {
            var start = new DateTime(model.Year, month, 1);
            financialYear.Periods.Add(new FinancialPeriod
            {
                PeriodNumber = month,
                StartDate = start,
                EndDate = start.AddMonths(1).AddDays(-1)
            });
        }

        db.FinancialYears.Add(financialYear);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم إنشاء السنة المالية وفتراتها الاثنتي عشرة";
        return RedirectToAction(nameof(Index), new { year = model.Year });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseYear(int id)
    {
        if (!CanManage())
        {
            return Forbid();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var year = await db.FinancialYears
            .Include(x => x.Periods)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (year is null)
        {
            return NotFound();
        }
        if (!year.IsOpen || year.Periods.Count != 12 || year.Periods.Any(x => x.IsOpen))
        {
            TempData["Error"] = "أغلق جميع فترات السنة قبل إغلاقها";
            return RedirectToAction(nameof(Index), new { year = year.Year });
        }

        year.IsOpen = false;
        year.ClosedBy = User.Identity?.Name ?? "غير معروف";
        year.ClosedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم إغلاق السنة المالية";
        return RedirectToAction(nameof(Index), new { year = year.Year });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        if (!CanManage())
        {
            return Forbid();
        }

        var period = await db.FinancialPeriods.AsNoTracking()
            .Include(x => x.FinancialYear)
            .Include(x => x.Expenses)
                .ThenInclude(x => x.ExpenseCategory)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (period is null)
        {
            return NotFound();
        }
        var lastOpenedPeriodId = await db.FinancialPeriods.AsNoTracking()
            .Where(x => x.OpenedAt != null)
            .OrderByDescending(x => x.StartDate)
            .Select(x => (int?)x.Id)
            .FirstOrDefaultAsync();
        ViewBag.CanReopenPeriod = period.ClosedAt.HasValue && lastOpenedPeriodId == period.Id;

        var operations = await db.Operations.AsNoTracking()
            .Where(x => x.FinancialPeriodId == id && !x.IsDeleted)
            .Include(x => x.OperationCategory)
            .ToListAsync();
        var expenseActuals = operations
            .Where(x => x.Type == OperationType.Expense && x.ExpenseCategoryId.HasValue)
            .GroupBy(x => x.ExpenseCategoryId!.Value)
            .ToDictionary(
                x => x.Key,
                x => x.Sum(operation => operation.CashAmount + operation.BankAmount
                    + operation.CreditAmount + operation.TabbyAmount + operation.TamaraAmount));
        var supplierBalances = await BuildSupplierBalancesAsync(period, operations);
        var customerBalances = await BuildCustomerBalancesAsync(period, operations);
        var existingSupplierIds = supplierBalances.Select(x => x.PartyId).ToHashSet();
        var existingCustomerIds = customerBalances.Select(x => x.PartyId).ToHashSet();

        return View(new FinancialPeriodDetailsViewModel
        {
            Period = period,
            Expenses = period.Expenses
                .OrderBy(x => x.ExpenseCategory.SortOrder)
                .ThenBy(x => x.ExpenseCategory.Name)
                .Select(x => new FinancialPeriodExpenseRowViewModel
                {
                    Id = x.Id,
                    CategoryName = x.ExpenseCategory.Name,
                    DefaultAmount = x.DefaultAmount,
                    CarriedAmount = x.CarriedAmount,
                    ExpectedAmount = x.ExpectedAmount,
                    ActualAmount = expenseActuals.GetValueOrDefault(x.ExpenseCategoryId),
                    UnpaidClosingAmount = x.UnpaidClosingAmount,
                    IsReviewed = x.IsReviewed
                })
                .ToList(),
            SupplierBalances = supplierBalances,
            CustomerBalances = customerBalances,
            Actions = await db.FinancialPeriodActions.AsNoTracking()
                .Where(x => x.FinancialPeriodId == id)
                .OrderByDescending(x => x.OccurredAt)
                .ToListAsync(),
            SupplierOptions = await db.Suppliers.AsNoTracking()
                .Where(x => x.IsActive || existingSupplierIds.Contains(x.Id))
                .OrderBy(x => x.Name)
                .ToListAsync(),
            CustomerOptions = await db.Customers.AsNoTracking()
                .Where(x => x.IsActive || existingCustomerIds.Contains(x.Id))
                .OrderBy(x => x.Name)
                .ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OpenPeriod(FinancialPeriodOpenViewModel model)
    {
        if (!CanManage())
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "تحقق من بيانات فتح الفترة وسبب إعادة الفتح";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var period = await db.FinancialPeriods
            .Include(x => x.FinancialYear)
            .SingleOrDefaultAsync(x => x.Id == model.PeriodId);
        if (period is null)
        {
            return NotFound();
        }

        var openPeriod = await db.FinancialPeriods.SingleOrDefaultAsync(x => x.IsOpen);
        if (openPeriod is not null)
        {
            TempData["Error"] = "أغلق الفترة المفتوحة قبل فتح فترة أخرى";
            return RedirectToAction(nameof(Index), new { year = period.FinancialYear.Year });
        }
        if (!period.FinancialYear.IsOpen)
        {
            TempData["Error"] = "افتح السنة المالية أولًا";
            return RedirectToAction(nameof(Index), new { year = period.FinancialYear.Year });
        }

        var lastOpened = await db.FinancialPeriods.AsNoTracking()
            .Where(x => x.OpenedAt != null)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefaultAsync();
        var isReopening = period.ClosedAt is not null && lastOpened?.Id == period.Id;
        if (isReopening)
        {
            if (string.IsNullOrWhiteSpace(model.Reason))
            {
                TempData["Error"] = "اكتب سبب إعادة فتح الفترة";
                return RedirectToAction(nameof(Details), new { id = period.Id });
            }
            await db.FinancialPeriodExpenses
                .Where(x => x.FinancialPeriodId == period.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.IsReviewed, false));
        }
        else
        {
            var expectedStart = lastOpened?.StartDate.AddMonths(1);
            if (period.OpenedAt is not null
                || (expectedStart.HasValue && period.StartDate != expectedStart.Value)
                || (!expectedStart.HasValue && period.PeriodNumber != 1))
            {
                TempData["Error"] = "لا يمكن تجاوز تسلسل الفترات؛ اختر الفترة التالية مباشرة";
                return RedirectToAction(nameof(Index), new { year = period.FinancialYear.Year });
            }

            await InitializePeriodBalancesAsync(period);
        }

        var now = DateTime.UtcNow;
        period.IsOpen = true;
        period.OpenedAt = now;
        period.OpenedBy = User.Identity?.Name ?? "غير معروف";
        period.ClosedAt = null;
        period.ClosedBy = null;
        db.FinancialPeriodActions.Add(new FinancialPeriodAction
        {
            FinancialPeriod = period,
            Action = isReopening ? "Reopened" : "Opened",
            UserName = User.Identity?.Name ?? "غير معروف",
            OccurredAt = now,
            Reason = isReopening ? model.Reason?.Trim() : null
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = isReopening ? "تمت إعادة فتح الفترة" : "تم فتح الفترة";
        return RedirectToAction(nameof(Details), new { id = period.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClosePeriod(int id)
    {
        if (!CanManage())
        {
            return Forbid();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var period = await db.FinancialPeriods
            .Include(x => x.FinancialYear)
            .SingleOrDefaultAsync(x => x.Id == id);
        if (period is null)
        {
            return NotFound();
        }
        if (!period.IsOpen)
        {
            TempData["Error"] = "الفترة مغلقة مسبقًا";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (await db.FinancialPeriodExpenses.AnyAsync(x => x.FinancialPeriodId == id && !x.IsReviewed))
        {
            TempData["Error"] = "راجع المبالغ غير المسددة لجميع المصروفات قبل إغلاق الفترة";
            return RedirectToAction(nameof(Details), new { id });
        }

        var now = DateTime.UtcNow;
        period.IsOpen = false;
        period.ClosedBy = User.Identity?.Name ?? "غير معروف";
        period.ClosedAt = now;
        db.FinancialPeriodActions.Add(new FinancialPeriodAction
        {
            FinancialPeriodId = id,
            Action = "Closed",
            UserName = User.Identity?.Name ?? "غير معروف",
            OccurredAt = now
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم إغلاق الفترة وأصبحت للقراءة فقط";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExpenseReview(FinancialPeriodExpenseReviewViewModel model)
    {
        if (!CanManage())
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var period = await db.FinancialPeriods.SingleOrDefaultAsync(x => x.Id == model.PeriodId);
        if (period is null)
        {
            return NotFound();
        }
        if (!period.IsOpen)
        {
            TempData["Error"] = "لا يمكن تعديل بيانات فترة مغلقة";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "تحقق من مبالغ المصروفات المدخلة";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }

        var expenseIds = model.Rows.Select(x => x.Id).ToHashSet();
        var expenses = await db.FinancialPeriodExpenses
            .Where(x => x.FinancialPeriodId == model.PeriodId && expenseIds.Contains(x.Id))
            .ToListAsync();
        if (expenses.Count != expenseIds.Count || model.Rows.Count != expenseIds.Count)
        {
            return BadRequest();
        }
        foreach (var expense in expenses)
        {
            var row = model.Rows.Single(x => x.Id == expense.Id);
            expense.ExpectedAmount = row.ExpectedAmount;
            expense.UnpaidClosingAmount = row.UnpaidClosingAmount;
            expense.IsReviewed = row.IsReviewed;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حفظ مراجعة المصروفات";
        return RedirectToAction(nameof(Details), new { id = model.PeriodId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSupplierBalance(FinancialPeriodBalanceEditViewModel model)
    {
        if (!CanManage())
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var period = await db.FinancialPeriods.SingleOrDefaultAsync(x => x.Id == model.PeriodId);
        if (period is null)
        {
            return NotFound();
        }
        if (!period.IsOpen)
        {
            TempData["Error"] = "لا يمكن تعديل رصيد فترة مغلقة";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }
        var supplier = await db.Suppliers.SingleOrDefaultAsync(x => x.Id == model.PartyId);
        if (supplier is null || (!supplier.IsActive
            && !await db.FinancialPeriodSupplierBalances.AnyAsync(
                x => x.FinancialPeriodId == model.PeriodId && x.SupplierId == model.PartyId)
            && !await db.Operations.AnyAsync(
                x => x.FinancialPeriodId == model.PeriodId && x.SupplierId == model.PartyId)))
        {
            return BadRequest();
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "أدخل رصيدًا افتتاحيًا صحيحًا";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }

        var balance = await db.FinancialPeriodSupplierBalances.SingleOrDefaultAsync(
            x => x.FinancialPeriodId == model.PeriodId && x.SupplierId == model.PartyId);
        if (model.OpeningBalance == 0)
        {
            if (balance is not null)
            {
                db.FinancialPeriodSupplierBalances.Remove(balance);
            }
        }
        else if (balance is null)
        {
            db.FinancialPeriodSupplierBalances.Add(new FinancialPeriodSupplierBalance
            {
                FinancialPeriodId = model.PeriodId,
                SupplierId = model.PartyId,
                OpeningBalance = model.OpeningBalance
            });
        }
        else
        {
            balance.OpeningBalance = model.OpeningBalance;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حفظ رصيد المورد الافتتاحي";
        return RedirectToAction(nameof(Details), new { id = model.PeriodId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCustomerBalance(FinancialPeriodBalanceEditViewModel model)
    {
        if (!CanManage())
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var period = await db.FinancialPeriods.SingleOrDefaultAsync(x => x.Id == model.PeriodId);
        if (period is null)
        {
            return NotFound();
        }
        if (!period.IsOpen)
        {
            TempData["Error"] = "لا يمكن تعديل رصيد فترة مغلقة";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }
        var customer = await db.Customers.SingleOrDefaultAsync(x => x.Id == model.PartyId);
        if (customer is null || (!customer.IsActive
            && !await db.FinancialPeriodCustomerBalances.AnyAsync(
                x => x.FinancialPeriodId == model.PeriodId && x.CustomerId == model.PartyId)
            && !await db.Operations.AnyAsync(
                x => x.FinancialPeriodId == model.PeriodId && x.CustomerId == model.PartyId)))
        {
            return BadRequest();
        }
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "أدخل رصيدًا افتتاحيًا صحيحًا";
            return RedirectToAction(nameof(Details), new { id = model.PeriodId });
        }

        var balance = await db.FinancialPeriodCustomerBalances.SingleOrDefaultAsync(
            x => x.FinancialPeriodId == model.PeriodId && x.CustomerId == model.PartyId);
        if (model.OpeningBalance == 0)
        {
            if (balance is not null)
            {
                db.FinancialPeriodCustomerBalances.Remove(balance);
            }
        }
        else if (balance is null)
        {
            db.FinancialPeriodCustomerBalances.Add(new FinancialPeriodCustomerBalance
            {
                FinancialPeriodId = model.PeriodId,
                CustomerId = model.PartyId,
                OpeningBalance = model.OpeningBalance
            });
        }
        else
        {
            balance.OpeningBalance = model.OpeningBalance;
        }
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حفظ رصيد العميل الافتتاحي";
        return RedirectToAction(nameof(Details), new { id = model.PeriodId });
    }

    private bool CanManage() =>
        PermissionNames.HasPermission(User, PermissionNames.FinancialPeriodsManage);

    private async Task InitializePeriodBalancesAsync(FinancialPeriod period)
    {
        var priorPeriod = await db.FinancialPeriods.AsNoTracking()
            .Where(x => x.StartDate < period.StartDate && x.OpenedAt != null && x.ClosedAt != null)
            .OrderByDescending(x => x.StartDate)
            .FirstOrDefaultAsync();

        var defaults = await db.MonthlyExpenseDefaults.AsNoTracking()
            .Where(x => x.MonthNumber == period.PeriodNumber)
            .ToListAsync();
        var carried = priorPeriod is null
            ? []
            : await db.FinancialPeriodExpenses.AsNoTracking()
                .Where(x => x.FinancialPeriodId == priorPeriod.Id && x.UnpaidClosingAmount > 0)
                .Select(x => new { x.ExpenseCategoryId, x.UnpaidClosingAmount })
                .ToListAsync();
        var expenseAmounts = defaults.ToDictionary(x => x.ExpenseCategoryId, x => x.Amount);
        foreach (var item in carried)
        {
            expenseAmounts[item.ExpenseCategoryId] = expenseAmounts.GetValueOrDefault(item.ExpenseCategoryId)
                + item.UnpaidClosingAmount;
        }
        foreach (var item in expenseAmounts)
        {
            var defaultAmount = defaults.FirstOrDefault(x => x.ExpenseCategoryId == item.Key)?.Amount ?? 0;
            db.FinancialPeriodExpenses.Add(new FinancialPeriodExpense
            {
                FinancialPeriodId = period.Id,
                ExpenseCategoryId = item.Key,
                DefaultAmount = defaultAmount,
                CarriedAmount = item.Value - defaultAmount,
                ExpectedAmount = item.Value
            });
        }

        if (priorPeriod is not null)
        {
            var priorOperations = await db.Operations.AsNoTracking()
                .Where(x => x.FinancialPeriodId == priorPeriod.Id && !x.IsDeleted)
                .Include(x => x.OperationCategory)
                .ToListAsync();
            foreach (var balance in await BuildSupplierBalancesAsync(priorPeriod, priorOperations))
            {
                if (balance.ClosingBalance > 0)
                {
                    db.FinancialPeriodSupplierBalances.Add(new FinancialPeriodSupplierBalance
                    {
                        FinancialPeriodId = period.Id,
                        SupplierId = balance.PartyId,
                        OpeningBalance = balance.ClosingBalance
                    });
                }
            }
            foreach (var balance in await BuildCustomerBalancesAsync(priorPeriod, priorOperations))
            {
                if (balance.ClosingBalance > 0)
                {
                    db.FinancialPeriodCustomerBalances.Add(new FinancialPeriodCustomerBalance
                    {
                        FinancialPeriodId = period.Id,
                        CustomerId = balance.PartyId,
                        OpeningBalance = balance.ClosingBalance
                    });
                }
            }
        }
    }

    private async Task<List<FinancialPeriodBalanceRowViewModel>> BuildSupplierBalancesAsync(
        FinancialPeriod period,
        IReadOnlyCollection<Operation> operations)
    {
        var openingBalances = await db.FinancialPeriodSupplierBalances.AsNoTracking()
            .Where(x => x.FinancialPeriodId == period.Id)
            .ToDictionaryAsync(x => x.SupplierId, x => x.OpeningBalance);
        var supplierIds = openingBalances.Keys
            .Concat(operations.Where(x => x.SupplierId.HasValue).Select(x => x.SupplierId!.Value))
            .Distinct()
            .ToList();
        var suppliers = await db.Suppliers.AsNoTracking()
            .Where(x => supplierIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        return supplierIds.Select(id =>
        {
            var supplierOperations = operations.Where(x => x.SupplierId == id).ToList();
            var purchases = supplierOperations
                .Where(x => x.Type == OperationType.Purchase)
                .Sum(x => x.CreditAmount);
            var payments = supplierOperations
                .Where(x => x.Type == OperationType.Repayment
                    && x.OperationCategory?.Code == OperationCategoryCodes.SupplierRepayment)
                .Sum(TotalPayment);
            return new FinancialPeriodBalanceRowViewModel
            {
                PartyId = id,
                PartyName = suppliers.GetValueOrDefault(id) ?? string.Empty,
                OpeningBalance = openingBalances.GetValueOrDefault(id),
                PeriodDebits = purchases,
                PeriodPayments = payments
            };
        })
        .Where(x => x.OpeningBalance != 0 || x.PeriodDebits != 0 || x.PeriodPayments != 0)
        .OrderBy(x => x.PartyName)
        .ToList();
    }

    private async Task<List<FinancialPeriodBalanceRowViewModel>> BuildCustomerBalancesAsync(
        FinancialPeriod period,
        IReadOnlyCollection<Operation> operations)
    {
        var openingBalances = await db.FinancialPeriodCustomerBalances.AsNoTracking()
            .Where(x => x.FinancialPeriodId == period.Id)
            .ToDictionaryAsync(x => x.CustomerId, x => x.OpeningBalance);
        var customerIds = openingBalances.Keys
            .Concat(operations.Where(x => x.CustomerId.HasValue).Select(x => x.CustomerId!.Value))
            .Distinct()
            .ToList();
        var customers = await db.Customers.AsNoTracking()
            .Where(x => customerIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Name);

        return customerIds.Select(id =>
        {
            var customerOperations = operations.Where(x => x.CustomerId == id).ToList();
            var creditSales = customerOperations
                .Where(x => x.Type == OperationType.Sale)
                .Sum(x => x.CreditAmount);
            var collections = customerOperations
                .Where(x => x.Type == OperationType.CustomerCollection)
                .Sum(TotalPayment);
            return new FinancialPeriodBalanceRowViewModel
            {
                PartyId = id,
                PartyName = customers.GetValueOrDefault(id) ?? string.Empty,
                OpeningBalance = openingBalances.GetValueOrDefault(id),
                PeriodDebits = creditSales,
                PeriodPayments = collections
            };
        })
        .Where(x => x.OpeningBalance != 0 || x.PeriodDebits != 0 || x.PeriodPayments != 0)
        .OrderBy(x => x.PartyName)
        .ToList();
    }

    private static decimal TotalPayment(Operation operation) =>
        operation.CashAmount + operation.BankAmount + operation.TabbyAmount + operation.TamaraAmount;
}
