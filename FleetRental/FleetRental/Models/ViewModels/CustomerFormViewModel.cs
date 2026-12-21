using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إضافة/تعديل عميل.</summary>
public class CustomerFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اسم العميل مطلوب")]
    [StringLength(100, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "اسم العميل")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهوية مطلوب")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "رقم الهوية أو الإقامة يجب أن يتكون من 10 أرقام")]
    [RegularExpression(@"^[1-4][0-9]{9}$", ErrorMessage = "رقم الهوية أو الإقامة يجب أن يبدأ برقم من 1 إلى 4 ويتكون من 10 أرقام")]
    [Display(Name = "رقم الهوية")]
    public string NationalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "رقم الهاتف مطلوب")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "رقم الجوال يجب أن يتكون من 10 أرقام")]
    [RegularExpression(@"^05[0-9]{8}$", ErrorMessage = "رقم الجوال يجب أن يتكون من 10 أرقام ويبدأ بـ 05")]
    [Display(Name = "رقم الهاتف")]
    public string Phone { get; set; } = string.Empty;

    [RegularExpression(@"^[0-9٠-٩۰-۹]{9,20}$", ErrorMessage = "رقم الهاتف الإضافي يجب أن يتكون من 9 أرقام على الأقل")]
    [StringLength(20, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "هاتف إضافي / ضامن")]
    public string? SecondaryPhone { get; set; }

    [StringLength(200, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "العنوان")]
    public string? Address { get; set; }

    [StringLength(500, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrEmpty(FullName) && !Regex.IsMatch(FullName, @"^[\p{L}\p{M} ]+$"))
        {
            yield return new ValidationResult("اسم العميل يقبل الحروف والمسافات فقط", new[] { nameof(FullName) });
        }
    }
}
