using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Plant_Nursery.Models;

namespace Plant_Nursery.Data;

public sealed class PlantNurseryDbContext(DbContextOptions<PlantNurseryDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    /// <summary>
    /// مجموعة التصنيفات الرئيسية للمنتجات والخدمات.
    /// </summary>
    public DbSet<Category> Categories => Set<Category>();

    /// <summary>
    /// مجموعة السلع والخدمات المستخدمة في واجهة المحل وتصنيفات العمليات.
    /// </summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>
    /// مجموعة السجلات المالية الموحدة للمشتريات والمبيعات والمصروفات والسحوبات والتسديدات.
    /// </summary>
    public DbSet<Operation> Operations => Set<Operation>();

    public DbSet<DailyOperationSheet> DailyOperationSheets => Set<DailyOperationSheet>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Worker> Workers => Set<Worker>();

    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();

    public DbSet<MonthlyExpenseDefault> MonthlyExpenseDefaults => Set<MonthlyExpenseDefault>();

    public DbSet<OperationTypeDefinition> OperationTypes => Set<OperationTypeDefinition>();

    public DbSet<OperationCategory> OperationCategories => Set<OperationCategory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // تهيئة Identity أولًا حتى لا تتعارض الجداول الأساسية مع جداول الهوية.
        base.OnModelCreating(builder);

        // الأرقام تحفظ بدقة مناسبة للقيم المالية السورية.
        builder.Entity<Operation>().Property(x => x.CashAmount).HasPrecision(18, 2);
        builder.Entity<Operation>().Property(x => x.BankAmount).HasPrecision(18, 2);
        builder.Entity<Operation>().Property(x => x.Bank2Amount).HasPrecision(18, 2);
        builder.Entity<Operation>().Property(x => x.CreditAmount).HasPrecision(18, 2);
        builder.Entity<Operation>().Property(x => x.TabbyAmount).HasPrecision(18, 2);
        builder.Entity<Operation>().Property(x => x.TamaraAmount).HasPrecision(18, 2);
        builder.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);
        builder.Entity<MonthlyExpenseDefault>().Property(x => x.Amount).HasPrecision(18, 2);
        builder.Entity<Category>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<Supplier>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<Customer>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<Worker>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<Supplier>().Property(x => x.PhoneNumber).HasMaxLength(30);
        builder.Entity<Customer>().Property(x => x.PhoneNumber).HasMaxLength(30);
        builder.Entity<Worker>().Property(x => x.PhoneNumber).HasMaxLength(30);
        builder.Entity<ExpenseCategory>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<OperationTypeDefinition>().Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Entity<OperationTypeDefinition>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<OperationCategory>().Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Entity<OperationCategory>().Property(x => x.OperationTypeCode).HasMaxLength(32).IsRequired();
        builder.Entity<OperationCategory>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<Product>().Property(x => x.LegacyCategory)
            .HasColumnName("Category")
            .HasMaxLength(100)
            .IsRequired();

        builder.Entity<Operation>().Property(x => x.OperationDate).IsRequired();
        builder.Entity<Operation>().Property(x => x.TypeCode).HasMaxLength(32).IsRequired();
        builder.Entity<Operation>()
            .HasOne(x => x.OperationTypeDefinition)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.TypeCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>()
            .HasOne(x => x.DailyOperationSheet)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.DailyOperationSheetId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.DailyOperationSheetId);
        builder.Entity<Operation>()
            .HasOne(x => x.ProductCategory)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.ProductCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.ProductCategoryId);
        builder.Entity<Operation>()
            .HasOne(x => x.Supplier)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.SupplierId);
        builder.Entity<Operation>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.CustomerId);
        builder.Entity<Operation>()
            .HasOne(x => x.Worker)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.WorkerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.WorkerId);
        builder.Entity<Operation>()
            .HasOne(x => x.ExpenseCategory)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.ExpenseCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.ExpenseCategoryId);
        builder.Entity<Operation>()
            .HasOne(x => x.OperationCategory)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.OperationCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => x.OperationCategoryId);
        builder.Entity<OperationCategory>()
            .HasOne(x => x.OperationType)
            .WithMany(x => x.Categories)
            .HasForeignKey(x => x.OperationTypeCode)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<MonthlyExpenseDefault>()
            .HasOne(x => x.ExpenseCategory)
            .WithMany(x => x.MonthlyDefaults)
            .HasForeignKey(x => x.ExpenseCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<DailyOperationSheet>().Property(x => x.OperationDate).HasColumnType("date");
        builder.Entity<DailyOperationSheet>().Property(x => x.CreatedBy).HasMaxLength(256).IsRequired();
        builder.Entity<DailyOperationSheet>().Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Entity<DailyOperationSheet>().HasIndex(x => x.OperationDate).IsUnique();
        builder.Entity<Operation>().Property(x => x.Description).HasMaxLength(300).IsRequired(false);
        builder.Entity<Operation>().Property(x => x.Category).HasMaxLength(100).IsRequired();
        builder.Entity<Operation>().Property(x => x.Party).HasMaxLength(200);
        builder.Entity<Operation>().Property(x => x.CreatedBy).HasMaxLength(256).IsRequired();
        builder.Entity<Operation>().Property(x => x.UpdatedBy).HasMaxLength(256);
        builder.Entity<Product>().Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Entity<Product>()
            .HasOne(x => x.Category)
            .WithMany(x => x.Products)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // قيود تتكامل مع قيود SQL وتمنع القيم المالية أو الأنواع غير المعروفة من التطبيق.
        builder.Entity<Operation>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Operations_CashAmount_NonNegative", "[CashAmount] >= 0");
            t.HasCheckConstraint("CK_Operations_BankAmount_NonNegative", "[BankAmount] >= 0");
            t.HasCheckConstraint("CK_Operations_Bank2Amount_NonNegative", "[Bank2Amount] >= 0");
            t.HasCheckConstraint("CK_Operations_CreditAmount_NonNegative", "[CreditAmount] >= 0");
            t.HasCheckConstraint("CK_Operations_TabbyAmount_NonNegative", "[TabbyAmount] >= 0");
            t.HasCheckConstraint("CK_Operations_TamaraAmount_NonNegative", "[TamaraAmount] >= 0");
            t.HasCheckConstraint("CK_Operations_TotalPositive", "[CashAmount] + [BankAmount] + [Bank2Amount] + [CreditAmount] + [TabbyAmount] + [TamaraAmount] > 0");
            t.HasCheckConstraint("CK_Operations_TypeCode_NotEmpty", "LTRIM(RTRIM([TypeCode])) <> ''");
            t.HasCheckConstraint("CK_Operations_Bank2_SaleOnly", "[TypeCode] = N'Sale' OR [Bank2Amount] = 0");
            t.HasCheckConstraint("CK_Operations_Category_NotEmpty", "LTRIM(RTRIM([Category])) <> ''");
            t.HasCheckConstraint("CK_Operations_RepaymentCreditZero", "[TypeCode] NOT IN (N'Withdrawal', N'Repayment') OR [CreditAmount] = 0");
            t.HasCheckConstraint("CK_Operations_SupplierType", "[SupplierId] IS NULL OR [TypeCode] = N'Purchase' OR ([TypeCode] = N'Repayment' AND [OperationCategoryId] IS NOT NULL)");
            t.HasCheckConstraint("CK_Operations_CustomerType", "[CustomerId] IS NULL OR [TypeCode] = N'Sale'");
            t.HasCheckConstraint("CK_Operations_WorkerType", "[WorkerId] IS NULL OR ([TypeCode] = N'Withdrawal' AND [OperationCategoryId] IS NOT NULL)");
            t.HasCheckConstraint("CK_Operations_ExpenseCategoryType", "[ExpenseCategoryId] IS NULL OR [TypeCode] = N'Expense'");
        });

        builder.Entity<OperationTypeDefinition>().ToTable(t =>
            t.HasCheckConstraint("CK_OperationTypes_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''"));
        builder.Entity<OperationCategory>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_OperationCategories_Code_NotEmpty", "LTRIM(RTRIM([Code])) <> ''");
            t.HasCheckConstraint("CK_OperationCategories_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''");
            t.HasCheckConstraint("CK_OperationCategories_SortOrder_NonNegative", "[SortOrder] >= 0");
        });
        builder.Entity<Supplier>().ToTable(t =>
            t.HasCheckConstraint("CK_Suppliers_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''"));
        builder.Entity<Customer>().ToTable(t =>
            t.HasCheckConstraint("CK_Customers_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''"));
        builder.Entity<Worker>().ToTable(t =>
            t.HasCheckConstraint("CK_Workers_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''"));
        builder.Entity<ExpenseCategory>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_ExpenseCategories_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''");
            t.HasCheckConstraint("CK_ExpenseCategories_SortOrder_NonNegative", "[SortOrder] >= 0");
        });
        builder.Entity<MonthlyExpenseDefault>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_MonthlyExpenseDefaults_MonthNumber", "[MonthNumber] BETWEEN 1 AND 12");
            t.HasCheckConstraint("CK_MonthlyExpenseDefaults_Amount", "[Amount] >= 0");
        });

        builder.Entity<Product>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Products_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''");
            t.HasCheckConstraint("CK_Products_Category_NotEmpty", "LTRIM(RTRIM([Category])) <> ''");
            t.HasCheckConstraint("CK_Products_Price_NonNegative", "[Price] >= 0");
        });

        builder.Entity<Product>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Customer>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<OperationTypeDefinition>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<OperationTypeDefinition>().HasIndex(x => x.LegacyValue).IsUnique().HasFilter("[LegacyValue] IS NOT NULL");
        builder.Entity<OperationTypeDefinition>().HasIndex(x => x.SortOrder);
        builder.Entity<OperationCategory>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<OperationCategory>().HasIndex(x => new { x.OperationTypeCode, x.Name }).IsUnique();
        builder.Entity<OperationCategory>().HasIndex(x => new { x.OperationTypeCode, x.SortOrder });
        builder.Entity<Supplier>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Worker>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<ExpenseCategory>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<MonthlyExpenseDefault>()
            .HasIndex(x => new { x.ExpenseCategoryId, x.MonthNumber })
            .IsUnique();
        builder.Entity<Category>().HasIndex(x => x.SortOrder);
        builder.Entity<Operation>().HasIndex(x => x.OperationDate);
        builder.Entity<Operation>().HasIndex(x => new { x.TypeCode, x.OperationDate, x.IsDeleted });
        builder.Entity<Product>().HasIndex(x => new { x.CategoryId, x.Name });
    }
}
