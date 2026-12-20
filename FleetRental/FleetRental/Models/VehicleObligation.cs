using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>نوع الالتزام على المركبة.</summary>
public enum ObligationType
{
    [Display(Name = "مخالفة مرورية")] TrafficViolation = 0,
    [Display(Name = "رسوم حكومية")] Fee = 1,
    [Display(Name = "تجديد استمارة")] RegistrationRenewal = 3,
    [Display(Name = "تجديد تأمين")] InsuranceRenewal = 4,
    [Display(Name = "فحص دوري")] InspectionRenewal = 5
}

/// <summary>دورة حياة المخالفة أو الرسم.</summary>
public enum ObligationStatus
{
    [Display(Name = "في انتظار السداد")] PendingCustomer = 0,
    [Display(Name = "سددها المالك")] PaidByOwner = 1,
    [Display(Name = "مسددة")] Settled = 2
}

/// <summary>مخالفة أو رسم على المركبة، مستقل تماماً عن أقساط العقد.</summary>
public class VehicleObligation
{
    public int Id { get; set; }

    [Required(ErrorMessage = "المركبة مطلوبة")]
    [Display(Name = "المركبة")]
    public int VehicleId { get; set; }

    [Display(Name = "العقد")]
    public int? ContractId { get; set; }

    [Display(Name = "النوع")]
    public ObligationType Type { get; set; } = ObligationType.TrafficViolation;

    [Required(ErrorMessage = "الوصف مطلوب")]
    [StringLength(200)]
    [Display(Name = "الوصف")]
    public string Description { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ")]
    public decimal Amount { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ المخالفة")]
    public DateTime ObligationDate { get; set; } = DateTime.Today;

    [Display(Name = "الحالة")]
    public ObligationStatus Status { get; set; } = ObligationStatus.PendingCustomer;

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ سداد المالك")]
    public DateTime? PaidByOwnerDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ التسوية")]
    public DateTime? SettledDate { get; set; }

    [StringLength(500)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "تاريخ التسجيل")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Vehicle? Vehicle { get; set; }

    public Contract? Contract { get; set; }
}
