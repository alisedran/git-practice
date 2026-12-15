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
}
