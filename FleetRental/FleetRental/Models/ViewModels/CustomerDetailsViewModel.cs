namespace FleetRental.Models.ViewModels;

public class CustomerDetailsViewModel
{
    public Customer Customer { get; set; } = null!;
    public List<ContractListItemViewModel> Contracts { get; set; } = new();
    public decimal TotalAgreedPrice { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalRemaining { get; set; }
}
