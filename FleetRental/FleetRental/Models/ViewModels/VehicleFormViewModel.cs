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

    [Required(ErrorMessage = "الرقم التسلسلي مطلوب")]
    [RegularExpression(@"^[0-9]{1,9}$", ErrorMessage = "الرقم التسلسلي يجب أن يتكون من رقم إلى 9 أرقام")]
    [Display(Name = "الرقم التسلسلي")]
    public string SerialNumber { get; set; } = string.Empty;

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
    public int Year { get; set; }

    [Required(ErrorMessage = "اللون مطلوب")]
    [StringLength(30, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "اللون")]
    public string? Color { get; set; }

    [Required(ErrorMessage = "رقم الهيكل مطلوب")]
    [StringLength(17, MinimumLength = 17, ErrorMessage = "رقم الهيكل يجب أن يتكون من 17 خانة بالضبط")]
    [RegularExpression(@"^[A-HJ-NPR-Z0-9]{17}$", ErrorMessage = "رقم الهيكل غير صحيح (17 خانة من الحروف الإنجليزية والأرقام، ولا يقبل حروف I, O, Q)")]
    [Display(Name = "رقم الهيكل")]
    public string? ChassisNumber { get; set; }

    [Required(ErrorMessage = "حالة المركبة مطلوبة")]
    [EnumDataType(typeof(VehicleStatus), ErrorMessage = "حالة المركبة غير صحيحة")]
    [Display(Name = "الحالة")]
    public VehicleStatus? Status { get; set; }

    [Required(ErrorMessage = "سعر الشراء مطلوب")]
    [Range(0, 999999999, ErrorMessage = "سعر الشراء غير صحيح")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "سعر الشراء")]
    public decimal? PurchasePrice { get; set; }

    [Required(ErrorMessage = "تاريخ انتهاء الاستمارة مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "انتهاء الاستمارة")]
    public DateTime? RegistrationExpiryDate { get; set; }

    [Required(ErrorMessage = "تاريخ انتهاء الفحص الدوري مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "انتهاء الفحص الدوري")]
    public DateTime? InspectionExpiryDate { get; set; }

    [Required(ErrorMessage = "تاريخ انتهاء التأمين مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "انتهاء التأمين")]
    public DateTime? InsuranceExpiryDate { get; set; }

    [Required(ErrorMessage = "الملاحظات مطلوبة")]
    [StringLength(500, ErrorMessage = "لا يجوز أن يتجاوز {0} {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }
}
