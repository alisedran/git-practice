using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using System.Text.Json;

namespace Plant_Nursery.Controllers;

[Authorize]
/// <summary>
/// ينفذ دورة حياة العمليات التشغيلية: العرض والتسجيل والتعديل والحذف والمنطق النقدي المرتبط بها.
/// </summary>
public sealed class OperationsController(PlantNurseryDbContext db) : Controller
{
    /// <summary>
    /// يعرض أحدث العمليات مع ترشيح النوع والتاريخ والعمليات الخاصة بحسب صلاحيات المستخدم.
    /// </summary>
    public async Task<IActionResult> Index(OperationType? type, DateTime? date, bool? confidential)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Operations))
        {
            return Forbid();
        }
        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        if (confidential == true)
        {
            canViewConfidential = canViewConfidential
                || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        }
        var query = db.Operations.AsNoTracking()
            .Where(x => !x.IsDeleted)
            .Where(x => canViewConfidential || !x.IsConfidential);

        if (type.HasValue)
        {
            query = query.Where(x => x.Type == type.Value);
        }
        if (date.HasValue)
        {
            query = query.Where(x => x.OperationDate == date.Value.Date);
        }
        if (confidential.HasValue)
        {
            query = query.Where(x => x.IsConfidential == confidential.Value);
        }

        var operations = await query
            .OrderByDescending(x => x.OperationDate)
            .ThenByDescending(x => x.Id)
            .Take(200)
            .ToListAsync();

        ViewBag.Type = type;
        ViewBag.Date = date?.Date;
        ViewBag.Confidential = confidential;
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
        ViewBag.CanMarkConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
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
        await PrepareCategoryOptionsAsync(operation.Type);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يتحقق من بيانات العملية ثم يضيف السجل ويضبط حقول الإنشاء والتدقيق.
    /// </summary>
    public async Task<IActionResult> Create(
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,CreditAmount,TabbyAmount,TamaraAmount,IsConfidential,Party")]
        Operation operation)
    {
        var permission = PermissionNames.PermissionFor(operation.Type);
        if (!PermissionNames.HasPermission(User, permission))
        {
            return Forbid();
        }
        var canMarkConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        if (!canMarkConfidential)
        {
            operation.IsConfidential = false;
        }
        operation.Id = 0;
        operation.IsDeleted = false;
        operation.CreatedBy = string.Empty;
        operation.CreatedAt = DateTime.UtcNow;
        operation.UpdatedBy = null;
        operation.UpdatedAt = null;
        operation.CashAmount = NormalizeAmount(operation.CashAmount);
        operation.BankAmount = NormalizeAmount(operation.BankAmount);
        operation.CreditAmount = NormalizeAmount(operation.CreditAmount);
        operation.TabbyAmount = operation.Type != OperationType.Withdrawal ? NormalizeAmount(operation.TabbyAmount) : 0;
        operation.TamaraAmount = operation.Type != OperationType.Withdrawal ? NormalizeAmount(operation.TamaraAmount) : 0;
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
        if (operation.CreditAmount < 0)
            ModelState.AddModelError(nameof(operation.CreditAmount), "يجب أن يكون المبلغ الآجل صفرًا أو أكبر.");
        if (operation.TabbyAmount < 0)
            ModelState.AddModelError(nameof(operation.TabbyAmount), "يجب أن يكون مبلغ تابي صفرًا أو أكبر.");
        if (operation.TamaraAmount < 0)
            ModelState.AddModelError(nameof(operation.TamaraAmount), "يجب أن يكون مبلغ تمارا صفرًا أو أكبر.");
        if (operation.IsConfidential && !canMarkConfidential)
        {
            ModelState.AddModelError(nameof(operation.IsConfidential), "ليس لديك صلاحية لتسجيل عملية خاصة");
        }
        if (operation.CashAmount + operation.BankAmount + operation.CreditAmount + operation.TabbyAmount + operation.TamaraAmount <= 0)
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
            ViewBag.CanMarkConfidential = canMarkConfidential;
            await PrepareCategoryOptionsAsync(operation.Type);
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

        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        if (!PermissionNames.HasPermission(User, PermissionNames.PermissionFor(operation.Type)))
        {
            return Forbid();
        }
        if (operation.IsConfidential && !canViewConfidential)
        {
            return Forbid();
        }

        ViewBag.CanMarkConfidential = canViewConfidential;
        ViewBag.PreservedCategory = operation.Category;
        ViewBag.PreservedCategoryType = operation.Type.ToString();
        await PrepareCategoryOptionsAsync(operation.Type);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>
    /// يطبق بيانات التعديل المعتمدة ويحدث حقول التدقيق مع الحفاظ على سلامة المبالغ والتصنيف.
    /// </summary>
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Type,OperationDate,Category,Description,CashAmount,BankAmount,CreditAmount,TabbyAmount,TamaraAmount,IsConfidential,Party")]
        Operation submitted)
    {
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        var canViewConfidential = User.IsInRole("مدير")
            || PermissionNames.HasPermission(User, PermissionNames.PrivateOperations);
        if (!PermissionNames.HasPermission(User, PermissionNames.PermissionFor(submitted.Type)))
        {
            return Forbid();
        }
        if (!canViewConfidential)
        {
            submitted.IsConfidential = false;
        }
        submitted.CashAmount = NormalizeAmount(submitted.CashAmount);
        submitted.BankAmount = NormalizeAmount(submitted.BankAmount);
        submitted.CreditAmount = NormalizeAmount(submitted.CreditAmount);
        submitted.TabbyAmount = submitted.Type != OperationType.Withdrawal ? NormalizeAmount(submitted.TabbyAmount) : 0;
        submitted.TamaraAmount = submitted.Type != OperationType.Withdrawal ? NormalizeAmount(submitted.TamaraAmount) : 0;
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
        if (submitted.CreditAmount < 0)
            ModelState.AddModelError(nameof(submitted.CreditAmount), "يجب أن يكون المبلغ الآجل صفرًا أو أكبر.");
        if (submitted.TabbyAmount < 0)
            ModelState.AddModelError(nameof(submitted.TabbyAmount), "يجب أن يكون مبلغ تابي صفرًا أو أكبر.");
        if (submitted.TamaraAmount < 0)
            ModelState.AddModelError(nameof(submitted.TamaraAmount), "يجب أن يكون مبلغ تمارا صفرًا أو أكبر.");

        if (operation.IsConfidential && !canViewConfidential)
        {
            return Forbid();
        }
        if (submitted.IsConfidential && !canViewConfidential)
        {
            ModelState.AddModelError(nameof(submitted.IsConfidential), "ليس لديك صلاحية لتعديل هذه العملية لتصبح خاصة");
        }
        if (submitted.CashAmount + submitted.BankAmount + submitted.CreditAmount + submitted.TabbyAmount + submitted.TamaraAmount <= 0)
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
            ViewBag.CanMarkConfidential = canViewConfidential;
            ViewBag.PreservedCategory = operation.Category;
            ViewBag.PreservedCategoryType = operation.Type.ToString();
            await PrepareCategoryOptionsAsync(submitted.Type);
            return View(submitted);
        }

        operation.Type = submitted.Type;
        operation.OperationDate = submitted.OperationDate;
        operation.Category = submitted.Category;
        operation.ProductCategoryId = productCategoryId;
        operation.Description = submitted.Description;
        operation.CashAmount = submitted.CashAmount;
        operation.BankAmount = submitted.BankAmount;
        operation.CreditAmount = submitted.CreditAmount;
        operation.TabbyAmount = submitted.TabbyAmount;
        operation.TamaraAmount = submitted.TamaraAmount;
        operation.IsConfidential = submitted.IsConfidential;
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

        if (operation.IsConfidential && !User.IsInRole("مدير"))
        {
            return Forbid();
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
    private async Task PrepareCategoryOptionsAsync(OperationType type)
    {
        var options = await GetCategoryOptionsAsync();
        ViewBag.CategoryOptionsJson = JsonSerializer.Serialize(options);
        ViewBag.CategoryOptions = await GetAllowedCategoriesAsync(type);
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

    /// <summary>
    /// نقطة توحيد معالجة المبالغ حتى يبقى التحويل مستقلاً في مكان واحد عند تطوير قواعد المبلغ لاحقًا.
    /// </summary>
    private static decimal NormalizeAmount(decimal value)
    {
        return value;
    }
}
