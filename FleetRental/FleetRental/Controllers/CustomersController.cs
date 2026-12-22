using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

public class CustomersController : Controller
{
    private readonly FleetRentalDbContext _db;
    private readonly IAuditService _auditService;

    public CustomersController(FleetRentalDbContext db, IAuditService auditService)
    {
        _db = db;
        _auditService = auditService;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.Customers.AsNoTracking();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(c => c.FullName.Contains(search) || c.NationalId.Contains(search) ||
                c.Phone.Contains(search) || (c.SecondaryPhone != null && c.SecondaryPhone.Contains(search)) ||
                (c.Address != null && c.Address.Contains(search)));
        }

        var customers = await query
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(customers);
    }

    public async Task<IActionResult> Details(int id)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        var contracts = _db.Contracts.AsNoTracking().Where(c => c.CustomerId == id);
        var items = await contracts.OrderByDescending(c => c.CreatedAt)
            .Select(c => new ContractListItemViewModel
            {
                Id = c.Id,
                PlateNumbers = c.Vehicles.Select(v => v.Vehicle!.PlateNumber).ToList(),
                AgreedPrice = c.AgreedPrice,
                StartDate = c.StartDate,
                Status = c.Status,
                Remaining = c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount)
            }).ToListAsync();

        var model = new CustomerDetailsViewModel
        {
            Customer = customer,
            Contracts = items
        };
        if (User.HasPermission(AppPermissions.CanViewFinancialSummaries))
        {
            var price = await contracts.SumAsync(c => (decimal?)c.AgreedPrice) ?? 0;
            var downPayments = await contracts.SumAsync(c => (decimal?)c.DownPayment) ?? 0;
            var paymentTotals = await _db.ContractPayments.AsNoTracking()
                .Where(p => p.Contract!.CustomerId == id)
                .GroupBy(p => p.Type)
                .Select(g => new { Type = g.Key, Total = g.Sum(p => p.Amount) })
                .ToListAsync();
            var paid = paymentTotals.Where(p => p.Type is PaymentType.Payment or PaymentType.OpeningBalance).Sum(p => p.Total);
            var discounts = paymentTotals.Where(p => p.Type is PaymentType.NegotiatedDiscount or PaymentType.ClosingWaiver).Sum(p => p.Total);
            model.TotalAgreedPrice = price;
            model.TotalPaid = downPayments + paid;
            model.TotalRemaining = price - downPayments - paid - discounts;
        }
        return View(model);
    }

    public IActionResult Create()
    {
        return View(new CustomerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        if (await _db.Customers.AnyAsync(c => c.NationalId == model.NationalId))
        {
            ModelState.AddModelError(nameof(model.NationalId), "رقم الهوية مسجّل مسبقاً");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var customer = new Customer
        {
            FullName = model.FullName,
            NationalId = model.NationalId,
            Phone = model.Phone,
            SecondaryPhone = model.SecondaryPhone,
            Address = model.Address,
            Notes = model.Notes
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();
        await _auditService.LogAsync("إضافة", "Customer", customer.Id.ToString(), $"إضافة عميل: {customer.FullName}");

        TempData["Success"] = "تمت إضافة العميل بنجاح";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        var model = new CustomerFormViewModel
        {
            Id = customer.Id,
            FullName = customer.FullName,
            NationalId = customer.NationalId,
            Phone = customer.Phone,
            SecondaryPhone = customer.SecondaryPhone,
            Address = customer.Address,
            Notes = customer.Notes
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CustomerFormViewModel model)
    {
        if (id != model.Id)
        {
            return NotFound();
        }

        var customer = await _db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        if (await _db.Customers.AnyAsync(c => c.NationalId == model.NationalId && c.Id != id))
        {
            ModelState.AddModelError(nameof(model.NationalId), "رقم الهوية مسجّل مسبقاً");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        customer.FullName = model.FullName;
        customer.NationalId = model.NationalId;
        customer.Phone = model.Phone;
        customer.SecondaryPhone = model.SecondaryPhone;
        customer.Address = model.Address;
        customer.Notes = model.Notes;

        await _db.SaveChangesAsync();
        await _auditService.LogAsync("تعديل", "Customer", customer.Id.ToString(), $"تعديل بيانات عميل: {customer.FullName}");

        TempData["Success"] = "تم حفظ التعديلات بنجاح";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
        {
            return NotFound();
        }

        return View(customer);
    }

    [HttpPost]
    [ActionName(nameof(Delete))]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null)
        {
            return NotFound();
        }

        try
        {
            _db.Customers.Remove(customer);
            await _db.SaveChangesAsync();
            await _auditService.LogAsync("حذف", "Customer", id.ToString(), $"حذف عميل: {customer.FullName}");
            TempData["Success"] = "تم حذف العميل بنجاح";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "تعذّر حذف العميل لوجود عقود مرتبطة به.";
        }

        return RedirectToAction(nameof(Index));
    }
}
