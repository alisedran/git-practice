using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>نوع الحركة على رصيد العقد.</summary>
public enum PaymentType
{
    [Display(Name = "دفعة")] Payment = 0,
    [Display(Name = "خصم تفاوضي")] NegotiatedDiscount = 1,
    [Display(Name = "دفعات سابقة مرحلة")] OpeningBalance = 2,
    [Display(Name = "تسوية عند الإغلاق")] ClosingWaiver = 3
}

/// <summary>طريقة السداد.</summary>
public enum PaymentMethod
{
    [Display(Name = "نقداً")] Cash = 0,
    [Display(Name = "تحويل بنكي")] BankTransfer = 1,
    [Display(Name = "شيك")] Cheque = 2,
    [Display(Name = "أخرى")] Other = 3
}

/// <summary>دفعة أو خصم تفاوضي يُخصم من رصيد العقد.</summary>
public class ContractPayment
{
    public int Id { get; set; }

    [Required(ErrorMessage = "العقد مطلوب")]
    [Display(Name = "العقد")]
    public int ContractId { get; set; }

    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ")]
    public decimal Amount { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ الدفعة")]
    public DateTime PaymentDate { get; set; } = DateTime.Today;

    [Display(Name = "النوع")]
    public PaymentType Type { get; set; } = PaymentType.Payment;

    [Display(Name = "طريقة الدفع")]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    [StringLength(100)]
    [Display(Name = "اسم المستلم")]
    public string? ReceivedBy { get; set; }

    [StringLength(500)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "تاريخ التسجيل")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Contract? Contract { get; set; }
}
