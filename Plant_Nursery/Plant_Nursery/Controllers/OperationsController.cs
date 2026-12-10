using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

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
    public IActionResult Create(OperationType? type)
    {
        ViewBag.CanMarkConfidential = User.IsInRole("مدير") || User.IsInRole("عامل سري");
        return View(new Operation
        {
            OperationDate = DateTime.Today,
            Type = type ?? OperationType.Sale
        });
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

        if (!ModelState.IsValid)
        {
            ViewBag.CanMarkConfidential = canMarkConfidential;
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

        if (!ModelState.IsValid)
        {
            ViewBag.CanMarkConfidential = canViewConfidential;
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
}
