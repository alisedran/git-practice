using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using Plant_Nursery.Services;
using System.Data;
using System.Text.Json;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// ينفذ دورة حياة العمليات التشغيلية: العرض والتسجيل والتعديل والحذف والمنطق النقدي المرتبط بها.
/// </summary>
public sealed class OperationsController(
    PlantNurseryDbContext db,
    ILogger<OperationsController> logger,
    FinancialPeriodService financialPeriodService,
    UserManager<IdentityUser> userManager,
    SignInManager<IdentityUser> signInManager) : Controller
{
    /// <summary>
    /// يعرض أحدث العمليات مع ترشيح النوع والتاريخ وصلاحية بنك 2 على المبالغ.
    /// </summary>
    public async Task<IActionResult> Index(OperationType? type, DateTime? date)
    {
        if (!await RefreshPermissionsAsync() || !PermissionNames.HasPermission(User, PermissionNames.Operations))
        {
            return Forbid();
        }
        var query = db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (type.HasValue)
        {
            var typeCode = OperationTypeCodes.For(type.Value);
            query = query.Where(x => x.TypeCode == typeCode);
        }
        if (date.HasValue)
        {
            query = query.Where(x => x.OperationDate == date.Value.Date);
        }
        var operations = await query
            .Include(x => x.OperationTypeDefinition)
            .Include(x => x.ProductCategory)
            .Include(x => x.ExpenseCategory)
            .Include(x => x.OperationCategory)
            .Include(x => x.FinancialPeriod)
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .Take(200)
            .ToListAsync();

        ViewBag.Type = type;
        ViewBag.Date = date?.Date;
        var activePeriodId = await financialPeriodService.GetOpenPeriodAsync();
        ViewBag.CanWriteInPeriod = activePeriodId is not null;
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        ViewBag.OperationTypes = await db.OperationTypes.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ToListAsync();
        return View(operations);
    }

    [HttpGet]
    /// <summary>
    /// يجهز نموذج تسجيل عملية جديدة ويطبق الصلاحية الخاصة بنوع العملية المطلوب.
    /// </summary>
    public async Task<IActionResult> Create(OperationType? type)
    {
        var permission = PermissionNames.PermissionFor(type ?? OperationType.Sale);
        if (!PermissionNames.HasPermission(User, permission))
        {
            return Forbid();
        }
        var operationType = type ?? OperationType.Sale;
        var openPeriod = await financialPeriodService.GetOpenPeriodAsync();
        if (openPeriod is null)
        {
            TempData["Error"] = "لا توجد فترة مالية مفتوحة لتسجيل العمليات";
            return RedirectToAction(nameof(Index));
        }
        var categories = await GetAllowedCategoriesAsync(operationType);
        var defaultCategory = operationType == OperationType.Withdrawal
            ? (await GetCategoryOptionsAsync())[OperationTypeCodes.Withdrawal]
                .FirstOrDefault(x => x.Code == OperationCategoryCodes.OwnerWithdrawal)?.Name
            : categories.FirstOrDefault();
        var operation = new Operation
        {
            OperationDate = DateTime.Today,
            Type = operationType,
            Category = defaultCategory ?? string.Empty
        };
        if (operationType == OperationType.Purchase)
        {
            operation.SupplierId = await db.Suppliers.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();
        }
        else if (operationType is OperationType.Sale or OperationType.CustomerCollection)
        {
            operation.CustomerId = await db.Customers.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.Name)
                .Select(x => (int?)x.Id)
                .FirstOrDefaultAsync();
        }
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        SetPeriodDateBounds(openPeriod);
        await PrepareOperationFormAsync(operation.SupplierId, operation.WorkerId, operation.CustomerId);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يتحقق من بيانات العملية ثم يضيف السجل ويضبط حقول الإنشاء والتدقيق.
    /// </summary>
    public async Task<IActionResult> Create(
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,Bank2Amount,CreditAmount,TabbyAmount,TamaraAmount,Party,SupplierId,CustomerId,WorkerId")]
        Operation operation)
    {
        var permission = PermissionNames.PermissionFor(operation.Type);
        if (!PermissionNames.HasPermission(User, permission))
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        EmptyAmountModelStateNormalizer.Normalize(ModelState);
        var canUseBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        ViewBag.CanViewBank2 = canUseBank2;
        if (!canUseBank2 || operation.Type != OperationType.Sale)
        {
            EmptyAmountModelStateNormalizer.RemoveBank2Entries(ModelState);
        }
        if (!canUseBank2 || operation.Type != OperationType.Sale)
        {
            operation.Bank2Amount = 0;
        }
        operation.Id = 0;
        operation.IsDeleted = false;
        operation.CreatedBy = string.Empty;
        operation.CreatedAt = DateTime.UtcNow;
        operation.UpdatedBy = null;
        operation.UpdatedAt = null;
        var typeDefinition = await db.OperationTypes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Code == operation.TypeCode);
        if (typeDefinition?.LegacyValue is int legacyTypeValue)
        {
            operation.LegacyTypeValue = legacyTypeValue;
        }
        else
        {
            ModelState.AddModelError(nameof(operation.Type), "نوع العملية غير معرف في البيانات الأساسية");
        }
        if (operation.Type == OperationType.CustomerCollection)
        {
            var fixedCollectionCategory = await db.OperationCategories.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Code == OperationCategoryCodes.CustomerCollection && x.IsActive);
            if (fixedCollectionCategory is null)
            {
                ModelState.AddModelError(nameof(operation.Category), "تصنيف تحصيل العملاء غير مهيأ");
            }
            else
            {
                operation.Category = fixedCollectionCategory.Name;
                ModelState.Remove(nameof(operation.Category));
            }
        }
        if (operation.Type is OperationType.Withdrawal or OperationType.OwnerSupport)
        {
            operation.TabbyAmount = 0;
            operation.TamaraAmount = 0;
        }
        if (operation.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection or OperationType.OwnerSupport)
        {
            operation.CreditAmount = 0;
        }
        if (operation.Type == OperationType.OwnerSupport)
        {
            operation.Party = null;
        }
        operation.Party = NormalizeOptionalText(operation.Party);
        operation.Description = NormalizeOptionalText(operation.Description);
        if (operation.CashAmount < 0)
            ModelState.AddModelError(nameof(operation.CashAmount), "يجب أن يكون المبلغ النقدي صفرًا أو أكبر.");
        if (operation.BankAmount < 0)
            ModelState.AddModelError(nameof(operation.BankAmount), "يجب أن يكون مبلغ البنك صفرًا أو أكبر.");
        if (operation.Bank2Amount < 0)
            ModelState.AddModelError(nameof(operation.Bank2Amount), "يجب أن يكون مبلغ بنك 2 صفرًا أو أكبر.");
        if (operation.CreditAmount < 0)
            ModelState.AddModelError(nameof(operation.CreditAmount), "يجب أن يكون المبلغ الآجل صفرًا أو أكبر.");
        if (operation.TabbyAmount < 0)
            ModelState.AddModelError(nameof(operation.TabbyAmount), "يجب أن يكون مبلغ تابي صفرًا أو أكبر.");
        if (operation.TamaraAmount < 0)
            ModelState.AddModelError(nameof(operation.TamaraAmount), "يجب أن يكون مبلغ تمارا صفرًا أو أكبر.");
        if (operation.CashAmount + operation.BankAmount + operation.Bank2Amount + operation.CreditAmount + operation.TabbyAmount + operation.TamaraAmount <= 0)
        {
            ModelState.AddModelError(string.Empty, "يجب إدخال مبلغ نقدي أو بنكي أو آجل أكبر من صفر");
        }
        if (operation.OperationDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(operation.OperationDate), "لا يمكن تسجيل عملية بتاريخ مستقبلي");
        }
        var openPeriod = await financialPeriodService.GetOpenPeriodForDateAsync(operation.OperationDate);
        if (openPeriod is null)
        {
            ModelState.AddModelError(nameof(operation.OperationDate), "تاريخ العملية يجب أن يقع ضمن الفترة المالية المفتوحة");
        }
        else
        {
            operation.FinancialPeriodId = openPeriod.Id;
            SetPeriodDateBounds(openPeriod);
        }
        var allowedCategories = await GetAllowedCategoriesAsync(operation.Type);
        if (string.IsNullOrWhiteSpace(operation.Category) || !allowedCategories.Contains(operation.Category))
        {
            ModelState.AddModelError(nameof(operation.Category), "اختر تصنيفا مناسبا لنوع العملية");
        }
        operation.ProductCategoryId = operation.Type is OperationType.Purchase or OperationType.Sale
            ? await FindProductCategoryIdAsync(operation.Category)
            : null;
        if ((operation.Type is OperationType.Purchase or OperationType.Sale) && operation.ProductCategoryId is null)
        {
            ModelState.AddModelError(nameof(operation.Category), "اختر تصنيفًا موجودًا");
        }
        operation.ExpenseCategoryId = operation.Type == OperationType.Expense
            ? await FindExpenseCategoryIdAsync(operation.Category)
            : null;
        if (operation.Type == OperationType.Expense && operation.ExpenseCategoryId is null)
        {
            ModelState.AddModelError(nameof(operation.Category), "اختر تصنيف مصروف موجودًا ونشطًا");
        }
        var operationCategory = operation.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection
            ? await FindOperationCategoryAsync(operation.Type, operation.Category, activeOnly: true)
            : null;
        if (operation.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection
            && operationCategory is null)
        {
            ModelState.AddModelError(nameof(operation.Category), "اختر تصنيفًا نشطًا لنوع العملية");
        }
        operation.OperationCategoryId = operationCategory?.Id;

        var supplier = operation.SupplierId.HasValue
            ? await db.Suppliers.SingleOrDefaultAsync(x => x.Id == operation.SupplierId.Value)
            : null;
        if (operation.SupplierId.HasValue && (supplier is null || !supplier.IsActive))
        {
            ModelState.AddModelError(nameof(operation.SupplierId), "اختر موردًا نشطًا");
        }
        if (operation.Type == OperationType.Purchase && !operation.SupplierId.HasValue)
        {
            ModelState.AddModelError(nameof(operation.SupplierId), "اختر موردًا مسجلًا لإتمام الشراء");
        }
        if (operation.Type == OperationType.CustomerCollection && !operation.CustomerId.HasValue)
        {
            ModelState.AddModelError(nameof(operation.CustomerId), "اختر العميل الذي تم التحصيل منه");
        }
        if (operation.Type == OperationType.Repayment
            && operationCategory?.Code == OperationCategoryCodes.SupplierRepayment
            && !operation.SupplierId.HasValue)
        {
            ModelState.AddModelError(nameof(operation.SupplierId), "اختر المورد الذي تم تسديده");
        }
        if (operation.SupplierId.HasValue
            && operation.Type is not OperationType.Purchase
            && !(operation.Type == OperationType.Repayment
                && operationCategory?.Code == OperationCategoryCodes.SupplierRepayment))
        {
            ModelState.AddModelError(nameof(operation.SupplierId), "يمكن ربط المورد بالمشتريات أو تسديد المورد فقط");
        }

        var customer = operation.CustomerId.HasValue
            ? await db.Customers.SingleOrDefaultAsync(x => x.Id == operation.CustomerId.Value)
            : null;
        if (operation.CustomerId.HasValue && (customer is null || !customer.IsActive))
        {
            ModelState.AddModelError(nameof(operation.CustomerId), "اختر عميلًا نشطًا");
        }
        if (operation.CustomerId.HasValue && operation.Type is not (OperationType.Sale or OperationType.CustomerCollection))
        {
            ModelState.AddModelError(nameof(operation.CustomerId), "يمكن ربط العميل بالمبيعات أو التحصيل فقط");
        }

        var worker = operation.WorkerId.HasValue
            ? await db.Workers.SingleOrDefaultAsync(x => x.Id == operation.WorkerId.Value)
            : null;
        if (operation.WorkerId.HasValue && (worker is null || !worker.IsActive))
        {
            ModelState.AddModelError(nameof(operation.WorkerId), "اختر عاملًا نشطًا");
        }
        if (operation.Type == OperationType.Withdrawal
            && operationCategory?.Code == OperationCategoryCodes.WorkerWithdrawal
            && !operation.WorkerId.HasValue)
        {
            ModelState.AddModelError(nameof(operation.WorkerId), "اختر العامل المسحوب له");
        }
        if (operation.WorkerId.HasValue
            && (operation.Type != OperationType.Withdrawal
                || operationCategory?.Code != OperationCategoryCodes.WorkerWithdrawal))
        {
            ModelState.AddModelError(nameof(operation.WorkerId), "يمكن ربط العامل بسحب العامل فقط");
        }
        if (supplier is not null && ModelState.IsValid)
        {
            operation.Party = supplier.Name;
        }
        else if (customer is not null && ModelState.IsValid)
        {
            operation.Party = customer.Name;
        }
        else if (worker is not null && ModelState.IsValid)
        {
            operation.Party = worker.Name;
        }

        if (!ModelState.IsValid)
        {
            await PrepareOperationFormAsync(operation.SupplierId, operation.WorkerId, operation.CustomerId);
            return View(operation);
        }

        db.Operations.Add(operation);
        operation.CreatedBy = User.Identity?.Name ?? "غير معروف";
        operation.CreatedAt = DateTime.UtcNow;
        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Failed to save operation of type {OperationType}.", operation.TypeCode);
            ModelState.AddModelError(string.Empty, "تعذر حفظ العملية. تحقق من البيانات وحاول مرة أخرى.");
            await PrepareOperationFormAsync(operation.SupplierId, operation.WorkerId, operation.CustomerId);
            return View(operation);
        }
        TempData["Success"] = "تم حفظ العملية بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    /// <summary>
    /// يعرض عملية موجودة للتعديل بعد التحقق من وجودها وأحقية عرضها وتعديلها.
    /// </summary>
    public async Task<IActionResult> Edit(int id)
    {
        var operation = await db.Operations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }
        var openPeriod = await financialPeriodService.GetOpenPeriodAsync();
        if (openPeriod is null || operation.FinancialPeriodId != openPeriod.Id)
        {
            return Forbid();
        }

        if (!PermissionNames.HasPermission(User, PermissionNames.PermissionFor(operation.Type)))
        {
            return Forbid();
        }

        ViewBag.PreservedCategory = operation.Category;
        ViewBag.PreservedCategoryType = operation.Type.ToString();
        ViewBag.PreservedCategoryCode = await db.OperationCategories.AsNoTracking()
            .Where(x => x.Id == operation.OperationCategoryId)
            .Select(x => x.Code)
            .SingleOrDefaultAsync();
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        SetPeriodDateBounds(openPeriod);
        await PrepareOperationFormAsync(operation.SupplierId, operation.WorkerId, operation.CustomerId);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يطبق بيانات التعديل المعتمدة ويحدث حقول التدقيق مع الحفاظ على سلامة المبالغ والتصنيف.
    /// </summary>
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,Bank2Amount,CreditAmount,TabbyAmount,TamaraAmount,Party,SupplierId,CustomerId,WorkerId")]
        Operation submitted)
    {
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        if (!PermissionNames.HasPermission(User, PermissionNames.PermissionFor(submitted.Type)))
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var openPeriod = await financialPeriodService.GetOpenPeriodAsync();
        if (openPeriod is null || operation.FinancialPeriodId != openPeriod.Id)
        {
            return Forbid();
        }
        ViewBag.PreservedCategoryCode = await db.OperationCategories.AsNoTracking()
            .Where(x => x.Id == operation.OperationCategoryId)
            .Select(x => x.Code)
            .SingleOrDefaultAsync();
        var typeDefinition = await db.OperationTypes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Code == OperationTypeCodes.For(submitted.Type));
        if (typeDefinition?.LegacyValue is not int legacyTypeValue)
        {
            ModelState.AddModelError(nameof(submitted.Type), "نوع العملية غير معرف في البيانات الأساسية");
        }
        EmptyAmountModelStateNormalizer.Normalize(ModelState);
        var canUseBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        ViewBag.CanViewBank2 = canUseBank2;
        if (!canUseBank2 || submitted.Type != OperationType.Sale)
        {
            EmptyAmountModelStateNormalizer.RemoveBank2Entries(ModelState);
        }
        if (!canUseBank2)
        {
            if (operation.Bank2Amount > 0 && submitted.Type != OperationType.Sale)
            {
                ModelState.AddModelError(nameof(submitted.Type), "لا يمكن تغيير نوع هذه العملية دون صلاحية بنك 2.");
            }
            submitted.Bank2Amount = submitted.Type == OperationType.Sale ? operation.Bank2Amount : 0;
        }
        else if (submitted.Type != OperationType.Sale)
        {
            submitted.Bank2Amount = 0;
        }
        if (submitted.Type is OperationType.Withdrawal or OperationType.OwnerSupport)
        {
            submitted.TabbyAmount = 0;
            submitted.TamaraAmount = 0;
        }
        if (submitted.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection or OperationType.OwnerSupport)
        {
            submitted.CreditAmount = 0;
        }
        submitted.Party = NormalizeOptionalText(submitted.Party);
        submitted.Description = NormalizeOptionalText(submitted.Description);
        if (submitted.CashAmount < 0)
            ModelState.AddModelError(nameof(submitted.CashAmount), "يجب أن يكون المبلغ النقدي صفرًا أو أكبر.");
        if (submitted.BankAmount < 0)
            ModelState.AddModelError(nameof(submitted.BankAmount), "يجب أن يكون مبلغ البنك صفرًا أو أكبر.");
        if (submitted.Bank2Amount < 0)
            ModelState.AddModelError(nameof(submitted.Bank2Amount), "يجب أن يكون مبلغ بنك 2 صفرًا أو أكبر.");
        if (submitted.CreditAmount < 0)
            ModelState.AddModelError(nameof(submitted.CreditAmount), "يجب أن يكون المبلغ الآجل صفرًا أو أكبر.");
        if (submitted.TabbyAmount < 0)
            ModelState.AddModelError(nameof(submitted.TabbyAmount), "يجب أن يكون مبلغ تابي صفرًا أو أكبر.");
        if (submitted.TamaraAmount < 0)
            ModelState.AddModelError(nameof(submitted.TamaraAmount), "يجب أن يكون مبلغ تمارا صفرًا أو أكبر.");

        if (submitted.CashAmount + submitted.BankAmount + submitted.Bank2Amount + submitted.CreditAmount + submitted.TabbyAmount + submitted.TamaraAmount <= 0)
        {
            ModelState.AddModelError(string.Empty, "يجب إدخال مبلغ أكبر من صفر");
        }
        if (submitted.OperationDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(submitted.OperationDate), "لا يمكن تسجيل عملية بتاريخ مستقبلي");
        }
        if (submitted.OperationDate.Date < openPeriod.StartDate.Date
            || submitted.OperationDate.Date > openPeriod.EndDate.Date)
        {
            ModelState.AddModelError(nameof(submitted.OperationDate), "تاريخ العملية يجب أن يقع ضمن الفترة المالية المفتوحة");
        }
        var allowedCategories = await GetAllowedCategoriesAsync(submitted.Type);
        if (submitted.Type == OperationType.CustomerCollection)
        {
            var fixedCollectionCategory = await db.OperationCategories.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Code == OperationCategoryCodes.CustomerCollection && x.IsActive);
            if (fixedCollectionCategory is null)
            {
                ModelState.AddModelError(nameof(submitted.Category), "تصنيف تحصيل العملاء غير مهيأ");
            }
            else
            {
                submitted.Category = fixedCollectionCategory.Name;
                ModelState.Remove(nameof(submitted.Category));
            }
        }
        var isPreservedLegacyCategory = submitted.Type == operation.Type
            && submitted.Category == operation.Category;
        if (string.IsNullOrWhiteSpace(submitted.Category)
            || (!allowedCategories.Contains(submitted.Category) && !isPreservedLegacyCategory))
        {
            ModelState.AddModelError(nameof(submitted.Category), "اختر تصنيفا مناسبا لنوع العملية");
        }

        var productCategoryId = submitted.Type is OperationType.Purchase or OperationType.Sale
            ? allowedCategories.Contains(submitted.Category)
                ? await FindProductCategoryIdAsync(submitted.Category)
                : isPreservedLegacyCategory
                    ? operation.ProductCategoryId
                    : null
            : null;
        if ((submitted.Type is OperationType.Purchase or OperationType.Sale)
            && allowedCategories.Contains(submitted.Category)
            && productCategoryId is null)
        {
            ModelState.AddModelError(nameof(submitted.Category), "اختر تصنيفًا موجودًا");
        }
        var expenseCategoryId = submitted.Type == OperationType.Expense
            ? await FindExpenseCategoryIdAsync(submitted.Category)
            : null;
        if (submitted.Type == OperationType.Expense
            && expenseCategoryId is null
            && !isPreservedLegacyCategory)
        {
            ModelState.AddModelError(nameof(submitted.Category), "اختر تصنيف مصروف موجودًا ونشطًا");
        }
        if (submitted.Type == OperationType.Expense
            && expenseCategoryId is null
            && isPreservedLegacyCategory)
        {
            expenseCategoryId = operation.ExpenseCategoryId;
        }

        var operationCategory = submitted.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection
            ? isPreservedLegacyCategory && operation.OperationCategoryId.HasValue
                ? await db.OperationCategories.SingleOrDefaultAsync(x => x.Id == operation.OperationCategoryId.Value)
                : await FindOperationCategoryAsync(submitted.Type, submitted.Category, activeOnly: true)
            : null;
        if (submitted.Type is OperationType.Withdrawal or OperationType.Repayment or OperationType.CustomerCollection
            && operationCategory is null)
        {
            ModelState.AddModelError(nameof(submitted.Category), "اختر تصنيفًا نشطًا لنوع العملية");
        }

        var supplier = submitted.SupplierId.HasValue
            ? await db.Suppliers.SingleOrDefaultAsync(x => x.Id == submitted.SupplierId.Value)
            : null;
        if (submitted.SupplierId.HasValue
            && (supplier is null || (!supplier.IsActive && submitted.SupplierId != operation.SupplierId)))
        {
            ModelState.AddModelError(nameof(submitted.SupplierId), "اختر موردًا نشطًا");
        }
        if (submitted.Type == OperationType.Purchase && !submitted.SupplierId.HasValue)
        {
            ModelState.AddModelError(nameof(submitted.SupplierId), "اختر موردًا مسجلًا لإتمام الشراء");
        }
        if (submitted.Type == OperationType.Repayment
            && operationCategory?.Code == OperationCategoryCodes.SupplierRepayment
            && !submitted.SupplierId.HasValue)
        {
            ModelState.AddModelError(nameof(submitted.SupplierId), "اختر المورد الذي تم تسديده");
        }
        if (submitted.SupplierId.HasValue
            && submitted.Type is not OperationType.Purchase
            && !(submitted.Type == OperationType.Repayment
                && operationCategory?.Code == OperationCategoryCodes.SupplierRepayment))
        {
            ModelState.AddModelError(nameof(submitted.SupplierId), "يمكن ربط المورد بالمشتريات أو تسديد المورد فقط");
        }

        var customer = submitted.CustomerId.HasValue
            ? await db.Customers.SingleOrDefaultAsync(x => x.Id == submitted.CustomerId.Value)
            : null;
        if (submitted.CustomerId.HasValue
            && (customer is null || (!customer.IsActive && submitted.CustomerId != operation.CustomerId)))
        {
            ModelState.AddModelError(nameof(submitted.CustomerId), "اختر عميلًا نشطًا");
        }
        if (submitted.Type == OperationType.CustomerCollection && !submitted.CustomerId.HasValue)
        {
            ModelState.AddModelError(nameof(submitted.CustomerId), "اختر العميل الذي تم التحصيل منه");
        }
        if (submitted.CustomerId.HasValue && submitted.Type is not (OperationType.Sale or OperationType.CustomerCollection))
        {
            ModelState.AddModelError(nameof(submitted.CustomerId), "يمكن ربط العميل بالمبيعات أو التحصيل فقط");
        }

        var worker = submitted.WorkerId.HasValue
            ? await db.Workers.SingleOrDefaultAsync(x => x.Id == submitted.WorkerId.Value)
            : null;
        if (submitted.WorkerId.HasValue
            && (worker is null || (!worker.IsActive && submitted.WorkerId != operation.WorkerId)))
        {
            ModelState.AddModelError(nameof(submitted.WorkerId), "اختر عاملًا نشطًا");
        }
        if (submitted.Type == OperationType.Withdrawal
            && operationCategory?.Code == OperationCategoryCodes.WorkerWithdrawal
            && !submitted.WorkerId.HasValue)
        {
            ModelState.AddModelError(nameof(submitted.WorkerId), "اختر العامل المسحوب له");
        }
        if (submitted.WorkerId.HasValue
            && (submitted.Type != OperationType.Withdrawal
                || operationCategory?.Code != OperationCategoryCodes.WorkerWithdrawal))
        {
            ModelState.AddModelError(nameof(submitted.WorkerId), "يمكن ربط العامل بسحب العامل فقط");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.PreservedCategory = operation.Category;
            ViewBag.PreservedCategoryType = operation.Type.ToString();
            SetPeriodDateBounds(openPeriod);
            await PrepareOperationFormAsync(submitted.SupplierId, submitted.WorkerId, submitted.CustomerId);
            return View(submitted);
        }

        var previousType = operation.Type;
        var previousCategory = operation.Category;
        var previousSupplierId = operation.SupplierId;
        var previousCustomerId = operation.CustomerId;
        var previousWorkerId = operation.WorkerId;
        operation.Type = submitted.Type;
        if (typeDefinition?.LegacyValue is int mappedLegacyTypeValue)
        {
            operation.LegacyTypeValue = mappedLegacyTypeValue;
        }
        operation.OperationDate = submitted.OperationDate;
        operation.FinancialPeriodId = openPeriod.Id;
        operation.Category = submitted.Category;
        operation.ProductCategoryId = productCategoryId;
        operation.ExpenseCategoryId = expenseCategoryId;
        operation.OperationCategoryId = operationCategory?.Id;
        operation.SupplierId = submitted.SupplierId;
        operation.CustomerId = submitted.CustomerId;
        operation.WorkerId = submitted.WorkerId;
        operation.Description = submitted.Description;
        operation.CashAmount = submitted.CashAmount;
        operation.BankAmount = submitted.BankAmount;
        operation.Bank2Amount = submitted.Bank2Amount;
        operation.CreditAmount = submitted.CreditAmount;
        operation.TabbyAmount = submitted.TabbyAmount;
        operation.TamaraAmount = submitted.TamaraAmount;
        if (supplier is not null)
        {
            operation.Party = supplier.Name;
        }
        else if (customer is not null)
        {
            operation.Party = customer.Name;
        }
        else if (worker is not null)
        {
            operation.Party = worker.Name;
        }
        else if (submitted.Type == OperationType.Sale)
        {
            operation.Party = previousType == OperationType.Sale
                && previousCustomerId is null
                && submitted.CustomerId is null
                ? operation.Party
                : null;
        }
        else if (submitted.Type == OperationType.Withdrawal)
        {
            operation.Party = previousType == OperationType.Withdrawal
                && previousCategory == submitted.Category
                && previousWorkerId is null
                && submitted.WorkerId is null
                ? operation.Party
                : null;
        }
        else if (submitted.Type == OperationType.Repayment)
        {
            operation.Party = previousType == OperationType.Repayment
                && previousCategory == submitted.Category
                && previousSupplierId is null
                && submitted.SupplierId is null
                ? operation.Party
                : null;
        }
        else if (submitted.Type == OperationType.OwnerSupport)
        {
            operation.Party = null;
        }
        else
        {
            operation.Party = submitted.Party;
        }
        operation.UpdatedBy = User.Identity?.Name ?? "غير معروف";
        operation.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "Failed to update operation {OperationId}.", operation.Id);
            ModelState.AddModelError(string.Empty, "تعذر حفظ التعديل. تحقق من البيانات وحاول مرة أخرى.");
            ViewBag.PreservedCategory = previousCategory;
            ViewBag.PreservedCategoryType = previousType.ToString();
            await PrepareOperationFormAsync(submitted.SupplierId, submitted.WorkerId, submitted.CustomerId);
            return View(submitted);
        }
        TempData["Success"] = "تم تعديل العملية بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// ينفذ حذفًا منطقيًا للحفاظ على أثر السجل المالي بدلاً من حذف الصف نهائيًا.
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        if (!await RefreshPermissionsAsync()
            || !PermissionNames.HasPermission(User, PermissionNames.Operations)
            || !PermissionNames.HasPermission(User, PermissionNames.DeleteOperations))
        {
            return Forbid();
        }
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }
        if (!PermissionNames.CanDeleteOperation(User, operation))
        {
            return Forbid();
        }
        var openPeriodId = await financialPeriodService.GetOpenPeriodIdForDateAsync(operation.OperationDate);
        if (openPeriodId != operation.FinancialPeriodId)
        {
            return Forbid();
        }

        operation.IsDeleted = true;
        operation.UpdatedBy = User.Identity?.Name ?? "غير معروف";
        operation.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حذف العملية من الحسابات";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> RefreshPermissionsAsync()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return false;
        }

        HttpContext.User = await signInManager.CreateUserPrincipalAsync(user);
        return true;
    }

    /// <summary>
    /// يجهز قائمة التصنيفات الحالية ويحولها إلى بيانات JSON تستخدمها واجهة المستخدم ديناميكيًا.
    /// </summary>
    private async Task PrepareOperationFormAsync(
        int? selectedSupplierId = null,
        int? selectedWorkerId = null,
        int? selectedCustomerId = null)
    {
        var options = await GetCategoryOptionsAsync();
        ViewBag.CategoryOptionsJson = JsonSerializer.Serialize(options, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        var operationTypes = await db.OperationTypes.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ToListAsync();
        ViewBag.OperationTypes = operationTypes;
        ViewBag.OperationTypeNamesJson = JsonSerializer.Serialize(
            operationTypes.ToDictionary(x => x.Code, x => x.Name));
        ViewBag.OperationCategoryCodesJson = JsonSerializer.Serialize(new
        {
            OperationCategoryCodes.OwnerWithdrawal,
            OperationCategoryCodes.WorkerWithdrawal,
            OperationCategoryCodes.SupplierRepayment,
            OperationCategoryCodes.CustomerCollection
        }, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        var suppliers = await db.Suppliers.AsNoTracking()
            .Where(x => x.IsActive || x.Id == selectedSupplierId)
            .OrderBy(x => x.Name)
            .ToListAsync();
        var workers = await db.Workers.AsNoTracking()
            .Where(x => x.IsActive || x.Id == selectedWorkerId)
            .OrderBy(x => x.Name)
            .ToListAsync();
        var customers = await db.Customers.AsNoTracking()
            .Where(x => x.IsActive || x.Id == selectedCustomerId)
            .OrderBy(x => x.Name)
            .ToListAsync();
        ViewBag.SupplierOptions = new SelectList(suppliers, nameof(Supplier.Id), nameof(Supplier.Name), selectedSupplierId);
        ViewBag.WorkerOptions = new SelectList(workers, nameof(Worker.Id), nameof(Worker.Name), selectedWorkerId);
        ViewBag.CustomerOptions = new SelectList(customers, nameof(Customer.Id), nameof(Customer.Name), selectedCustomerId);
    }

    private void SetPeriodDateBounds(FinancialPeriod period)
    {
        ViewBag.OpenPeriodStart = period.StartDate.ToString("yyyy-MM-dd");
        ViewBag.OpenPeriodEnd = period.EndDate < DateTime.Today ? period.EndDate.ToString("yyyy-MM-dd") : DateTime.Today.ToString("yyyy-MM-dd");
        ViewBag.OpenPeriodLabel = $"{period.FinancialYear.Year} / {period.PeriodNumber}";
    }

    /// <summary>
    /// يبني قاموس التصنيفات المسموح بها لكل نوع من أنواع العمليات التشغيلية.
    /// </summary>
    private async Task<Dictionary<string, List<CategoryOption>>> GetCategoryOptionsAsync()
    {
        var productOptions = await db.Categories.AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => new CategoryOption(x.Name, string.Empty))
            .ToListAsync();

        return new Dictionary<string, List<CategoryOption>>
        {
            ["Purchase"] = productOptions,
            ["Sale"] = productOptions,
            ["Expense"] = await db.ExpenseCategories.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Id)
                .Select(x => new CategoryOption(x.Name, string.Empty))
                .ToListAsync(),
            [OperationTypeCodes.Withdrawal] = await GetOperationCategoryOptionsAsync(OperationTypeCodes.Withdrawal),
            [OperationTypeCodes.Repayment] = await GetOperationCategoryOptionsAsync(OperationTypeCodes.Repayment),
            [OperationTypeCodes.CustomerCollection] = await GetOperationCategoryOptionsAsync(OperationTypeCodes.CustomerCollection),
            [OperationTypeCodes.OwnerSupport] = await db.OperationTypes.AsNoTracking()
                .Where(x => x.Code == OperationTypeCodes.OwnerSupport)
                .Select(x => new CategoryOption(x.Name, string.Empty))
                .ToListAsync()
        };
    }

    private Task<List<CategoryOption>> GetOperationCategoryOptionsAsync(string typeCode)
    {
        return db.OperationCategories.AsNoTracking()
            .Where(x => x.OperationTypeCode == typeCode && x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => new CategoryOption(x.Name, x.Code))
            .ToListAsync();
    }

    private Task<OperationCategory?> FindOperationCategoryAsync(
        OperationType type,
        string categoryName,
        bool activeOnly)
    {
        var typeCode = OperationTypeCodes.For(type);
        return db.OperationCategories.AsNoTracking()
            .Where(x => x.OperationTypeCode == typeCode
                && x.Name == categoryName
                && (!activeOnly || x.IsActive))
            .SingleOrDefaultAsync();
    }

    private Task<int?> FindProductCategoryIdAsync(string categoryName)
    {
        return db.Categories.AsNoTracking()
            .Where(x => x.Name == categoryName && x.IsActive)
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();
    }

    private Task<int?> FindExpenseCategoryIdAsync(string categoryName)
    {
        return db.ExpenseCategories.AsNoTracking()
            .Where(x => x.Name == categoryName && x.IsActive)
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();
    }

    /// <summary>
    /// يعيد التصنيفات المسموحة لنوع العملية المحدد فقط.
    /// </summary>
    private async Task<List<string>> GetAllowedCategoriesAsync(OperationType type)
    {
        var options = await GetCategoryOptionsAsync();
        return options.TryGetValue(OperationTypeCodes.For(type), out var categories)
            ? categories.Select(x => x.Name).ToList()
            : [];
    }

    private sealed record CategoryOption(string Name, string Code);

    /// <summary>
    /// يحول الفراغات النصية الاختيارية إلى null ويزيل المسافات الزائدة قبل الحفظ.
    /// </summary>
    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

}
