using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using Plant_Nursery.Services;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class DailyOperationsController(
    PlantNurseryDbContext db,
    FinancialPeriodService financialPeriodService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateTime? date)
    {
        if (!CanManageDailyOperations())
        {
            return Forbid();
        }

        var selectedDate = date?.Date ?? DateTime.Today;
        var selectedPeriod = await financialPeriodService.GetOpenPeriodForDateAsync(selectedDate);
        ViewBag.CanWriteToSelectedPeriod = selectedPeriod is not null && selectedDate <= DateTime.Today;
        ViewBag.SelectedFinancialPeriod = selectedPeriod;
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        var operationTypes = await GetOperationTypesAsync();
        var typeNames = operationTypes.ToDictionary(x => x.Code, x => x.Name);
        var model = CreateViewModel(selectedDate, operationTypes);
        var sheet = await db.DailyOperationSheets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OperationDate == selectedDate);

        if (sheet is not null)
        {
            var operations = await db.Operations.AsNoTracking()
                .Include(x => x.OperationCategory)
                .Where(x => x.DailyOperationSheetId == sheet.Id && !x.IsDeleted)
                .ToListAsync();
            LoadRows(model, operations);
        }

        await PrepareReferenceOptionsAsync(model.Rows);
        if (selectedDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.OperationDate), "لا يمكن تسجيل عمليات بتاريخ مستقبلي");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(DailyOperationsViewModel model)
    {
        if (!CanManageDailyOperations())
        {
            return Forbid();
        }

        EmptyAmountModelStateNormalizer.Normalize(ModelState);
        var operationTypes = await GetOperationTypesAsync();
        var typeNames = operationTypes.ToDictionary(x => x.Code, x => x.Name);
        var legacyTypeValues = operationTypes.ToDictionary(x => x.Code, x => x.LegacyValue);
        NormalizeRows(model, operationTypes);
        model.OperationDate = model.OperationDate.Date;
        var canUseBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        ViewBag.CanViewBank2 = canUseBank2;
        if (!canUseBank2)
        {
            EmptyAmountModelStateNormalizer.RemoveBank2Entries(ModelState);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var financialPeriod = await financialPeriodService.GetOpenPeriodForDateAsync(model.OperationDate);
        ViewBag.CanWriteToSelectedPeriod = financialPeriod is not null && model.OperationDate <= DateTime.Today;
        ViewBag.SelectedFinancialPeriod = financialPeriod;
        if (financialPeriod is null)
        {
            ModelState.AddModelError(nameof(model.OperationDate), "تاريخ العمليات يجب أن يقع ضمن الفترة المالية المفتوحة");
        }
        var sheet = await db.DailyOperationSheets
            .SingleOrDefaultAsync(x => x.OperationDate == model.OperationDate);
        List<Operation> existingOperations = sheet is null
            ? []
            : await db.Operations
                .Where(x => x.DailyOperationSheetId == sheet.Id)
                .ToListAsync();

        if (!canUseBank2)
        {
            var savedBank2Amount = existingOperations
                .FirstOrDefault(x => x.Type == OperationType.Sale)?.Bank2Amount ?? 0;
            var saleRow = model.Rows.FirstOrDefault(x => x.Type == OperationType.Sale);
            if (saleRow is not null)
            {
                saleRow.Bank2Amount = savedBank2Amount;
            }

            foreach (var row in model.Rows.Where(x => x.Type != OperationType.Sale))
            {
                row.Bank2Amount = 0;
            }
        }

        var existingByType = existingOperations
            .GroupBy(x => x.Type)
            .ToDictionary(group => group.Key, group => group.First());
        foreach (var row in model.Rows.Where(HasAmounts))
        {
            var existing = existingByType.GetValueOrDefault(row.Type);
            var supplier = row.SupplierId.HasValue
                ? await db.Suppliers.SingleOrDefaultAsync(x => x.Id == row.SupplierId.Value)
                : null;
            var customer = row.CustomerId.HasValue
                ? await db.Customers.SingleOrDefaultAsync(x => x.Id == row.CustomerId.Value)
                : null;
            var worker = row.WorkerId.HasValue
                ? await db.Workers.SingleOrDefaultAsync(x => x.Id == row.WorkerId.Value)
                : null;
            var expenseCategory = row.ExpenseCategoryId.HasValue
                ? await db.ExpenseCategories.SingleOrDefaultAsync(x => x.Id == row.ExpenseCategoryId.Value)
                : null;
            var operationCategory = row.Type == OperationType.CustomerCollection
                ? await db.OperationCategories.SingleOrDefaultAsync(
                    x => x.Code == OperationCategoryCodes.CustomerCollection && x.IsActive)
                : row.OperationCategoryId.HasValue
                    ? await db.OperationCategories.SingleOrDefaultAsync(x => x.Id == row.OperationCategoryId.Value)
                    : null;
            if (row.Type == OperationType.CustomerCollection)
            {
                row.OperationCategoryId = operationCategory?.Id;
            }
            var categoryTypeCode = OperationTypeCodes.For(row.Type);
            var requiresOperationCategory = row.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection;
            if (requiresOperationCategory
                && (operationCategory is null
                    || operationCategory.OperationTypeCode != categoryTypeCode
                    || (!operationCategory.IsActive && row.OperationCategoryId != existing?.OperationCategoryId)))
            {
                ModelState.AddModelError(string.Empty, "اختر تصنيفًا نشطًا ومناسبًا لنوع العملية");
            }
            if (!requiresOperationCategory && row.OperationCategoryId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "تصنيف العملية غير متاح لهذا النوع");
            }
            var isWorkerWithdrawal = operationCategory?.Code == OperationCategoryCodes.WorkerWithdrawal;
            var isSupplierRepayment = operationCategory?.Code == OperationCategoryCodes.SupplierRepayment;

            if (row.SupplierId.HasValue
                && (supplier is null || (!supplier.IsActive && row.SupplierId != existing?.SupplierId)))
            {
                ModelState.AddModelError(string.Empty, "اختر موردًا نشطًا");
            }
            if (row.CustomerId.HasValue
                && (customer is null || (!customer.IsActive && row.CustomerId != existing?.CustomerId)))
            {
                ModelState.AddModelError(string.Empty, "اختر عميلًا نشطًا");
            }
            if (row.WorkerId.HasValue
                && (worker is null || (!worker.IsActive && row.WorkerId != existing?.WorkerId)))
            {
                ModelState.AddModelError(string.Empty, "اختر عاملًا نشطًا");
            }
            if (row.ExpenseCategoryId.HasValue
                && (expenseCategory is null
                    || (!expenseCategory.IsActive && row.ExpenseCategoryId != existing?.ExpenseCategoryId)))
            {
                ModelState.AddModelError(string.Empty, "اختر تصنيف مصروف نشطًا");
            }
            if (row.Type == OperationType.Purchase && row.WorkerId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "لا يمكن ربط العامل بعملية مشتريات");
            }
            if (row.Type == OperationType.Expense
                && (row.SupplierId.HasValue || row.WorkerId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "اختر تصنيف المصروف فقط لصف المصروفات");
            }
            if (row.Type == OperationType.Purchase && row.ExpenseCategoryId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "تصنيف المصروف غير متاح للمشتريات");
            }
            if (row.Type == OperationType.Withdrawal
                && (row.SupplierId.HasValue || row.ExpenseCategoryId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "لا يمكن ربط مورد أو تصنيف مصروف بالسحوبات");
            }
            if (row.Type == OperationType.OwnerSupport
                && (row.SupplierId.HasValue
                    || row.CustomerId.HasValue
                    || row.WorkerId.HasValue
                    || row.ExpenseCategoryId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "دعم المتجر لا يرتبط بطرف أو تصنيف آخر");
            }
            if (row.Type == OperationType.Withdrawal
                && isWorkerWithdrawal
                && row.WorkerId is null)
            {
                ModelState.AddModelError(string.Empty, "اختر العامل المسحوب له");
            }
            if (row.Type == OperationType.Withdrawal
                && row.WorkerId.HasValue
                && !isWorkerWithdrawal)
            {
                ModelState.AddModelError(string.Empty, "اختر تصنيف سحب العامل لربط عامل");
            }
            if (row.Type == OperationType.Repayment
                && !isSupplierRepayment
                && row.SupplierId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "اختر المورد عند التسديد للمورد فقط");
            }
            if (row.Type == OperationType.Repayment
                && isSupplierRepayment
                && row.SupplierId is null)
            {
                ModelState.AddModelError(string.Empty, "اختر المورد الذي تم تسديده");
            }
            if (row.Type == OperationType.Repayment
                && (row.WorkerId.HasValue || row.ExpenseCategoryId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "لا يمكن ربط عامل أو تصنيف مصروف بالتسديدات");
            }
            if (row.Type == OperationType.CustomerCollection && !row.CustomerId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "اختر العميل الذي تم التحصيل منه");
            }
            if (row.Type == OperationType.CustomerCollection
                && customer is not null
                && !customer.IsActive
                && row.CustomerId != existing?.CustomerId)
            {
                ModelState.AddModelError(string.Empty, "اختر عميلًا نشطًا للتحصيل");
            }
            if (row.Type is not (OperationType.Sale or OperationType.CustomerCollection) && row.CustomerId.HasValue)
            {
                ModelState.AddModelError(string.Empty, "يمكن ربط العميل بالمبيعات أو التحصيل فقط");
            }
            if (row.Type == OperationType.CustomerCollection
                && (operationCategory?.Code != OperationCategoryCodes.CustomerCollection
                    || row.SupplierId.HasValue
                    || row.WorkerId.HasValue
                    || row.ExpenseCategoryId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "بيانات تحصيل العميل غير صحيحة");
            }
            if (row.Type == OperationType.Sale
                && (row.SupplierId.HasValue || row.WorkerId.HasValue || row.ExpenseCategoryId.HasValue))
            {
                ModelState.AddModelError(string.Empty, "لا يمكن ربط هذه البيانات بالمبيعات");
            }
        }

        if (model.OperationDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.OperationDate), "لا يمكن تسجيل عمليات بتاريخ مستقبلي");
        }

        foreach (var row in model.Rows)
        {
            if (row.Type != OperationType.Sale && row.Bank2Amount != 0)
            {
                ModelState.AddModelError(string.Empty, "بنك 2 متاح للمبيعات فقط");
            }
        }

        var rowsWithAmounts = model.Rows.Where(HasAmounts).ToList();
        if (rowsWithAmounts.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "أدخل مبلغًا واحدًا على الأقل");
        }

        foreach (var row in model.Rows)
        {
            if (row.Type is OperationType.Withdrawal or OperationType.OwnerSupport
                && (row.TabbyAmount != 0 || row.TamaraAmount != 0))
            {
                ModelState.AddModelError(string.Empty, "تابي وتمارا غير متاحين للسحوبات ودعم المتجر");
            }
            if ((row.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection or OperationType.OwnerSupport)
                && row.CreditAmount != 0)
            {
                ModelState.AddModelError(string.Empty, "السحوبات والتسديدات والتحصيلات ودعم المتجر لا تقبل مبلغًا آجلًا");
            }
        }

        if (!ModelState.IsValid)
        {
            await PrepareReferenceOptionsAsync(model.Rows);
            return View("Index", model);
        }

        var userName = User.Identity?.Name ?? "غير معروف";
        var now = DateTime.UtcNow;
        if (sheet is null)
        {
            sheet = new DailyOperationSheet
            {
                OperationDate = model.OperationDate,
                CreatedBy = userName,
                CreatedAt = now
            };
            db.DailyOperationSheets.Add(sheet);
        }
        else
        {
            sheet.UpdatedBy = userName;
            sheet.UpdatedAt = now;
        }

        foreach (var row in model.Rows)
        {
            var operation = existingOperations.FirstOrDefault(x => x.Type == row.Type);
            if (!HasAmounts(row))
            {
                if (operation is not null && !operation.IsDeleted)
                {
                    operation.IsDeleted = true;
                    operation.UpdatedBy = userName;
                    operation.UpdatedAt = now;
                }
                continue;
            }

            if (operation is null)
            {
                operation = new Operation
                {
                    Type = row.Type,
                    CreatedBy = userName,
                    CreatedAt = now,
                    DailyOperationSheet = sheet
                };
                db.Operations.Add(operation);
            }
            else
            {
                operation.UpdatedBy = userName;
                operation.UpdatedAt = now;
                operation.IsDeleted = false;
            }

            var supplierChanged = operation.SupplierId != row.SupplierId;
            var customerChanged = operation.CustomerId != row.CustomerId;
            var workerChanged = operation.WorkerId != row.WorkerId;
            var operationCategory = row.OperationCategoryId.HasValue
                ? await db.OperationCategories.SingleAsync(x => x.Id == row.OperationCategoryId.Value)
                : null;
            operation.OperationDate = model.OperationDate;
            operation.FinancialPeriodId = financialPeriod!.Id;
            operation.LegacyTypeValue = legacyTypeValues[OperationTypeCodes.For(row.Type)]
                ?? throw new InvalidOperationException("نوع العملية لا يملك قيمة توافقية.");
            operation.Category = operationCategory?.Name
                ?? (row.Type == OperationType.Expense && row.ExpenseCategoryId.HasValue
                    ? await db.ExpenseCategories.Where(x => x.Id == row.ExpenseCategoryId.Value).Select(x => x.Name).SingleAsync()
                    : typeNames[OperationTypeCodes.For(row.Type)]);
            operation.SupplierId = row.Type is OperationType.Purchase or OperationType.Repayment
                ? row.SupplierId
                : null;
            operation.CustomerId = row.Type is OperationType.Sale or OperationType.CustomerCollection
                ? row.CustomerId
                : null;
            operation.WorkerId = row.Type == OperationType.Withdrawal ? row.WorkerId : null;
            operation.ExpenseCategoryId = row.Type == OperationType.Expense ? row.ExpenseCategoryId : null;
            operation.OperationCategoryId = operationCategory?.Id;
            operation.Description = NormalizeOptionalText(row.Description);
            operation.CashAmount = row.CashAmount;
            operation.BankAmount = row.BankAmount;
            operation.Bank2Amount = row.Type == OperationType.Sale ? row.Bank2Amount : 0;
            operation.CreditAmount = row.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection or OperationType.OwnerSupport
                ? 0
                : row.CreditAmount;
            operation.TabbyAmount = row.TabbyAmount;
            operation.TamaraAmount = row.TamaraAmount;
            operation.Party = row.SupplierId.HasValue
                ? !supplierChanged && !string.IsNullOrWhiteSpace(operation.Party)
                    ? operation.Party
                    : await db.Suppliers.Where(x => x.Id == row.SupplierId.Value).Select(x => x.Name).SingleAsync()
                : row.WorkerId.HasValue
                    ? !workerChanged && !string.IsNullOrWhiteSpace(operation.Party)
                        ? operation.Party
                        : await db.Workers.Where(x => x.Id == row.WorkerId.Value).Select(x => x.Name).SingleAsync()
                    : operation.CustomerId.HasValue
                        ? !customerChanged && !string.IsNullOrWhiteSpace(operation.Party)
                            ? operation.Party
                            : await db.Customers
                                .Where(x => x.Id == operation.CustomerId.Value)
                                .Select(x => x.Name)
                                .SingleAsync()
                    : null;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حفظ العمليات اليومية";
        return RedirectToAction("Index", "Home");
    }

    private bool CanManageDailyOperations()
    {
        return PermissionNames.HasPermission(User, PermissionNames.DailyOperations);
    }

    private async Task PrepareReferenceOptionsAsync(IEnumerable<DailyOperationRowViewModel> rows)
    {
        var supplierIds = rows.Where(x => x.SupplierId.HasValue).Select(x => x.SupplierId!.Value).ToHashSet();
        var customerIds = rows.Where(x => x.CustomerId.HasValue).Select(x => x.CustomerId!.Value).ToHashSet();
        var workerIds = rows.Where(x => x.WorkerId.HasValue).Select(x => x.WorkerId!.Value).ToHashSet();
        var expenseCategoryIds = rows.Where(x => x.ExpenseCategoryId.HasValue).Select(x => x.ExpenseCategoryId!.Value).ToHashSet();

        ViewBag.Suppliers = await db.Suppliers.AsNoTracking()
            .Where(x => x.IsActive || supplierIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.Customers = await db.Customers.AsNoTracking()
            .Where(x => x.IsActive || customerIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.Workers = await db.Workers.AsNoTracking()
            .Where(x => x.IsActive || workerIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.ExpenseCategories = await db.ExpenseCategories.AsNoTracking()
            .Where(x => x.IsActive || expenseCategoryIds.Contains(x.Id))
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync();
        var operationCategoryIds = rows.Where(x => x.OperationCategoryId.HasValue)
            .Select(x => x.OperationCategoryId!.Value)
            .ToHashSet();
        var operationCategories = await db.OperationCategories.AsNoTracking()
            .Where(x => x.IsActive || operationCategoryIds.Contains(x.Id))
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync();
        ViewBag.WithdrawalCategories = operationCategories
            .Where(x => x.OperationTypeCode == OperationTypeCodes.Withdrawal)
            .ToList();
        ViewBag.RepaymentCategories = operationCategories
            .Where(x => x.OperationTypeCode == OperationTypeCodes.Repayment)
            .ToList();
        foreach (var row in rows.Where(x => x.OperationCategoryId is null))
        {
            var defaultCode = row.Type switch
            {
                OperationType.Withdrawal => OperationCategoryCodes.OwnerWithdrawal,
                OperationType.Repayment => OperationCategoryCodes.UnspecifiedRepayment,
                OperationType.CustomerCollection => OperationCategoryCodes.CustomerCollection,
                _ => null
            };
            if (defaultCode is not null)
            {
                row.OperationCategoryId = operationCategories
                    .FirstOrDefault(x => x.Code == defaultCode)?.Id;
            }
        }
    }

    private static DailyOperationsViewModel CreateViewModel(
        DateTime date,
        IReadOnlyCollection<OperationTypeDefinition> operationTypes)
    {
        return new DailyOperationsViewModel
        {
            OperationDate = date,
            Rows = operationTypes.Select(operationType => new DailyOperationRowViewModel
            {
                Type = OperationTypeCodes.Parse(operationType.Code),
                Label = operationType.Name
            }).ToList()
        };
    }

    private void NormalizeRows(
        DailyOperationsViewModel model,
        IReadOnlyCollection<OperationTypeDefinition> operationTypes)
    {
        var submittedRows = model.Rows ?? [];
        if (submittedRows.Count != operationTypes.Count)
        {
            ModelState.AddModelError(nameof(model.Rows), "يجب إدخال صف لكل نوع عملية");
        }

        var rows = CreateViewModel(model.OperationDate, operationTypes).Rows;
        for (var index = 0; index < Math.Min(submittedRows.Count, rows.Count); index++)
        {
            var submitted = submittedRows[index];
            rows[index].CashAmount = submitted.CashAmount;
            rows[index].BankAmount = submitted.BankAmount;
            rows[index].Bank2Amount = submitted.Bank2Amount;
            rows[index].CreditAmount = submitted.CreditAmount;
            rows[index].TabbyAmount = submitted.TabbyAmount;
            rows[index].TamaraAmount = submitted.TamaraAmount;
            rows[index].Description = submitted.Description;
            rows[index].SupplierId = submitted.SupplierId;
            rows[index].CustomerId = submitted.CustomerId;
            rows[index].WorkerId = submitted.WorkerId;
            rows[index].ExpenseCategoryId = submitted.ExpenseCategoryId;
            rows[index].OperationCategoryId = submitted.OperationCategoryId;
        }
        model.Rows = rows;
    }

    private static void LoadRows(DailyOperationsViewModel model, IEnumerable<Operation> operations)
    {
        foreach (var operation in operations)
        {
            var row = model.Rows.FirstOrDefault(x => x.Type == operation.Type);
            if (row is null)
            {
                continue;
            }

            row.CashAmount = operation.CashAmount;
            row.BankAmount = operation.BankAmount;
            row.Bank2Amount = operation.Bank2Amount;
            row.CreditAmount = operation.CreditAmount;
            row.TabbyAmount = operation.TabbyAmount;
            row.TamaraAmount = operation.TamaraAmount;
            row.Description = operation.Description;
            row.SupplierId = operation.SupplierId;
            row.CustomerId = operation.CustomerId;
            row.WorkerId = operation.WorkerId;
            row.ExpenseCategoryId = operation.ExpenseCategoryId;
            row.OperationCategoryId = operation.OperationCategoryId;
        }
    }

    private static bool HasAmounts(DailyOperationRowViewModel row)
    {
        return row.CashAmount > 0
            || row.BankAmount > 0
            || row.Bank2Amount > 0
            || row.CreditAmount > 0
            || row.TabbyAmount > 0
            || row.TamaraAmount > 0;
    }

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private Task<List<OperationTypeDefinition>> GetOperationTypesAsync()
    {
        return db.OperationTypes.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ToListAsync();
    }
}
