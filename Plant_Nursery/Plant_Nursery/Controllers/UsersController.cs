using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

// إدارة المستخدمين والأدوار متاحة للمدير فقط.
[Authorize]
/// <summary>
/// يدير حسابات المستخدمين وأدوارهم وكلمات مرورهم والصلاحيات المنحلة لكل شاشة أو عملية.
/// </summary>
public sealed class UsersController(
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
    /// <summary>يعرض المستخدمين والأدوار والصلاحيات الفعلية المخزنة لكل حساب.</summary>
    public async Task<IActionResult> Index()
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        var users = await userManager.Users.OrderBy(x => x.UserName).ToListAsync();
        var items = new List<UserListItem>();

        foreach (var user in users)
        {
            items.Add(new UserListItem
            {
                Id = user.Id,
                UserName = user.UserName ?? "",
                Roles = await userManager.GetRolesAsync(user),
                Permissions = (await userManager.GetClaimsAsync(user))
                    .Where(x => x.Type == PermissionNames.ClaimType)
                    .Select(x => x.Value)
                    .ToList()
            });
        }

        return View(items);
    }

    [HttpGet]
    /// <summary>يعرض نموذج إنشاء مستخدم مع قائمة صلاحيات قابلة للاختيار.</summary>
    public IActionResult Create()
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        return View(new CreateUserViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>ينشئ المستخدم ويعين دوره ويخزن Claims الصلاحيات المختارة له.</summary>
    public async Task<IActionResult> Create(CreateUserViewModel model)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (!await roleManager.RoleExistsAsync(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "الدور غير معروف");
            return View(model);
        }

        var existing = await userManager.FindByNameAsync(model.UserName);
        if (existing is not null)
        {
            ModelState.AddModelError(nameof(model.UserName), "اسم المستخدم موجود مسبقا");
            return View(model);
        }

        var user = new IdentityUser
        {
            UserName = model.UserName,
            Email = model.UserName
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await userManager.AddToRoleAsync(user, model.Role);
        var selectedPermissions = model.SelectedPermissions;
        if (selectedPermissions is null || selectedPermissions.Length == 0)
        {
            selectedPermissions = model.Role switch
            {
                "مدير" => PermissionNames.Labels.Keys.ToArray(),
                "عامل سري" =>
                [
                    PermissionNames.Operations,
                    PermissionNames.Purchase,
                    PermissionNames.Sale,
                    PermissionNames.Expense,
                    PermissionNames.Withdrawal,
                    PermissionNames.Repayment,
                    PermissionNames.PrivateOperations,
                    PermissionNames.Products,
                    PermissionNames.DailyReport,
                    PermissionNames.MonthlyReport
                ],
                _ =>
                [
                    PermissionNames.Operations,
                    PermissionNames.Purchase,
                    PermissionNames.Sale,
                    PermissionNames.Expense,
                    PermissionNames.Withdrawal,
                    PermissionNames.Repayment,
                    PermissionNames.Products,
                    PermissionNames.DailyReport,
                    PermissionNames.MonthlyReport
                ]
            };
        }
        await ReplaceUserPermissionsAsync(user, selectedPermissions);
        TempData["Success"] = "تم إنشاء المستخدم وتعيين دوره بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يحذف حسابًا عاديًا ويمنع حذف الحساب الإداري الرئيسي.</summary>
    public async Task<IActionResult> Delete(string id)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.UserName == "admin")
        {
            TempData["Error"] = "لا يمكن حذف حساب المدير الرئيسي";
            return RedirectToAction(nameof(Index));
        }

        await userManager.DeleteAsync(user);
        TempData["Success"] = "تم حذف المستخدم";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    /// <summary>يعرض نموذج تغيير كلمة مرور مستخدم محدد دون كشف كلمة المرور الحالية.</summary>
    public async Task<IActionResult> ChangePassword(string id)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new ChangeUserPasswordViewModel
        {
            UserId = user.Id,
            UserName = user.UserName ?? ""
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يتحقق من تطابق كلمة المرور الجديدة ويثبتها بأمان عبر Identity ResetToken.</summary>
    public async Task<IActionResult> ChangePassword(ChangeUserPasswordViewModel model)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        if (!string.Equals(model.NewPassword, model.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.ConfirmPassword), "كلمتا المرور غير متطابقتين");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var result = await userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            model.UserName = user.UserName ?? "";
            return View(model);
        }

        TempData["Success"] = $"تم تغيير كلمة مرور المستخدم {user.UserName} بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    /// <summary>يعرض جميع صلاحيات التطبيق ويحدد الصلاحيات المخولة للمستخدم حاليًا.</summary>
    public async Task<IActionResult> Permissions(string id)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var claims = await userManager.GetClaimsAsync(user);
        var selectedPermissions = claims
            .Where(x => x.Type == PermissionNames.ClaimType)
            .Select(x => x.Value)
            .ToHashSet(StringComparer.Ordinal);

        return View(new UserPermissionsViewModel
        {
            UserId = user.Id,
            UserName = user.UserName ?? "",
            SelectedPermissions = selectedPermissions
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يستبدل Claims الصلاحيات للمستخدم وفق الاختيارات المحددة من المدير.</summary>
    public async Task<IActionResult> Permissions(UserPermissionsViewModel model)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Users))
        {
            return Forbid();
        }
        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }

        await ReplaceUserPermissionsAsync(user, model.SelectedPermissions);
        TempData["Success"] = $"تم تحديث صلاحيات المستخدم {user.UserName} بنجاح";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// يزيل Claims الصلاحيات السابقة ويعيد إنشاء المجموعة الجديدة بعد تصفيتها من القيم غير المعرفة.
    /// </summary>
    private async Task ReplaceUserPermissionsAsync(
        IdentityUser user,
        IEnumerable<string>? selectedPermissions)
    {
        var existingClaims = await userManager.GetClaimsAsync(user);
        var permissionClaims = existingClaims
            .Where(x => x.Type == PermissionNames.ClaimType)
            .ToList();

        foreach (var claim in permissionClaims)
        {
            await userManager.RemoveClaimAsync(user, claim);
        }

        var validPermissions = selectedPermissions?
            .Where(PermissionNames.Labels.ContainsKey)
            .Distinct(StringComparer.Ordinal)
            .ToList() ?? [];

        foreach (var permission in validPermissions)
        {
            await userManager.AddClaimAsync(
                user,
                new Claim(PermissionNames.ClaimType, permission));
        }
    }
}

public sealed class CreateUserViewModel
{
    // اسم الدخول الذي يتيح التمييز بين الحسابات ولا يسمح بالتكرار.
    [Display(Name = "اسم المستخدم")]
    [Required(ErrorMessage = "اسم المستخدم مطلوب")]
    [RegularExpression(@"^[A-Za-z][A-Za-z0-9._-]*$", ErrorMessage = "استخدم حروفا لاتينية وأرقام فقط")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "كلمة المرور")]
    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "كلمة المرور من 8 رموز")]
    // كلمة المرور الابتدائية للمستخدم الجديد ويحددها Identity وفق قواعد الطول والأمان.
    public string Password { get; set; } = string.Empty;

    // الدور الأساسي الذي يحدد مجموعة الصلاحيات الافتراضية لحساب المستخدم.
    [Display(Name = "الدور")]
    [Required(ErrorMessage = "الدور مطلوب")]
    public string Role { get; set; } = "عامل";

    public string[] SelectedPermissions { get; set; } = [];
}

public sealed class UserListItem
{
    // معرّف حساب ASP.NET Identity ويستخدمه التعديل والحذف والتصاريح.
    public string Id { get; set; } = string.Empty;
    // اسم المستخدم الذي يظهر في القوائم والتدقيق.
    public string UserName { get; set; } = string.Empty;
    // الأدوار المخولة للحساب مثل المدير والعامل والعامل الخاص.
    public IList<string> Roles { get; set; } = [];
    // عدد وطبيعة Claims الصلاحيات المخولة له في الشاشات والعمليات.
    public IList<string> Permissions { get; set; } = [];
}

public sealed class ChangeUserPasswordViewModel
{
    // معرّف المستخدم المستهدف لتغيير كلمة مروره دون السماح بتغيير حساب آخر.
    [Required]
    public string UserId { get; set; } = string.Empty;

    // اسم المستخدم الظاهر في الصفحة دون السماح بتعديله داخل النموذج.
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "كلمة المرور الجديدة")]
    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
    [DataType(DataType.Password)]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "كلمة المرور يجب أن تتكون من 8 رموز")]
    // كلمة المرور الجديدة التي يثبتها Identity بعد التحقق من التطابق والقاعدة الأمنية.
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "تأكيد كلمة المرور")]
    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "كلمتا المرور غير متطابقتين")]
    // التأكيد الإضافي لمنع أخطاء الإدخال قبل استدعاء Identity لإعادة تعيين كلمة المرور.
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class UserPermissionsViewModel
{
    // حساب المستخدم المستهدف الذي سيستبدل المدير صلاحياته.
    [Required]
    public string UserId { get; set; } = string.Empty;

    // اسم المستخدم لعرضه في عنوان الصفحة والتحقق من هوية السجل.
    public string UserName { get; set; } = string.Empty;

    // مجموعة صلاحيات Claim المختارة والتي ستستبدل الصلاحيات السابقة للمستخدم.
    public HashSet<string> SelectedPermissions { get; set; } =
        new HashSet<string>(StringComparer.Ordinal);
}
