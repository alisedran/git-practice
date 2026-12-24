using System.Security.Claims;

namespace FleetRental.Models;

public static class AppPermissions
{
    public const string ClaimType = "Permission";

    public const string CanApplyDiscount = "CanApplyDiscount";
    public const string CanEditContractPrice = "CanEditContractPrice";
    public const string CanDeletePayment = "CanDeletePayment";
    public const string CanCloseOrTransferContract = "CanCloseOrTransferContract";
    public const string CanViewAuditLogs = "CanViewAuditLogs";
    public const string CanViewFinancialSummaries = "CanViewFinancialSummaries";
    public const string CanViewReports = "CanViewReports";
    public const string CanManageUsers = "CanManageUsers";

    public static readonly List<(string Key, string Title, string Description)> All = new()
    {
        (CanApplyDiscount, "منح خصم تفاوضي", "السماح للموظف بعمل خصومات عند تسوية العقود"),
        (CanEditContractPrice, "تعديل قيمة عقد قائم", "السماح بتعديل السعر الإجمالي للعقد بعد إنشائه"),
        (CanDeletePayment, "حذف أو إلغاء دفعة", "السماح بحذف سندات القبض المسجلة مسبقاً"),
        (CanCloseOrTransferContract, "إغلاق العقود ونقل الملكية", "السماح باسترجاع المركبات أو اعتماد نقل الملكية"),
        (CanViewAuditLogs, "الاطلاع على سجل التدقيق", "السماح بمشاهدة حركات الإضافة والتعديل والحذف في النظام"),
        (CanViewFinancialSummaries, "الاطلاع على الإيرادات وحجم الأعمال", "السماح بمشاهدة الملخصات المالية المجمعة"),
        (CanViewReports, "الاطلاع على التقارير", "السماح بعرض التقارير وتصديرها"),
        (CanManageUsers, "إدارة الموظفين والصلاحيات", "متاحة للمالك فقط")
    };

    public static bool HasPermission(this ClaimsPrincipal user, string permission)
    {
        if (user.Identity?.IsAuthenticated != true) return false;
        if (user.IsInRole("Owner")) return true;
        if (permission == CanManageUsers) return false;
        return user.HasClaim(ClaimType, permission);
    }
}
