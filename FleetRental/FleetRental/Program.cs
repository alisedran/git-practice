using FleetRental.Data;
using FleetRental.Models;
using FleetRental.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // كل الصفحات تتطلب تسجيل الدخول افتراضياً، ما عدا ما يُعلَّم صراحةً بـ [AllowAnonymous]
    options.Filters.Add(new AuthorizeFilter(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build()));

    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustNotBeNullAccessor(_ => "هذا الحقل مطلوب");
    messages.SetValueIsInvalidAccessor(value => $"القيمة '{value}' غير صالحة");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"القيمة '{value}' غير صالحة للحقل {field}");
    messages.SetMissingBindRequiredValueAccessor(field => $"الحقل {field} مطلوب");
    messages.SetMissingKeyOrValueAccessor(() => "أدخل قيمة صالحة");
    messages.SetMissingRequestBodyRequiredValueAccessor(() => "بيانات الطلب مطلوبة");
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"القيمة '{value}' غير صالحة");
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "القيمة غير صالحة");
    messages.SetNonPropertyValueMustBeANumberAccessor(() => "أدخل رقماً صحيحاً");
    messages.SetUnknownValueIsInvalidAccessor(field => $"القيمة غير صالحة للحقل {field}");
    messages.SetValueMustBeANumberAccessor(field => $"يجب أن يكون {field} رقماً");
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddSingleton<PdfReportService>();

builder.Services.AddDbContext<FleetRentalDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = false;
        options.Password.RequiredLength = 8;
    })
    .AddEntityFrameworkStores<FleetRentalDbContext>()
    .AddErrorDescriber<ArabicIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);

QuestPDF.Settings.License = LicenseType.Community;
builder.Services.AddAuthorization(options =>
{
    foreach (var perm in AppPermissions.All)
    {
        options.AddPolicy(perm.Key, policy =>
            policy.RequireAuthenticatedUser().RequireAssertion(context => context.User.HasPermission(perm.Key)));
    }
});

var app = builder.Build();

var fontsPath = Path.Combine(app.Environment.WebRootPath, "fonts");
if (Directory.Exists(fontsPath))
{
    FontManager.RegisterFontsFromDirectory(fontsPath);
}

await InitializeDatabaseAsync(app);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

static async Task InitializeDatabaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();

    await services.GetRequiredService<FleetRentalDbContext>().Database.EnsureCreatedAsync();

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in new[] { "Owner", "Employee" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    var adminPassword = Environment.GetEnvironmentVariable("FLEET_ADMIN_PASSWORD");
    if (string.IsNullOrWhiteSpace(adminPassword) && app.Environment.IsDevelopment())
    {
        adminPassword = "Admin@123456";
    }

    if (string.IsNullOrWhiteSpace(adminPassword))
    {
        logger.LogWarning("لم يتم إنشاء حساب المدير: المتغير FLEET_ADMIN_PASSWORD غير مضبوط.");
        return;
    }

    var userManager = services.GetRequiredService<UserManager<IdentityUser>>();
    var admin = await userManager.FindByNameAsync("admin");
    if (admin is null)
    {
        admin = new IdentityUser { UserName = "admin" };
        var result = await userManager.CreateAsync(admin, adminPassword);
        if (!result.Succeeded)
        {
            logger.LogError("فشل إنشاء حساب المدير: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
            return;
        }
    }

    if (!await userManager.IsInRoleAsync(admin, "Owner"))
    {
        await userManager.AddToRoleAsync(admin, "Owner");
    }
}
