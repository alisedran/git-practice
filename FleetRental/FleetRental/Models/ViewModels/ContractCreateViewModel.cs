using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إنشاء عقد جديد.</summary>
public class ContractCreateViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "اختيار العميل مطلوب")]
    [Display(Name = "العميل")]
    public int? CustomerId { get; set; }

    public List<ContractVehicleFormViewModel> Items { get; set; } = new();

    [Display(Name = "عقد سارٍ سابق")]
    public bool IsHistorical { get; set; }

    [Required(ErrorMessage = "مجموع الدفعات السابقة مطلوب")]
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "مجموع الدفعات السابقة غير صحيح")]
    [WholeAmount]
    [Display(Name = "مجموع الدفعات السابقة شامل المقدم")]
    public decimal PreviousPayments { get; set; }

    [BindNever, ValidateNever]
    public decimal SettledAmount { get; set; }

    [Required(ErrorMessage = "عدد الأشهر مطلوب")]
    [Range(1, 600, ErrorMessage = "عدد الأشهر يجب أن يكون بين 1 و600")]
    [Display(Name = "عدد الأشهر")]
    public int DurationMonths { get; set; } = 12;

    [Required(ErrorMessage = "تاريخ بدء العقد مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "تاريخ بدء العقد")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [StringLength(1000, ErrorMessage = "لا يجوز أن تتجاوز الملاحظات {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> Vehicles { get; set; } = new();

    [BindNever, ValidateNever]
    public List<SelectListItem> Customers { get; set; } = new();
}

public class ContractVehicleFormViewModel
{
    [BindNever, ValidateNever]
    public bool IsClosed { get; set; }

    [Required(ErrorMessage = "اختيار المركبة مطلوب")]
    public int? VehicleId { get; set; }

    [Required(ErrorMessage = "قيمة المركبة مطلوبة")]
    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "سعر المركبة غير صحيح")]
    [WholeAmount]
    [Display(Name = "قيمة المركبة")]
    public decimal? AgreedPrice { get; set; }

    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "المقدم غير صحيح")]
    [WholeAmount]
    [Display(Name = "المقدم")]
    public decimal? DownPayment { get; set; }
}
