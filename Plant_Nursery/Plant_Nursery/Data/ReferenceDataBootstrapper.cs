using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Models;

namespace Plant_Nursery.Data;

public static class ReferenceDataBootstrapper
{
    public static async Task InitializeAsync(
        PlantNurseryDbContext db,
        string contentRootPath,
        CancellationToken cancellationToken = default)
    {
        await EnsureSchemaAsync(db, cancellationToken);

        var seedPath = Path.Combine(contentRootPath, "deployment", "SeedReferenceData.sql");
        var seedSql = await File.ReadAllTextAsync(seedPath, cancellationToken);
        await db.Database.ExecuteSqlRawAsync(seedSql, cancellationToken);

        await MigrateLegacyDataAsync(db, cancellationToken);
        await FinancialPeriodBootstrapper.InitializeAsync(db, cancellationToken);
    }

    private static async Task EnsureSchemaAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken)
    {
        var statements = new[]
        {
            """
            IF OBJECT_ID(N'dbo.Categories', N'U') IS NULL
                CREATE TABLE [dbo].[Categories] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_Categories] PRIMARY KEY,
                    [Name] nvarchar(100) NOT NULL,
                    [SortOrder] int NOT NULL,
                    [IsActive] bit NOT NULL CONSTRAINT [DF_Categories_IsActive] DEFAULT(CAST(1 AS bit))
                );
            IF COL_LENGTH('dbo.Categories', 'IsActive') IS NULL
                ALTER TABLE [dbo].[Categories] ADD [IsActive] bit NOT NULL
                    CONSTRAINT [DF_Categories_IsActive] DEFAULT(CAST(1 AS bit));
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
            IF OBJECT_ID(N'dbo.OperationTypes', N'U') IS NULL
                CREATE TABLE [dbo].[OperationTypes] (
                    [Code] nvarchar(32) NOT NULL CONSTRAINT [PK_OperationTypes] PRIMARY KEY,
                    [Name] nvarchar(100) NOT NULL,
                    [SortOrder] int NOT NULL,
                    [LegacyValue] int NULL
                );
            IF OBJECT_ID(N'dbo.OperationCategories', N'U') IS NULL
                CREATE TABLE [dbo].[OperationCategories] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_OperationCategories] PRIMARY KEY,
                    [Code] nvarchar(32) NOT NULL,
                    [OperationTypeCode] nvarchar(32) NOT NULL,
                    [Name] nvarchar(100) NOT NULL,
                    [SortOrder] int NOT NULL,
                    [IsActive] bit NOT NULL CONSTRAINT [DF_OperationCategories_IsActive] DEFAULT(CAST(1 AS bit)),
                    CONSTRAINT [FK_OperationCategories_OperationTypes_OperationTypeCode]
                        FOREIGN KEY ([OperationTypeCode]) REFERENCES [dbo].[OperationTypes] ([Code])
                );
            """,
            """
            IF COL_LENGTH('dbo.Products', 'CategoryId') IS NULL
                ALTER TABLE [dbo].[Products] ADD [CategoryId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'TypeCode') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [TypeCode] nvarchar(32) NULL;
            IF COL_LENGTH('dbo.Operations', 'IsDeleted') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [IsDeleted] bit NOT NULL
                    CONSTRAINT [DF_Operations_IsDeleted] DEFAULT(CAST(0 AS bit));
            IF COL_LENGTH('dbo.Operations', 'OperationCategoryId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [OperationCategoryId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'SupplierId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [SupplierId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'CustomerId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [CustomerId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'WorkerId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [WorkerId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'ExpenseCategoryId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [ExpenseCategoryId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'ProductCategoryId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [ProductCategoryId] int NULL;
            IF COL_LENGTH('dbo.Operations', 'Bank2Amount') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [Bank2Amount] decimal(18,2) NOT NULL
                    CONSTRAINT [DF_Operations_Bank2Amount] DEFAULT((0));
            IF COL_LENGTH('dbo.Operations', 'CreditAmount') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [CreditAmount] decimal(18,2) NOT NULL
                    CONSTRAINT [DF_Operations_CreditAmount] DEFAULT((0));
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Categories_Name')
                CREATE UNIQUE INDEX [IX_Categories_Name] ON [dbo].[Categories] ([Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationTypes_Name')
                CREATE UNIQUE INDEX [IX_OperationTypes_Name] ON [dbo].[OperationTypes] ([Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationTypes_LegacyValue')
                CREATE UNIQUE INDEX [IX_OperationTypes_LegacyValue] ON [dbo].[OperationTypes] ([LegacyValue])
                    WHERE [LegacyValue] IS NOT NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationTypes_SortOrder')
                CREATE INDEX [IX_OperationTypes_SortOrder] ON [dbo].[OperationTypes] ([SortOrder]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationCategories_Code')
                CREATE UNIQUE INDEX [IX_OperationCategories_Code] ON [dbo].[OperationCategories] ([Code]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationCategories_OperationTypeCode_Name')
                CREATE UNIQUE INDEX [IX_OperationCategories_OperationTypeCode_Name]
                    ON [dbo].[OperationCategories] ([OperationTypeCode], [Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_OperationCategories_OperationTypeCode_SortOrder')
                CREATE INDEX [IX_OperationCategories_OperationTypeCode_SortOrder]
                    ON [dbo].[OperationCategories] ([OperationTypeCode], [SortOrder]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Suppliers_Name')
                CREATE UNIQUE INDEX [IX_Suppliers_Name] ON [dbo].[Suppliers] ([Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Customers_Name')
                CREATE UNIQUE INDEX [IX_Customers_Name] ON [dbo].[Customers] ([Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Workers_Name')
                CREATE UNIQUE INDEX [IX_Workers_Name] ON [dbo].[Workers] ([Name]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_ExpenseCategories_Name')
                CREATE UNIQUE INDEX [IX_ExpenseCategories_Name] ON [dbo].[ExpenseCategories] ([Name]);
            """
        };

        foreach (var statement in statements)
        {
            await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        }
    }

    private static async Task MigrateLegacyDataAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken)
    {
        var statements = new[]
        {
            """
            IF COL_LENGTH('dbo.Operations', 'Type') IS NOT NULL
                EXEC(N'
                    UPDATE operation
                    SET [TypeCode] = operationType.[Code]
                    FROM [dbo].[Operations] operation
                    INNER JOIN [dbo].[OperationTypes] operationType
                        ON operationType.[LegacyValue] = operation.[Type]
                    WHERE operation.[TypeCode] IS NULL;');
            IF EXISTS (SELECT 1 FROM [dbo].[Operations] WHERE [TypeCode] IS NULL)
                THROW 51000, 'Existing operations could not be mapped to a registered operation type.', 1;
            IF EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.Operations')
                    AND name = N'TypeCode'
                    AND is_nullable = 1
            )
                ALTER TABLE [dbo].[Operations] ALTER COLUMN [TypeCode] nvarchar(32) NOT NULL;
            """,
            """
            INSERT INTO [dbo].[Categories] ([Name], [SortOrder])
            SELECT names.[Name], COALESCE((SELECT MAX([SortOrder]) FROM [dbo].[Categories]), 0)
                + ROW_NUMBER() OVER (ORDER BY names.[Name])
            FROM (
                SELECT DISTINCT LTRIM(RTRIM([Category])) AS [Name]
                FROM [dbo].[Products]
                WHERE [CategoryId] IS NULL
                    AND NULLIF(LTRIM(RTRIM([Category])), N'') IS NOT NULL
            ) names
            WHERE NOT EXISTS (
                SELECT 1 FROM [dbo].[Categories] category WHERE category.[Name] = names.[Name]
            );
            UPDATE product
            SET [CategoryId] = category.[Id]
            FROM [dbo].[Products] product
            INNER JOIN [dbo].[Categories] category
                ON category.[Name] = LTRIM(RTRIM(product.[Category]))
            WHERE product.[CategoryId] IS NULL;
            IF EXISTS (SELECT 1 FROM [dbo].[Products] WHERE [CategoryId] IS NULL)
                THROW 51001, 'Existing products could not be mapped to a product category.', 1;
            IF EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.Products')
                    AND name = N'CategoryId'
                    AND is_nullable = 1
            )
                ALTER TABLE [dbo].[Products] ALTER COLUMN [CategoryId] int NOT NULL;
            """,
            """
            INSERT INTO [dbo].[Categories] ([Name], [SortOrder])
            SELECT names.[Name], COALESCE((SELECT MAX([SortOrder]) FROM [dbo].[Categories]), 0)
                + ROW_NUMBER() OVER (ORDER BY names.[Name])
            FROM (
                SELECT DISTINCT LTRIM(RTRIM(operation.[Category])) AS [Name]
                FROM [dbo].[Operations] operation
                WHERE operation.[TypeCode] IN (N'Purchase', N'Sale')
                    AND operation.[IsDeleted] = 0
                    AND operation.[ProductCategoryId] IS NULL
                    AND NULLIF(LTRIM(RTRIM(operation.[Category])), N'') IS NOT NULL
            ) names
            WHERE NOT EXISTS (
                SELECT 1 FROM [dbo].[Categories] category WHERE category.[Name] = names.[Name]
            )
                AND NOT EXISTS (
                    SELECT 1 FROM [dbo].[Products] product WHERE product.[Name] = names.[Name]
                );
            INSERT INTO [dbo].[ExpenseCategories] ([Name], [SortOrder], [IsActive])
            SELECT names.[Name], COALESCE((SELECT MAX([SortOrder]) FROM [dbo].[ExpenseCategories]), 0)
                + ROW_NUMBER() OVER (ORDER BY names.[Name]), 1
            FROM (
                SELECT DISTINCT LTRIM(RTRIM(operation.[Category])) AS [Name]
                FROM [dbo].[Operations] operation
                WHERE operation.[TypeCode] = N'Expense'
                    AND operation.[IsDeleted] = 0
                    AND operation.[ExpenseCategoryId] IS NULL
                    AND NULLIF(LTRIM(RTRIM(operation.[Category])), N'') IS NOT NULL
            ) names
            WHERE NOT EXISTS (
                SELECT 1 FROM [dbo].[ExpenseCategories] category WHERE category.[Name] = names.[Name]
            );
            INSERT INTO [dbo].[OperationCategories] ([Code], [OperationTypeCode], [Name], [SortOrder], [IsActive])
            SELECT N'legacy-' + LEFT(REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N''), 25),
                names.[OperationTypeCode],
                names.[Name],
                COALESCE((
                    SELECT MAX(category.[SortOrder])
                    FROM [dbo].[OperationCategories] category
                    WHERE category.[OperationTypeCode] = names.[OperationTypeCode]
                ), 0) + ROW_NUMBER() OVER (
                    PARTITION BY names.[OperationTypeCode]
                    ORDER BY names.[Name]),
                1
            FROM (
                SELECT DISTINCT operation.[TypeCode] AS [OperationTypeCode],
                    LTRIM(RTRIM(operation.[Category])) AS [Name]
                FROM [dbo].[Operations] operation
                WHERE operation.[TypeCode] IN (N'Withdrawal', N'Repayment')
                    AND operation.[IsDeleted] = 0
                    AND NULLIF(LTRIM(RTRIM(operation.[Category])), N'') IS NOT NULL
            ) names
            WHERE NOT EXISTS (
                SELECT 1
                FROM [dbo].[OperationCategories] category
                WHERE category.[OperationTypeCode] = names.[OperationTypeCode]
                    AND category.[Name] = names.[Name]
            );
            UPDATE operation
            SET [ProductCategoryId] = product.[CategoryId]
            FROM [dbo].[Operations] operation
            INNER JOIN [dbo].[Products] product ON product.[Name] = LTRIM(RTRIM(operation.[Category]))
            WHERE operation.[TypeCode] IN (N'Purchase', N'Sale')
                AND operation.[ProductCategoryId] IS NULL;
            UPDATE operation
            SET [ProductCategoryId] = category.[Id]
            FROM [dbo].[Operations] operation
            INNER JOIN [dbo].[Categories] category ON category.[Name] = LTRIM(RTRIM(operation.[Category]))
            WHERE operation.[TypeCode] IN (N'Purchase', N'Sale')
                AND operation.[ProductCategoryId] IS NULL;
            UPDATE operation
            SET [ExpenseCategoryId] = category.[Id]
            FROM [dbo].[Operations] operation
            INNER JOIN [dbo].[ExpenseCategories] category ON category.[Name] = LTRIM(RTRIM(operation.[Category]))
            WHERE operation.[TypeCode] = N'Expense'
                AND operation.[ExpenseCategoryId] IS NULL;
            UPDATE operation
            SET [OperationCategoryId] = category.[Id]
            FROM [dbo].[Operations] operation
            INNER JOIN [dbo].[OperationCategories] category
                ON category.[OperationTypeCode] = operation.[TypeCode]
            AND category.[Name] = LTRIM(RTRIM(operation.[Category]))
            WHERE operation.[OperationCategoryId] IS NULL;
            """,
            """
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Bank2_SaleOnly')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_Bank2_SaleOnly];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_TypeCode_NotEmpty')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_TypeCode_NotEmpty];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_Type_Range')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_Type_Range];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_RepaymentCreditZero')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_RepaymentCreditZero];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_SupplierType')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_SupplierType];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_CustomerType')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_CustomerType];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_WorkerType')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_WorkerType];
            IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name='CK_Operations_ExpenseCategoryType')
                ALTER TABLE [dbo].[Operations] DROP CONSTRAINT [CK_Operations_ExpenseCategoryType];
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_TypeCode_NotEmpty]
                CHECK (LTRIM(RTRIM([TypeCode])) <> '');
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_Bank2_SaleOnly]
                CHECK ([TypeCode] = N'Sale' OR [Bank2Amount] = 0);
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_RepaymentCreditZero]
                CHECK ([TypeCode] NOT IN (N'Withdrawal', N'Repayment', N'CustomerCollection') OR [CreditAmount] = 0);
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_SupplierType]
                CHECK ([SupplierId] IS NULL OR [TypeCode] = N'Purchase'
                    OR ([TypeCode] = N'Repayment' AND [OperationCategoryId] IS NOT NULL));
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_CustomerType]
                CHECK ([CustomerId] IS NULL OR [TypeCode] IN (N'Sale', N'CustomerCollection'));
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_WorkerType]
                CHECK ([WorkerId] IS NULL OR ([TypeCode] = N'Withdrawal' AND [OperationCategoryId] IS NOT NULL));
            ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [CK_Operations_ExpenseCategoryType]
                CHECK ([ExpenseCategoryId] IS NULL OR [TypeCode] = N'Expense');
            """,
            """
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_OperationTypes_TypeCode')
                ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_OperationTypes_TypeCode]
                    FOREIGN KEY ([TypeCode]) REFERENCES [dbo].[OperationTypes] ([Code]);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_OperationCategories_OperationCategoryId')
                ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_OperationCategories_OperationCategoryId]
                    FOREIGN KEY ([OperationCategoryId]) REFERENCES [dbo].[OperationCategories] ([Id]);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_Categories_ProductCategoryId')
                ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_Categories_ProductCategoryId]
                    FOREIGN KEY ([ProductCategoryId]) REFERENCES [dbo].[Categories] ([Id]);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_ExpenseCategories_ExpenseCategoryId')
                ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_ExpenseCategories_ExpenseCategoryId]
                    FOREIGN KEY ([ExpenseCategoryId]) REFERENCES [dbo].[ExpenseCategories] ([Id]);
            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Products_Categories_CategoryId')
                ALTER TABLE [dbo].[Products] ADD CONSTRAINT [FK_Products_Categories_CategoryId]
                    FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([Id]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_TypeCode_OperationDate_IsDeleted')
                CREATE INDEX [IX_Operations_TypeCode_OperationDate_IsDeleted]
                    ON [dbo].[Operations] ([TypeCode], [OperationDate], [IsDeleted]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_OperationCategoryId')
                CREATE INDEX [IX_Operations_OperationCategoryId] ON [dbo].[Operations] ([OperationCategoryId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_ProductCategoryId')
                CREATE INDEX [IX_Operations_ProductCategoryId] ON [dbo].[Operations] ([ProductCategoryId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Products_CategoryId_Name')
                CREATE INDEX [IX_Products_CategoryId_Name] ON [dbo].[Products] ([CategoryId], [Name]);
            """
        };

        foreach (var statement in statements)
        {
            await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        }
    }
}
