using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FleetRental.Models.ViewModels;

public class UserPermissionsViewModel
{
    public string UserId { get; set; } = string.Empty;
    [ValidateNever]
    public string UserName { get; set; } = string.Empty;
    public List<PermissionItemViewModel> Permissions { get; set; } = new();
}

public class PermissionItemViewModel
{
    public string Key { get; set; } = string.Empty;
    [ValidateNever]
    public string Title { get; set; } = string.Empty;
    [ValidateNever]
    public string Description { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
}
