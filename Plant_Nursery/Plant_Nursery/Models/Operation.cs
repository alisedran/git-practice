using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Plant_Nursery.Models;

/// <summary>
/// يمثل الأنواع التشغيلية التي يدعمها برنامج المشتل، ويحدد سلوك التصفية والتقارير وطرق الدفع.
/// </summary>
public enum OperationType
{
    // سجل مشتريات السلع والخدمات من الموردين.
    Purchase,
    // سجل مبيعات للمشتري أو الزبون عبر وسائل التحصيل المختلفة.
    Sale,
    // سجل مصروف تشغيلي مثل الصيانة والرواتب والمصاريف.
    Expense,
    // سجل سحب مال من رأس المال، للمالك أو العامل.
    Withdrawal,
    // سجل تسديد للبنك أو للمورد دون آجال إضافية.
    Repayment,
    CustomerCollection,
    OwnerSupport
}

/// <summary>
/// السجل المالي الموحد للعمليات التشغيلية وطرق الدفع وبيانات التدقيق.
/// </summary>
public sealed class Operation
{
    /// <summary>المعرّف الرقمي للسجل، وينشأ تلقائيًا عند الحفظ.</summary>
    public int Id { get; set; }

    public int? DailyOperationSheetId { get; set; }

    public DailyOperationSheet? DailyOperationSheet { get; set; }

    public int FinancialPeriodId { get; set; }

    [ValidateNever]
    public FinancialPeriod FinancialPeriod { get; set; } = null!;

    /// <summary>نوع العملية التشغيلية ويحدد التصنيفات وطرق التحصيل المتاحة.</summary>
    [NotMapped]
    public OperationType Type
    {
        get => OperationTypeCodes.Parse(TypeCode);
        set => TypeCode = OperationTypeCodes.For(value);
    }

    [Column("Type")]
    public int LegacyTypeValue { get; set; }

    [Required]
    [MaxLength(32)]
    public string TypeCode { get; set; } = OperationTypeCodes.Sale;

    [ValidateNever]
    public OperationTypeDefinition OperationTypeDefinition { get; set; } = null!;

    // تاريخ القيد ويمنع إنشاء أو تعديل سجل بتاريخ مستقبلي.
    [Display(Name = "التاريخ")]
    [Required(ErrorMessage = "تاريخ العملية مطلوب")]
    /// <summary>تاريخ العملية ولا يسمح بتاريخ مستقبلي في واجهة التسجيل والتعديل.</summary>
    public DateTime OperationDate { get; set; } = DateTime.Today;

    // التصنيف الذي يحدد السلع أو المصاريف أو جهات السحب والتسديد.
    [Display(Name = "التصنيف")]
    [Required(ErrorMessage = "التصنيف مطلوب")]
    public string Category { get; set; } = string.Empty;

    public int? ProductCategoryId { get; set; }

    public Category? ProductCategory { get; set; }

    public int? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public int? WorkerId { get; set; }

    public Worker? Worker { get; set; }

    public int? ExpenseCategoryId { get; set; }

    public ExpenseCategory? ExpenseCategory { get; set; }

    public int? OperationCategoryId { get; set; }

    public OperationCategory? OperationCategory { get; set; }

    // بيان وصفي اختياري يشرح تفاصيل العملية.
    [Display(Name = "البيان")]
    [MaxLength(300)]
    public string? Description { get; set; }

    // المبلغ المحصل أو المدفوع نقدًا ولا يمكن أن يكون سالبًا.
    [Display(Name = "مدفوع نقدا")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ النقدي صفرًا أو أكبر")]
    public decimal CashAmount { get; set; }

    // المبلغ المحصل أو المدفوع عبر البطاقة أو البنك ولا يمكن أن يكون سالبًا.
    [Display(Name = "مدفوع بالبطاقة أو البنك")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ البنك صفرًا أو أكبر")]
    public decimal BankAmount { get; set; }

    [Display(Name = "بنك 2")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ بنك 2 صفرًا أو أكبر")]
    public decimal Bank2Amount { get; set; }

    // المبلغ المؤجل الذي يبقى مستحقًا ولا يظهر للسحب والتسديد.
    [Display(Name = "آجل")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ الآجل صفرًا أو أكبر")]
    public decimal CreditAmount { get; set; }

    // المبلغ المدفوع أو المحصل عبر تابي.
    [Display(Name = "تابي")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ تابي صفرًا أو أكبر")]
    public decimal TabbyAmount { get; set; }

    // المبلغ المدفوع أو المحصل عبر تمارا.
    [Display(Name = "تمارا")]
    [WholeAmount]
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ تمارا صفرًا أو أكبر")]
    public decimal TamaraAmount { get; set; }

    // الطرف المرتبط بالعملية مثل المورد أو العميل أو جهة السحب.
    [Display(Name = "الطرف")]
    [MaxLength(200)]
    public string? Party { get; set; }

    // حقول التدقيق تساعد على معرفة من سجل العملية وأي تعديل حدث عليها.
    // اسم المستخدم الذي أنشأ السجل ويستخدم لأغراض التدقيق.
    [MaxLength(256)]
    public string CreatedBy { get; set; } = string.Empty;

    // وقت الإنشاء UTC ويحافظ على تاريخ موحد مهما اختلف توقيت الجهاز.
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // اسم المستخدم الذي نفذ آخر تعديل وسيتغير عند كل تحديث.
    [MaxLength(256)]
    public string? UpdatedBy { get; set; }

    // وقت آخر تعديل بالصيغة UTC، ويظل فارغًا للسجلات غير المعدلة.
    public DateTime? UpdatedAt { get; set; }

    // الحذف المالي يستخدم حذفا منطقيا لتفادي فقد المعاملات التاريخية.
    public bool IsDeleted { get; set; }
}
