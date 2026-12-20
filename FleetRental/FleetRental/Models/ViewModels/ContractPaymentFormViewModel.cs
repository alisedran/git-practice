using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models.ViewModels;

/// <summary>نموذج إضافة دفعة سداد أو خصم تفاوضي على عقد.</summary>
public class ContractPaymentFormViewModel
{
    [Required(ErrorMessage = "العقد مطلوب")]
    public int ContractId { get; set; }

    [Required(ErrorMessage = "المبلغ مطلوب")]
    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "المبلغ يجب أن يكون عدداً صحيحاً أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "التاريخ مطلوب")]
    [DataType(DataType.Date)]
    [Display(Name = "التاريخ")]
    public DateTime PaymentDate { get; set; } = DateTime.Today;

    [Display(Name = "طريقة الدفع")]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    [StringLength(500, ErrorMessage = "لا يجوز أن تتجاوز الملاحظات {1} حرفاً")]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }
}
