using System.Security.Claims;
using FleetRental.Data;
using FleetRental.Models;

namespace FleetRental.Services;

public class AuditService : IAuditService
{
    private readonly FleetRentalDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditService(FleetRentalDbContext db, IHttpContextAccessor httpContextAccessor)
    {
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string action, string entityName, string? entityId, string? details = null)
    {
        var user = _httpContextAccessor.HttpContext?.User;

        var log = new AuditLog
        {
            Timestamp = DateTime.UtcNow,
            UserId = user?.FindFirstValue(ClaimTypes.NameIdentifier),
            UserName = user?.Identity?.IsAuthenticated == true ? user.Identity.Name : null,
            Action = action,
            EntityName = entityName,
            EntityId = entityId,
            Details = details
        };

        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync();
    }
}
