using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إضافة/تعديل مركبة.</summary>
public class VehicleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "رقم اللوحة مطلوب")]
    [StringLength(20, ErrorMessage = "رقم اللوحة يجب ألا يتجاوز {1} حرفاً")]
    [Display(Name = "رقم اللوحة")]
    public string PlateNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "الشركة المصنّعة مطلوبة")]
    [StringLength(50, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "الشركة المصنّعة")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "الموديل مطلوب")]
    [StringLength(50, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "الموديل")]
    public string Model { get; set; } = string.Empty;

    [Required(ErrorMessage = "سنة الصنع مطلوبة")]
    [Range(1980, 2100, ErrorMessage = "سنة الصنع غير صحيحة")]
    [Display(Name = "سنة الصنع")]
    public int Year { get; set; } = DateTime.Today.Year;

    [StringLength(30, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "اللون")]
    public string? Color { get; set; }

    [StringLength(30, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "رقم الهيكل يقبل الحروف والأرقام الإنجليزية فقط")]
    [Display(Name = "رقم الهيكل")]
    public string? ChassisNumber { get; set; }

    [Display(Name = "الحالة")]
    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    [Range(0, 999999999, ErrorMessage = "سعر الشراء غير صحيح")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "سعر الشراء")]
    public decimal? PurchasePrice { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "انتهاء الاستمارة")]
    public DateTime? RegistrationExpiryDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "انتهاء الفحص الدوري")]
    public DateTime? InspectionExpiryDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "انتهاء التأمين")]
    public DateTime? InsuranceExpiryDate { get; set; }

    [StringLength(500, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }
}
