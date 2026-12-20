using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialPeriod
{
    public int Id { get; set; }

    [Required]
    public int FinancialYearId { get; set; }

    public FinancialYear FinancialYear { get; set; } = null!;

    [Range(1, 12)]
    public int PeriodNumber { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public bool IsOpen { get; set; }

    [MaxLength(256)]
    public string? OpenedBy { get; set; }

    public DateTime? OpenedAt { get; set; }

    [MaxLength(256)]
    public string? ClosedBy { get; set; }

    public DateTime? ClosedAt { get; set; }

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();

    public ICollection<FinancialPeriodExpense> Expenses { get; set; } = new List<FinancialPeriodExpense>();

    public ICollection<FinancialPeriodSupplierBalance> SupplierBalances { get; set; } = new List<FinancialPeriodSupplierBalance>();

    public ICollection<FinancialPeriodCustomerBalance> CustomerBalances { get; set; } = new List<FinancialPeriodCustomerBalance>();
}
