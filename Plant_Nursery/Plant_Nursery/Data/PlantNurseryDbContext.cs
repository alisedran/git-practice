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

    public DbSet<FinancialYear> FinancialYears => Set<FinancialYear>();

    public DbSet<FinancialPeriod> FinancialPeriods => Set<FinancialPeriod>();

    public DbSet<FinancialPeriodExpense> FinancialPeriodExpenses => Set<FinancialPeriodExpense>();

    public DbSet<FinancialPeriodSupplierBalance> FinancialPeriodSupplierBalances => Set<FinancialPeriodSupplierBalance>();

    public DbSet<FinancialPeriodCustomerBalance> FinancialPeriodCustomerBalances => Set<FinancialPeriodCustomerBalance>();

    public DbSet<FinancialPeriodAction> FinancialPeriodActions => Set<FinancialPeriodAction>();

    public DbSet<BusinessDocument> BusinessDocuments => Set<BusinessDocument>();

    public DbSet<BusinessDocumentLine> BusinessDocumentLines => Set<BusinessDocumentLine>();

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
        builder.Entity<FinancialPeriodExpense>().Property(x => x.DefaultAmount).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodExpense>().Property(x => x.CarriedAmount).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodExpense>().Property(x => x.ExpectedAmount).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodExpense>().Property(x => x.UnpaidClosingAmount).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodExpense>().Property(x => x.IsReviewed).HasDefaultValue(false);
        builder.Entity<FinancialPeriodSupplierBalance>().Property(x => x.OpeningBalance).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodCustomerBalance>().Property(x => x.OpeningBalance).HasPrecision(18, 2);
        builder.Entity<BusinessDocument>().Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Entity<BusinessDocument>().Property(x => x.Number).HasMaxLength(40).IsRequired();
        builder.Entity<BusinessDocument>().Property(x => x.IssueDate).HasColumnType("date");
        builder.Entity<BusinessDocument>().Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
        builder.Entity<BusinessDocument>().Property(x => x.CustomerPhoneNumber).HasMaxLength(30);
        builder.Entity<BusinessDocument>().Property(x => x.TotalAmount).HasPrecision(18, 2);
        builder.Entity<BusinessDocument>().Property(x => x.TotalInWords).HasMaxLength(300);
        builder.Entity<BusinessDocument>().Property(x => x.Notes).HasMaxLength(500);
        builder.Entity<BusinessDocument>().Property(x => x.CreatedBy).HasMaxLength(256).IsRequired();
        builder.Entity<BusinessDocument>().Property(x => x.IsDeleted).HasDefaultValue(false).IsConcurrencyToken();
        builder.Entity<BusinessDocumentLine>().Property(x => x.Description).HasMaxLength(200).IsRequired();
        builder.Entity<BusinessDocumentLine>().Property(x => x.Quantity).HasPrecision(18, 3);
        builder.Entity<BusinessDocumentLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        builder.Entity<BusinessDocumentLine>().Property(x => x.LineTotal).HasPrecision(18, 2);
        builder.Entity<FinancialPeriodAction>().Property(x => x.Action).HasMaxLength(32).IsRequired();
        builder.Entity<FinancialPeriodAction>().Property(x => x.UserName).HasMaxLength(256).IsRequired();
        builder.Entity<FinancialPeriodAction>().Property(x => x.Reason).HasMaxLength(300);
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
            .HasOne(x => x.FinancialPeriod)
            .WithMany(x => x.Operations)
            .HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Operation>().HasIndex(x => new { x.FinancialPeriodId, x.OperationDate });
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
        builder.Entity<FinancialPeriod>()
            .HasOne(x => x.FinancialYear)
            .WithMany(x => x.Periods)
            .HasForeignKey(x => x.FinancialYearId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodExpense>()
            .HasOne(x => x.FinancialPeriod)
            .WithMany(x => x.Expenses)
            .HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodExpense>()
            .HasOne(x => x.ExpenseCategory)
            .WithMany()
            .HasForeignKey(x => x.ExpenseCategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodSupplierBalance>()
            .HasOne(x => x.FinancialPeriod)
            .WithMany(x => x.SupplierBalances)
            .HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodSupplierBalance>()
            .HasOne(x => x.Supplier)
            .WithMany()
            .HasForeignKey(x => x.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodCustomerBalance>()
            .HasOne(x => x.FinancialPeriod)
            .WithMany(x => x.CustomerBalances)
            .HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodCustomerBalance>()
            .HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinancialPeriodAction>()
            .HasOne(x => x.FinancialPeriod)
            .WithMany()
            .HasForeignKey(x => x.FinancialPeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<BusinessDocument>()
            .HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.Entity<BusinessDocument>()
            .HasMany(x => x.Lines)
            .WithOne(x => x.BusinessDocument)
            .HasForeignKey(x => x.BusinessDocumentId)
            .OnDelete(DeleteBehavior.Cascade);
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
            t.HasCheckConstraint("CK_Operations_RepaymentCreditZero", "[TypeCode] NOT IN (N'Withdrawal', N'Repayment', N'CustomerCollection') OR [CreditAmount] = 0");
            t.HasCheckConstraint("CK_Operations_SupplierType", "[SupplierId] IS NULL OR [TypeCode] = N'Purchase' OR ([TypeCode] = N'Repayment' AND [OperationCategoryId] IS NOT NULL)");
            t.HasCheckConstraint("CK_Operations_CustomerType", "[CustomerId] IS NULL OR [TypeCode] IN (N'Sale', N'CustomerCollection')");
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
        builder.Entity<FinancialYear>().ToTable(t =>
            t.HasCheckConstraint("CK_FinancialYears_Year", "[Year] BETWEEN 2000 AND 9999"));
        builder.Entity<FinancialPeriod>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_FinancialPeriods_PeriodNumber", "[PeriodNumber] BETWEEN 1 AND 12");
            t.HasCheckConstraint("CK_FinancialPeriods_DateRange", "[StartDate] <= [EndDate]");
        });
        builder.Entity<FinancialPeriodExpense>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_FinancialPeriodExpenses_Amounts", "[DefaultAmount] >= 0 AND [CarriedAmount] >= 0 AND [ExpectedAmount] >= 0 AND [UnpaidClosingAmount] >= 0");
        });
        builder.Entity<FinancialPeriodSupplierBalance>().ToTable(t =>
            t.HasCheckConstraint("CK_FinancialPeriodSupplierBalances_OpeningBalance", "[OpeningBalance] >= 0"));
        builder.Entity<FinancialPeriodCustomerBalance>().ToTable(t =>
            t.HasCheckConstraint("CK_FinancialPeriodCustomerBalances_OpeningBalance", "[OpeningBalance] >= 0"));
        builder.Entity<FinancialPeriodAction>().ToTable(t =>
            t.HasCheckConstraint("CK_FinancialPeriodActions_Action_NotEmpty", "LTRIM(RTRIM([Action])) <> ''"));
        builder.Entity<BusinessDocument>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_BusinessDocuments_Type", "[Type] IN (N'Invoice', N'Quotation')");
            t.HasCheckConstraint("CK_BusinessDocuments_Number_NotEmpty", "LTRIM(RTRIM([Number])) <> ''");
            t.HasCheckConstraint("CK_BusinessDocuments_TotalAmount", "[TotalAmount] >= 0");
        });
        builder.Entity<BusinessDocumentLine>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_BusinessDocumentLines_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_BusinessDocumentLines_UnitPrice", "[UnitPrice] >= 0");
            t.HasCheckConstraint("CK_BusinessDocumentLines_LineTotal", "[LineTotal] >= 0");
            t.HasCheckConstraint("CK_BusinessDocumentLines_SortOrder", "[SortOrder] >= 0");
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
        builder.Entity<FinancialYear>().HasIndex(x => x.Year).IsUnique();
        builder.Entity<FinancialPeriod>()
            .HasIndex(x => new { x.FinancialYearId, x.PeriodNumber })
            .IsUnique();
        builder.Entity<FinancialPeriod>()
            .HasIndex(x => x.IsOpen)
            .IsUnique()
            .HasFilter("[IsOpen] = 1")
            .HasDatabaseName("IX_FinancialPeriods_OnlyOneOpen");
        builder.Entity<FinancialPeriodExpense>()
            .HasIndex(x => new { x.FinancialPeriodId, x.ExpenseCategoryId })
            .IsUnique()
            .HasDatabaseName("IX_FinancialPeriodExpenses_Period_Category");
        builder.Entity<FinancialPeriodSupplierBalance>()
            .HasIndex(x => new { x.FinancialPeriodId, x.SupplierId })
            .IsUnique()
            .HasDatabaseName("IX_FinancialPeriodSupplierBalances_Period_Supplier");
        builder.Entity<FinancialPeriodCustomerBalance>()
            .HasIndex(x => new { x.FinancialPeriodId, x.CustomerId })
            .IsUnique()
            .HasDatabaseName("IX_FinancialPeriodCustomerBalances_Period_Customer");
        builder.Entity<FinancialPeriodAction>().HasIndex(x => new { x.FinancialPeriodId, x.OccurredAt });
        builder.Entity<BusinessDocument>()
            .HasIndex(x => new { x.Type, x.Number })
            .IsUnique()
            .HasDatabaseName("IX_BusinessDocuments_Type_Number");
        builder.Entity<BusinessDocument>().HasIndex(x => x.IssueDate);
        builder.Entity<BusinessDocumentLine>()
            .HasIndex(x => new { x.BusinessDocumentId, x.SortOrder })
            .HasDatabaseName("IX_BusinessDocumentLines_Document_SortOrder");
        builder.Entity<FinancialYear>()
            .HasIndex(x => x.IsOpen)
            .IsUnique()
            .HasFilter("[IsOpen] = 1")
            .HasDatabaseName("IX_FinancialYears_OnlyOneOpen");
        builder.Entity<Category>().HasIndex(x => x.SortOrder);
        builder.Entity<Operation>().HasIndex(x => x.OperationDate);
        builder.Entity<Operation>().HasIndex(x => new { x.TypeCode, x.OperationDate, x.IsDeleted });
        builder.Entity<Product>().HasIndex(x => new { x.CategoryId, x.Name });
    }
}
