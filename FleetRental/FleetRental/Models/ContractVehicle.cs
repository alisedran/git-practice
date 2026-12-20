using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

public enum ContractVehicleStatus
{
    [Display(Name = "نشطة")] Active,
    [Display(Name = "مسترجعة")] Returned,
    [Display(Name = "منقولة الملكية")] Transferred
}

public class ContractVehicle
{
    public int Id { get; set; }
    public int ContractId { get; set; }
    public int VehicleId { get; set; }
    public decimal AgreedPrice { get; set; }
    public decimal DownPayment { get; set; }
    public ContractVehicleStatus Status { get; set; } = ContractVehicleStatus.Active;
    public DateTime? ClosedDate { get; set; }
    public int? ReturnMeterReading { get; set; }
    [StringLength(500)]
    public string? ClosingNotes { get; set; }
    [StringLength(100)]
    public string? ClosedBy { get; set; }
    public Contract? Contract { get; set; }
    public Vehicle? Vehicle { get; set; }
}
