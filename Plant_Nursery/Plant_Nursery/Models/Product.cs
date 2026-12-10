using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

/// <summary>
/// يمثل سلعة أو خدمة متاحة في المشتل، ويستخدم في تصنيفات عمليات الشراء والبيع.
/// </summary>
public sealed class Product
{
    // المعرّف الرقمي للسلعة أو الخدمة وينشأ تلقائيًا من قاعدة البيانات.
    public int Id { get; set; }

    // الاسم الظاهر للمنتج ويستخدم في التصنيفات وقائمة العمليات ويحظر التكرار.
    [Display(Name = "الاسم")]
    [Required(ErrorMessage = "اسم المنتج مطلوب")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    // التصنيف المنظم الذي يختاره المستخدم من فئات المشتل.
    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "تصنيف المنتج مطلوب")]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    // سعر البيع المرجعي والافتراضي ويحتمل أن يكون صفرًا للمنتجات غير المسعرة.
    [Display(Name = "سعر البيع")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون سعر البيع صفرًا أو أكبر")]
    public decimal Price { get; set; }

    // يحدد هل السجل خدمة تقدم كمنتج أم سلعة مادية.
    [Display(Name = "خدمة")]
    public bool IsService { get; set; }
}
