namespace FleetRental.Models.ViewModels;

public enum ReportType
{
    Registration = 1,
    Inspection = 2,
    Insurance = 3,
    Overdue = 4,
    Obligations = 5,
    Customer = 6,
    AvailableVehicles = 7,
    RentedVehicles = 8
}

public class ReportsViewModel
{
    public ReportType? Type { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int? CustomerId { get; set; }
    public List<ReportCustomerOption> Customers { get; set; } = new();
    public string? Error { get; set; }
    public ReportResult? Result { get; set; }
}

public class ReportResult
{
    public required string Title { get; init; }
    public required DateTime From { get; init; }
    public required DateTime To { get; init; }
    public bool IsSnapshot { get; init; }
    public string? Note { get; set; }
    public List<ReportDetail> Details { get; init; } = new();
    public List<string> Headers { get; init; } = new();
    public List<ReportRow> Rows { get; init; } = new();
    public List<ReportSummary> Summaries { get; init; } = new();
    public List<ReportSection> Sections { get; init; } = new();
}

public record ReportCustomerOption(int Id, string Name, string NationalId);
public record ReportDetail(string Label, string Value);
public record ReportRow(string[] Cells, string? Severity = null);
public record ReportSummary(string Label, decimal Amount);

public class ReportSection(string title, params string[] headers)
{
    public string Title { get; } = title;
    public string[] Headers { get; } = headers;
    public List<ReportRow> Rows { get; } = new();
}
