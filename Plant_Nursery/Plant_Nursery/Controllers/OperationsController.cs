using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using System.Text.Json;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class OperationsController(PlantNurseryDbContext db) : Controller
{
    // عرض العمليات مع إخفاء العمليات السرية من العامل العادي.
    public async Task<IActionResult> Index(OperationType? type, DateTime? date, bool? confidential)
    {
        var canViewConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        var query = db.Operations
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
    public async Task<IActionResult> Create(OperationType? type)
    {
        ViewBag.CanMarkConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        var operation = new Operation
        {
            OperationDate = DateTime.Today,
            Type = type ?? OperationType.Sale
        };
        await PrepareCategoryOptionsAsync(operation.Type);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Operation operation)
    {
        var canMarkConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        if (operation.IsConfidential && !canMarkConfidential)
        {
            ModelState.AddModelError(nameof(operation.IsConfidential), "ليس لديك صلاحية لتسجيل عملية سرية");
        }
        if (operation.CashAmount + operation.BankAmount + operation.CreditAmount <= 0)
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
    public async Task<IActionResult> Edit(int id)
    {
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        var canViewConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        if (operation.IsConfidential && !canViewConfidential)
        {
            return Forbid();
        }

        ViewBag.CanMarkConfidential = canViewConfidential;
        await PrepareCategoryOptionsAsync(operation.Type);
        return View(operation);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Operation submitted)
    {
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        var canViewConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        if (operation.IsConfidential && !canViewConfidential)
        {
            return Forbid();
        }
        if (submitted.IsConfidential && !canViewConfidential)
        {
            ModelState.AddModelError(nameof(submitted.IsConfidential), "ليس لديك صلاحية لتعديل هذه العملية لتصبح سرية");
        }
        if (submitted.CashAmount + submitted.BankAmount + submitted.CreditAmount <= 0)
        {
            ModelState.AddModelError(string.Empty, "يجب إدخال مبلغ أكبر من صفر");
        }
        var allowedCategories = await GetAllowedCategoriesAsync(submitted.Type);
        if (string.IsNullOrWhiteSpace(submitted.Category) || !allowedCategories.Contains(submitted.Category))
        {
            ModelState.AddModelError(nameof(submitted.Category), "اختر تصنيفا مناسبا لنوع العملية");
        }

        if (!ModelState.IsValid)
        {
            ViewBag.CanMarkConfidential = canViewConfidential;
            await PrepareCategoryOptionsAsync(submitted.Type);
            return View(submitted);
        }

        operation.Type = submitted.Type;
        operation.OperationDate = submitted.OperationDate;
        operation.Category = submitted.Category;
        operation.Description = submitted.Description;
        operation.CashAmount = submitted.CashAmount;
        operation.BankAmount = submitted.BankAmount;
        operation.CreditAmount = submitted.CreditAmount;
        operation.IsConfidential = submitted.IsConfidential;
        operation.Party = submitted.Party;
        operation.UpdatedBy = User.Identity?.Name ?? "غير معروف";
        operation.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        TempData["Success"] = "تم تعديل العملية بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "مدير,عامل سري")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var operation = await db.Operations.FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
        if (operation is null)
        {
            return NotFound();
        }

        if (operation.IsConfidential && !User.IsInRole("مدير") && !User.IsInRole("عامل سري"))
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

    private async Task PrepareCategoryOptionsAsync(OperationType type)
    {
        var options = await GetCategoryOptionsAsync();
        ViewBag.CategoryOptionsJson = JsonSerializer.Serialize(options);
        ViewBag.CategoryOptions = await GetAllowedCategoriesAsync(type);
    }

    private async Task<Dictionary<string, List<string>>> GetCategoryOptionsAsync()
    {
        var products = await db.Products
            .Where(x => !x.IsService)
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync();
        var saleItems = await db.Products
            .OrderBy(x => x.Name)
            .Select(x => x.Name)
            .ToListAsync();

        return new Dictionary<string, List<string>>
        {
            ["Purchase"] = products,
            ["Sale"] = saleItems,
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
            ["Withdrawal"] = ["سحب المالك", "سحب العامل"],
            ["Repayment"] = ["تسديد للبنك", "تسديد للمورد"]
        };
    }

    private async Task<List<string>> GetAllowedCategoriesAsync(OperationType type)
    {
        var options = await GetCategoryOptionsAsync();
        return options.TryGetValue(type.ToString(), out var categories)
            ? categories
            : [];
    }
}
