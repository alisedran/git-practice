namespace Plant_Nursery.Models;

public sealed class MonthlyReportViewModel
{
    public int Year { get; init; }
    public int Month { get; init; }
    public bool CanViewBank2 { get; init; }
    public MonthlyPaymentTotals Sales { get; init; } = new();
    public decimal VisibleSalesTotal => Sales.Total - (CanViewBank2 ? 0 : Sales.Bank2);
    public MonthlyPaymentTotals Purchases { get; init; } = new();
    public List<MonthlyCategoryTotal> Expenses { get; init; } = [];
    public List<MonthlyCategoryTotal> Withdrawals { get; init; } = [];
    public List<MonthlyCategoryTotal> Repayments { get; init; } = [];
    public decimal OwnerSupport { get; init; }
}

public sealed class MonthlyPaymentTotals
{
    public decimal Cash { get; init; }
    public decimal Bank { get; init; }
    public decimal Bank2 { get; init; }
    public decimal Credit { get; init; }
    public decimal Tabby { get; init; }
    public decimal Tamara { get; init; }
    public decimal Total => Cash + Bank + Bank2 + Credit + Tabby + Tamara;

    public IEnumerable<MonthlyCategoryTotal> Rows(bool includeBank2)
    {
        yield return new("نقدًا", Cash);
        yield return new("بنك", Bank);
        if (includeBank2)
        {
            yield return new("بنك 2", Bank2);
        }
        yield return new("آجل", Credit);
        yield return new("تابي", Tabby);
        yield return new("تمارا", Tamara);
    }
}

public sealed record MonthlyCategoryTotal(string Name, decimal Amount);
