namespace Plant_Nursery.Models;

public sealed class ReferenceDataPageViewModel
{
    public List<Category> ProductCategories { get; set; } = [];

    public List<Supplier> Suppliers { get; set; } = [];

    public List<Customer> Customers { get; set; } = [];

    public List<Worker> Workers { get; set; } = [];

    public List<ExpenseCategory> ExpenseCategories { get; set; } = [];

    public List<MonthlyExpenseDefault> MonthlyExpenseDefaults { get; set; } = [];

    public List<OperationTypeDefinition> OperationTypes { get; set; } = [];

    public List<OperationCategory> OperationCategories { get; set; } = [];
}
