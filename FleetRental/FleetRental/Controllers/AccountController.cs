using FleetRental.Models.ViewModels;
using FleetRental.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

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
}
