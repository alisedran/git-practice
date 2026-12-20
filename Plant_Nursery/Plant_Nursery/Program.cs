using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using System.Security.Claims;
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

if (!app.Environment.IsProduction())
{
    await InitializeDatabaseAsync();
}

async Task InitializeDatabaseAsync()
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PlantNurseryDbContext>();
    await EnsureConfidentialDataIsWithinApprovedWindowAsync(db);
    await ReferenceDataBootstrapper.InitializeAsync(db, app.Environment.ContentRootPath);
    await BusinessDocumentBootstrapper.InitializeAsync(db);
    await EnsureDatabaseIntegrityAsync(db);

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var roleName in new[] { "مدير", "عامل" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var legacyPrivateRole = await roleManager.FindByNameAsync("عامل خاص");
    if (legacyPrivateRole is not null)
    {
        foreach (var user in await userManager.GetUsersInRoleAsync("عامل خاص"))
        {
            if (!await userManager.IsInRoleAsync(user, "عامل"))
            {
                var addWorkerRole = await userManager.AddToRoleAsync(user, "عامل");
                if (!addWorkerRole.Succeeded)
                {
                    throw new InvalidOperationException("تعذر تحويل مستخدم من دور عامل خاص إلى عامل.");
                }
            }

            var removeLegacyRole = await userManager.RemoveFromRoleAsync(user, "عامل خاص");
            if (!removeLegacyRole.Succeeded)
            {
                throw new InvalidOperationException("تعذر إزالة دور عامل خاص من مستخدم.");
            }
        }

        var deleteLegacyRole = await roleManager.DeleteAsync(legacyPrivateRole);
        if (!deleteLegacyRole.Succeeded)
        {
            throw new InvalidOperationException("تعذر حذف دور عامل خاص.");
        }
    }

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
        var legacyPermissionClaims = (await userManager.GetClaimsAsync(user))
            .Where(claim => claim.Type == PermissionNames.ClaimType && claim.Value == "PrivateOperations")
            .ToList();
        if (legacyPermissionClaims.Count > 0)
        {
            var removeLegacyClaims = await userManager.RemoveClaimsAsync(user, legacyPermissionClaims);
            if (!removeLegacyClaims.Succeeded)
            {
                throw new InvalidOperationException("تعذر إزالة صلاحية العمليات الخاصة.");
            }
        }

        await EnsureUserPermissionsAsync(userManager, roleManager, user);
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
    await EnsureConfidentialDataIsWithinApprovedWindowAsync(db);

    // يضيف الأعمدة والقيود والفهارس المفقودة للقاعدة المنشأة سابقًا دون الاعتماد على ترحيلات خارجية.
    var statements = new[]
    {
        """
        IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
            CREATE TABLE [dbo].[Categories] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Categories] PRIMARY KEY,
                [Name] nvarchar(100) NOT NULL,
                [SortOrder] int NOT NULL
            );
        """,
        """
        IF OBJECT_ID(N'dbo.Suppliers', N'U') IS NULL
            CREATE TABLE [dbo].[Suppliers] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Suppliers] PRIMARY KEY,
                [Name] nvarchar(200) NOT NULL,
                [IsActive] bit NOT NULL CONSTRAINT [DF_Suppliers_IsActive] DEFAULT(CAST(1 AS bit))
            );
        IF OBJECT_ID(N'dbo.Customers', N'U') IS NULL
            CREATE TABLE [dbo].[Customers] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Customers] PRIMARY KEY,
                [Name] nvarchar(200) NOT NULL,
                [IsActive] bit NOT NULL CONSTRAINT [DF_Customers_IsActive] DEFAULT(CAST(1 AS bit))
            );
        IF OBJECT_ID(N'dbo.Workers', N'U') IS NULL
            CREATE TABLE [dbo].[Workers] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Workers] PRIMARY KEY,
                [Name] nvarchar(200) NOT NULL,
                [IsActive] bit NOT NULL CONSTRAINT [DF_Workers_IsActive] DEFAULT(CAST(1 AS bit))
            );
        IF COL_LENGTH('dbo.Suppliers', 'PhoneNumber') IS NULL
            ALTER TABLE [dbo].[Suppliers] ADD [PhoneNumber] nvarchar(30) NULL;
        IF COL_LENGTH('dbo.Customers', 'PhoneNumber') IS NULL
            ALTER TABLE [dbo].[Customers] ADD [PhoneNumber] nvarchar(30) NULL;
        IF COL_LENGTH('dbo.Workers', 'PhoneNumber') IS NULL
            ALTER TABLE [dbo].[Workers] ADD [PhoneNumber] nvarchar(30) NULL;
        IF OBJECT_ID(N'dbo.ExpenseCategories', N'U') IS NULL
            CREATE TABLE [dbo].[ExpenseCategories] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_ExpenseCategories] PRIMARY KEY,
                [Name] nvarchar(100) NOT NULL,
                [SortOrder] int NOT NULL,
                [IsActive] bit NOT NULL CONSTRAINT [DF_ExpenseCategories_IsActive] DEFAULT(CAST(1 AS bit))
            );
        IF OBJECT_ID(N'dbo.MonthlyExpenseDefaults', N'U') IS NULL
            CREATE TABLE [dbo].[MonthlyExpenseDefaults] (
                [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_MonthlyExpenseDefaults] PRIMARY KEY,
                [ExpenseCategoryId] int NOT NULL,
                [MonthNumber] int NOT NULL,
                [Amount] decimal(18,2) NOT NULL,
                CONSTRAINT [FK_MonthlyExpenseDefaults_ExpenseCategories_ExpenseCategoryId]
                    FOREIGN KEY ([ExpenseCategoryId]) REFERENCES [dbo].[ExpenseCategories] ([Id]),
                CONSTRAINT [CK_MonthlyExpenseDefaults_MonthNumber] CHECK ([MonthNumber] BETWEEN 1 AND 12),
                CONSTRAINT [CK_MonthlyExpenseDefaults_Amount] CHECK ([Amount] >= 0)
            );
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'SupplierId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [SupplierId] int NULL;
        IF COL_LENGTH('dbo.Operations', 'CustomerId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [CustomerId] int NULL;
        IF COL_LENGTH('dbo.Operations', 'WorkerId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [WorkerId] int NULL;
        IF COL_LENGTH('dbo.Operations', 'ExpenseCategoryId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [ExpenseCategoryId] int NULL;
        UPDATE operation
        SET [ExpenseCategoryId] = category.[Id]
        FROM [dbo].[Operations] operation
        INNER JOIN [dbo].[ExpenseCategories] category ON category.[Name] = operation.[Category]
        WHERE operation.[TypeCode] = N'Expense' AND operation.[ExpenseCategoryId] IS NULL;
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_Suppliers_SupplierId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_Suppliers_SupplierId]
                FOREIGN KEY ([SupplierId]) REFERENCES [dbo].[Suppliers] ([Id]);
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_Customers_CustomerId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_Customers_CustomerId]
                FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers] ([Id]);
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_Workers_WorkerId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_Workers_WorkerId]
                FOREIGN KEY ([WorkerId]) REFERENCES [dbo].[Workers] ([Id]);
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_ExpenseCategories_ExpenseCategoryId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_ExpenseCategories_ExpenseCategoryId]
                FOREIGN KEY ([ExpenseCategoryId]) REFERENCES [dbo].[ExpenseCategories] ([Id]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Suppliers_Name')
            CREATE UNIQUE INDEX [IX_Suppliers_Name] ON [dbo].[Suppliers] ([Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Customers_Name')
            CREATE UNIQUE INDEX [IX_Customers_Name] ON [dbo].[Customers] ([Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Workers_Name')
            CREATE UNIQUE INDEX [IX_Workers_Name] ON [dbo].[Workers] ([Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_ExpenseCategories_Name')
            CREATE UNIQUE INDEX [IX_ExpenseCategories_Name] ON [dbo].[ExpenseCategories] ([Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_MonthlyExpenseDefaults_ExpenseCategoryId_MonthNumber')
            CREATE UNIQUE INDEX [IX_MonthlyExpenseDefaults_ExpenseCategoryId_MonthNumber]
                ON [dbo].[MonthlyExpenseDefaults] ([ExpenseCategoryId], [MonthNumber]);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_MonthlyExpenseDefaults_MonthNumber')
            ALTER TABLE [dbo].[MonthlyExpenseDefaults] ADD CONSTRAINT [CK_MonthlyExpenseDefaults_MonthNumber]
                CHECK ([MonthNumber] BETWEEN 1 AND 12);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_MonthlyExpenseDefaults_Amount')
            ALTER TABLE [dbo].[MonthlyExpenseDefaults] ADD CONSTRAINT [CK_MonthlyExpenseDefaults_Amount]
                CHECK ([Amount] >= 0);
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Suppliers_Name_NotEmpty')
            ALTER TABLE [dbo].[Suppliers] ADD CONSTRAINT [CK_Suppliers_Name_NotEmpty]
                CHECK (LTRIM(RTRIM([Name])) <> '');
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Customers_Name_NotEmpty')
            ALTER TABLE [dbo].[Customers] ADD CONSTRAINT [CK_Customers_Name_NotEmpty]
                CHECK (LTRIM(RTRIM([Name])) <> '');
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Workers_Name_NotEmpty')
            ALTER TABLE [dbo].[Workers] ADD CONSTRAINT [CK_Workers_Name_NotEmpty]
                CHECK (LTRIM(RTRIM([Name])) <> '');
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_ExpenseCategories_Name_NotEmpty')
            ALTER TABLE [dbo].[ExpenseCategories] ADD CONSTRAINT [CK_ExpenseCategories_Name_NotEmpty]
                CHECK (LTRIM(RTRIM([Name])) <> '');
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_ExpenseCategories_SortOrder_NonNegative')
            ALTER TABLE [dbo].[ExpenseCategories] ADD CONSTRAINT [CK_ExpenseCategories_SortOrder_NonNegative]
                CHECK ([SortOrder] >= 0);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_SupplierId')
            CREATE INDEX [IX_Operations_SupplierId] ON [dbo].[Operations] ([SupplierId]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_CustomerId')
            CREATE INDEX [IX_Operations_CustomerId] ON [dbo].[Operations] ([CustomerId]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_WorkerId')
            CREATE INDEX [IX_Operations_WorkerId] ON [dbo].[Operations] ([WorkerId]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_ExpenseCategoryId')
            CREATE INDEX [IX_Operations_ExpenseCategoryId] ON [dbo].[Operations] ([ExpenseCategoryId]);
        """,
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
        IF COL_LENGTH('dbo.Operations', 'Bank2Amount') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [Bank2Amount] decimal(18,2) NOT NULL CONSTRAINT [DF_Operations_Bank2Amount] DEFAULT((0));
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'IsConfidential') IS NOT NULL
        BEGIN
            EXEC(N'
                IF EXISTS (
                    SELECT 1
                    FROM [dbo].[Operations]
                    WHERE [IsConfidential] = 1
                        AND (
                            [OperationDate] IS NULL
                            OR [OperationDate] < DATEADD(day, -2, GETDATE())
                            OR [OperationDate] > GETDATE()
                        )
                )
                BEGIN
                    ;THROW 51002, ''Confidential operations outside the approved two-day window require review.'', 1;
                END;
                DELETE FROM [dbo].[Operations]
                WHERE [IsConfidential] = 1
                    AND [OperationDate] >= DATEADD(day, -2, GETDATE())
                    AND [OperationDate] <= GETDATE();');
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_IsConfidential')
                DROP INDEX [IX_Operations_IsConfidential] ON [dbo].[Operations];
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_OperationDate_IsDeleted_IsConfidential')
                DROP INDEX [IX_Operations_OperationDate_IsDeleted_IsConfidential] ON [dbo].[Operations];
            DECLARE @confidentialDefault sysname;
            SELECT @confidentialDefault = [name]
            FROM sys.default_constraints
            WHERE [parent_object_id] = OBJECT_ID(N'dbo.Operations')
                AND [parent_column_id] = COLUMNPROPERTY(OBJECT_ID(N'dbo.Operations'), N'IsConfidential', 'ColumnId');
            IF @confidentialDefault IS NOT NULL
            BEGIN
                DECLARE @dropConfidentialDefaultSql nvarchar(max) =
                    N'ALTER TABLE [dbo].[Operations] DROP CONSTRAINT ' + QUOTENAME(@confidentialDefault);
                EXEC sp_executesql @dropConfidentialDefaultSql;
            END;
            ALTER TABLE [dbo].[Operations] DROP COLUMN [IsConfidential];
        END;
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
        DECLARE @isServiceDefaultConstraint sysname;
        SELECT @isServiceDefaultConstraint = constraintDefinition.[name]
        FROM sys.default_constraints constraintDefinition
        INNER JOIN sys.columns columnDefinition
            ON columnDefinition.[object_id] = constraintDefinition.[parent_object_id]
            AND columnDefinition.[column_id] = constraintDefinition.[parent_column_id]
        WHERE constraintDefinition.[parent_object_id] = OBJECT_ID(N'dbo.Products')
            AND columnDefinition.[name] = N'IsService';
        IF @isServiceDefaultConstraint IS NOT NULL
        BEGIN
            DECLARE @dropConstraintSql nvarchar(max) =
                N'ALTER TABLE [dbo].[Products] DROP CONSTRAINT ' + QUOTENAME(@isServiceDefaultConstraint);
            EXEC sp_executesql @dropConstraintSql;
        END;
        IF COL_LENGTH('dbo.Products', 'IsService') IS NOT NULL
            EXEC(N'ALTER TABLE [dbo].[Products] DROP COLUMN [IsService]');
        """,
        """
        IF COL_LENGTH('dbo.Products', 'CategoryId') IS NULL
            ALTER TABLE [dbo].[Products] ADD [CategoryId] int NULL;
        """,
        """
        IF EXISTS (
            SELECT 1 FROM sys.columns
            WHERE object_id = OBJECT_ID(N'dbo.Products') AND name = N'CategoryId' AND is_nullable = 1
        )
            ALTER TABLE [dbo].[Products] ALTER COLUMN [CategoryId] int NOT NULL;
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Products_Categories_CategoryId')
            ALTER TABLE [dbo].[Products] ADD CONSTRAINT [FK_Products_Categories_CategoryId]
                FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([Id]);
        """,
        """
        IF COL_LENGTH('dbo.Operations', 'ProductCategoryId') IS NULL
            ALTER TABLE [dbo].[Operations] ADD [ProductCategoryId] int NULL;
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_Categories_ProductCategoryId')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_Categories_ProductCategoryId]
                FOREIGN KEY ([ProductCategoryId]) REFERENCES [dbo].[Categories] ([Id]);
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
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Bank2Amount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Bank2Amount_NonNegative] CHECK ([Bank2Amount] >= 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_CreditAmount_NonNegative')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_CreditAmount_NonNegative] CHECK ([CreditAmount] >= 0);
        """,
        """
        IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TotalPositive')
            ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_TotalPositive];
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TotalPositive')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_TotalPositive] CHECK ([CashAmount] + [BankAmount] + [Bank2Amount] + [CreditAmount] + [TabbyAmount] + [TamaraAmount] > 0);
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
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Bank2_SaleOnly')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Bank2_SaleOnly] CHECK ([TypeCode] = N'Sale' OR [Bank2Amount] = 0);
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Category_NotEmpty')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Category_NotEmpty] CHECK (LTRIM(RTRIM([Category])) <> '');
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_RepaymentCreditZero')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_RepaymentCreditZero] CHECK ([TypeCode] NOT IN (N'Withdrawal', N'Repayment') OR [CreditAmount] = 0);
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
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_Bank2Amount')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_Bank2Amount] DEFAULT((0)) FOR [Bank2Amount];
        """,
        """
        IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name='DF_Operations_CreditAmount')
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [DF_Operations_CreditAmount] DEFAULT((0)) FOR [CreditAmount];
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
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_TypeCode_OperationDate_IsDeleted')
            CREATE INDEX [IX_Operations_TypeCode_OperationDate_IsDeleted] ON [dbo].[Operations] ([TypeCode], [OperationDate], [IsDeleted]);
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
        IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Products_Category_Name')
            DROP INDEX [IX_Products_Category_Name] ON [dbo].[Products];
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Products_CategoryId_Name')
            CREATE INDEX [IX_Products_CategoryId_Name] ON [dbo].[Products] ([CategoryId], [Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Categories_Name')
            CREATE UNIQUE INDEX [IX_Categories_Name] ON [dbo].[Categories] ([Name]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Categories_SortOrder')
            CREATE INDEX [IX_Categories_SortOrder] ON [dbo].[Categories] ([SortOrder]);
        IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_ProductCategoryId')
            CREATE INDEX [IX_Operations_ProductCategoryId] ON [dbo].[Operations] ([ProductCategoryId]);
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
        defaultPermissions.UnionWith(PermissionNames.DefaultEmployeePermissions);
    }

    foreach (var permission in defaultPermissions)
    {
        if (!existingPermissionClaims.Contains(permission))
        {
            await userManager.AddClaimAsync(user, new Claim(PermissionNames.ClaimType, permission));
        }
    }
}

async Task EnsureConfidentialDataIsWithinApprovedWindowAsync(PlantNurseryDbContext db)
{
    await db.Database.ExecuteSqlRawAsync(
        """
        IF COL_LENGTH('dbo.Operations', 'IsConfidential') IS NOT NULL
            EXEC(N'
                IF EXISTS (
                    SELECT 1
                    FROM [dbo].[Operations]
                    WHERE [IsConfidential] = 1
                        AND (
                            [OperationDate] IS NULL
                            OR [OperationDate] < DATEADD(day, -2, GETDATE())
                            OR [OperationDate] > GETDATE()
                        )
                )
                BEGIN
                    ;THROW 51002, ''Confidential operations outside the approved two-day window require review.'', 1;
                END;');
        """);
}

app.Run();
