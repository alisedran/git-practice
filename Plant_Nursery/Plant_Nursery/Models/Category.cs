using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

/// <summary>
/// التصنيف الرئيسي الثابت الذي ترتبط به تفاصيل المنتجات والعمليات ذات الصلة.
/// </summary>
public sealed class Category
{
    public int Id { get; set; }

    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "اسم التصنيف مطلوب")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = new List<Product>();

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
