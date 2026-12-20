using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class BalanceReportsController(PlantNurseryDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Suppliers(int? periodId)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.MonthlyReport))
        {
            return Forbid();
        }

        var periods = await GetPeriodsAsync();
        var selectedPeriod = periods.FirstOrDefault(x => x.Id == periodId)
            ?? periods.FirstOrDefault(x => x.IsOpen)
            ?? periods.FirstOrDefault();
        var rows = new List<BalanceReportRowViewModel>();
        if (selectedPeriod is not null)
        {
            var balances = await db.FinancialPeriodSupplierBalances.AsNoTracking()
                .Where(x => x.FinancialPeriodId == selectedPeriod.Id)
                .ToDictionaryAsync(x => x.SupplierId, x => x.OpeningBalance);
            var operations = await db.Operations.AsNoTracking()
                .Where(x => x.FinancialPeriodId == selectedPeriod.Id && !x.IsDeleted)
                .Where(x => x.TypeCode == OperationTypeCodes.Purchase
                    || x.TypeCode == OperationTypeCodes.Repayment)
                .Include(x => x.OperationCategory)
                .ToListAsync();
            var supplierIds = balances.Keys
                .Concat(operations.Where(x => x.SupplierId.HasValue).Select(x => x.SupplierId!.Value))
                .Distinct()
                .ToList();
            var names = await db.Suppliers.AsNoTracking()
                .Where(x => supplierIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            rows = supplierIds.Select(id =>
            {
                var supplierOperations = operations.Where(x => x.SupplierId == id);
                return new BalanceReportRowViewModel
                {
                    PartyName = names.GetValueOrDefault(id) ?? string.Empty,
                    OpeningBalance = balances.GetValueOrDefault(id),
                    PeriodDebits = supplierOperations
                        .Where(x => x.Type == OperationType.Purchase)
                        .Sum(x => x.CreditAmount),
                    PeriodPayments = supplierOperations
                        .Where(x => x.Type == OperationType.Repayment
                            && x.OperationCategory?.Code == OperationCategoryCodes.SupplierRepayment)
                        .Sum(TotalPayment)
                };
            })
            .Where(x => x.OpeningBalance != 0 || x.PeriodDebits != 0 || x.PeriodPayments != 0)
            .OrderBy(x => x.PartyName)
            .ToList();
        }

        return View(new SupplierBalanceReportViewModel
        {
            Periods = periods,
            SelectedPeriodId = selectedPeriod?.Id ?? 0,
            Rows = rows
        });
    }

    [HttpGet]
    public async Task<IActionResult> Customers(int? periodId)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.MonthlyReport)
            && !PermissionNames.HasPermission(User, PermissionNames.CustomerBalanceReport))
        {
            return Forbid();
        }

        var periods = await GetPeriodsAsync();
        var selectedPeriod = periods.FirstOrDefault(x => x.Id == periodId)
            ?? periods.FirstOrDefault(x => x.IsOpen)
            ?? periods.FirstOrDefault();
        var rows = new List<BalanceReportRowViewModel>();
        if (selectedPeriod is not null)
        {
            var balances = await db.FinancialPeriodCustomerBalances.AsNoTracking()
                .Where(x => x.FinancialPeriodId == selectedPeriod.Id)
                .ToDictionaryAsync(x => x.CustomerId, x => x.OpeningBalance);
            var operations = await db.Operations.AsNoTracking()
                .Where(x => x.FinancialPeriodId == selectedPeriod.Id && !x.IsDeleted)
                .Where(x => x.TypeCode == OperationTypeCodes.Sale
                    || x.TypeCode == OperationTypeCodes.CustomerCollection)
                .ToListAsync();
            var customerIds = balances.Keys
                .Concat(operations.Where(x => x.CustomerId.HasValue).Select(x => x.CustomerId!.Value))
                .Distinct()
                .ToList();
            var names = await db.Customers.AsNoTracking()
                .Where(x => customerIds.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.Name);

            rows = customerIds.Select(id =>
            {
                var customerOperations = operations.Where(x => x.CustomerId == id);
                return new BalanceReportRowViewModel
                {
                    PartyName = names.GetValueOrDefault(id) ?? string.Empty,
                    OpeningBalance = balances.GetValueOrDefault(id),
                    PeriodDebits = customerOperations
                        .Where(x => x.Type == OperationType.Sale)
                        .Sum(x => x.CreditAmount),
                    PeriodPayments = customerOperations
                        .Where(x => x.Type == OperationType.CustomerCollection)
                        .Sum(TotalPayment)
                };
            })
            .Where(x => x.OpeningBalance != 0 || x.PeriodDebits != 0 || x.PeriodPayments != 0)
            .OrderBy(x => x.PartyName)
            .ToList();
        }

        return View(new CustomerBalanceReportViewModel
        {
            Periods = periods,
            SelectedPeriodId = selectedPeriod?.Id ?? 0,
            Rows = rows
        });
    }

    private Task<List<FinancialPeriod>> GetPeriodsAsync() =>
        db.FinancialPeriods.AsNoTracking()
            .Include(x => x.FinancialYear)
            .OrderByDescending(x => x.StartDate)
            .ToListAsync();

    private static decimal TotalPayment(Operation operation) =>
        operation.CashAmount + operation.BankAmount + operation.TabbyAmount + operation.TamaraAmount;
}
