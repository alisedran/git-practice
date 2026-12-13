using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using Plant_Nursery.Services;
using System.Text.Json;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// ينفذ دورة حياة العمليات التشغيلية: العرض والتسجيل والتعديل والحذف والمنطق النقدي المرتبط بها.
/// </summary>
public sealed class OperationsController(PlantNurseryDbContext db) : Controller
{
    /// <summary>
    /// يعرض أحدث العمليات مع ترشيح النوع والتاريخ وصلاحية بنك 2 على المبالغ.
    /// </summary>
    public async Task<IActionResult> Index(OperationType? type, DateTime? date)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Operations))
        {
            return Forbid();
        }
        var query = db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (type.HasValue)
        {
            query = query.Where(x => x.Type == type.Value);
        }
        if (date.HasValue)
        {
            query = query.Where(x => x.OperationDate == date.Value.Date);
        }
        var operations = await query
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .Take(200)
            .ToListAsync();

        ViewBag.Type = type;
        ViewBag.Date = date?.Date;
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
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
        var categories = await GetAllowedCategoriesAsync(operationType);
        var operation = new Operation
        {
            OperationDate = DateTime.Today,
            Type = operationType,
            Category = operationType == OperationType.Withdrawal
                ? "سحوبات المالك"
                : operationType is OperationType.Purchase or OperationType.Sale
                    ? categories.FirstOrDefault() ?? string.Empty
                    : string.Empty
        };
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        await PrepareCategoryOptionsAsync();
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يتحقق من بيانات العملية ثم يضيف السجل ويضبط حقول الإنشاء والتدقيق.
    /// </summary>
    public async Task<IActionResult> Create(
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,Bank2Amount,CreditAmount,TabbyAmount,TamaraAmount,Party")]
        Operation operation)
    {
        var permission = PermissionNames.PermissionFor(operation.Type);
        if (!PermissionNames.HasPermission(User, permission))
        {
            return Forbid();
        }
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
        if (operation.Type == OperationType.Withdrawal)
        {
            operation.TabbyAmount = 0;
            operation.TamaraAmount = 0;
        }
        if (operation.Type == OperationType.Withdrawal || operation.Type == OperationType.Repayment)
        {
            operation.CreditAmount = 0;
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

        if (!ModelState.IsValid)
        {
            await PrepareCategoryOptionsAsync();
            return View(operation);
        }

        db.Operations.Add(operation);
        operation.CreatedBy = User.Identity?.Name ?? "غير معروف";
        operation.CreatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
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

        if (!PermissionNames.HasPermission(User, PermissionNames.PermissionFor(operation.Type)))
        {
            return Forbid();
        }

        ViewBag.PreservedCategory = operation.Category;
        ViewBag.PreservedCategoryType = operation.Type.ToString();
        ViewBag.CanViewBank2 = PermissionNames.HasPermission(User, PermissionNames.Bank2);
        await PrepareCategoryOptionsAsync();
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يطبق بيانات التعديل المعتمدة ويحدث حقول التدقيق مع الحفاظ على سلامة المبالغ والتصنيف.
    /// </summary>
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,Bank2Amount,CreditAmount,TabbyAmount,TamaraAmount,Party")]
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
        if (submitted.Type == OperationType.Withdrawal)
        {
            submitted.TabbyAmount = 0;
            submitted.TamaraAmount = 0;
        }
        if (submitted.Type == OperationType.Withdrawal || submitted.Type == OperationType.Repayment)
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
        var allowedCategories = await GetAllowedCategoriesAsync(submitted.Type);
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

        if (!ModelState.IsValid)
        {
            ViewBag.PreservedCategory = operation.Category;
            ViewBag.PreservedCategoryType = operation.Type.ToString();
            await PrepareCategoryOptionsAsync();
            return View(submitted);
        }

        operation.Type = submitted.Type;
        operation.OperationDate = submitted.OperationDate;
        operation.Category = submitted.Category;
        operation.ProductCategoryId = productCategoryId;
        operation.Description = submitted.Description;
        operation.CashAmount = submitted.CashAmount;
        operation.BankAmount = submitted.BankAmount;
        operation.Bank2Amount = submitted.Bank2Amount;
        operation.CreditAmount = submitted.CreditAmount;
        operation.TabbyAmount = submitted.TabbyAmount;
        operation.TamaraAmount = submitted.TamaraAmount;
        operation.Party = submitted.Party;
        operation.UpdatedBy = User.Identity?.Name ?? "غير معروف";
        operation.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        TempData["Success"] = "تم تعديل العملية بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "مدير")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// ينفذ حذفًا منطقيًا للحفاظ على أثر السجل المالي بدلاً من حذف الصف نهائيًا.
    /// </summary>
    public async Task<IActionResult> Delete(int id)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Operations))
        {
            return Forbid();
        }
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        operation.IsDeleted = true;
        operation.UpdatedBy = User.Identity?.Name ?? "غير معروف";
        operation.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Success"] = "تم حذف العملية من الحسابات";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// يجهز قائمة التصنيفات الحالية ويحولها إلى بيانات JSON تستخدمها واجهة المستخدم ديناميكيًا.
    /// </summary>
    private async Task PrepareCategoryOptionsAsync()
    {
        var options = await GetCategoryOptionsAsync();
        ViewBag.CategoryOptionsJson = JsonSerializer.Serialize(options);
    }

    /// <summary>
    /// يبني قاموس التصنيفات المسموح بها لكل نوع من أنواع العمليات التشغيلية.
    /// </summary>
    private async Task<Dictionary<string, List<string>>> GetCategoryOptionsAsync()
    {
        var productOptions = await db.Categories.AsNoTracking()
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .Select(x => x.Name)
            .ToListAsync();

        return new Dictionary<string, List<string>>
        {
            ["Purchase"] = productOptions,
            ["Sale"] = productOptions,
            ["Expense"] =
            [
                "السيارات",
                "معيشة العاملين",
                "الصيانة",
                "الرواتب",
                "الرسوم الحكومية",
                "مصاريف المزرعة",
                "الإيجار",
                "المياه",
                "الكهرباء",
                "أخرى"
            ],
            ["Withdrawal"] = ["سحوبات المالك", "سحب العامل"],
            ["Repayment"] = ["تسديد للبنك", "تسديد للمورد"]
        };
    }

    private Task<int?> FindProductCategoryIdAsync(string categoryName)
    {
        return db.Categories.AsNoTracking()
            .Where(x => x.Name == categoryName)
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync();
    }

    /// <summary>
    /// يعيد التصنيفات المسموحة لنوع العملية المحدد فقط.
    /// </summary>
    private async Task<List<string>> GetAllowedCategoriesAsync(OperationType type)
    {
        var options = await GetCategoryOptionsAsync();
        return options.TryGetValue(type.ToString(), out var categories)
            ? categories
            : [];
    }

    /// <summary>
    /// يحول الفراغات النصية الاختيارية إلى null ويزيل المسافات الزائدة قبل الحفظ.
    /// </summary>
    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

}
