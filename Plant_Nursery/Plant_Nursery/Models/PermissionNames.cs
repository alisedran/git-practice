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
    public const string Purchase = "Purchase";
    public const string Sale = "Sale";
    public const string Expense = "Expense";
    public const string Withdrawal = "Withdrawal";
    public const string Repayment = "Repayment";
    public const string DailyOperations = "DailyOperations";
    public const string PrivateOperations = "PrivateOperations";
    public const string Products = "Products";
    public const string DailyReport = "DailyReport";
    public const string MonthlyReport = "MonthlyReport";
    public const string Users = "Users";

    public static readonly IReadOnlyDictionary<string, string> Labels =
        new Dictionary<string, string>
        {
            [Operations] = "عرض العمليات",
            [Purchase] = "تسجيل المشتريات",
            [Sale] = "تسجيل المبيعات",
            [Expense] = "تسجيل المصروفات",
            [Withdrawal] = "تسجيل السحوبات",
            [Repayment] = "تسجيل التسديدات",
            [DailyOperations] = "العمليات اليومية",
            [PrivateOperations] = "العمليات الخاصة",
            [Products] = "المنتجات والخدمات",
            [DailyReport] = "التقرير اليومي",
            [MonthlyReport] = "التقرير الشهري",
            [Users] = "الأدوار والمستخدمون"
        };

    public static bool HasPermission(ClaimsPrincipal user, string permission)
    {
        if (user.IsInRole("مدير"))
        {
            return true;
        }

        return user.HasClaim(ClaimType, permission)
            || (permission == PrivateOperations && user.IsInRole("عامل سري"));
    }

    public static string PermissionFor(OperationType type) => type switch
    {
        OperationType.Purchase => Purchase,
        OperationType.Sale => Sale,
        OperationType.Expense => Expense,
        OperationType.Withdrawal => Withdrawal,
        OperationType.Repayment => Repayment,
        _ => Operations
    };
}
