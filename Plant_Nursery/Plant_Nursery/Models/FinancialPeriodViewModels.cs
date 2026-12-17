using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class FinancialPeriodOverviewViewModel
{
    public List<FinancialYear> Years { get; set; } = [];

    public int? SelectedYear { get; set; }

    public List<FinancialPeriod> Periods { get; set; } = [];

    public bool CanManage { get; set; }
}

public sealed class FinancialPeriodDetailsViewModel
{
    public FinancialPeriod Period { get; set; } = null!;

    public List<FinancialPeriodExpenseRowViewModel> Expenses { get; set; } = [];

    public List<FinancialPeriodBalanceRowViewModel> SupplierBalances { get; set; } = [];

    public List<FinancialPeriodBalanceRowViewModel> CustomerBalances { get; set; } = [];

    public List<FinancialPeriodAction> Actions { get; set; } = [];

    public List<Supplier> SupplierOptions { get; set; } = [];

    public List<Customer> CustomerOptions { get; set; } = [];
}

public sealed class FinancialPeriodExpenseRowViewModel
{
    public int Id { get; set; }

    public string CategoryName { get; set; } = string.Empty;

    public decimal DefaultAmount { get; set; }

    public decimal CarriedAmount { get; set; }

    [WholeAmount]
    public decimal ExpectedAmount { get; set; }

    public decimal ActualAmount { get; set; }

    [WholeAmount]
    public decimal UnpaidClosingAmount { get; set; }

    public bool IsReviewed { get; set; }
}

public sealed class FinancialPeriodBalanceRowViewModel
{
    public int PartyId { get; set; }

    public string PartyName { get; set; } = string.Empty;

    [WholeAmount]
    public decimal OpeningBalance { get; set; }

    public decimal PeriodDebits { get; set; }

    public decimal PeriodPayments { get; set; }

    public decimal ClosingBalance => OpeningBalance + PeriodDebits - PeriodPayments;
}

public sealed class FinancialPeriodExpenseReviewViewModel
{
    [Required]
    public int PeriodId { get; set; }

    public List<FinancialPeriodExpenseReviewRowViewModel> Rows { get; set; } = [];
}

public sealed class FinancialPeriodExpenseReviewRowViewModel
{
    [Required]
    public int Id { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "القيمة المتوقعة يجب أن تكون صفرًا أو أكبر")]
    [WholeAmount]
    public decimal ExpectedAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "المبلغ غير المسدد يجب أن يكون صفرًا أو أكبر")]
    [WholeAmount]
    public decimal UnpaidClosingAmount { get; set; }

    public bool IsReviewed { get; set; }
}

public sealed class FinancialPeriodBalanceEditViewModel
{
    [Required]
    public int PeriodId { get; set; }

    [Required]
    public int PartyId { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "الرصيد الافتتاحي يجب أن يكون صفرًا أو أكبر")]
    [WholeAmount]
    public decimal OpeningBalance { get; set; }
}

public sealed class FinancialYearCreateViewModel
{
    [Range(2000, 9999, ErrorMessage = "أدخل سنة ميلادية صحيحة")]
    public int Year { get; set; }
}

public sealed class FinancialPeriodOpenViewModel
{
    [Required]
    public int PeriodId { get; set; }

    [MaxLength(300, ErrorMessage = "سبب إعادة الفتح يجب ألا يتجاوز 300 حرف")]
    public string? Reason { get; set; }
}

public sealed class SupplierBalanceReportViewModel
{
    public List<FinancialPeriod> Periods { get; set; } = [];

    public int SelectedPeriodId { get; set; }

    public List<BalanceReportRowViewModel> Rows { get; set; } = [];

    public decimal TotalOpening => Rows.Sum(x => x.OpeningBalance);

    public decimal TotalDebits => Rows.Sum(x => x.PeriodDebits);

    public decimal TotalPayments => Rows.Sum(x => x.PeriodPayments);

    public decimal TotalClosing => Rows.Sum(x => x.ClosingBalance);
}

public sealed class CustomerBalanceReportViewModel
{
    public List<FinancialPeriod> Periods { get; set; } = [];

    public int SelectedPeriodId { get; set; }

    public List<BalanceReportRowViewModel> Rows { get; set; } = [];

    public decimal TotalOpening => Rows.Sum(x => x.OpeningBalance);

    public decimal TotalDebits => Rows.Sum(x => x.PeriodDebits);

    public decimal TotalPayments => Rows.Sum(x => x.PeriodPayments);

    public decimal TotalClosing => Rows.Sum(x => x.ClosingBalance);
}

public sealed class BalanceReportRowViewModel
{
    public string PartyName { get; set; } = string.Empty;

    public decimal OpeningBalance { get; set; }

    public decimal PeriodDebits { get; set; }

    public decimal PeriodPayments { get; set; }

    public decimal ClosingBalance => OpeningBalance + PeriodDebits - PeriodPayments;
}
