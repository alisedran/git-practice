namespace FleetRental.Models.ViewModels;

/// <summary>عرض ملخص لحساب موظف ضمن شاشة إدارة المستخدمين.</summary>
public class EmployeeListItemViewModel
{
    public string Id { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public bool IsOwner { get; set; }
}
