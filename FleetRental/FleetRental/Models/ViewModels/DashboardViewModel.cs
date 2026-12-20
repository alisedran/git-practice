namespace FleetRental.Models.ViewModels;

/// <summary>درجة خطورة تنبيه انتهاء وثيقة المركبة.</summary>
public enum AlertSeverity
{
    /// <summary>متبقٍ أكثر من 7 أيام وحتى 30 يوماً.</summary>
    Warning,

    /// <summary>متبقٍ 7 أيام أو أقل، أو منتهية بالفعل.</summary>
    Critical
}

/// <summary>تنبيه انتهاء وثيقة واحدة (استمارة/فحص دوري/تأمين) لمركبة معيّنة.</summary>
public class DocumentAlertViewModel
{
    public int VehicleId { get; set; }

    public string PlateNumber { get; set; } = string.Empty;

    public string DocumentLabel { get; set; } = string.Empty;

    public DateTime ExpiryDate { get; set; }

    public int DaysRemaining { get; set; }

    public AlertSeverity Severity { get; set; }
}

/// <summary>بيانات لوحة التحكم الرئيسية.</summary>
public class DashboardViewModel
{
    public int TotalVehicles { get; set; }

    public int RentedVehicles { get; set; }

    public int AvailableVehicles { get; set; }

    public int OutOfServiceVehicles { get; set; }

    public decimal TotalOutstandingBalance { get; set; }

    public int PendingViolationsCount { get; set; }

    public decimal PendingViolationsTotal { get; set; }

    public int PendingFeesCount { get; set; }

    public decimal PendingFeesTotal { get; set; }

    public List<DocumentAlertViewModel> DocumentAlerts { get; set; } = new();
}
