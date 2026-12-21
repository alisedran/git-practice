using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>حالة المركبة ضمن الأسطول.</summary>
public enum VehicleStatus
{
    [Display(Name = "متاحة")] Available = 0,
    [Display(Name = "مؤجرة")] Rented = 1,
    [Display(Name = "منقولة الملكية")] Transferred = 2,
    [Display(Name = "خارج الخدمة")] OutOfService = 3
}

/// <summary>بطاقة المركبة الشاملة.</summary>
public class Vehicle
{
    public int Id { get; set; }

    [Required(ErrorMessage = "رقم اللوحة مطلوب")]
    [StringLength(20, ErrorMessage = "رقم اللوحة يجب ألا يتجاوز {1} حرفاً")]
    [Display(Name = "رقم اللوحة")]
    public string PlateNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(9)]
    [Display(Name = "الرقم التسلسلي")]
    public string SerialNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "الشركة المصنّعة مطلوبة")]
    [StringLength(50)]
    [Display(Name = "الشركة المصنّعة")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "الموديل مطلوب")]
    [StringLength(50)]
    [Display(Name = "الموديل")]
    public string Model { get; set; } = string.Empty;

    [Range(1980, 2100, ErrorMessage = "سنة الصنع غير صحيحة")]
    [Display(Name = "سنة الصنع")]
    public int Year { get; set; }

    [StringLength(30)]
    [Display(Name = "اللون")]
    public string? Color { get; set; }

    [StringLength(17, MinimumLength = 17, ErrorMessage = "رقم الهيكل يجب أن يتكون من 17 خانة بالضبط")]
    [RegularExpression(@"^[A-HJ-NPR-Z0-9]{17}$", ErrorMessage = "رقم الهيكل غير صحيح (17 خانة من الحروف الإنجليزية والأرقام، ولا يقبل حروف I, O, Q)")]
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

    [StringLength(500)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "تاريخ الإضافة")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ContractVehicle> ContractVehicles { get; set; } = new List<ContractVehicle>();

    public ICollection<VehicleObligation> Obligations { get; set; } = new List<VehicleObligation>();
}
