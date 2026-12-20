using FleetRental.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

/// <summary>عرض سجل التدقيق؛ متاح للمالك فقط، وغير قابل للحذف أو التعديل.</summary>
[Authorize(Roles = "Owner")]
public class AuditLogsController : Controller
{
    private readonly FleetRentalDbContext _db;

    public AuditLogsController(FleetRentalDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var logs = await _db.AuditLogs
            .AsNoTracking()
            .OrderByDescending(l => l.Timestamp)
            .Take(200)
            .ToListAsync();

        return View(logs);
    }
}
