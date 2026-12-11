using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using System.Security.Claims;
using QuestPDF.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// QuestPDF يستخدم ترخيص المجتمع للمشاريع المؤهلة للاستخدام المجتمعي.
QuestPDF.Settings.License = LicenseType.Community;
// تمكين الخطوط النظامية ضروري للخط العربي المستخدم في تقارير المشتل.
QuestPDF.Settings.UseSystemFonts = true;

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
        options.Password.RequiredLength = 8;
        options.Password.RequiredUniqueChars = 1;
    })
    .AddEntityFrameworkStores<PlantNurseryDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<Plant_Nursery.Services.ReportPdfService>();

// تحديد مسارات المصادقة ورفض الوصول دون الاعتماد على مسارات افتراضية متعددة.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();

// تهيئة قاعدة البيانات والأدوار والحساب الإداري والبيانات الابتدائية عند تشغيل التطبيق.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PlantNurseryDbContext>();
    await db.Database.EnsureCreatedAsync();
    await EnsureDatabaseIntegrityAsync(db);

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var roleName in new[] { "مدير", "عامل", "عامل سري" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    const string managerName = "admin";
    var manager = await userManager.FindByNameAsync(managerName);
    if (manager is null)
    {
        var configuredManagerPassword = builder.Configuration["MASHTAL_ADMIN_PASSWORD"];
        if (string.IsNullOrWhiteSpace(configuredManagerPassword))
        {
            throw new InvalidOperationException(
                "يجب تعيين إعداد MASHTAL_ADMIN_PASSWORD بكلمة مرور آمنة قبل إنشاء حساب المدير لأول مرة.");
        }
        manager = new IdentityUser { UserName = managerName };
        var createManagerResult = await userManager.CreateAsync(manager, configuredManagerPassword);
        if (!createManagerResult.Succeeded)
        {
            var errors = string.Join("، ", createManagerResult.Errors.Select(x => x.Description));
            throw new InvalidOperationException($"تعذر إنشاء حساب المدير: {errors}");
        }
    }
    if (!await userManager.IsInRoleAsync(manager, "مدير"))
    {
        await userManager.AddToRoleAsync(manager, "مدير");
    }
    await EnsureUserPermissionsAsync(userManager, roleManager, manager);

    var users = await userManager.Users.ToListAsync();
    foreach (var user in users)
    {
        await EnsureUserPermissionsAsync(userManager, roleManager, user);
    }

    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new Product { Name = "نباتات الزينة", Category = "نباتات", Price = 0, IsService = false },
            new Product { Name = "شتلات الفاكهة", Category = "نباتات", Price = 0, IsService = false },
            new Product { Name = "أدوات الري", Category = "أدوات زراعية", Price = 0, IsService = false },
            new Product { Name = "سماد عضوي", Category = "أسمدة", Price = 0, IsService = false },
            new Product { Name = "مبيد زراعي", Category = "مبيدات", Price = 0, IsService = false },
            new Product { Name = "قص الزيل", Category = "خدمات الحدائق", Price = 0, IsService = true },
            new Product { Name = "الزراعة", Category = "خدمات الحدائق", Price = 0, IsService = true },
            new Product { Name = "مكافحة الآفات والأوبئة", Category = "خدمات الحدائق", Price = 0, IsService = true },
            new Product { Name = "التسميد", Category = "خدمات الحدائق", Price = 0, IsService = true },
            new Product { Name = "العناية بالحدائق", Category = "خدمات الحدائق", Price = 0, IsService = true });
        await db.SaveChangesAsync();
    }
}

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

async Task EnsureDatabaseIntegrityAsync(PlantNurseryDbContext db)
{
    // يضيف الأعمدة والقيود والفهارس المفقودة للقاعدة المنشأة سابقًا دون الاعتماد على ترحيلات خارجية.
    var statements = new[]
    {
        """
        IF COL_LENGTH('dbo.Operations', 'CreatedBy') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [CreatedBy] nvarchar(256) NOT NULL CONSTRAINT [DF_Operations_CreatedBy] DEFAULT(N'');
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'CreatedAt') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [CreatedAt] datetime2 NOT NULL CONSTRAINT [DF_Operations_CreatedAt] DEFAULT(SYSUTCDATETIME());
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'UpdatedBy') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [UpdatedBy] nvarchar(256) NULL;
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'UpdatedAt') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [UpdatedAt] datetime2 NULL;
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'IsDeleted') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [IsDeleted] bit NOT NULL CONSTRAINT [DF_Operations_IsDeleted] DEFAULT(CAST(0 AS bit));
        """,
        """
        IF OBJECT_ID(N'dbo.DailyOperationSheets', N'U') IS NULL
            CREATE TABLE [dbo].[DailyOperationSheets] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_DailyOperationSheets] PRIMARY KEY,
                [OperationDate] date NOT NULL,
                [CreatedBy] nvarchar(256) NOT NULL,
                [CreatedAt] datetime2 NOT NULL,
                [UpdatedBy] nvarchar(256) NULL,
                [UpdatedAt] datetime2 NULL
            );
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'DailyOperationSheetId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [DailyOperationSheetId] int NULL;
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_DailyOperationSheets_DailyOperationSheetId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_DailyOperationSheets_DailyOperationSheetId]
                FOREIGN KEY ([DailyOperationSheetId]) REFERENCES [dbo].[DailyOperationSheets] ([Id]);
        """,
        """
        ALTER TABLE [dbo].[Operations] ALTER COLUMN [Category] nvarchar(100) NOT NULL;
        """,
        """
        ALTER TABLE [dbo].[Operations] ALTER COLUMN [Party] nvarchar(200) NULL;
        """,
        """
        ALTER TABLE [dbo].[Operations] ALTER COLUMN [Description] nvarchar(300) NULL;
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'TabbyAmount') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [TabbyAmount] decimal(18,2) NOT NULL CONSTRAINT [DF_Operations_TabbyAmount] DEFAULT((0));
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'TamaraAmount') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [TamaraAmount] decimal(18,2) NOT NULL CONSTRAINT [DF_Operations_TamaraAmount] DEFAULT((0));
        """,
        """
        ALTER TABLE [dbo].[Products] ALTER COLUMN [Name] nvarchar(200) NOT NULL;
        """,
        """
        ALTER TABLE [dbo].[Products] ALTER COLUMN [Category] nvarchar(100) NOT NULL;
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_CashAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_CashAmount_NonNegative] CHECK ([CashAmount] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_BankAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_BankAmount_NonNegative] CHECK ([BankAmount] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_CreditAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_CreditAmount_NonNegative] CHECK ([CreditAmount] >= 0);
        """,
        """
        IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TotalPositive')
            ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_TotalPositive];
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TotalPositive')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_TotalPositive] CHECK ([CashAmount] + [BankAmount] + [CreditAmount] + [TabbyAmount] + [TamaraAmount] > 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TabbyAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_TabbyAmount_NonNegative] CHECK ([TabbyAmount] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TamaraAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_TamaraAmount_NonNegative] CHECK ([TamaraAmount] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Type_Range')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Type_Range] CHECK ([Type] >= 0 AND [Type] <= 4);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Category_NotEmpty')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Category_NotEmpty] CHECK (LTRIM(RTRIM([Category])) <> '');
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_RepaymentCreditZero')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_RepaymentCreditZero] CHECK ([Type] NOT IN (3, 4) OR [CreditAmount] = 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Products_Name_NotEmpty')
            ALTER TABLE [dbo].[Products] ADD CONSTRAINT [CK_Products_Name_NotEmpty] CHECK (LTRIM(RTRIM([Name])) <> '');
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Products_Category_NotEmpty')
            ALTER TABLE [dbo].[Products] ADD CONSTRAINT [CK_Products_Category_NotEmpty] CHECK (LTRIM(RTRIM([Category])) <> '');
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Products_Price_NonNegative')
            ALTER TABLE [dbo].[Products] ADD CONSTRAINT [CK_Products_Price_NonNegative] CHECK ([Price] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_CashAmount')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_CashAmount] DEFAULT((0)) FOR [CashAmount];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_BankAmount')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_BankAmount] DEFAULT((0)) FOR [BankAmount];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_CreditAmount')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_CreditAmount] DEFAULT((0)) FOR [CreditAmount];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_IsConfidential')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_IsConfidential] DEFAULT(CAST(0 AS bit)) FOR [IsConfidential];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Products_Price')
            ALTER TABLE [dbo].[Products] ADD CONSTRAINT [DF_Products_Price] DEFAULT((0)) FOR [Price];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_OperationDate')
            CREATE INDEX [IX_Operations_OperationDate] ON [dbo].[Operations] ([OperationDate]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_Type_OperationDate_IsDeleted')
            CREATE INDEX [IX_Operations_Type_OperationDate_IsDeleted] ON [dbo].[Operations] ([Type], [OperationDate], [IsDeleted]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_IsConfidential')
            CREATE INDEX [IX_Operations_IsConfidential] ON [dbo].[Operations] ([IsConfidential]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_OperationDate_IsDeleted_IsConfidential')
            CREATE INDEX [IX_Operations_OperationDate_IsDeleted_IsConfidential] ON [dbo].[Operations] ([OperationDate], [IsDeleted], [IsConfidential]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_DailyOperationSheetId')
            CREATE INDEX [IX_Operations_DailyOperationSheetId] ON [dbo].[Operations] ([DailyOperationSheetId]) WHERE [DailyOperationSheetId] IS NOT NULL;
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_DailyOperationSheets_OperationDate')
            CREATE UNIQUE INDEX [IX_DailyOperationSheets_OperationDate] ON [dbo].[DailyOperationSheets] ([OperationDate]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Products_Name')
            CREATE UNIQUE INDEX [IX_Products_Name] ON [dbo].[Products] ([Name]);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Products_Category_Name')
            CREATE INDEX [IX_Products_Category_Name] ON [dbo].[Products] ([Category], [Name]);
        """
    };

    foreach (var statement in statements)
    {
        await db.Database.ExecuteSqlRawAsync(statement);
    }
}

async Task EnsureUserPermissionsAsync(
    UserManager<IdentityUser> userManager,
    RoleManager<IdentityRole> roleManager,
    IdentityUser user)
{
    // يقرأ الأدوار والClaims الحالية لكي لا يزيل الصلاحيات التي منحها المدير يدويًا.
    var roles = await userManager.GetRolesAsync(user);
    var existingClaims = await userManager.GetClaimsAsync(user);
    var existingPermissionClaims = existingClaims
        .Where(x => x.Type == PermissionNames.ClaimType)
        .Select(x => x.Value)
        .ToHashSet(StringComparer.Ordinal);

    var defaultPermissions = new HashSet<string>(StringComparer.Ordinal);
    if (roles.Contains("مدير"))
    {
        defaultPermissions.UnionWith(PermissionNames.Labels.Keys);
    }
    else
    {
        defaultPermissions.UnionWith(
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
        ]);
        if (roles.Contains("عامل سري"))
        {
            defaultPermissions.Add(PermissionNames.PrivateOperations);
        }
    }

    foreach (var permission in defaultPermissions)
    {
        if (!existingPermissionClaims.Contains(permission))
        {
            await userManager.AddClaimAsync(user, new Claim(PermissionNames.ClaimType, permission));
        }
    }
}

app.Run();
