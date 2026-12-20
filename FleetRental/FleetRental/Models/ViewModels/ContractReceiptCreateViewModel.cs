using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetRental.Models.ViewModels;

public class ContractReceiptCreateViewModel
{
    public int? CustomerId { get; set; }
    public List<SelectListItem> Customers { get; set; } = new();
    public List<SelectListItem> Contracts { get; set; } = new();
}
