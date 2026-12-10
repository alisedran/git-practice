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
public sealed class UsersController(
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager) : Controller
{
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
    [Display(Name = "اسم المستخدم")]
    [Required(ErrorMessage = "اسم المستخدم مطلوب")]
    [RegularExpression(@"^[A-Za-z][A-Za-z0-9._-]*$", ErrorMessage = "استخدم حروفا لاتينية وأرقام فقط")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "كلمة المرور")]
    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "كلمة المرور من 8 رموز")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "الدور")]
    [Required(ErrorMessage = "الدور مطلوب")]
    public string Role { get; set; } = "عامل";

    public string[] SelectedPermissions { get; set; } = [];
}

public sealed class UserListItem
{
    public string Id { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = [];
    public IList<string> Permissions { get; set; } = [];
}

public sealed class ChangeUserPasswordViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    [Display(Name = "كلمة المرور الجديدة")]
    [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
    [DataType(DataType.Password)]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "كلمة المرور يجب أن تتكون من 8 رموز")]
    public string NewPassword { get; set; } = string.Empty;

    [Display(Name = "تأكيد كلمة المرور")]
    [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
    [DataType(DataType.Password)]
    [Compare(nameof(NewPassword), ErrorMessage = "كلمتا المرور غير متطابقتين")]
    public string ConfirmPassword { get; set; } = string.Empty;
}

public sealed class UserPermissionsViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public HashSet<string> SelectedPermissions { get; set; } =
        new HashSet<string>(StringComparer.Ordinal);
}
