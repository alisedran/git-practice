using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using FleetRental.Services;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

public class ContractPaymentsController : Controller
{
    private readonly FleetRentalDbContext _db;
    private readonly IAuditService _auditService;
    private readonly PdfReportService _pdfReportService;

    public ContractPaymentsController(FleetRentalDbContext db, IAuditService auditService, PdfReportService pdfReportService)
    {
        _db = db;
        _auditService = auditService;
        _pdfReportService = pdfReportService;
    }

    public async Task<IActionResult> Create(int? customerId)
    {
        var form = new ContractReceiptCreateViewModel
        {
            CustomerId = customerId,
            Customers = await _db.Customers.AsNoTracking().OrderBy(c => c.FullName)
                .Select(c => new SelectListItem(c.FullName + " - " + c.NationalId, c.Id.ToString()))
                .ToListAsync()
        };

        if (customerId.HasValue)
        {
            if (!await _db.Customers.AnyAsync(c => c.Id == customerId.Value))
            {
                return NotFound();
            }

            var contracts = await _db.Contracts.AsNoTracking()
                .Where(c => c.CustomerId == customerId.Value &&
                    (c.Status == ContractStatus.Active ||
                     c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount) > 0))
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new
                {
                    c.Id,
                    c.Status,
                    PlateNumbers = c.Vehicles.Select(v => v.Vehicle!.PlateNumber).ToList(),
                    Remaining = c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount)
                })
                .ToListAsync();
            form.Contracts = contracts.Select(c => new SelectListItem(
                $"عقد {c.Id} - {string.Join("، ", c.PlateNumbers.Select(PlateNumberHelper.Display))} - {c.Status.GetDisplayName()} - المتبقي {c.Remaining:N0}",
                c.Id.ToString())).ToList();
        }

        return View(form);
    }

    /// <summary>دفعة سداد: متاحة للموظف والمالك بلا حد أقصى سوى ألا تتجاوز المتبقي للتمليك.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AddPayment(ContractPaymentFormViewModel form) =>
        AddEntryAsync(form, PaymentType.Payment);

    /// <summary>خصم تفاوضي للمستخدم المخوّل.</summary>
    [Authorize(Policy = AppPermissions.CanApplyDiscount)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> AddDiscount(ContractPaymentFormViewModel form) =>
        AddEntryAsync(form, PaymentType.NegotiatedDiscount);

    [Authorize(Policy = AppPermissions.CanDeletePayment)]
    public async Task<IActionResult> Delete(int id)
    {
        var payment = await _db.ContractPayments.AsNoTracking()
            .Include(p => p.Contract).ThenInclude(c => c!.Customer)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null)
        {
            return NotFound();
        }

        if (payment.Contract!.Status != ContractStatus.Active || payment.Type == PaymentType.ClosingWaiver)
        {
            TempData["Error"] = "لا يمكن حذف حركة إغلاق أو حركة من عقد غير ساري.";
            return RedirectToAction("Details", "Contracts", new { id = payment.ContractId });
        }

        return View(payment);
    }

    [Authorize(Policy = AppPermissions.CanDeletePayment)]
    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var payment = await _db.ContractPayments.Include(p => p.Contract).FirstOrDefaultAsync(p => p.Id == id);
        if (payment is null)
        {
            return NotFound();
        }

        var contractId = payment.ContractId;
        if (payment.Contract!.Status != ContractStatus.Active || payment.Type == PaymentType.ClosingWaiver)
        {
            TempData["Error"] = "لا يمكن حذف حركة إغلاق أو حركة من عقد غير ساري.";
            return RedirectToAction("Details", "Contracts", new { id = contractId });
        }

        _db.ContractPayments.Remove(payment);
        await _db.SaveChangesAsync();

        await _auditService.LogAsync("حذف", "ContractPayment", id.ToString(),
            $"حذف {payment.Type.GetDisplayName()} بمبلغ {payment.Amount:N0} من العقد رقم {contractId}");
        await transaction.CommitAsync();

        TempData["Success"] = "تم حذف الحركة وإعادة احتساب المتبقي للتمليك";
        return RedirectToAction("Details", "Contracts", new { id = contractId });
    }

    public async Task<IActionResult> Receipt(int id)
    {
        var payment = await _db.ContractPayments.AsNoTracking()
            .Include(p => p.Contract).ThenInclude(c => c!.Customer)
            .Include(p => p.Contract).ThenInclude(c => c!.Vehicles).ThenInclude(v => v.Vehicle)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payment is null || payment.Type != PaymentType.Payment)
        {
            return NotFound();
        }

        var totals = await _db.GetContractTotalsAsync(payment.ContractId, payment.Id);
        var remainingAfter = totals.RemainingFor(payment.Contract!);

        return File(_pdfReportService.GenerateReceipt(payment, remainingAfter), "application/pdf");
    }

    private async Task<IActionResult> AddEntryAsync(ContractPaymentFormViewModel form, PaymentType type)
    {
        var detailsRedirect = RedirectToAction("Details", "Contracts", new { id = form.ContractId });

        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage ?? "بيانات غير صحيحة";
            return detailsRedirect;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var contract = await _db.Contracts.AsNoTracking().FirstOrDefaultAsync(c => c.Id == form.ContractId);
        if (contract is null)
        {
            return NotFound();
        }

        // العقد المغلق (ملغي أو منقول الملكية) يبقى قابلاً لتحصيل سداد الذمة المتبقية؛ الخصومات للعقد الساري فقط.
        var isClosedWithBalance = type == PaymentType.Payment &&
            contract.Status is ContractStatus.Cancelled or ContractStatus.CompletedOwnership or ContractStatus.Completed;
        if (contract.Status != ContractStatus.Active && !isClosedWithBalance)
        {
            TempData["Error"] = "لا يمكن إضافة حركات على عقد غير ساري.";
            return detailsRedirect;
        }

        var totals = await _db.GetContractTotalsAsync(contract.Id);
        var remaining = totals.RemainingFor(contract);
        if (remaining <= 0)
        {
            TempData["Error"] = "لا يوجد متبقٍ على العقد لتحصيله.";
            return detailsRedirect;
        }

        if (form.Amount > remaining)
        {
            TempData["Error"] = $"المبلغ يتجاوز المتبقي للتمليك ({remaining:N0}).";
            return detailsRedirect;
        }

        var payment = new ContractPayment
        {
            ContractId = contract.Id,
            Amount = form.Amount,
            PaymentDate = form.PaymentDate,
            Type = type,
            Method = type == PaymentType.Payment ? form.Method : PaymentMethod.Other,
            ReceivedBy = User.Identity?.Name,
            Notes = form.Notes
        };

        _db.ContractPayments.Add(payment);
        await _db.SaveChangesAsync();

        await _auditService.LogAsync("إضافة", "ContractPayment", payment.Id.ToString(),
            $"{type.GetDisplayName()} بمبلغ {payment.Amount:N0} على العقد رقم {contract.Id}");
        await transaction.CommitAsync();

        TempData["Success"] = type == PaymentType.Payment ? "تم تسجيل الدفعة، يمكنك طباعة سند القبض من الجدول" : "تم تسجيل الخصم التفاوضي";
        return detailsRedirect;
    }
}
