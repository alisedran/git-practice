using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

// أنواع العمليات التشغيلية المطلوبة في محل المشتل.
public enum OperationType
{
    Purchase,
    Sale,
    Expense,
    Withdrawal,
    Repayment
}

// سجل مالي موحد يحتوي النقد والبنك والأجل في نموذج واحد.
public sealed class Operation
{
    public int Id { get; set; }

    [Display(Name = "النوع")]
    [Required(ErrorMessage = "نوع العملية مطلوب")]
    public OperationType Type { get; set; }

    [Display(Name = "التاريخ")]
    [Required(ErrorMessage = "تاريخ العملية مطلوب")]
    public DateTime OperationDate { get; set; } = DateTime.Today;

    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "التصنيف مطلوب")]
    public string Category { get; set; } = string.Empty;

    [Display(Name = "البيان")]
    [MaxLength(300)]
    public string? Description { get; set; }

    [Display(Name = "مدفوع نقدا")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ النقدي صفرًا أو أكبر")]
    public decimal CashAmount { get; set; }

    [Display(Name = "مدفوع بالبطاقة أو البنك")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ البنك صفرًا أو أكبر")]
    public decimal BankAmount { get; set; }

    [Display(Name = "آجل")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ الآجل صفرًا أو أكبر")]
    public decimal CreditAmount { get; set; }

    [Display(Name = "تابي")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ تابي صفرًا أو أكبر")]
    public decimal TabbyAmount { get; set; }

    [Display(Name = "تمارا")]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ تمارا صفرًا أو أكبر")]
    public decimal TamaraAmount { get; set; }

    [Display(Name = "عملية خاصة")]
    public bool IsConfidential { get; set; }

    [Display(Name = "الطرف")]
    [MaxLength(200)]
    public string? Party { get; set; }

    // حقول التدقيق تساعد على معرفة من سجل العملية وأي تعديل حدث عليها.
    [MaxLength(256)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(256)]
    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // الحذف المالي يستخدم حذفا منطقيا لتفادي فقد المعاملات التاريخية.
    public bool IsDeleted { get; set; }
}
