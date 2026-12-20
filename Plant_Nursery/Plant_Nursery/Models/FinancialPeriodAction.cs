using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialPeriodAction
{
    public int Id { get; set; }

    [Required]
    public int FinancialPeriodId { get; set; }

    public FinancialPeriod FinancialPeriod { get; set; } = null!;

    [Required]
    [MaxLength(32)]
    public string Action { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string UserName { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    [MaxLength(300)]
    public string? Reason { get; set; }
}
