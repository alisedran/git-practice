using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialYear
{
    public int Id { get; set; }

    [Range(2000, 9999)]
    public int Year { get; set; }

    public bool IsOpen { get; set; }

    [MaxLength(256)]
    public string? OpenedBy { get; set; }

    public DateTime? OpenedAt { get; set; }

    [MaxLength(256)]
    public string? ClosedBy { get; set; }

    public DateTime? ClosedAt { get; set; }

    public ICollection<FinancialPeriod> Periods { get; set; } = new List<FinancialPeriod>();
}
