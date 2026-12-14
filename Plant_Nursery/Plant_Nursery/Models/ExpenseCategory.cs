using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class ExpenseCategory
{
    public int Id { get; set; }

    [Display(Name = "تصنيف المصروف")]
    [Required(ErrorMessage = "اسم تصنيف المصروف مطلوب")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();

    public ICollection<MonthlyExpenseDefault> MonthlyDefaults { get; set; } = new List<MonthlyExpenseDefault>();
}
