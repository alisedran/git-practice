namespace Plant_Nursery.Models;

public static class OperationTypeCodes
{
    public const string Purchase = "Purchase";
    public const string Sale = "Sale";
    public const string Expense = "Expense";
    public const string Withdrawal = "Withdrawal";
    public const string Repayment = "Repayment";
    public const string CustomerCollection = "CustomerCollection";
    public const string OwnerSupport = "OwnerSupport";

    public static string For(OperationType type) => type switch
    {
        OperationType.Purchase => Purchase,
        OperationType.Sale => Sale,
        OperationType.Expense => Expense,
        OperationType.Withdrawal => Withdrawal,
        OperationType.Repayment => Repayment,
        OperationType.CustomerCollection => CustomerCollection,
        OperationType.OwnerSupport => OwnerSupport,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "نوع العملية غير معروف")
    };

    public static OperationType Parse(string code) => code switch
    {
        Purchase => OperationType.Purchase,
        Sale => OperationType.Sale,
        Expense => OperationType.Expense,
        Withdrawal => OperationType.Withdrawal,
        Repayment => OperationType.Repayment,
        CustomerCollection => OperationType.CustomerCollection,
        OwnerSupport => OperationType.OwnerSupport,
        _ => throw new InvalidOperationException($"رمز نوع العملية غير معروف: {code}")
    };
}
