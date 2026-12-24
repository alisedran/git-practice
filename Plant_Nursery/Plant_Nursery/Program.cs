using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using QuestPDF.Drawing;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF يستخدم ترخيص المجتمع للمشاريع المؤهلة للاستخدام المجتمعي.
QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.UseSystemFonts = true;
var fontsPath = Path.Combine(builder.Environment.ContentRootPath, "wwwroot", "fonts");
foreach (var fontFile in new[] { "NotoNaskhArabic-Regular.ttf", "NotoNaskhArabic-Bold.ttf" })
{
    using var fontStream = File.OpenRead(Path.Combine(fontsPath, fontFile));
    FontManager.RegisterFontFromStream(fontStream);
}

// قراءة سلسلة الاتصال يتيح فصل إعدادات البيئة عن كود التطبيق.
var connectionString = builder.Configuration.GetConnectionString("Mashtal");

// تسجيل سياق EF Core وربطه بقاعدة SQL Server واستخدامه خلال عمر الطلب.
builder.Services.AddDbContext<PlantNurseryDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        // يسمح بكلمة المرور الرقمية البسيطة بطول 8 أرقام لحساب المدير.
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 4;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddEntityFrameworkStores<PlantNurseryDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddControllersWithViews();
builder.Services.AddAuthorization(options =>
    options.AddPolicy(PermissionNames.ReferenceData, policy =>
        policy.RequireAuthenticatedUser().RequireAssertion(context =>
            PermissionNames.HasPermission(context.User, PermissionNames.ReferenceData))));
builder.Services.AddSingleton<Plant_Nursery.Services.ReportPdfService>();
builder.Services.AddSingleton<Plant_Nursery.Services.BusinessDocumentPdfService>();
builder.Services.AddScoped<Plant_Nursery.Services.FinancialPeriodService>();
builder.Services.AddScoped<Plant_Nursery.Services.BusinessDocumentService>();

// تحديد مسارات المصادقة ورفض الوصول دون الاعتماد على مسارات افتراضية متعددة.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
