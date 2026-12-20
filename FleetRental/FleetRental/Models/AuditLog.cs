using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>سجل تدقيق للعمليات (إضافة/تعديل/حذف)؛ غير قابل للحذف من الواجهة.</summary>
public class AuditLog
{
    public long Id { get; set; }

    [Display(Name = "التاريخ والوقت")]
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    [StringLength(450)]
    [Display(Name = "معرّف المستخدم")]
    public string? UserId { get; set; }

    [StringLength(256)]
    [Display(Name = "المستخدم")]
    public string? UserName { get; set; }

    [Required]
    [StringLength(20)]
    [Display(Name = "العملية")]
    public string Action { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [Display(Name = "الكيان")]
    public string EntityName { get; set; } = string.Empty;

    [StringLength(100)]
    [Display(Name = "معرّف السجل")]
    public string? EntityId { get; set; }

    [Display(Name = "التفاصيل")]
    public string? Details { get; set; }
}
