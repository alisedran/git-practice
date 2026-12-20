using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إضافة/تعديل عميل.</summary>
public class CustomerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اسم العميل مطلوب")]
    [StringLength(100, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "اسم العميل")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهوية مطلوب")]
    [StringLength(30, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [RegularExpression(@"^[0-9٠-٩۰-۹]+$", ErrorMessage = "رقم الهوية يقبل الأرقام فقط")]
    [Display(Name = "رقم الهوية")]
    public string NationalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
    [StringLength(20, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "رقم الهاتف")]
    public string Phone { get; set; } = string.Empty;

    [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
    [StringLength(20, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "هاتف إضافي / ضامن")]
    public string? SecondaryPhone { get; set; }

    [StringLength(200, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "العنوان")]
    public string? Address { get; set; }

    [StringLength(500, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }
}
