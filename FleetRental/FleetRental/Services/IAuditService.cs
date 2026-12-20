using FleetRental.Models;

namespace FleetRental.Services;

/// <summary>خدمة تسجيل عمليات الإضافة والتعديل والحذف في سجل التدقيق (<see cref="AuditLog"/>).</summary>
public interface IAuditService
{
    /// <summary>يسجّل عملية جديدة في سجل التدقيق باستخدام المستخدم الحالي من سياق الطلب.</summary>
    Task LogAsync(string action, string entityName, string? entityId, string? details = null);
}
