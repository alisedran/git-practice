using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize(Roles = "مدير")]
public sealed class ReferenceDataController(PlantNurseryDbContext db) : Controller
{
    private static readonly string[] MonthNames =
    [
        "كانون الثاني",
        "شباط",
        "آذار",
        "نيسان",
        "أيار",
        "حزيران",
        "تموز",
        "آب",
        "أيلول",
        "تشرين الأول",
        "تشرين الثاني",
        "كانون الأول"
    ];

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new ReferenceDataPageViewModel
        {
            ProductCategories = await db.Categories.AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken),
            Suppliers = await db.Suppliers.AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync(cancellationToken),
            Workers = await db.Workers.AsNoTracking()
                .OrderBy(x => x.Name)
                .ToListAsync(cancellationToken),
            ExpenseCategories = await db.ExpenseCategories.AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ToListAsync(cancellationToken),
            MonthlyExpenseDefaults = await db.MonthlyExpenseDefaults.AsNoTracking()
                .Include(x => x.ExpenseCategory)
                .OrderBy(x => x.MonthNumber)
                .ThenBy(x => x.ExpenseCategory.SortOrder)
                .ToListAsync(cancellationToken),
            OperationTypes = await db.OperationTypes.AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .ToListAsync(cancellationToken),
            OperationCategories = await db.OperationCategories.AsNoTracking()
                .Include(x => x.OperationType)
                .OrderBy(x => x.OperationType.SortOrder)
                .ThenBy(x => x.SortOrder)
                .ToListAsync(cancellationToken)
        };

        ViewBag.ExpenseCategoryOptions = new SelectList(
            model.ExpenseCategories.Where(x => x.IsActive),
            nameof(ExpenseCategory.Id),
            nameof(ExpenseCategory.Name));
        ViewBag.MonthOptions = new SelectList(
            MonthNames.Select((name, index) => new { Value = index + 1, Name = name }),
            "Value",
            "Name");
        ViewBag.MonthNames = MonthNames;
        ViewBag.NextExpenseCategorySortOrder = model.ExpenseCategories.Count == 0
            ? 0
            : model.ExpenseCategories.Max(x => x.SortOrder) + 1;
        ViewBag.OperationTypeOptions = new SelectList(
            model.OperationTypes.Where(x => x.Code is OperationTypeCodes.Withdrawal or OperationTypeCodes.Repayment),
            nameof(OperationTypeDefinition.Code),
            nameof(OperationTypeDefinition.Name));
        ViewBag.NextProductCategorySortOrder = model.ProductCategories.Count == 0
            ? 0
            : model.ProductCategories.Max(x => x.SortOrder) + 1;
        ViewBag.NextOperationCategorySortOrder = model.OperationCategories.Count == 0
            ? 0
            : model.OperationCategories.Max(x => x.SortOrder) + 1;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProductCategory(
        int? id,
        string? name,
        int sortOrder,
        bool isActive = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
        {
            return Fail("اسم تصنيف المنتجات مطلوب");
        }
        if (sortOrder < 0)
        {
            return Fail("ترتيب التصنيف يجب أن يكون صفرًا أو أكبر");
        }

        var category = id.HasValue
            ? await db.Categories.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            : new Category();
        if (category is null)
        {
            return NotFound();
        }
        if (await db.Categories.AnyAsync(x => x.Id != category.Id && x.Name == normalizedName, cancellationToken))
        {
            return Fail("اسم تصنيف المنتجات مستخدم مسبقًا");
        }
        if (id.HasValue
            && category.IsActive
            && !isActive
            && await db.Categories.CountAsync(x => x.IsActive, cancellationToken) <= 1)
        {
            return Fail("يجب إبقاء تصنيف منتجات واحد نشطًا على الأقل");
        }

        category.Name = normalizedName;
        category.SortOrder = sortOrder;
        category.IsActive = isActive;
        if (!id.HasValue)
        {
            db.Categories.Add(category);
        }
        return await SaveAndRedirectAsync("تم حفظ تصنيف المنتجات", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSupplier(int? id, string? name, bool isActive = false, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
        {
            return Fail("اسم المورد مطلوب");
        }

        var supplier = id.HasValue
            ? await db.Suppliers.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            : new Supplier();
        if (supplier is null)
        {
            return NotFound();
        }
        if (await db.Suppliers.AnyAsync(x => x.Id != supplier.Id && x.Name == normalizedName, cancellationToken))
        {
            return Fail("اسم المورد مستخدم مسبقًا");
        }

        supplier.Name = normalizedName;
        supplier.IsActive = isActive;
        if (!id.HasValue)
        {
            db.Suppliers.Add(supplier);
        }
        return await SaveAndRedirectAsync("تم حفظ بيانات المورد", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveWorker(int? id, string? name, bool isActive = false, CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
        {
            return Fail("اسم العامل مطلوب");
        }

        var worker = id.HasValue
            ? await db.Workers.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            : new Worker();
        if (worker is null)
        {
            return NotFound();
        }
        if (await db.Workers.AnyAsync(x => x.Id != worker.Id && x.Name == normalizedName, cancellationToken))
        {
            return Fail("اسم العامل مستخدم مسبقًا");
        }

        worker.Name = normalizedName;
        worker.IsActive = isActive;
        if (!id.HasValue)
        {
            db.Workers.Add(worker);
        }
        return await SaveAndRedirectAsync("تم حفظ بيانات العامل", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveExpenseCategory(
        int? id,
        string? name,
        int sortOrder,
        bool isActive = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
        {
            return Fail("اسم تصنيف المصروف مطلوب");
        }
        if (sortOrder < 0)
        {
            return Fail("ترتيب التصنيف يجب أن يكون صفرًا أو أكبر");
        }

        var category = id.HasValue
            ? await db.ExpenseCategories.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            : new ExpenseCategory();
        if (category is null)
        {
            return NotFound();
        }
        if (await db.ExpenseCategories.AnyAsync(x => x.Id != category.Id && x.Name == normalizedName, cancellationToken))
        {
            return Fail("اسم تصنيف المصروف مستخدم مسبقًا");
        }
        if (category.IsActive
            && !isActive
            && await db.ExpenseCategories.CountAsync(x => x.IsActive, cancellationToken) <= 1)
        {
            return Fail("يجب إبقاء تصنيف مصروف واحد نشطًا على الأقل");
        }

        category.Name = normalizedName;
        category.SortOrder = sortOrder;
        category.IsActive = isActive;
        if (!id.HasValue)
        {
            db.ExpenseCategories.Add(category);
        }
        return await SaveAndRedirectAsync("تم حفظ تصنيف المصروف", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOperationType(
        string? code,
        string? name,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        var operationType = string.IsNullOrWhiteSpace(code)
            ? null
            : await db.OperationTypes.SingleOrDefaultAsync(x => x.Code == code, cancellationToken);
        var normalizedName = NormalizeName(name);
        if (operationType is null)
        {
            return NotFound();
        }
        if (normalizedName is null)
        {
            return Fail("اسم نوع العملية مطلوب");
        }
        if (sortOrder < 0)
        {
            return Fail("ترتيب نوع العملية يجب أن يكون صفرًا أو أكبر");
        }
        if (await db.OperationTypes.AnyAsync(
            x => x.Code != operationType.Code && x.Name == normalizedName,
            cancellationToken))
        {
            return Fail("اسم نوع العملية مستخدم مسبقًا");
        }

        operationType.Name = normalizedName;
        operationType.SortOrder = sortOrder;
        return await SaveAndRedirectAsync("تم حفظ نوع العملية", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveOperationCategory(
        int? id,
        string? code,
        string? operationTypeCode,
        string? name,
        int sortOrder,
        bool isActive = false,
        CancellationToken cancellationToken = default)
    {
        var normalizedName = NormalizeName(name);
        if (normalizedName is null)
        {
            return Fail("اسم تصنيف العملية مطلوب");
        }
        if (sortOrder < 0)
        {
            return Fail("ترتيب التصنيف يجب أن يكون صفرًا أو أكبر");
        }

        OperationCategory? category;
        if (id.HasValue)
        {
            category = await db.OperationCategories.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken);
            if (category is null)
            {
                return NotFound();
            }
            if (await db.OperationCategories.AnyAsync(
                x => x.Id != category.Id
                    && x.OperationTypeCode == category.OperationTypeCode
                    && x.Name == normalizedName,
                cancellationToken))
            {
                return Fail("اسم تصنيف العملية مستخدم مسبقًا لهذا النوع");
            }
        }
        else
        {
            var normalizedCode = NormalizeCode(code);
            if (normalizedCode is null || string.IsNullOrWhiteSpace(operationTypeCode))
            {
                return Fail("أدخل رمزًا صالحًا واختر نوع العملية");
            }
            if (operationTypeCode is not OperationTypeCodes.Withdrawal and not OperationTypeCodes.Repayment
                || !await db.OperationTypes.AnyAsync(x => x.Code == operationTypeCode, cancellationToken))
            {
                return Fail("اختر نوع سحب أو تسديد موجودًا");
            }
            if (await db.OperationCategories.AnyAsync(x => x.Code == normalizedCode, cancellationToken))
            {
                return Fail("رمز تصنيف العملية مستخدم مسبقًا");
            }
            if (await db.OperationCategories.AnyAsync(
                x => x.OperationTypeCode == operationTypeCode && x.Name == normalizedName,
                cancellationToken))
            {
                return Fail("اسم تصنيف العملية مستخدم مسبقًا لهذا النوع");
            }
            category = new OperationCategory
            {
                Code = normalizedCode,
                OperationTypeCode = operationTypeCode
            };
            db.OperationCategories.Add(category);
        }

        if (id.HasValue
            && category.IsActive
            && !isActive
            && await db.OperationCategories.CountAsync(
                x => x.OperationTypeCode == category.OperationTypeCode && x.IsActive,
                cancellationToken) <= 1)
        {
            return Fail("يجب إبقاء تصنيف نشط واحد على الأقل لهذا النوع");
        }

        category.Name = normalizedName;
        category.SortOrder = sortOrder;
        category.IsActive = isActive;
        return await SaveAndRedirectAsync("تم حفظ تصنيف العملية", cancellationToken);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMonthlyDefault(
        int? id,
        int expenseCategoryId,
        int monthNumber,
        decimal amount,
        CancellationToken cancellationToken)
    {
        if (monthNumber is < 1 or > 12)
        {
            return Fail("اختر شهرًا صحيحًا");
        }
        if (amount < 0)
        {
            return Fail("القيمة الافتراضية يجب أن تكون صفرًا أو أكبر");
        }
        var expenseCategory = await db.ExpenseCategories.SingleOrDefaultAsync(
            x => x.Id == expenseCategoryId,
            cancellationToken);
        if (expenseCategory is null)
        {
            return Fail("اختر تصنيف مصروف موجودًا");
        }

        var monthlyDefault = id.HasValue
            ? await db.MonthlyExpenseDefaults.SingleOrDefaultAsync(x => x.Id == id.Value, cancellationToken)
            : await db.MonthlyExpenseDefaults.SingleOrDefaultAsync(
                x => x.ExpenseCategoryId == expenseCategoryId && x.MonthNumber == monthNumber,
                cancellationToken);
        if (id.HasValue && monthlyDefault is null)
        {
            return NotFound();
        }
        if (!expenseCategory.IsActive
            && (monthlyDefault is null || monthlyDefault.ExpenseCategoryId != expenseCategoryId))
        {
            return Fail("لا يمكن إضافة قيمة افتراضية لتصنيف غير نشط");
        }
        if (monthlyDefault is not null
            && await db.MonthlyExpenseDefaults.AnyAsync(
                x => x.Id != monthlyDefault.Id
                    && x.ExpenseCategoryId == expenseCategoryId
                    && x.MonthNumber == monthNumber,
                cancellationToken))
        {
            return Fail("توجد قيمة افتراضية لهذا التصنيف والشهر");
        }

        monthlyDefault ??= new MonthlyExpenseDefault();
        monthlyDefault.ExpenseCategoryId = expenseCategoryId;
        monthlyDefault.MonthNumber = monthNumber;
        monthlyDefault.Amount = amount;
        if (!db.Entry(monthlyDefault).IsKeySet)
        {
            db.MonthlyExpenseDefaults.Add(monthlyDefault);
        }

        return await SaveAndRedirectAsync("تم حفظ القيمة الافتراضية للمصروف", cancellationToken);
    }

    private async Task<IActionResult> SaveAndRedirectAsync(string successMessage, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return Fail("تعذر حفظ البيانات؛ تحقق من عدم تكرار الاسم أو القيمة الشهرية");
        }

        TempData["Success"] = successMessage;
        return RedirectToAction(nameof(Index));
    }

    private IActionResult Fail(string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    private static string? NormalizeName(string? name)
    {
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    private static string? NormalizeCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var normalized = code.Trim();
        return normalized.Length <= 32
            && normalized.All(character => char.IsAsciiLetterOrDigit(character) || character == '-')
            && char.IsAsciiLetter(normalized[0])
            ? normalized
            : null;
    }
}
