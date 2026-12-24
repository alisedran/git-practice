using System.Globalization;
using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetRental.Controllers;

[Authorize(Policy = AppPermissions.CanViewReports)]
public class ReportsController(FleetRentalDbContext db, PdfReportService pdf) : Controller
{
    private static string Money(decimal value) => value.ToString("N0", CultureInfo.InvariantCulture);
    private static string Date(DateTime value) => value.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture);

    [HttpGet]
    public async Task<IActionResult> Index(ReportType? type, DateTime? from, DateTime? to, bool export = false, int? customerId = null)
    {
        var model = new ReportsViewModel
        {
            Type = type,
            CustomerId = customerId,
            From = from?.Date ?? DateTime.Today,
            To = to?.Date ?? DateTime.Today.AddDays(30)
        };
        if (type is null && from is null && to is null && !export)
            return await IndexViewAsync(model);

        if (!ModelState.IsValid || type is null || !Enum.IsDefined(type.Value))
        {
            model.Error = "اختر تقريراً وبيانات صحيحة.";
            return await IndexViewAsync(model);
        }

        var snapshot = type is ReportType.Customer or ReportType.AvailableVehicles or ReportType.RentedVehicles;
        if (!snapshot && (from is null || to is null || model.From > model.To))
        {
            model.Error = "اختر تاريخين صحيحين، وتأكد أن تاريخ البداية لا يتجاوز النهاية.";
            return await IndexViewAsync(model);
        }
        if (type == ReportType.Customer && (customerId is null || customerId <= 0))
        {
            model.Error = "اختر العميل المطلوب.";
            return await IndexViewAsync(model);
        }

        model.Result = snapshot
            ? await BuildSnapshotAsync(type.Value, customerId)
            : await BuildReportAsync(type.Value, model.From, model.To);
        if (model.Result is null)
        {
            model.Error = "العميل المحدد غير موجود.";
            return await IndexViewAsync(model);
        }
        if (export)
            return File(pdf.GenerateReport(model.Result), "application/pdf", $"report-{type.Value}-{DateTime.Today:yyyyMMdd}.pdf");
        return await IndexViewAsync(model);
    }

    private async Task<IActionResult> IndexViewAsync(ReportsViewModel model)
    {
        model.Customers = await db.Customers.AsNoTracking().OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new ReportCustomerOption(c.Id, c.FullName, c.NationalId)).ToListAsync();
        return View("Index", model);
    }

    private async Task<ReportResult?> BuildSnapshotAsync(ReportType type, int? customerId)
    {
        var today = DateTime.Today;
        var result = new ReportResult { Title = Title(type), From = today, To = today, IsSnapshot = true };
        if (type is ReportType.AvailableVehicles or ReportType.RentedVehicles)
        {
            var status = type == ReportType.AvailableVehicles ? VehicleStatus.Available : VehicleStatus.Rented;
            var snapshotVehicles = await db.Vehicles.AsNoTracking().Where(v => v.Status == status)
                .OrderBy(v => v.PlateNumber)
                .Select(v => new
                {
                    v.PlateNumber, v.Make, v.Model, v.Year,
                    Tenant = v.ContractVehicles
                        .Where(cv => cv.Status == ContractVehicleStatus.Active && cv.Contract!.Status == ContractStatus.Active)
                        .Select(cv => cv.Contract!.Customer!.FullName).FirstOrDefault()
                }).ToListAsync();
            result.Headers.AddRange(["رقم اللوحة", "الشركة المصنعة", "الموديل", "سنة الصنع"]);
            if (type == ReportType.RentedVehicles)
                result.Headers.Add("اسم المستأجر");
            foreach (var vehicle in snapshotVehicles)
            {
                var cells = new List<string> { PlateNumberHelper.Display(vehicle.PlateNumber), vehicle.Make, vehicle.Model, vehicle.Year.ToString() };
                if (type == ReportType.RentedVehicles)
                    cells.Add(vehicle.Tenant ?? "لا يوجد عقد نشط مرتبط");
                result.Rows.Add(new ReportRow(cells.ToArray()));
            }
            result.Note = "يعكس التقرير حالة المركبات الحالية.";
            return result;
        }

        var customer = await db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == customerId);
        if (customer is null)
            return null;

        result.Note = "جميع السجلات المرتبطة بعقود العميل؛ المخالفات غير المرتبطة بعقد لا تُنسب تلقائياً للعميل. التأخر بعد شهر من آخر دفعة فعلية أو تاريخ بدء العقد.";
        result.Details.AddRange([
            new("رقم العميل", customer.Id.ToString()), new("الاسم", customer.FullName), new("الهوية أو الإقامة", customer.NationalId),
            new("الجوال", customer.Phone), new("هاتف إضافي / ضامن", customer.SecondaryPhone ?? "—"),
            new("العنوان", customer.Address ?? "—"), new("الملاحظات", customer.Notes ?? "—"),
            new("تاريخ الإضافة", Date(customer.CreatedAt))
        ]);
        var contracts = db.Contracts.AsNoTracking().Where(c => c.CustomerId == customer.Id)
            .Select(c => new
            {
                c.Id, c.Status, c.StartDate, c.DurationMonths, c.AgreedPrice, c.DownPayment,
                Paid = c.Payments.Where(p => p.Type == PaymentType.Payment || p.Type == PaymentType.OpeningBalance).Sum(p => p.Amount),
                Discounts = c.Payments.Where(p => p.Type == PaymentType.NegotiatedDiscount || p.Type == PaymentType.ClosingWaiver).Sum(p => p.Amount),
                LastPayment = c.Payments.Where(p => p.Type == PaymentType.Payment && p.PaymentDate.Date <= today).Max(p => (DateTime?)p.PaymentDate)
            });
        var contractRows = await contracts.OrderBy(c => c.Id).ToListAsync();
        var contractSection = new ReportSection("العقود وأرصدة التملك", "العقد", "الحالة", "البدء", "المدة بالأشهر", "الإجمالي", "المقدم", "الدفعات", "الخصومات", "المتبقي");
        foreach (var c in contractRows)
            contractSection.Rows.Add(new ReportRow([c.Id.ToString(), c.Status.GetDisplayName(), Date(c.StartDate), c.DurationMonths.ToString(),
                Money(c.AgreedPrice), Money(c.DownPayment), Money(c.Paid), Money(c.Discounts), Money(c.AgreedPrice - c.DownPayment - c.Paid - c.Discounts)]));
        result.Sections.Add(contractSection);

        var overdue = await contracts.Select(c => new
        {
            c.Id, c.Status, c.AgreedPrice, c.DownPayment, c.Paid, c.Discounts,
            Due = (c.LastPayment ?? c.StartDate).Date.AddMonths(1)
        }).Where(c => c.Status == ContractStatus.Active && c.AgreedPrice - c.DownPayment - c.Paid - c.Discounts > 0 && c.Due < today)
            .OrderBy(c => c.Due).ThenBy(c => c.Id).ToListAsync();
        var overdueSection = new ReportSection("العقود المتأخرة (الرصيد الكامل للعقد وليس قيمة قسط متأخر)", "العقد", "تاريخ الاستحقاق", "الرصيد المتبقي");
        foreach (var c in overdue)
            overdueSection.Rows.Add(new ReportRow([c.Id.ToString(), Date(c.Due), Money(c.AgreedPrice - c.DownPayment - c.Paid - c.Discounts)], "expired"));
        result.Sections.Add(overdueSection);

        var vehicles = await db.ContractVehicles.AsNoTracking().Where(v => v.Contract!.CustomerId == customer.Id)
            .OrderBy(v => v.ContractId).ThenBy(v => v.Id)
            .Select(v => new { v.ContractId, v.Status, v.Vehicle!.PlateNumber, v.Vehicle.Make, v.Vehicle.Model, v.Vehicle.Year }).ToListAsync();
        var vehicleSection = new ReportSection("مركبات العقود", "العقد", "اللوحة", "الشركة المصنعة", "الموديل", "سنة الصنع", "حالة المركبة في العقد");
        foreach (var v in vehicles)
            vehicleSection.Rows.Add(new ReportRow([v.ContractId.ToString(), PlateNumberHelper.Display(v.PlateNumber), v.Make, v.Model, v.Year.ToString(), v.Status.GetDisplayName()]));
        result.Sections.Add(vehicleSection);

        var payments = await db.ContractPayments.AsNoTracking().Where(p => p.Contract!.CustomerId == customer.Id)
            .OrderBy(p => p.PaymentDate).ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.ContractId, p.PaymentDate, p.Type, p.Method, p.Amount, p.ReceivedBy, p.Notes }).ToListAsync();
        var paymentSection = new ReportSection("الدفعات والخصومات", "الرقم", "العقد", "التاريخ", "النوع", "الطريقة", "المبلغ", "المستلم", "ملاحظات");
        foreach (var p in payments)
            paymentSection.Rows.Add(new ReportRow([p.Id.ToString(), p.ContractId.ToString(), Date(p.PaymentDate), p.Type.GetDisplayName(),
                p.Type == PaymentType.Payment ? p.Method.GetDisplayName() : "—", Money(p.Amount), p.ReceivedBy ?? "—", p.Notes ?? "—"]));
        result.Sections.Add(paymentSection);

        var obligationQuery = db.VehicleObligations.AsNoTracking().Where(o => o.Contract != null && o.Contract.CustomerId == customer.Id);
        var totals = await obligationQuery.Where(o => o.Status != ObligationStatus.Settled)
            .GroupBy(o => o.Status).Select(g => new { Status = g.Key, Amount = g.Sum(o => o.Amount) }).ToListAsync();
        result.Summaries.Add(new("بانتظار سداد العميل للجهة", totals.FirstOrDefault(t => t.Status == ObligationStatus.PendingCustomer)?.Amount ?? 0));
        result.Summaries.Add(new("سددها المالك ومستحقة على العميل", totals.FirstOrDefault(t => t.Status == ObligationStatus.PaidByOwner)?.Amount ?? 0));
        var obligations = await obligationQuery.OrderBy(o => o.ObligationDate).ThenBy(o => o.Id)
            .Select(o => new { o.Id, o.ContractId, o.ObligationDate, o.Type, o.Description, o.Amount, o.Status, o.Vehicle!.PlateNumber }).ToListAsync();
        var obligationSection = new ReportSection("المخالفات والرسوم المرتبطة بالعقود", "الرقم", "العقد", "التاريخ", "اللوحة", "النوع", "الوصف", "المبلغ", "الحالة");
        foreach (var o in obligations)
            obligationSection.Rows.Add(new ReportRow([o.Id.ToString(), o.ContractId!.Value.ToString(), Date(o.ObligationDate),
                PlateNumberHelper.Display(o.PlateNumber), o.Type.GetDisplayName(), o.Description, Money(o.Amount), o.Status.GetDisplayName()]));
        result.Sections.Add(obligationSection);
        return result;
    }

    private async Task<ReportResult> BuildReportAsync(ReportType type, DateTime from, DateTime to)
    {
        var result = new ReportResult { Title = Title(type), From = from, To = to };
        if (type is ReportType.Registration or ReportType.Inspection or ReportType.Insurance)
        {
            var vehicles = db.Vehicles.AsNoTracking().Select(v => new
            {
                v.PlateNumber, v.Make, v.Model, v.Year,
                Expiry = type == ReportType.Registration ? v.RegistrationExpiryDate :
                    type == ReportType.Inspection ? v.InspectionExpiryDate : v.InsuranceExpiryDate
            });
            var rows = await vehicles.Where(v => v.Expiry != null && v.Expiry.Value.Date >= from && v.Expiry.Value.Date <= to)
                .OrderBy(v => v.Expiry).ThenBy(v => v.PlateNumber).ToListAsync();
            result.Headers.AddRange(["اللوحة", "المركبة", "السنة", "تاريخ الانتهاء", "الحالة"]);
            foreach (var row in rows)
            {
                var days = (row.Expiry!.Value.Date - DateTime.Today).Days;
                var severity = days < 0 ? "expired" : days <= 30 ? "warning" : null;
                result.Rows.Add(new ReportRow([PlateNumberHelper.Display(row.PlateNumber), $"{row.Make} {row.Model}",
                    row.Year.ToString(), Date(row.Expiry.Value), days < 0 ? "منتهية" : days <= 30 ? "قريبة من الانتهاء" : "سارية"], severity));
            }
        }
        else if (type == ReportType.Overdue)
        {
            var today = DateTime.Today;
            var query = db.Contracts.AsNoTracking().Where(c => c.Status == ContractStatus.Active)
                .Select(c => new
                {
                    c.Id, c.AgreedPrice, c.DownPayment,
                    Customer = c.Customer!.FullName, Phone = c.Customer.Phone,
                    Paid = c.Payments.Where(p => p.Type == PaymentType.Payment || p.Type == PaymentType.OpeningBalance).Sum(p => p.Amount),
                    Discounts = c.Payments.Where(p => p.Type == PaymentType.NegotiatedDiscount || p.Type == PaymentType.ClosingWaiver).Sum(p => p.Amount),
                    LastPayment = c.Payments.Where(p => p.Type == PaymentType.Payment && p.PaymentDate.Date <= today)
                        .Max(p => (DateTime?)p.PaymentDate),
                    c.StartDate,
                    Vehicles = c.Vehicles.Select(v => v.Vehicle!.PlateNumber).ToList()
                })
                .Select(c => new
                {
                    c.Id, c.AgreedPrice, c.DownPayment, c.Customer, c.Phone, c.Paid, c.Discounts, c.Vehicles,
                    Due = (c.LastPayment ?? c.StartDate).Date.AddMonths(1)
                })
                .Where(c => c.AgreedPrice - c.DownPayment - c.Paid - c.Discounts > 0 &&
                    c.Due < today && c.Due >= from && c.Due <= to);
            var rows = await query.OrderBy(c => c.Due).ThenBy(c => c.Id).ToListAsync();
            result.Headers.AddRange(["العقد", "العميل", "الجوال", "المركبات", "إجمالي العقد", "المسدد", "الخصومات", "المتبقي", "الاستحقاق"]);
            result.Note = "التأخر بعد مرور شهر على آخر دفعة فعلية أو تاريخ بدء العقد؛ الفترة حسب تاريخ الاستحقاق. المسدد يشمل المقدّم والدفعات السابقة المرحلة.";
            foreach (var row in rows)
                result.Rows.Add(new ReportRow([row.Id.ToString(), row.Customer, row.Phone,
                    string.Join("، ", row.Vehicles.Select(PlateNumberHelper.Display)), Money(row.AgreedPrice),
                    Money(row.DownPayment + row.Paid), Money(row.Discounts),
                    Money(row.AgreedPrice - row.DownPayment - row.Paid - row.Discounts), Date(row.Due)]));
        }
        else
        {
            var query = db.VehicleObligations.AsNoTracking().Where(o =>
                (o.ObligationDate.Date >= from && o.ObligationDate.Date <= to) ||
                (o.ObligationDate.Date < from && o.Status != ObligationStatus.Settled));
            var totals = await query.Where(o => o.Status != ObligationStatus.Settled)
                .GroupBy(o => o.Status).Select(g => new { Status = g.Key, Amount = g.Sum(o => o.Amount) }).ToListAsync();
            var rows = await query.OrderBy(o => o.ObligationDate).ThenBy(o => o.Id)
                .Select(o => new { o.ObligationDate, o.Type, o.Description, o.Amount, o.Status,
                    Plate = o.Vehicle!.PlateNumber, Customer = o.Contract != null ? o.Contract.Customer!.FullName : null })
                .ToListAsync();
            result.Headers.AddRange(["التاريخ", "اللوحة", "العميل", "النوع", "الوصف", "المبلغ", "الحالة"]);
            result.Note = "تشمل الفترة جميع الحالات، بالإضافة إلى الالتزامات السابقة غير المسددة؛ المجاميع للالتزامات غير المسددة فقط.";
            result.Summaries.Add(new("بانتظار سداد العميل للجهة", totals.FirstOrDefault(t => t.Status == ObligationStatus.PendingCustomer)?.Amount ?? 0));
            result.Summaries.Add(new("سددها المالك ومستحقة على العميل", totals.FirstOrDefault(t => t.Status == ObligationStatus.PaidByOwner)?.Amount ?? 0));
            foreach (var row in rows)
                result.Rows.Add(new ReportRow([Date(row.ObligationDate), PlateNumberHelper.Display(row.Plate), row.Customer ?? "—",
                    row.Type.GetDisplayName(), row.Description, Money(row.Amount), row.Status.GetDisplayName()]));
        }
        return result;
    }

    private static string Title(ReportType type) => type switch
    {
        ReportType.Registration => "تقرير انتهاء الاستمارة",
        ReportType.Inspection => "تقرير انتهاء الفحص الدوري",
        ReportType.Insurance => "تقرير انتهاء التأمين",
        ReportType.Overdue => "تقرير العملاء المتأخرين في السداد",
        ReportType.Obligations => "تقرير المخالفات والرسوم",
        ReportType.Customer => "التقرير الشامل للعميل",
        ReportType.AvailableVehicles => "تقرير المركبات المتاحة",
        ReportType.RentedVehicles => "تقرير المركبات المؤجرة",
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };
}
