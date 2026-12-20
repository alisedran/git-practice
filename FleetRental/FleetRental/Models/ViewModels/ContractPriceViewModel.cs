using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج تعديل القيمة الإجمالية للعقد (للمالك فقط).</summary>
public class ContractPriceViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "القيمة الإجمالية مطلوبة")]
    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "القيمة الإجمالية يجب أن تكون أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "القيمة الإجمالية الجديدة")]
    public decimal AgreedPrice { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string PlateNumber { get; set; } = string.Empty;

    public decimal CurrentAgreedPrice { get; set; }

    public decimal DownPayment { get; set; }

    /// <summary>المسدد + الخصومات؛ لا يجوز أن تقل القيمة الجديدة عن هذا الحد مع الدفعة المقدمة.</summary>
    public decimal SettledAmount { get; set; }
}
