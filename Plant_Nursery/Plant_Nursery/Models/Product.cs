using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

// يمثل هذا النموذج السلع والخدمات، مع إمكانية بيع الخدمة كمنتج.
public sealed class Product
{
    public int Id { get; set; }

    [Display(Name = "الاسم")]
    [Required(ErrorMessage = "اسم المنتج مطلوب")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "تصنيف المنتج مطلوب")]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    [Display(Name = "سعر البيع")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون سعر البيع صفرًا أو أكبر")]
    public decimal Price { get; set; }

    [Display(Name = "خدمة")]
    public bool IsService { get; set; }
}
