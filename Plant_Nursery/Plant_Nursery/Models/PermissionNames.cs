using System.Security.Claims;

namespace Plant_Nursery.Models;

/// <summary>
/// المصدر المركزي لأسماء الصلاحيات العربية والإنجليزية المستخدمة في النظام.
/// لا يكتفي الدور وحده؛ يفحص التحقق الفعلي وجود Claim محدد لكل مستخدم.
/// </summary>
public static class PermissionNames
{
    public const string ClaimType = "permission";

    // اسم الصلاحيات الخاصة بعرض العمليات وتسجيل النوعات المختلفة.
    public const string Operations = "Operations";
    public const string DeleteOperations = "DeleteOperations";
    public const string Purchase = "Purchase";
    public const string Sale = "Sale";
    public const string Expense = "Expense";
    public const string Withdrawal = "Withdrawal";
    public const string Repayment = "Repayment";
    public const string CustomerCollection = "CustomerCollection";
    public const string CustomerBalanceReport = "CustomerBalanceReport";
    public const string OwnerSupport = "OwnerSupport";
    public const string FinancialPeriodsManage = "FinancialPeriodsManage";
    public const string DailyOperations = "DailyOperations";
    public const string Bank2 = "Bank2";
    public const string Products = "Products";
    public const string ReferenceData = "ReferenceData";
    public const string DailyReport = "DailyReport";
    public const string MonthlyReport = "MonthlyReport";
    public const string Users = "Users";
    public const string BusinessDocuments = "BusinessDocuments";

    public static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>
        {
            [Operations] = "عرض العمليات",
            [DeleteOperations] = "حذف العمليات",
            [Purchase] = "تسجيل المشتريات",
            [Sale] = "تسجيل المبيعات",
            [Expense] = "تسجيل المصروفات",
            [Withdrawal] = "تسجيل السحوبات",
            [Repayment] = "تسجيل التسديدات",
            [CustomerCollection] = "تحصيل المديونيات",
            [CustomerBalanceReport] = "مديونية العملاء",
            [OwnerSupport] = "دعم المتجر",
            [FinancialPeriodsManage] = "إدارة الفترات المالية",
            [DailyOperations] = "العمليات اليومية",
            [Bank2] = "بنك 2",
            [Products] = "المنتجات والخدمات",
            [ReferenceData] = "البيانات الأساسية",
            [DailyReport] = "التقرير اليومي",
            [MonthlyReport] = "التقرير الشهري",
            [Users] = "الأدوار والمستخدمون",
            [BusinessDocuments] = "الفواتير وعروض الأسعار"
        };

    public static readonly IReadOnlyList<string> DefaultEmployeePermissions =
    [
        Operations,
        Purchase,
        Sale,
        Expense,
        Withdrawal,
        Repayment,
        CustomerCollection,
        Products,
        DailyReport,
        MonthlyReport
    ];

    public static bool HasPermission(ClaimsPrincipal user, string permission)
    {
        if (user.IsInRole("مدير"))
        {
            return true;
        }

        return user.HasClaim(ClaimType, permission);
    }

    public static bool CanDeleteOperation(ClaimsPrincipal user, Operation operation) =>
        HasPermission(user, DeleteOperations)
        && HasPermission(user, PermissionFor(operation.Type))
        && (operation.Type != OperationType.Sale || operation.Bank2Amount == 0 || HasPermission(user, Bank2));

    public static string PermissionFor(OperationType type) => type switch
    {
        OperationType.Purchase => Purchase,
        OperationType.Sale => Sale,
        OperationType.Expense => Expense,
        OperationType.Withdrawal => Withdrawal,
        OperationType.Repayment => Repayment,
        OperationType.CustomerCollection => CustomerCollection,
        OperationType.OwnerSupport => OwnerSupport,
        _ => Operations
    };
}
