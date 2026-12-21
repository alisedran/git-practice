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

public class ContractsController : Controller
{
    private readonly FleetRentalDbContext _db;
    private readonly IAuditService _auditService;
    private readonly PdfReportService _pdfReportService;

    public ContractsController(FleetRentalDbContext db, IAuditService auditService, PdfReportService pdfReportService)
    {
        _db = db;
        _auditService = auditService;
        _pdfReportService = pdfReportService;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Contracts.AsNoTracking();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var plateSearch = search.Replace(" ", "");
            var isId = int.TryParse(search.TrimStart('#'), out var id);
            var statuses = Enum.GetValues<ContractStatus>()
                .Where(s => s.GetDisplayName().Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            query = query.Where(c => (isId && c.Id == id) || c.Customer!.FullName.Contains(search) ||
                c.Customer.NationalId.Contains(search) || c.Customer.Phone.Contains(search) ||
                c.Vehicles.Any(v => v.Vehicle!.PlateNumber.Contains(plateSearch)) || statuses.Contains(c.Status));
        }

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ContractListItemViewModel
            {
                Id = c.Id,
                CustomerName = c.Customer!.FullName,
                PlateNumbers = c.Vehicles.Select(v => v.Vehicle!.PlateNumber).ToList(),
                AgreedPrice = c.AgreedPrice,
                StartDate = c.StartDate,
                Status = c.Status,
                Remaining = c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount)
            })
            .ToListAsync();

        return View(items);
    }

    public async Task<IActionResult> Create()
    {
        var form = new ContractCreateViewModel { Items = new() { new() } };
        await PopulateListsAsync(form);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ContractCreateViewModel form)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var vehicles = await ValidateContractFormAsync(form);
        if (form.IsHistorical && form.Items.Any(i => i.DownPayment.GetValueOrDefault() != 0))
            ModelState.AddModelError(nameof(form.Items), "في العقد السابق أدخل المقدم ضمن الدفعات السابقة، واترك مقدم البنود صفراً.");
        if (!form.IsHistorical && form.PreviousPayments != 0)
            ModelState.AddModelError(nameof(form.PreviousPayments), "الدفعات السابقة متاحة للعقد السابق فقط.");
        if (ModelState.IsValid && form.PreviousPayments > form.Items.Sum(i => i.AgreedPrice.GetValueOrDefault()))
            ModelState.AddModelError(nameof(form.PreviousPayments), "الدفعات السابقة لا يمكن أن تتجاوز قيمة العقد.");
        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(form);
            return View(form);
        }

        var contract = new Contract
        {
            CustomerId = form.CustomerId!.Value,
            AgreedPrice = form.Items.Sum(i => i.AgreedPrice.GetValueOrDefault()),
            DownPayment = form.Items.Sum(i => i.DownPayment.GetValueOrDefault()),
            DurationMonths = form.DurationMonths,
            StartDate = form.StartDate,
            Notes = form.Notes,
            Vehicles = form.Items.Select(i => new ContractVehicle
            {
                VehicleId = i.VehicleId!.Value, AgreedPrice = i.AgreedPrice!.Value, DownPayment = i.DownPayment.GetValueOrDefault()
            }).ToList()
        };
        foreach (var vehicle in vehicles) vehicle.Status = VehicleStatus.Rented;
        if (form.IsHistorical && form.PreviousPayments > 0)
        {
            contract.Payments.Add(new ContractPayment
            {
                Amount = form.PreviousPayments, PaymentDate = DateTime.Today,
                Type = PaymentType.OpeningBalance, Method = PaymentMethod.Other,
                Notes = "دفعات سابقة مرحلة؛ تاريخ الحركة هو تاريخ الإدخال وليس تواريخ السداد الأصلية", ReceivedBy = User.Identity?.Name
            });
        }
        _db.Contracts.Add(contract);
        await _db.SaveChangesAsync();
        await _auditService.LogAsync("إضافة", "Contract", contract.Id.ToString(),
            $"إنشاء عقد بقيمة {contract.AgreedPrice:N0} لمركبات {string.Join("، ", vehicles.Select(v => v.PlateNumber))}، الدفعات السابقة {form.PreviousPayments:N0}");
        if (form.IsHistorical && form.PreviousPayments > 0)
        {
            var opening = contract.Payments.Single();
            await _auditService.LogAsync("إضافة", "ContractPayment", opening.Id.ToString(),
                $"دفعات سابقة مرحلة بمبلغ {opening.Amount:N0} على العقد رقم {contract.Id}");
        }
        await transaction.CommitAsync();
        TempData["Success"] = "تم إنشاء العقد وتسجيل المركبات";
        return RedirectToAction(nameof(Details), new { id = contract.Id });
    }

    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> Edit(int id)
    {
        var contract = await _db.Contracts.AsNoTracking().Include(c => c.Vehicles).FirstOrDefaultAsync(c => c.Id == id);
        if (contract is null) return NotFound();
        if (contract.Status != ContractStatus.Active)
        {
            TempData["Error"] = "تعديل المركبات متاح للعقد الساري فقط.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var totals = await _db.GetContractTotalsAsync(id);
        var form = new ContractCreateViewModel
        {
            Id = id, CustomerId = contract.CustomerId, StartDate = contract.StartDate,
            DurationMonths = contract.DurationMonths, Notes = contract.Notes,
            SettledAmount = totals.Paid + totals.Discounts,
            Items = contract.Vehicles.OrderBy(v => v.Id).Select(v => new ContractVehicleFormViewModel
            {
                VehicleId = v.VehicleId, AgreedPrice = v.AgreedPrice, DownPayment = v.DownPayment == 0 ? null : v.DownPayment,
                IsClosed = v.Status != ContractVehicleStatus.Active
            }).ToList()
        };
        await PopulateListsAsync(form, contract.Vehicles.Select(v => v.VehicleId).ToArray());
        return View("Create", form);
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ContractCreateViewModel form)
    {
        if (id != form.Id) return NotFound();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var contract = await _db.Contracts.Include(c => c.Vehicles).FirstOrDefaultAsync(c => c.Id == id);
        if (contract is null) return NotFound();
        if (contract.Status != ContractStatus.Active)
        {
            TempData["Error"] = "لا يمكن تعديل عقد غير ساري.";
            return RedirectToAction(nameof(Details), new { id });
        }
        if (form.CustomerId != contract.CustomerId)
            ModelState.AddModelError(nameof(form.CustomerId), "لا يمكن تغيير عميل العقد.");
        if (form.IsHistorical || form.PreviousPayments != 0)
            ModelState.AddModelError(nameof(form.PreviousPayments), "لا يمكن إضافة رصيد افتتاحي من شاشة التعديل.");
        var existingIds = contract.Vehicles.Select(v => v.VehicleId).ToArray();
        var closedItems = contract.Vehicles.Where(v => v.Status != ContractVehicleStatus.Active).ToList();
        if (closedItems.Any(old => !form.Items.Any(item => item.VehicleId == old.VehicleId &&
            item.AgreedPrice == old.AgreedPrice && item.DownPayment.GetValueOrDefault() == old.DownPayment)))
            ModelState.AddModelError(nameof(form.Items), "لا يمكن تغيير أو حذف بيانات مركبة أُغلقت من العقد.");
        if (!form.Items.Any(item => item.VehicleId.HasValue &&
            closedItems.All(old => old.VehicleId != item.VehicleId.Value)))
            ModelState.AddModelError(nameof(form.Items), "يجب إبقاء مركبة نشطة واحدة على الأقل، أو استرجاعها أو نقل ملكيتها لإغلاق العقد.");
        var vehicles = await ValidateContractFormAsync(form, existingIds);
        var submittedIds = form.Items.Where(i => i.VehicleId.HasValue).Select(i => i.VehicleId!.Value).ToArray();
        if (await _db.VehicleObligations.AnyAsync(o => o.ContractId == id && !submittedIds.Contains(o.VehicleId)))
            ModelState.AddModelError(nameof(form.Items), "لا يمكن إزالة مركبة مرتبطة بمخالفة أو رسوم في هذا العقد.");
        var totals = await _db.GetContractTotalsAsync(id);
        if (ModelState.IsValid && form.Items.Sum(i => i.AgreedPrice.GetValueOrDefault()) < form.Items.Sum(i => i.DownPayment.GetValueOrDefault()) + totals.Paid + totals.Discounts)
            ModelState.AddModelError(nameof(form.Items), "قيمة العقد لا يمكن أن تقل عن المقدم والدفعات والخصومات.");
        if (!ModelState.IsValid)
        {
            foreach (var closed in closedItems.Where(v => form.Items.All(i => i.VehicleId != v.VehicleId)))
                form.Items.Add(new ContractVehicleFormViewModel
                {
                    VehicleId = closed.VehicleId, AgreedPrice = closed.AgreedPrice,
                    DownPayment = closed.DownPayment, IsClosed = true
                });
            foreach (var item in form.Items)
                item.IsClosed = closedItems.Any(v => v.VehicleId == item.VehicleId);
            form.SettledAmount = totals.Paid + totals.Discounts;
            await PopulateListsAsync(form, existingIds);
            return View("Create", form);
        }

        var selectedIds = form.Items.Select(i => i.VehicleId!.Value).ToHashSet();
        foreach (var item in contract.Vehicles.ToList())
        {
            if (!selectedIds.Contains(item.VehicleId))
            {
                var vehicle = await _db.Vehicles.FindAsync(item.VehicleId);
                vehicle!.Status = VehicleStatus.Available;
                _db.ContractVehicles.Remove(item);
            }
        }
        foreach (var item in form.Items)
        {
            var existing = contract.Vehicles.FirstOrDefault(v => v.VehicleId == item.VehicleId);
            if (existing is null)
                contract.Vehicles.Add(new ContractVehicle { VehicleId = item.VehicleId!.Value, AgreedPrice = item.AgreedPrice!.Value, DownPayment = item.DownPayment.GetValueOrDefault() });
            else
            {
                existing.AgreedPrice = item.AgreedPrice!.Value;
                existing.DownPayment = item.DownPayment.GetValueOrDefault();
            }
        }
        foreach (var vehicle in vehicles.Where(v => closedItems.All(c => c.VehicleId != v.Id)))
            vehicle.Status = VehicleStatus.Rented;
        var previousPrice = contract.AgreedPrice;
        contract.AgreedPrice = form.Items.Sum(i => i.AgreedPrice.GetValueOrDefault());
        contract.DownPayment = form.Items.Sum(i => i.DownPayment.GetValueOrDefault());
        contract.DurationMonths = form.DurationMonths;
        contract.StartDate = form.StartDate;
        contract.Notes = form.Notes;
        await _db.SaveChangesAsync();
        await _auditService.LogAsync("تعديل", "Contract", id.ToString(),
            $"تعديل مركبات العقد وقيمته من {previousPrice:N0} إلى {contract.AgreedPrice:N0}");
        await transaction.CommitAsync();
        TempData["Success"] = "تم تعديل العقد";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Details(int id)
    {
        var details = await _db.LoadContractDetailsAsync(id);
        return details is null ? NotFound() : View(details);
    }

    public async Task<IActionResult> Statement(int id)
    {
        var details = await _db.LoadContractDetailsAsync(id);
        if (details is null)
        {
            return NotFound();
        }

        return File(_pdfReportService.GenerateStatement(details), "application/pdf");
    }

    [Authorize(Roles = "Owner")]
    public IActionResult EditPrice(int id)
    {
        return RedirectToAction(nameof(Edit), new { id });
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult EditPrice(int id, ContractPriceViewModel form)
    {
        TempData["Error"] = "عدّل قيمة المركبات من نموذج تعديل العقد.";
        return RedirectToAction(nameof(Edit), new { id });
    }

    /// <summary>إلغاء العقد واسترجاع المركبة: بلا شروط مالية؛ يبقى المتبقي ذمة معلّقة على العميل ما لم يُصفَّر.</summary>
    public async Task<IActionResult> CancelAndReturn(int id, int? contractVehicleId)
    {
        var form = await BuildCloseFormAsync(id, contractVehicleId);
        if (form is null)
        {
            return NotFound();
        }

        if (!form.IsActive || form.Vehicles.Count == 0)
        {
            TempData["Error"] = "لا يمكن إلغاء إلا العقد الساري.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(form);
    }

    [HttpPost]
    [ActionName(nameof(CancelAndReturn))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelAndReturnConfirmed(int id, ContractCloseViewModel form)
    {
        return await CloseVehiclesAsync(id, form, transfer: false);
    }

    /// <summary>إنهاء العقد ونقل الملكية: بلا شروط مالية؛ يمكن تصفير المتبقي جزئياً أو كلياً، وما يبقى يُحتفظ به ذمة معلّقة.</summary>
    [Authorize(Roles = "Owner")]
    public async Task<IActionResult> CompleteTransfer(int id, int? contractVehicleId)
    {
        var form = await BuildCloseFormAsync(id, contractVehicleId);
        if (form is null)
        {
            return NotFound();
        }

        if (!form.IsActive || form.Vehicles.Count == 0)
        {
            TempData["Error"] = "لا يمكن إنهاء ونقل ملكية إلا لعقد ساري.";
            return RedirectToAction(nameof(Details), new { id });
        }

        return View(form);
    }

    [Authorize(Roles = "Owner")]
    [HttpPost]
    [ActionName(nameof(CompleteTransfer))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTransferConfirmed(int id, ContractCloseViewModel form)
    {
        return await CloseVehiclesAsync(id, form, transfer: true);
    }

    private async Task<IActionResult> CloseVehiclesAsync(int id, ContractCloseViewModel form, bool transfer)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var contract = await _db.Contracts.Include(c => c.Vehicles).ThenInclude(v => v.Vehicle)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (contract is null) return NotFound();
        var targets = contract.Vehicles.Where(v => v.Status == ContractVehicleStatus.Active &&
            (!form.ContractVehicleId.HasValue || v.Id == form.ContractVehicleId.Value)).ToList();
        if (contract.Status != ContractStatus.Active || targets.Count == 0)
        {
            TempData["Error"] = "المركبة أو العقد لم يعد نشطاً.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var remaining = (await _db.GetContractTotalsAsync(id)).RemainingFor(contract);
        ValidateWaiveAmount(form, remaining);
        var targetIds = form.Vehicles.Select(v => v.Id).ToArray();
        if (targetIds.Length != targets.Count || targetIds.Distinct().Count() != targetIds.Length ||
            targets.Any(v => !targetIds.Contains(v.Id)))
        {
            foreach (var key in ModelState.Keys.Where(k => k.StartsWith("Vehicles[", StringComparison.Ordinal)).ToList())
                ModelState.Remove(key);
            form.Vehicles.Clear();
            ModelState.AddModelError(string.Empty, "تغيّرت المركبات النشطة؛ راجع الاختيار قبل التأكيد.");
        }
        if (!transfer)
        {
            if (string.IsNullOrWhiteSpace(form.Reason))
                ModelState.AddModelError(nameof(form.Reason), "سبب الاسترجاع مطلوب.");
            if (form.Vehicles.Any(v => !v.ReturnMeterReading.HasValue))
                ModelState.AddModelError(string.Empty, "أدخل قراءة العداد لكل مركبة مسترجعة.");
        }
        if (!ModelState.IsValid)
        {
            var refill = await BuildCloseFormAsync(id, form.ContractVehicleId, form);
            return View(transfer ? "CompleteTransfer" : "CancelAndReturn", refill);
        }
        ContractPayment? waiver = null;
        if (form.WaiveAmount > 0)
        {
            waiver = new ContractPayment
            {
                ContractId = id, Amount = form.WaiveAmount, PaymentDate = form.ClosingDate,
                Type = PaymentType.ClosingWaiver, Method = PaymentMethod.Other,
                ReceivedBy = User.Identity?.Name, Notes = transfer ? "تسوية ودية عند نقل الملكية" : "تسوية عند الاسترجاع"
            };
            _db.ContractPayments.Add(waiver);
        }
        foreach (var target in targets)
        {
            target.Status = transfer ? ContractVehicleStatus.Transferred : ContractVehicleStatus.Returned;
            target.ClosedDate = form.ClosingDate;
            target.ClosedBy = User.Identity?.Name;
            target.ClosingNotes = form.Reason;
            target.ReturnMeterReading = transfer ? null : form.Vehicles.Single(v => v.Id == target.Id).ReturnMeterReading;
            target.Vehicle!.Status = transfer ? VehicleStatus.Transferred : VehicleStatus.Available;
        }
        contract.ClosingWaivedAmount += form.WaiveAmount;
        if (transfer)
        {
            contract.OwnershipTransferDate = form.ClosingDate;
            contract.OwnershipApprovedBy = User.Identity?.Name;
        }
        if (contract.Vehicles.All(v => v.Status != ContractVehicleStatus.Active))
        {
            contract.Status = contract.Vehicles.Any(v => v.Status == ContractVehicleStatus.Transferred)
                ? ContractStatus.CompletedOwnership : ContractStatus.Cancelled;
            contract.ClosingDate = form.ClosingDate;
            contract.ClosingNotes = form.Reason;
            contract.ClosingPendingAmount = remaining - form.WaiveAmount;
            contract.ReturnMeterReading = contract.Vehicles.Count == 1 ? contract.Vehicles.Single().ReturnMeterReading : null;
        }
        await _db.SaveChangesAsync();
        await _auditService.LogAsync(transfer ? "نقل ملكية" : "استرجاع مركبة", "Contract", id.ToString(),
            $"المركبات: {string.Join("، ", targets.Select(v => v.Vehicle!.PlateNumber))}. المتبقي على العقد {remaining - form.WaiveAmount:N0}، الإعفاء {form.WaiveAmount:N0}. {form.Reason}");
        if (waiver is not null)
            await _auditService.LogAsync("إضافة", "ContractPayment", waiver.Id.ToString(),
                $"تسوية عند الإغلاق بمبلغ {waiver.Amount:N0} على العقد رقم {id}");
        await transaction.CommitAsync();
        TempData["Success"] = $"تم حفظ الإجراء؛ الرصيد المتبقي على العقد {remaining - form.WaiveAmount:N0} ريال.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private void ValidateWaiveAmount(ContractCloseViewModel form, decimal remaining)
    {
        if (form.WaiveAmount < 0 || form.WaiveAmount > Math.Max(0, remaining))
        {
            ModelState.AddModelError(nameof(form.WaiveAmount), $"مبلغ التصفير يجب أن يكون بين 0 و{remaining:N0}");
        }

        if (form.WaiveAmount > 0 && !User.IsInRole("Owner"))
        {
            ModelState.AddModelError(nameof(form.WaiveAmount), "تصفير المبالغ أو الإعفاء منها متاح للمالك فقط");
        }
    }

    private async Task<ContractCloseViewModel?> BuildCloseFormAsync(int id, int? contractVehicleId, ContractCloseViewModel? input = null)
    {
        var contract = await _db.Contracts.AsNoTracking()
            .Include(c => c.Customer).Include(c => c.Vehicles).ThenInclude(v => v.Vehicle)
            .FirstOrDefaultAsync(c => c.Id == id);
        if (contract is null)
        {
            return null;
        }

        var remaining = (await _db.GetContractTotalsAsync(id)).RemainingFor(contract);
        var targets = contract.Vehicles.Where(v => v.Status == ContractVehicleStatus.Active &&
            (!contractVehicleId.HasValue || v.Id == contractVehicleId.Value)).OrderBy(v => v.Id).ToList();
        var form = new ContractCloseViewModel
        {
            Id = id,
            ContractVehicleId = contractVehicleId,
            CustomerName = contract.Customer!.FullName,
            PlateNumber = string.Join("، ", targets.Select(v => PlateNumberHelper.Display(v.Vehicle!.PlateNumber))),
            VehicleName = targets.Count == 1 ? targets[0].Vehicle!.Make + " " + targets[0].Vehicle!.Model : "المركبات المحددة",
            Vehicles = targets.Select(v => new ContractCloseVehicleViewModel
            {
                Id = v.Id, PlateNumber = v.Vehicle!.PlateNumber,
                ReturnMeterReading = input?.Vehicles.FirstOrDefault(x => x.Id == v.Id)?.ReturnMeterReading
            }).ToList(),
            RemainingAmount = remaining,
            IsActive = contract.Status == ContractStatus.Active,
            CanWaive = User.IsInRole("Owner")
        };

        if (input is not null)
        {
            form.ClosingDate = input.ClosingDate;
            form.ReturnMeterReading = input.ReturnMeterReading;
            form.Reason = input.Reason;
            form.WaiveAmount = input.WaiveAmount;
        }

        return form;
    }

    private async Task<List<Vehicle>> ValidateContractFormAsync(ContractCreateViewModel form, int[]? existingIds = null)
    {
        existingIds ??= Array.Empty<int>();
        if (form.Items.Count == 0 || form.Items.Count > 100)
            ModelState.AddModelError(nameof(form.Items), "اختر بين مركبة واحدة و100 مركبة.");
        var ids = form.Items.Where(i => i.VehicleId.HasValue).Select(i => i.VehicleId!.Value).ToArray();
        if (ids.Distinct().Count() != ids.Length)
            ModelState.AddModelError(nameof(form.Items), "لا يمكن إضافة المركبة نفسها أكثر من مرة.");
        if (form.Items.Any(i => i.DownPayment.GetValueOrDefault() > i.AgreedPrice.GetValueOrDefault() && i.AgreedPrice.HasValue))
            ModelState.AddModelError(nameof(form.Items), "مقدم المركبة لا يمكن أن يتجاوز قيمتها.");
        if (form.Items.Count <= 100 && form.Items.All(i => i.AgreedPrice is >= 0 and <= 999999999) &&
            form.Items.Sum(i => i.AgreedPrice.GetValueOrDefault()) > 999999999)
            ModelState.AddModelError(nameof(form.Items), "إجمالي العقد يتجاوز الحد المسموح.");
        if (form.CustomerId.HasValue && !await _db.Customers.AnyAsync(c => c.Id == form.CustomerId.Value))
            ModelState.AddModelError(nameof(form.CustomerId), "العميل غير موجود.");
        var vehicles = await _db.Vehicles.Where(v => ids.Contains(v.Id)).ToListAsync();
        if (vehicles.Count != ids.Distinct().Count() ||
            vehicles.Any(v => v.Status != VehicleStatus.Available && !existingIds.Contains(v.Id)))
            ModelState.AddModelError(nameof(form.Items), "إحدى المركبات المختارة غير موجودة أو غير متاحة.");
        if (await _db.ContractVehicles.AnyAsync(v => ids.Contains(v.VehicleId) &&
            !existingIds.Contains(v.VehicleId) && v.Status == ContractVehicleStatus.Active))
            ModelState.AddModelError(nameof(form.Items), "إحدى المركبات مرتبطة بعقد نشط بالفعل.");
        return vehicles;
    }

    private async Task PopulateListsAsync(ContractCreateViewModel form, int[]? existingIds = null)
    {
        existingIds ??= Array.Empty<int>();
        var vehicles = await _db.Vehicles.AsNoTracking()
            .Where(v => v.Status == VehicleStatus.Available || existingIds.Contains(v.Id))
            .OrderBy(v => v.PlateNumber)
            .Select(v => new { v.Id, v.PlateNumber, v.Make, v.Model })
            .ToListAsync();
        form.Vehicles = vehicles.Select(v => new SelectListItem(
            PlateNumberHelper.Display(v.PlateNumber) + " - " + v.Make + " " + v.Model, v.Id.ToString())).ToList();

        form.Customers = await _db.Customers.AsNoTracking()
            .OrderBy(c => c.FullName)
            .Select(c => new SelectListItem(c.FullName + " - " + c.NationalId, c.Id.ToString()))
            .ToListAsync();
    }

}
