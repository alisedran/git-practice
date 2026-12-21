using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>العميل (المستأجر).</summary>
public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اسم العميل مطلوب")]
    [StringLength(100)]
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

    [Phone(ErrorMessage = "رقم الهاتف غير صحيح")]
    [StringLength(20)]
    [Display(Name = "هاتف إضافي / ضامن")]
    public string? SecondaryPhone { get; set; }

    [StringLength(200)]
    [Display(Name = "العنوان")]
    public string? Address { get; set; }

    [StringLength(500)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "تاريخ الإضافة")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
}
