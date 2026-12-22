using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

/// <summary>المخالفات والرسوم: مسار مستقل عن أقساط العقد ولا يمنع احتساب الدفعات.</summary>
public class VehicleObligationsController : Controller
{
    private readonly FleetRentalDbContext _db;
    private readonly IAuditService _auditService;

    public VehicleObligationsController(FleetRentalDbContext db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index(ObligationStatus? status, bool fees = false, string? search = null)
    {
        var category = _db.VehicleObligations.AsNoTracking()
            .Where(o => fees ? o.Type != ObligationType.TrafficViolation : o.Type == ObligationType.TrafficViolation);
        var query = category;
        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var plateSearch = search.Replace(" ", "");
            var isContractId = int.TryParse(search.TrimStart('#'), out var contractId);
            var statuses = Enum.GetValues<ObligationStatus>()
                .Where(s => s.GetDisplayName().Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            var types = Enum.GetValues<ObligationType>()
                .Where(t => t.GetDisplayName().Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            query = query.Where(o => o.Description.Contains(search) ||
                (o.Notes != null && o.Notes.Contains(search)) ||
                o.Vehicle!.PlateNumber.Contains(plateSearch) ||
                (isContractId && o.ContractId == contractId) ||
                statuses.Contains(o.Status) || types.Contains(o.Type));
        }

        var items = await query
            .Include(o => o.Vehicle)
            .OrderByDescending(o => o.ObligationDate).ThenByDescending(o => o.Id)
            .ToListAsync();

        ViewData["SelectedStatus"] = status;
        ViewData["IsGovernmentFees"] = fees;
        if (User.HasPermission(AppPermissions.CanViewFinancialSummaries))
        {
            var totals = await category
                .Where(o => o.Status != ObligationStatus.Settled)
                .GroupBy(o => o.Status)
                .Select(g => new { Status = g.Key, Total = g.Sum(o => o.Amount) })
                .ToListAsync();
            ViewData["PendingCustomerTotal"] = totals.Where(t => t.Status == ObligationStatus.PendingCustomer).Sum(t => t.Total);
            ViewData["PaidByOwnerTotal"] = totals.Where(t => t.Status == ObligationStatus.PaidByOwner).Sum(t => t.Total);
        }

        return View(items);
    }

    public async Task<IActionResult> Create(int? contractId, bool fees = false)
    {
        var form = new ObligationFormViewModel
        {
            IsGovernmentFees = fees,
            Type = fees ? ObligationType.Fee : ObligationType.TrafficViolation
        };

        if (contractId.HasValue)
        {
            var contract = await _db.Contracts.AsNoTracking()
                .Include(c => c.Vehicles).Include(c => c.Customer)
                .FirstOrDefaultAsync(c => c.Id == contractId.Value);
            if (contract is null)
            {
                return NotFound();
            }

            form.ContractId = contract.Id;
            if (contract.Vehicles.Count == 1) form.VehicleId = contract.Vehicles.Single().VehicleId;
            form.ContextTitle = $"عقد رقم {contract.Id} - {contract.Customer!.FullName}";
        }

        await PopulateVehiclesAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ObligationFormViewModel form)
    {
        if (!Enum.IsDefined(form.Type) ||
            (form.IsGovernmentFees ? form.Type == ObligationType.TrafficViolation : form.Type != ObligationType.TrafficViolation))
        {
            ModelState.AddModelError(nameof(form.Type), "نوع السجل غير مناسب للقسم المحدد");
        }

        int? contractId = null;
        int? vehicleId = form.VehicleId;

        if (form.ContractId.HasValue)
        {
            var contract = await _db.Contracts.AsNoTracking()
                .Include(c => c.Vehicles).Include(c => c.Customer)
                .FirstOrDefaultAsync(c => c.Id == form.ContractId.Value);
            if (contract is null)
            {
                return NotFound();
            }

            contractId = contract.Id;
            if (vehicleId.HasValue && !contract.Vehicles.Any(v => v.VehicleId == vehicleId.Value))
                ModelState.AddModelError(nameof(form.VehicleId), "المركبة المختارة غير مرتبطة بهذا العقد.");
            form.ContextTitle = $"عقد رقم {contract.Id} - {contract.Customer!.FullName}";
        }
        else if (vehicleId.HasValue)
        {
            // ربط تلقائي بالعقد الساري للمركبة إن وُجد
            contractId = await _db.ContractVehicles.AsNoTracking()
                .Where(v => v.VehicleId == vehicleId.Value && v.Status == ContractVehicleStatus.Active &&
                    v.Contract!.Status == ContractStatus.Active)
                .Select(v => (int?)v.ContractId)
                .FirstOrDefaultAsync();
        }

        if (vehicleId.HasValue && !await _db.Vehicles.AnyAsync(v => v.Id == vehicleId.Value))
        {
            ModelState.AddModelError(nameof(form.VehicleId), "المركبة غير موجودة");
        }

        if (!ModelState.IsValid)
        {
            await PopulateVehiclesAsync(form);
            return View(form);
        }

        var today = DateTime.Today;
        var obligation = new VehicleObligation
        {
            VehicleId = vehicleId!.Value,
            ContractId = contractId,
            Type = form.Type,
            Description = form.Description,
            Amount = form.Amount!.Value,
            ObligationDate = form.ObligationDate,
            Status = form.Status,
            PaidByOwnerDate = form.Status == ObligationStatus.PaidByOwner ? today : null,
            SettledDate = form.Status == ObligationStatus.Settled ? today : null,
            Notes = form.Notes
        };

        _db.VehicleObligations.Add(obligation);
        await _db.SaveChangesAsync();

        await _auditService.LogAsync("إضافة", "VehicleObligation", obligation.Id.ToString(),
            $"{obligation.Type.GetDisplayName()}: {obligation.Description} بمبلغ {obligation.Amount:N0} ({obligation.Status.GetDisplayName()})");

        TempData["Success"] = "تمت إضافة المخالفة/الرسوم";
        return contractId.HasValue
            ? RedirectToAction("Details", "Contracts", new { id = contractId.Value })
            : RedirectToAction(nameof(Index), new { fees = form.IsGovernmentFees });
    }

    /// <summary>الانتقالات المسموحة: بانتظار المستأجر ← سددها المالك / مسددة، وسددها المالك ← مسددة.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, ObligationStatus newStatus, string? returnUrl)
    {
        var obligation = await _db.VehicleObligations.FirstOrDefaultAsync(o => o.Id == id);
        if (obligation is null)
        {
            return NotFound();
        }

        var allowed =
            (obligation.Status == ObligationStatus.PendingCustomer && newStatus is ObligationStatus.PaidByOwner or ObligationStatus.Settled) ||
            (obligation.Status == ObligationStatus.PaidByOwner && newStatus == ObligationStatus.Settled);

        if (!allowed)
        {
            TempData["Error"] = "تغيير الحالة المطلوب غير مسموح.";
        }
        else
        {
            var oldStatus = obligation.Status;
            obligation.Status = newStatus;
            if (newStatus == ObligationStatus.PaidByOwner)
            {
                obligation.PaidByOwnerDate = DateTime.Today;
            }
            else
            {
                obligation.SettledDate = DateTime.Today;
            }

            await _db.SaveChangesAsync();
            await _auditService.LogAsync("تعديل", "VehicleObligation", id.ToString(),
                $"تغيير حالة {obligation.Type.GetDisplayName()} ({obligation.Amount:N0}) من {oldStatus.GetDisplayName()} إلى {newStatus.GetDisplayName()}");

            TempData["Success"] = "تم تحديث الحالة";
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? Redirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }

    private async Task PopulateVehiclesAsync(ObligationFormViewModel form)
    {
        var vehicles = _db.Vehicles.AsNoTracking();
        if (form.ContractId.HasValue)
            vehicles = vehicles.Where(v => v.ContractVehicles.Any(cv => cv.ContractId == form.ContractId.Value));
        var choices = await vehicles
            .OrderBy(v => v.PlateNumber)
            .Select(v => new { v.Id, v.PlateNumber, v.Make, v.Model })
            .ToListAsync();
        form.Vehicles = choices.Select(v => new SelectListItem(
            PlateNumberHelper.Display(v.PlateNumber) + " - " + v.Make + " " + v.Model, v.Id.ToString())).ToList();
    }
}
