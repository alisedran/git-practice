using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Controllers;

/// <summary>
/// يتحكم في تسجيل الدخول والخروج، ويعرض صفحة رفض الصلاحية للمستخدمين الذين تجاوزوا حدود نفاذهم.
/// </summary>
public sealed class AccountController(
    SignInManager<IdentityUser> signInManager) : Controller
{
    /// <summary>يعرض شاشة الدخول ويحتفظ بعنوان الرجوع عند محاولة الوصول إلى صفحة محمية.</summary>
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يتحقق من بيانات الدخول ويطبق قفل الحساب ويعيد المستخدم إلى الوجهة الأصلية عند النجاح.</summary>
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            model.UserName,
            model.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return LocalRedirect(returnUrl ?? "/");
        }
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "تم قفل الحساب مؤقتًا بسبب محاولات دخول متكررة");
            return View(model);
        }

        ModelState.AddModelError(string.Empty, "اسم المستخدم أو كلمة المرور غير صحيحة");
        return View(model);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>ينهي الجلسة الحالية ويحمل المستخدم إلى شاشة الدخول من جديد.</summary>
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    /// <summary>يعرض صفحة توضح أن المستخدم المسجل ليس لديه إذن للوصول إلى المورد المطلوب.</summary>
    public IActionResult AccessDenied() => View();
}

// نموذج دخول بسيط يلتزم بتصميم التطبيق العربي.
public sealed class LoginViewModel
{
    // اسم المستخدم الذي سيطلبه SignInManager للتحقق من ASP.NET Identity.
    [Display(Name = "اسم المستخدم")]
    [Required(ErrorMessage = "اسم المستخدم مطلوب")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "كلمة المرور")]
    [Required(ErrorMessage = "كلمة المرور مطلوبة")]
    [DataType(DataType.Password)]
    // كلمة المرور تُعامل بسرية ولا تُخزن نصًا واضحًا ويضيف Identity تشفيرها.
    public string Password { get; set; } = string.Empty;
}
