using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>حالة العقد.</summary>
public enum ContractStatus
{
    [Display(Name = "ساري")] Active = 0,
    /// <summary>سجلات قديمة أُغلقت بنقل الملكية قبل إضافة الحالة الجديدة؛ تُحفظ للتوافق.</summary>
    [Display(Name = "مكتمل (نُقلت الملكية)")] Completed = 1,
    [Display(Name = "ملغي (مسترجع)")] Cancelled = 2,
    [Display(Name = "منتهي بنقل الملكية")] CompletedOwnership = 3
}

/// <summary>عقد تأجير منتهٍ بالتمليك العرفي (كشف حساب مفتوح).</summary>
public class Contract
{
    public int Id { get; set; }

    [Required(ErrorMessage = "العميل مطلوب")]
    [Display(Name = "العميل")]
    public int CustomerId { get; set; }

    [Range(typeof(decimal), "1", "999999999", ErrorMessage = "السعر المتفق عليه يجب أن يكون أكبر من صفر")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "السعر المتفق عليه")]
    public decimal AgreedPrice { get; set; }

    [Range(typeof(decimal), "0", "999999999", ErrorMessage = "الدفعة المقدمة غير صحيحة")]
    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "الدفعة المقدمة")]
    public decimal DownPayment { get; set; }

    [Range(1, 600, ErrorMessage = "عدد الأشهر يجب أن يكون بين 1 و600")]
    [Display(Name = "عدد الأشهر")]
    public int DurationMonths { get; set; } = 12;

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ بدء العقد")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Display(Name = "حالة العقد")]
    public ContractStatus Status { get; set; } = ContractStatus.Active;

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ نقل الملكية")]
    public DateTime? OwnershipTransferDate { get; set; }

    [StringLength(100)]
    [Display(Name = "اعتمد نقل الملكية")]
    public string? OwnershipApprovedBy { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "تاريخ الإغلاق / الاسترجاع")]
    public DateTime? ClosingDate { get; set; }

    [Display(Name = "قراءة العداد عند الاسترجاع")]
    public int? ReturnMeterReading { get; set; }

    [StringLength(500)]
    [Display(Name = "سبب الإلغاء / ملاحظات نقل الملكية")]
    public string? ClosingNotes { get; set; }

    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ المتبقي المعلّق عند الإغلاق")]
    public decimal? ClosingPendingAmount { get; set; }

    [WholeAmount]
    [DisplayFormat(DataFormatString = "{0:N0}")]
    [Display(Name = "المبلغ المصفّى / المُعفى عنه عند الإغلاق")]
    public decimal ClosingWaivedAmount { get; set; }

    [StringLength(1000)]
    [Display(Name = "ملاحظات")]
    public string? Notes { get; set; }

    [Display(Name = "تاريخ الإضافة")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer? Customer { get; set; }

    public ICollection<ContractVehicle> Vehicles { get; set; } = new List<ContractVehicle>();

    public ICollection<ContractPayment> Payments { get; set; } = new List<ContractPayment>();

    public ICollection<VehicleObligation> Obligations { get; set; } = new List<VehicleObligation>();

    /// <summary>الرصيد الابتدائي للعقد قبل أي دفعات أو خصومات.</summary>
    public decimal InitialBalance => AgreedPrice - DownPayment;
}
