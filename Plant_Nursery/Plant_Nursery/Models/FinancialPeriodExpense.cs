using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialPeriodExpense
{
    public int Id { get; set; }

    [Required]
    public int FinancialPeriodId { get; set; }

    public FinancialPeriod FinancialPeriod { get; set; } = null!;

    [Required]
    public int ExpenseCategoryId { get; set; }

    public ExpenseCategory ExpenseCategory { get; set; } = null!;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal DefaultAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal CarriedAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal ExpectedAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal UnpaidClosingAmount { get; set; }

    public bool IsReviewed { get; set; }

}
