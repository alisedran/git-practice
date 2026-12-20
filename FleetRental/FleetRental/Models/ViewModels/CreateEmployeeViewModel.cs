using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إنشاء حساب موظف جديد من قبل المالك.</summary>
public class CreateEmployeeViewModel
{
    [Required(ErrorMessage = "اسم المستخدم مطلوب")]
    [StringLength(100, ErrorMessage = "لا يجوز أن يتجاوز اسم المستخدم {1} حرفاً")]
    [Display(Name = "اسم المستخدم")]
    public string UserName { get; set; } = string.Empty;

    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "يجب أن تتكون كلمة المرور من {2} إلى {1} حرفاً")]
    [DataType(DataType.Password)]
    [Display(Name = "كلمة المرور")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين")]
    [Display(Name = "تأكيد كلمة المرور")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
