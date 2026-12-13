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
        builder.Entity<Category>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        builder.Entity<Product>().Property(x => x.LegacyCategory)
            .HasColumnName("Category")
            .HasMaxLength(100)
            .IsRequired();

        builder.Entity<Operation>().Property(x => x.OperationDate).IsRequired();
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
            t.HasCheckConstraint("CK_Operations_Bank2_SaleOnly", "[Type] = 1 OR [Bank2Amount] = 0");
            t.HasCheckConstraint("CK_Operations_Type_Range", "[Type] >= 0 AND [Type] <= 4");
            t.HasCheckConstraint("CK_Operations_Category_NotEmpty", "LTRIM(RTRIM([Category])) <> ''");
            t.HasCheckConstraint("CK_Operations_RepaymentCreditZero", "[Type] NOT IN (3, 4) OR [CreditAmount] = 0");
        });

        builder.Entity<Product>().ToTable(t =>
        {
            t.HasCheckConstraint("CK_Products_Name_NotEmpty", "LTRIM(RTRIM([Name])) <> ''");
            t.HasCheckConstraint("CK_Products_Category_NotEmpty", "LTRIM(RTRIM([Category])) <> ''");
            t.HasCheckConstraint("CK_Products_Price_NonNegative", "[Price] >= 0");
        });

        builder.Entity<Product>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Category>().HasIndex(x => x.Name).IsUnique();
        builder.Entity<Category>().HasIndex(x => x.SortOrder);
        builder.Entity<Operation>().HasIndex(x => x.OperationDate);
        builder.Entity<Operation>().HasIndex(x => new { x.Type, x.OperationDate, x.IsDeleted });
        builder.Entity<Product>().HasIndex(x => new { x.CategoryId, x.Name });
    }
}
