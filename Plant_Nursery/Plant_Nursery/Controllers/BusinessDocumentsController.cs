using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Models;
using Plant_Nursery.Services;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class BusinessDocumentsController(
    BusinessDocumentService businessDocumentService,
    BusinessDocumentPdfService pdfService,
    ILogger<BusinessDocumentsController> logger) : Controller
{
    public async Task<IActionResult> Index(BusinessDocumentIndexViewModel filters, CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        filters.Documents = await businessDocumentService.GetDocumentsAsync(filters, cancellationToken);
        return View(filters);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        await PopulateFormOptionsAsync(cancellationToken);
        return View(new BusinessDocumentFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        BusinessDocumentFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            input.Lines ??= [new BusinessDocumentLineFormViewModel()];
            await PopulateFormOptionsAsync(cancellationToken);
            return View(input);
        }

        var createdBy = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(createdBy))
        {
            return Forbid();
        }

        var result = await businessDocumentService.SaveAsync(input, createdBy, cancellationToken: cancellationToken);
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Key, error.Message);
        }

        if (result.Document is null)
        {
            input.Lines ??= [new BusinessDocumentLineFormViewModel()];
            await PopulateFormOptionsAsync(cancellationToken);
            return View(input);
        }

        TempData["Success"] = "تم حفظ المستند بنجاح، ويمكنك إعادة طباعته من القائمة";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        var input = await businessDocumentService.GetForEditingAsync(id, cancellationToken);
        if (input is null)
        {
            return NotFound();
        }

        ViewData["DocumentId"] = id;
        await PopulateFormOptionsAsync(cancellationToken, input.CustomerId);
        return View("Create", input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BusinessDocumentFormViewModel input, CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        var existing = await businessDocumentService.GetForEditingAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var createdBy = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(createdBy))
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            var result = await businessDocumentService.SaveAsync(input, createdBy, id, cancellationToken);
            if (result.Document is not null)
            {
                TempData["Success"] = "تم تعديل المستند بنجاح";
                return RedirectToAction(nameof(Index));
            }

            if (result.Errors.Count == 0)
            {
                return NotFound();
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(error.Key, error.Message);
            }
        }

        input.Lines ??= [new BusinessDocumentLineFormViewModel()];
        ViewData["DocumentId"] = id;
        await PopulateFormOptionsAsync(cancellationToken, existing.CustomerId);
        return View("Create", input);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        try
        {
            if (!await businessDocumentService.DeleteAsync(id, cancellationToken))
            {
                return NotFound();
            }
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception, "تعذر حذف المستند {DocumentId} لأنه تغيّر أو حُذف", id);
            TempData["Error"] = "تعذر حذف المستند لأنه تغيّر أو حُذف. أعد تحميل القائمة";
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "تم حذف المستند";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Print(int id, CancellationToken cancellationToken)
    {
        if (!CanManageDocuments())
        {
            return Forbid();
        }

        var document = await businessDocumentService.GetForPrintingAsync(id, cancellationToken);
        if (document is null)
        {
            return NotFound();
        }

        try
        {
            var pdf = pdfService.Generate(document);
            return File(pdf, "application/pdf");
        }
        catch (QuestPDF.Drawing.Exceptions.DocumentDrawingException exception)
        {
            logger.LogError(exception, "تعذر إنشاء PDF للمستند {DocumentId}", id);
            return Problem("تعذر إنشاء ملف المستند. حاول مجددًا أو تواصل مع مدير النظام");
        }
    }

    private bool CanManageDocuments() =>
        PermissionNames.HasPermission(User, PermissionNames.BusinessDocuments);

    private async Task PopulateFormOptionsAsync(CancellationToken cancellationToken, int? currentCustomerId = null)
    {
        ViewBag.FormOptions = await businessDocumentService.GetFormOptionsAsync(currentCustomerId, cancellationToken);
    }
}
