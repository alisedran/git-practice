using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إغلاق العقد: إلغاء واسترجاع المركبة، أو إنهاء ونقل الملكية. لا توجد قيود مالية تمنع الإغلاق.</summary>
public class ContractCloseViewModel
{
    public int Id { get; set; }

    public int? ContractVehicleId { get; set; }

    public List<ContractCloseVehicleViewModel> Vehicles { get; set; } = new();

    [ValidateNever]
    public string CustomerName { get; set; } = string.Empty;

    [ValidateNever]
    public string PlateNumber { get; set; } = string.Empty;

    [ValidateNever]
    public string VehicleName { get; set; } = string.Empty;

    /// <summary>إجمالي المتبقي على العميل قبل الإغلاق.</summary>
    public decimal RemainingAmount { get; set; }

    public bool IsActive { get; set; }

    /// <summary>التصفير/الإعفاء متاح للمالك فقط.</summary>
    public bool CanWaive { get; set; }

    [Required(ErrorMessage = "تاريخ الإغلاق مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "تاريخ الإغلاق")]
    public DateTime ClosingDate { get; set; } = DateTime.Today;

    [Range(0, 99999999, ErrorMessage = "قراءة العداد غير صحيحة")]
    [Display(Name = "قراءة العداد عند الاسترجاع")]
    public int? ReturnMeterReading { get; set; }

    [StringLength(500, ErrorMessage = "لا يجوز أن تتجاوز الملاحظات {1} حرفاً")]
    [Display(Name = "السبب / الملاحظات")]
    public string? Reason { get; set; }

    [Required(ErrorMessage = "مبلغ التصفير مطلوب")]
    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "مبلغ التصفير غير صحيح")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "مبلغ التصفير / الإعفاء")]
    public decimal WaiveAmount { get; set; }
}

public class ContractCloseVehicleViewModel
{
    public int Id { get; set; }
    [ValidateNever]
    public string PlateNumber { get; set; } = string.Empty;

    [Range(0, 99999999, ErrorMessage = "قراءة العداد غير صحيحة")]
    [Display(Name = "قراءة العداد عند الاسترجاع")]
    public int? ReturnMeterReading { get; set; }
}
