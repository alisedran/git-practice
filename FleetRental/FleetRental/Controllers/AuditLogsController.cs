using FleetRental.Data;
using FleetRental.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

/// <summary>عرض سجل التدقيق للمستخدم المخوّل؛ السجل غير قابل للحذف أو التعديل.</summary>
[Authorize(Policy = AppPermissions.CanViewAuditLogs)]
public class AuditLogsController : Controller
{
    private readonly FleetRentalDbContext _db;

    public AuditLogsController(FleetRentalDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var query = _db.AuditLogs.AsNoTracking();
        search = search?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(l => (l.UserName != null && l.UserName.Contains(search)) ||
                l.Action.Contains(search) || l.EntityName.Contains(search) ||
                (l.EntityId != null && l.EntityId.Contains(search)) ||
                (l.Details != null && l.Details.Contains(search)));
        }

        var ordered = query.OrderByDescending(l => l.Timestamp);
        var logs = await (string.IsNullOrEmpty(search) ? ordered.Take(200) : ordered).ToListAsync();

        return View(logs);
    }
}
