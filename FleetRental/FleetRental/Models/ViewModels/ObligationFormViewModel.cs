using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إضافة مخالفة أو رسوم على مركبة/عقد.</summary>
public class ObligationFormViewModel
{
    /// <summary>عند تعبئته (قادماً من صفحة العقد) تُثبَّت المركبة والعقد.</summary>
    public int? ContractId { get; set; }

    public bool IsGovernmentFees { get; set; }

    [Required(ErrorMessage = "اختيار المركبة مطلوب")]
    [Display(Name = "المركبة")]
    public int? VehicleId { get; set; }

    [Display(Name = "النوع")]
    public ObligationType Type { get; set; } = ObligationType.TrafficViolation;

    [Required(ErrorMessage = "الوصف مطلوب")]
    [StringLength(200, ErrorMessage = "لا يجوز أن يتجاوز الوصف {1} حرفاً")]
    [Display(Name = "الوصف")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "المبلغ مطلوب")]
    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "المبلغ يجب أن يكون عدداً صحيحاً أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ")]
    public decimal? Amount { get; set; }

    [Required(ErrorMessage = "التاريخ مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "التاريخ")]
    public DateTime ObligationDate { get; set; } = DateTime.Today;

    [Display(Name = "الحالة")]
    public ObligationStatus Status { get; set; } = ObligationStatus.PendingCustomer;

    [StringLength(500, ErrorMessage = "لا يجوز أن تتجاوز الملاحظات {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [BindNever, ValidateNever]
    public string? ContextTitle { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> Vehicles { get; set; } = new();
}
