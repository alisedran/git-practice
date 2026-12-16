using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Services;

public sealed class FinancialPeriodService(PlantNurseryDbContext db)
{
    public Task<FinancialPeriod?> GetOpenPeriodAsync(CancellationToken cancellationToken = default)
    {
        return db.FinancialPeriods
            .Include(x => x.FinancialYear)
            .SingleOrDefaultAsync(
                x => x.IsOpen && x.FinancialYear.IsOpen,
                cancellationToken);
    }

    public Task<FinancialPeriod?> GetOpenPeriodForDateAsync(
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var dateOnly = date.Date;
        return db.FinancialPeriods
            .Include(x => x.FinancialYear)
            .SingleOrDefaultAsync(
                x => x.IsOpen
                    && x.FinancialYear.IsOpen
                    && x.StartDate <= dateOnly
                    && x.EndDate >= dateOnly,
                cancellationToken);
    }

    public async Task<int?> GetOpenPeriodIdForDateAsync(
        DateTime date,
        CancellationToken cancellationToken = default)
    {
        var dateOnly = date.Date;
        return await db.FinancialPeriods
            .Where(x => x.IsOpen
                && x.FinancialYear.IsOpen
                && x.StartDate <= dateOnly
                && x.EndDate >= dateOnly)
            .Select(x => (int?)x.Id)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<decimal> GetOutstandingSupplierDebtTotalAsync(
        CancellationToken cancellationToken = default)
    {
        var period = await GetOpenPeriodAsync(cancellationToken);
        if (period is null)
        {
            return 0m;
        }

        var openingBalances = await db.FinancialPeriodSupplierBalances.AsNoTracking()
            .Where(x => x.FinancialPeriodId == period.Id)
            .ToDictionaryAsync(x => x.SupplierId, x => x.OpeningBalance, cancellationToken);
        var operations = await db.Operations.AsNoTracking()
            .Where(x => x.FinancialPeriodId == period.Id
                && !x.IsDeleted
                && x.SupplierId.HasValue
                && (x.TypeCode == OperationTypeCodes.Purchase
                    || x.TypeCode == OperationTypeCodes.Repayment))
            .Select(x => new
            {
                SupplierId = x.SupplierId!.Value,
                x.TypeCode,
                OperationCategoryCode = x.OperationCategory == null ? null : x.OperationCategory.Code,
                x.CreditAmount,
                x.CashAmount,
                x.BankAmount,
                x.TabbyAmount,
                x.TamaraAmount
            })
            .ToListAsync(cancellationToken);
        var operationTotals = operations
            .GroupBy(x => x.SupplierId)
            .ToDictionary(
                group => group.Key,
                group => (
                    Purchases: group
                        .Where(x => x.TypeCode == OperationTypeCodes.Purchase)
                        .Sum(x => x.CreditAmount),
                    Payments: group
                        .Where(x => x.TypeCode == OperationTypeCodes.Repayment
                            && x.OperationCategoryCode == OperationCategoryCodes.SupplierRepayment)
                        .Sum(x => x.CashAmount + x.BankAmount + x.TabbyAmount + x.TamaraAmount)));
        var supplierIds = openingBalances.Keys.Concat(operationTotals.Keys).Distinct();

        return supplierIds.Sum(supplierId =>
        {
            var totals = operationTotals.GetValueOrDefault(supplierId);
            return Math.Max(
                0m,
                openingBalances.GetValueOrDefault(supplierId) + totals.Purchases - totals.Payments);
        });
    }
}
