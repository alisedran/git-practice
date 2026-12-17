using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class MonthlyExpenseDefault
{
    public int Id { get; set; }

    [Required]
    public int ExpenseCategoryId { get; set; }

    public ExpenseCategory ExpenseCategory { get; set; } = null!;

    [Display(Name = "الشهر")]
    [Range(1, 12, ErrorMessage = "اختر شهرًا من 1 إلى 12")]
    public int MonthNumber { get; set; }

    [Display(Name = "القيمة الافتراضية")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن تكون القيمة صفرًا أو أكبر")]
    public decimal Amount { get; set; }
}
