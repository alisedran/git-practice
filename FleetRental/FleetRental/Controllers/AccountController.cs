using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetRental.Models;
using FleetRental.Data;
using System.Security.Claims;
using System.Data;
namespace FleetRental.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAuditService _auditService;
    private readonly FleetRentalDbContext _db;

    public AccountController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        IAuditService auditService,
        FleetRentalDbContext db)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _auditService = auditService;
        _db = db;
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(model.UserName, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "هذا الحساب موقوف حالياً، يرجى مراجعة المالك.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "اسم المستخدم أو كلمة المرور غير صحيحة.");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [Authorize(Policy = AppPermissions.CanManageUsers)]
    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var items = new List<EmployeeListItemViewModel>();

        foreach (var user in _userManager.Users.OrderBy(u => u.UserName).ToList())
        {
            items.Add(new EmployeeListItemViewModel
            {
                Id = user.Id,
                UserName = user.UserName ?? string.Empty,
                IsActive = !await _userManager.IsLockedOutAsync(user),
                IsOwner = await _userManager.IsInRoleAsync(user, "Owner")
            });
        }

        return View(items);
    }

    [Authorize(Policy = AppPermissions.CanManageUsers)]
    [HttpGet]
    public IActionResult CreateUser()
    {
        return View(new CreateEmployeeViewModel());
    }

    [Authorize(Policy = AppPermissions.CanManageUsers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(CreateEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (await _userManager.FindByNameAsync(model.UserName) is not null)
        {
            ModelState.AddModelError(nameof(model.UserName), "اسم المستخدم موجود مسبقاً");
            return View(model);
        }

        var user = new IdentityUser { UserName = model.UserName };
        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _userManager.AddToRoleAsync(user, "Employee");
        await _auditService.LogAsync("إضافة", "User", user.Id, $"إنشاء حساب موظف: {user.UserName}");

        TempData["Success"] = "تم إنشاء حساب الموظف بنجاح";
        return RedirectToAction(nameof(Users));
    }

    [Authorize(Policy = AppPermissions.CanManageUsers)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, "Owner"))
        {
            TempData["Error"] = "لا يمكن إيقاف حساب مالك من هذه الشاشة.";
            return RedirectToAction(nameof(Users));
        }

        var isCurrentlyLockedOut = await _userManager.IsLockedOutAsync(user);

        if (isCurrentlyLockedOut)
        {
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _auditService.LogAsync("تعديل", "User", user.Id, $"تفعيل حساب الموظف: {user.UserName}");
            TempData["Success"] = "تم تفعيل الحساب.";
        }
        else
        {
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            await _auditService.LogAsync("تعديل", "User", user.Id, $"إيقاف حساب الموظف: {user.UserName}");
            TempData["Success"] = "تم إيقاف الحساب.";
        }

        return RedirectToAction(nameof(Users));
    }
    [HttpGet]
    [Authorize(Policy = AppPermissions.CanManageUsers)]
    public async Task<IActionResult> Permissions(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (await _userManager.IsInRoleAsync(user, "Owner") || !await _userManager.IsInRoleAsync(user, "Employee"))
            return Forbid();

        var granted = (await _userManager.GetClaimsAsync(user))
            .Where(c => c.Type == AppPermissions.ClaimType).Select(c => c.Value).ToHashSet();
        return View(new UserPermissionsViewModel
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Permissions = AppPermissions.All.Where(p => p.Key != AppPermissions.CanManageUsers)
                .Select(p => new PermissionItemViewModel
                {
                    Key = p.Key, Title = p.Title, Description = p.Description, IsGranted = granted.Contains(p.Key)
                }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AppPermissions.CanManageUsers)]
    public async Task<IActionResult> Permissions(UserPermissionsViewModel model)
    {
        if (string.IsNullOrEmpty(model.UserId) || !ModelState.IsValid || model.Permissions is null)
            return BadRequest();

        var allowed = AppPermissions.All.Where(p => p.Key != AppPermissions.CanManageUsers).ToArray();
        var allowedKeys = allowed.Select(p => p.Key).ToHashSet();
        if (model.Permissions.Count != allowed.Length ||
            model.Permissions.Any(p => !allowedKeys.Contains(p.Key)) ||
            model.Permissions.Select(p => p.Key).Distinct().Count() != allowed.Length)
            return BadRequest();

        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null) return NotFound();
        if (await _userManager.IsInRoleAsync(user, "Owner") || !await _userManager.IsInRoleAsync(user, "Employee"))
            return Forbid();

        var oldClaims = (await _userManager.GetClaimsAsync(user))
            .Where(c => c.Type == AppPermissions.ClaimType).ToList();
        var oldKeys = oldClaims.Select(c => c.Value).ToHashSet();
        var newKeys = model.Permissions.Where(p => p.IsGranted).Select(p => p.Key).ToHashSet();
        var granted = allowed.Where(p => newKeys.Contains(p.Key) && !oldKeys.Contains(p.Key)).Select(p => p.Title);
        var revoked = oldKeys.Except(newKeys)
            .Select(key => AppPermissions.All.FirstOrDefault(p => p.Key == key).Title ?? key);

        if (oldClaims.Count > 0)
            EnsureSucceeded(await _userManager.RemoveClaimsAsync(user, oldClaims));
        if (newKeys.Count > 0)
            EnsureSucceeded(await _userManager.AddClaimsAsync(user, newKeys.Select(key => new Claim(AppPermissions.ClaimType, key))));
        EnsureSucceeded(await _userManager.UpdateSecurityStampAsync(user));
        await _auditService.LogAsync("تعديل", "User", user.Id,
            $"تحديث صلاحيات الموظف {user.UserName}. الممنوحة: {string.Join("، ", granted.DefaultIfEmpty("لا يوجد"))}. المسحوبة: {string.Join("، ", revoked.DefaultIfEmpty("لا يوجد"))}.");
        await transaction.CommitAsync();

        TempData["Success"] = $"تم تحديث صلاحيات الموظف ({user.UserName}) بنجاح.";
        return RedirectToAction(nameof(Users));
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }

}
