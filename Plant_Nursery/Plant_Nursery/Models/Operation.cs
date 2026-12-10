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
    public string Description { get; set; } = string.Empty;

    [Display(Name = "مدفوع نقدا")]
    [Range(0, double.MaxValue, ErrorMessage = "المبلغ غير صحيح")]
    public decimal CashAmount { get; set; }

    [Display(Name = "مدفوع بالبطاقة أو البنك")]
    [Range(0, double.MaxValue, ErrorMessage = "المبلغ غير صحيح")]
    public decimal BankAmount { get; set; }

    [Display(Name = "آجل")]
    [Range(0, double.MaxValue, ErrorMessage = "المبلغ غير صحيح")]
    public decimal CreditAmount { get; set; }

    [Display(Name = "عملية سرية")]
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
