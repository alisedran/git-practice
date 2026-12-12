using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Plant_Nursery.Models;

/// <summary>
/// يمثل تفاصيل سلعة أو خدمة ويربطها بتصنيفها الرئيسي.
/// </summary>
public sealed class Product
{
    // المعرّف الرقمي للسلعة أو الخدمة وينشأ تلقائيًا من قاعدة البيانات.
    public int Id { get; set; }

    // الاسم الظاهر للمنتج ويستخدم في شاشة المنتجات والخدمات ويحظر التكرار.
    [Display(Name = "الاسم")]
    [Required(ErrorMessage = "اسم المنتج مطلوب")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "التصنيف")]
    [Range(1, int.MaxValue, ErrorMessage = "اختر تصنيفًا صحيحًا")]
    public int CategoryId { get; set; }

    public Category? Category { get; set; }

    // يحتفظ باسم التصنيف السابق في عمود قاعدة البيانات القديم لحماية التوافق مع البيانات الموجودة.
    [Column("Category")]
    [MaxLength(100)]
    public string? LegacyCategory { get; set; }

    // سعر البيع المرجعي والافتراضي ويحتمل أن يكون صفرًا للمنتجات غير المسعرة.
    [Display(Name = "سعر البيع")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون سعر البيع صفرًا أو أكبر")]
    public decimal Price { get; set; }

    // يحدد هل السجل خدمة تقدم كمنتج أم سلعة مادية.
    [Display(Name = "خدمة")]
    public bool IsService { get; set; }
}
