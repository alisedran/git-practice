using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using FleetRental.Services;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

public class VehiclesController : Controller
{
    private readonly FleetRentalDbContext _db;
    private readonly IAuditService _auditService;

    public VehiclesController(FleetRentalDbContext db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Vehicles.AsNoTracking();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            var plateSearch = search.Replace(" ", "");
            var statuses = Enum.GetValues<VehicleStatus>()
                .Where(s => s.GetDisplayName().Contains(search, StringComparison.OrdinalIgnoreCase)).ToArray();
            var isYear = int.TryParse(search, out var year);
            query = query.Where(v => v.PlateNumber.Contains(plateSearch) ||
                v.SerialNumber.Contains(search) || v.Make.Contains(search) || v.Model.Contains(search) ||
                (v.Color != null && v.Color.Contains(search)) ||
                (v.ChassisNumber != null && v.ChassisNumber.Contains(search)) ||
                (isYear && v.Year == year) || statuses.Contains(v.Status));
        }

        var vehicles = await query
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync();

        return View(vehicles);
    }

    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vehicle is null)
        {
            return NotFound();
        }

        return View(vehicle);
    }

    public IActionResult Create()
    {
        return View(new VehicleFormViewModel { Year = DateTime.Today.Year, Status = VehicleStatus.Available });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleFormViewModel form)
    {
        if (!string.IsNullOrWhiteSpace(form.PlateNumber) && !PlateNumberHelper.IsStructured(form.PlateNumber))
            ModelState.AddModelError(nameof(form.PlateNumber), "رقم اللوحة يجب أن يتكون من رقم إلى أربعة أرقام وثلاثة حروف.");
        if (await _db.Vehicles.AnyAsync(v => v.PlateNumber == form.PlateNumber))
        {
            ModelState.AddModelError(nameof(form.PlateNumber), "رقم اللوحة مستخدم مسبقاً");
        }
        if (!string.IsNullOrWhiteSpace(form.ChassisNumber) &&
            await _db.Vehicles.AnyAsync(v => v.ChassisNumber == form.ChassisNumber))
        {
            ModelState.AddModelError(nameof(form.ChassisNumber), "رقم الهيكل مستخدم مسبقاً");
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var vehicle = new Vehicle
        {
            PlateNumber = form.PlateNumber,
            SerialNumber = form.SerialNumber,
            Make = form.Make,
            Model = form.Model,
            Year = form.Year,
            Color = form.Color,
            ChassisNumber = form.ChassisNumber,
            Status = form.Status!.Value,
            PurchasePrice = form.PurchasePrice,
            RegistrationExpiryDate = form.RegistrationExpiryDate,
            InspectionExpiryDate = form.InspectionExpiryDate,
            InsuranceExpiryDate = form.InsuranceExpiryDate,
            Notes = form.Notes
        };

        _db.Vehicles.Add(vehicle);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateChassis(ex))
        {
            ModelState.AddModelError(nameof(form.ChassisNumber), "رقم الهيكل مستخدم مسبقاً");
            return View(form);
        }
        await _auditService.LogAsync("إضافة", "Vehicle", vehicle.Id.ToString(), $"إضافة مركبة بلوحة {vehicle.PlateNumber}");

        TempData["Success"] = "تمت إضافة المركبة بنجاح";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle is null)
        {
            return NotFound();
        }

        var model = new VehicleFormViewModel
        {
            Id = vehicle.Id,
            PlateNumber = vehicle.PlateNumber,
            SerialNumber = vehicle.SerialNumber,
            Make = vehicle.Make,
            Model = vehicle.Model,
            Year = vehicle.Year,
            Color = vehicle.Color,
            ChassisNumber = vehicle.ChassisNumber,
            Status = vehicle.Status,
            PurchasePrice = vehicle.PurchasePrice,
            RegistrationExpiryDate = vehicle.RegistrationExpiryDate,
            InspectionExpiryDate = vehicle.InspectionExpiryDate,
            InsuranceExpiryDate = vehicle.InsuranceExpiryDate,
            Notes = vehicle.Notes
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VehicleFormViewModel form)
    {
        if (id != form.Id)
        {
            return NotFound();
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle is null)
        {
            return NotFound();
        }

        if (form.PlateNumber != vehicle.PlateNumber &&
            !string.IsNullOrWhiteSpace(form.PlateNumber) && !PlateNumberHelper.IsStructured(form.PlateNumber))
            ModelState.AddModelError(nameof(form.PlateNumber), "رقم اللوحة يجب أن يتكون من رقم إلى أربعة أرقام وثلاثة حروف.");
        if (await _db.Vehicles.AnyAsync(v => v.PlateNumber == form.PlateNumber && v.Id != id))
        {
            ModelState.AddModelError(nameof(form.PlateNumber), "رقم اللوحة مستخدم مسبقاً");
        }
        if (!string.IsNullOrWhiteSpace(form.ChassisNumber) &&
            await _db.Vehicles.AnyAsync(v => v.ChassisNumber == form.ChassisNumber && v.Id != id))
        {
            ModelState.AddModelError(nameof(form.ChassisNumber), "رقم الهيكل مستخدم مسبقاً");
        }

        if (form.Status.HasValue && form.Status != vehicle.Status &&
            (vehicle.Status == VehicleStatus.Transferred || form.Status == VehicleStatus.Transferred))
            ModelState.AddModelError(nameof(form.Status), "تغيير حالة نقل الملكية يتم من العقد فقط.");
        if (form.Status.HasValue && form.Status != VehicleStatus.Rented &&
            await _db.ContractVehicles.AnyAsync(v => v.VehicleId == id && v.Status == ContractVehicleStatus.Active))
            ModelState.AddModelError(nameof(form.Status), "المركبة مرتبطة بعقد نشط؛ استرجعها أو انقل ملكيتها من العقد.");

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        vehicle.PlateNumber = form.PlateNumber;
        vehicle.SerialNumber = form.SerialNumber;
        vehicle.Make = form.Make;
        vehicle.Model = form.Model;
        vehicle.Year = form.Year;
        vehicle.Color = form.Color;
        vehicle.ChassisNumber = form.ChassisNumber;
        vehicle.Status = form.Status!.Value;
        vehicle.PurchasePrice = form.PurchasePrice;
        vehicle.RegistrationExpiryDate = form.RegistrationExpiryDate;
        vehicle.InspectionExpiryDate = form.InspectionExpiryDate;
        vehicle.InsuranceExpiryDate = form.InsuranceExpiryDate;
        vehicle.Notes = form.Notes;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsDuplicateChassis(ex))
        {
            ModelState.AddModelError(nameof(form.ChassisNumber), "رقم الهيكل مستخدم مسبقاً");
            return View(form);
        }
        await _auditService.LogAsync("تعديل", "Vehicle", vehicle.Id.ToString(), $"تعديل بيانات مركبة بلوحة {vehicle.PlateNumber}");
        await transaction.CommitAsync();

        TempData["Success"] = "تم حفظ التعديلات بنجاح";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vehicle = await _db.Vehicles.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vehicle is null)
        {
            return NotFound();
        }

        return View(vehicle);
    }

    private static bool IsDuplicateChassis(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 } sqlException &&
        sqlException.Message.Contains("IX_Vehicles_ChassisNumber", StringComparison.OrdinalIgnoreCase);

    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vehicle = await _db.Vehicles.FindAsync(id);
        if (vehicle is null)
        {
            return NotFound();
        }

        try
        {
            _db.Vehicles.Remove(vehicle);
            await _db.SaveChangesAsync();
            await _auditService.LogAsync("حذف", "Vehicle", id.ToString(), $"حذف مركبة بلوحة {vehicle.PlateNumber}");
            TempData["Success"] = "تم حذف المركبة بنجاح";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "تعذّر حذف المركبة لوجود عقود أو مخالفات مرتبطة بها.";
        }

        return RedirectToAction(nameof(Index));
    }
}
