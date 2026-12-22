using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using FleetRental.Models;
namespace FleetRental.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IAuditService _auditService;

    public AccountController(
        SignInManager<IdentityUser> signInManager,
        UserManager<IdentityUser> userManager,
        IAuditService auditService)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _auditService = auditService;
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

    [Authorize(Roles = "Owner")]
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

    [Authorize(Roles = "Owner")]
    [HttpGet]
    public IActionResult CreateUser()
    {
        return View(new CreateEmployeeViewModel());
    }

    [Authorize(Roles = "Owner")]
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

    [Authorize(Roles = "Owner")]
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
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Permissions(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var existingClaims = await _userManager.GetClaimsAsync(user);
            var grantedKeys = existingClaims
                .Where(c => c.Type == AppPermissions.ClaimType)
                .Select(c => c.Value)
                .ToHashSet();

            var model = new UserPermissionsViewModel
            {
                UserId = user.Id,
                UserName = user.UserName ?? "",
                Role = roles.FirstOrDefault() ?? "Employee",
                Permissions = AppPermissions.All.Select(p => new PermissionItemViewModel
                {
                    Key = p.Key,
                    Title = p.Title,
                    Description = p.Description,
                    IsGranted = grantedKeys.Contains(p.Key)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Owner")]
        public async Task<IActionResult> Permissions(UserPermissionsViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null) return NotFound();

            // 1. تحديث الدور الأساسي (Owner / Employee)
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (!currentRoles.Contains(model.Role))
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
                await _userManager.AddToRoleAsync(user, model.Role);
            }

            // 2. تحديث الصلاحيات التفصيلية (Claims)
            var existingClaims = await _userManager.GetClaimsAsync(user);
            var oldPermissionClaims = existingClaims.Where(c => c.Type == AppPermissions.ClaimType).ToList();
            if (oldPermissionClaims.Any())
            {
                await _userManager.RemoveClaimsAsync(user, oldPermissionClaims);
            }

            var newClaims = model.Permissions
                .Where(p => p.IsGranted)
                .Select(p => new System.Security.Claims.Claim(AppPermissions.ClaimType, p.Key))
                .ToList();

            if (newClaims.Any())
            {
                await _userManager.AddClaimsAsync(user, newClaims);
            }

            TempData["Success"] = $"تم تحديث دور وصلاحيات المستخدم ({user.UserName}) بنجاح.";
            return RedirectToAction(nameof(Users));
        }

}
