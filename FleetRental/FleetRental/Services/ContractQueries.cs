using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Services;

/// <summary>مجاميع الدفعات والخصومات التفاوضية لعقد معيّن.</summary>
public record ContractTotals(decimal Paid, decimal Discounts)
{
    /// <summary>المتبقي للتمليك = AgreedPrice - DownPayment - المسدد - الخصومات.</summary>
    public decimal RemainingFor(Contract contract) => contract.AgreedPrice - contract.DownPayment - Paid - Discounts;
}

/// <summary>مجاميع المخالفات والرسوم غير المسددة بالكامل (مسار مستقل عن أقساط التمليك).</summary>
public record ObligationTotals(decimal PendingCustomer, decimal PaidByOwner);

public static class ContractQueries
{
    /// <summary>يحسب مجاميع الدفعات والخصومات داخل SQL؛ وعند تمرير upToPaymentId يشمل الحركات حتى تلك الحركة فقط.</summary>
    public static async Task<ContractTotals> GetContractTotalsAsync(this FleetRentalDbContext db, int contractId, int? upToPaymentId = null)
    {
        var query = db.ContractPayments.AsNoTracking().Where(p => p.ContractId == contractId);
        if (upToPaymentId.HasValue)
        {
            query = query.Where(p => p.Id <= upToPaymentId.Value);
        }

        var groups = await query
            .GroupBy(p => p.Type)
            .Select(g => new { Type = g.Key, Total = g.Sum(p => p.Amount) })
            .ToListAsync();

        return new ContractTotals(
            groups.Where(g => g.Type is PaymentType.Payment or PaymentType.OpeningBalance).Sum(g => g.Total),
            groups.Where(g => g.Type is PaymentType.NegotiatedDiscount or PaymentType.ClosingWaiver).Sum(g => g.Total));
    }

    public static async Task<ObligationTotals> GetObligationTotalsAsync(this FleetRentalDbContext db, int contractId)
    {
        var groups = await db.VehicleObligations.AsNoTracking()
            .Where(o => o.ContractId == contractId && o.Status != ObligationStatus.Settled)
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Total = g.Sum(o => o.Amount) })
            .ToListAsync();

        return new ObligationTotals(
            groups.Where(g => g.Status == ObligationStatus.PendingCustomer).Sum(g => g.Total),
            groups.Where(g => g.Status == ObligationStatus.PaidByOwner).Sum(g => g.Total));
    }

    /// <summary>يحمّل كل بيانات صفحة تفاصيل العقد وكشف الحساب؛ يعيد null إن لم يوجد العقد.</summary>
    public static async Task<ContractDetailsViewModel?> LoadContractDetailsAsync(this FleetRentalDbContext db, int id)
    {
        var contract = await db.Contracts.AsNoTracking()
            .Include(c => c.Customer)
            .Include(c => c.Vehicles).ThenInclude(v => v.Vehicle)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (contract is null)
        {
            return null;
        }

        var payments = await db.ContractPayments.AsNoTracking()
            .Where(p => p.ContractId == id)
            .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.Id)
            .ToListAsync();

        var obligations = await db.VehicleObligations.AsNoTracking()
            .Where(o => o.ContractId == id)
            .OrderByDescending(o => o.ObligationDate).ThenByDescending(o => o.Id)
            .ToListAsync();

        var totals = await db.GetContractTotalsAsync(id);
        var obligationTotals = await db.GetObligationTotalsAsync(id);

        return new ContractDetailsViewModel
        {
            Contract = contract,
            Payments = payments,
            Obligations = obligations,
            TotalPaid = totals.Paid,
            TotalDiscounts = totals.Discounts,
            OwnerPaidUnsettledTotal = obligationTotals.PaidByOwner,
            PendingCustomerTotal = obligationTotals.PendingCustomer
        };
    }
}
