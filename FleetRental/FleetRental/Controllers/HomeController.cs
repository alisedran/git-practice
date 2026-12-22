using System.Diagnostics;
using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

public class HomeController : Controller
{
    private const int WarningThresholdDays = 30;
    private const int CriticalThresholdDays = 7;

    private readonly FleetRentalDbContext _db;

    public HomeController(FleetRentalDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.Today;
        var warningCutoff = today.AddDays(WarningThresholdDays);

        var statusCounts = await _db.Vehicles
            .AsNoTracking()
            .GroupBy(v => v.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var pendingObligations = await _db.VehicleObligations
            .AsNoTracking()
            .Where(o => o.Status != ObligationStatus.Settled)
            .GroupBy(o => o.Type == ObligationType.TrafficViolation)
            .Select(g => new { IsViolation = g.Key, Count = g.Count() })
            .ToListAsync();

        var vehiclesWithExpiringDocuments = await _db.Vehicles
            .AsNoTracking()
            .Where(v =>
                (v.RegistrationExpiryDate != null && v.RegistrationExpiryDate <= warningCutoff) ||
                (v.InspectionExpiryDate != null && v.InspectionExpiryDate <= warningCutoff) ||
                (v.InsuranceExpiryDate != null && v.InsuranceExpiryDate <= warningCutoff))
            .ToListAsync();

        var alerts = new List<DocumentAlertViewModel>();
        foreach (var vehicle in vehiclesWithExpiringDocuments)
        {
            AddAlertIfExpiring(alerts, vehicle, vehicle.RegistrationExpiryDate, "الاستمارة", today, warningCutoff);
            AddAlertIfExpiring(alerts, vehicle, vehicle.InspectionExpiryDate, "الفحص الدوري", today, warningCutoff);
            AddAlertIfExpiring(alerts, vehicle, vehicle.InsuranceExpiryDate, "التأمين", today, warningCutoff);
        }

        var viewModel = new DashboardViewModel
        {
            TotalVehicles = statusCounts.Sum(s => s.Count),
            RentedVehicles = statusCounts.FirstOrDefault(s => s.Status == VehicleStatus.Rented)?.Count ?? 0,
            AvailableVehicles = statusCounts.FirstOrDefault(s => s.Status == VehicleStatus.Available)?.Count ?? 0,
            OutOfServiceVehicles = statusCounts.FirstOrDefault(s => s.Status == VehicleStatus.OutOfService)?.Count ?? 0,
            PendingViolationsCount = pendingObligations.Where(o => o.IsViolation).Sum(o => o.Count),
            PendingFeesCount = pendingObligations.Where(o => !o.IsViolation).Sum(o => o.Count),
            DocumentAlerts = alerts
                .OrderBy(a => a.DaysRemaining)
                .ToList()
        };

        if (User.HasPermission(AppPermissions.CanViewFinancialSummaries))
        {
            viewModel.TotalOutstandingBalance = await _db.Contracts.AsNoTracking()
                .SumAsync(c => (c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount)) > 0
                    ? (c.AgreedPrice - c.DownPayment - c.Payments.Sum(p => p.Amount)) : 0);
            var totals = await _db.VehicleObligations.AsNoTracking()
                .Where(o => o.Status != ObligationStatus.Settled)
                .GroupBy(o => o.Type == ObligationType.TrafficViolation)
                .Select(g => new { IsViolation = g.Key, Total = g.Sum(o => o.Amount) })
                .ToListAsync();
            viewModel.PendingViolationsTotal = totals.Where(o => o.IsViolation).Sum(o => o.Total);
            viewModel.PendingFeesTotal = totals.Where(o => !o.IsViolation).Sum(o => o.Total);
        }

        return View(viewModel);
    }

    private static void AddAlertIfExpiring(
        List<DocumentAlertViewModel> alerts,
        Vehicle vehicle,
        DateTime? expiryDate,
        string documentLabel,
        DateTime today,
        DateTime warningCutoff)
    {
        if (expiryDate is null || expiryDate > warningCutoff)
        {
            return;
        }

        var daysRemaining = (expiryDate.Value.Date - today).Days;

        alerts.Add(new DocumentAlertViewModel
        {
            VehicleId = vehicle.Id,
            PlateNumber = vehicle.PlateNumber,
            DocumentLabel = documentLabel,
            ExpiryDate = expiryDate.Value,
            DaysRemaining = daysRemaining,
            Severity = daysRemaining <= CriticalThresholdDays ? AlertSeverity.Critical : AlertSeverity.Warning
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
