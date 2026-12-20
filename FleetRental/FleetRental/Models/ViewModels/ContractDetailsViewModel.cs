namespace FleetRental.Models.ViewModels;

/// <summary>صف في قائمة العقود.</summary>
public class ContractListItemViewModel
{
    public int Id { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public List<string> PlateNumbers { get; set; } = new();

    public decimal AgreedPrice { get; set; }

    public decimal Remaining { get; set; }

    public DateTime StartDate { get; set; }

    public ContractStatus Status { get; set; }
}

/// <summary>بيانات صفحة تفاصيل العقد وكشف الحساب؛ المساران (تملك المركبة / المخالفات والرسوم) منفصلان تماماً.</summary>
public class ContractDetailsViewModel
{
    public Contract Contract { get; set; } = null!;

    public List<ContractPayment> Payments { get; set; } = new();

    public List<VehicleObligation> Obligations { get; set; } = new();

    public decimal TotalPaid { get; set; }

    public decimal TotalDiscounts { get; set; }

    /// <summary>مسار التملك: المتبقي = AgreedPrice - DownPayment - المسدد - الخصومات.</summary>
    public decimal RemainingForOwnership => Contract.AgreedPrice - Contract.DownPayment - TotalPaid - TotalDiscounts;

    /// <summary>مسار المخالفات والرسوم: مبالغ سددها المالك نيابة عن المستأجر ولم تُسدَّد له بعد.</summary>
    public decimal OwnerPaidUnsettledTotal { get; set; }

    /// <summary>مسار المخالفات والرسوم: مبالغ بانتظار سداد المستأجر للجهة الحكومية.</summary>
    public decimal PendingCustomerTotal { get; set; }

    public bool IsActive => Contract.Status == ContractStatus.Active;

    /// <summary>سداد المتبقي مسموح في العقود الساري والملغاة/المنقولة طالما بقي رصيد (المبالغ المعلّقة قابلة للمطالبة).</summary>
    public bool CanReceivePayments => RemainingForOwnership > 0 && Contract.Status is ContractStatus.Active
        or ContractStatus.Cancelled or ContractStatus.CompletedOwnership or ContractStatus.Completed;
}
