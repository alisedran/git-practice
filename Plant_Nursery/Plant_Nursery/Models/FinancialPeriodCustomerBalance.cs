using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialPeriodCustomerBalance
{
    public int Id { get; set; }

    [Required]
    public int FinancialPeriodId { get; set; }

    public FinancialPeriod FinancialPeriod { get; set; } = null!;

    [Required]
    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal OpeningBalance { get; set; }
}
