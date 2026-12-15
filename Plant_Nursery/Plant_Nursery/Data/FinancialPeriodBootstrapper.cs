using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Models;

namespace Plant_Nursery.Data;

public static class FinancialPeriodBootstrapper
{
    public static async Task InitializeAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken = default)
    {
        await EnsureSchemaAsync(db, cancellationToken);
        await EnsureCalendarAndAssignOperationsAsync(db, cancellationToken);
    }

    private static async Task EnsureSchemaAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'dbo.FinancialYears', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialYears] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialYears] PRIMARY KEY,
                    [Year] int NOT NULL,
                    [IsOpen] bit NOT NULL CONSTRAINT [DF_FinancialYears_IsOpen] DEFAULT(CAST(0 AS bit)),
                    [OpenedBy] nvarchar(256) NULL,
                    [OpenedAt] datetime2 NULL,
                    [ClosedBy] nvarchar(256) NULL,
                    [ClosedAt] datetime2 NULL,
                    CONSTRAINT [CK_FinancialYears_Year] CHECK ([Year] BETWEEN 2000 AND 9999)
                );
            IF OBJECT_ID(N'dbo.FinancialPeriods', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialPeriods] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialPeriods] PRIMARY KEY,
                    [FinancialYearId] int NOT NULL,
                    [PeriodNumber] int NOT NULL,
                    [StartDate] date NOT NULL,
                    [EndDate] date NOT NULL,
                    [IsOpen] bit NOT NULL CONSTRAINT [DF_FinancialPeriods_IsOpen] DEFAULT(CAST(0 AS bit)),
                    [OpenedBy] nvarchar(256) NULL,
                    [OpenedAt] datetime2 NULL,
                    [ClosedBy] nvarchar(256) NULL,
                    [ClosedAt] datetime2 NULL,
                    CONSTRAINT [FK_FinancialPeriods_FinancialYears_FinancialYearId]
                        FOREIGN KEY ([FinancialYearId]) REFERENCES [dbo].[FinancialYears] ([Id]),
                    CONSTRAINT [CK_FinancialPeriods_PeriodNumber] CHECK ([PeriodNumber] BETWEEN 1 AND 12),
                    CONSTRAINT [CK_FinancialPeriods_DateRange] CHECK ([StartDate] <= [EndDate])
                );
            IF OBJECT_ID(N'dbo.FinancialPeriodExpenses', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialPeriodExpenses] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialPeriodExpenses] PRIMARY KEY,
                    [FinancialPeriodId] int NOT NULL,
                    [ExpenseCategoryId] int NOT NULL,
                    [DefaultAmount] decimal(18,2) NOT NULL,
                    [CarriedAmount] decimal(18,2) NOT NULL,
                    [ExpectedAmount] decimal(18,2) NOT NULL,
                    [UnpaidClosingAmount] decimal(18,2) NOT NULL,
                    [IsReviewed] bit NOT NULL CONSTRAINT [DF_FinancialPeriodExpenses_IsReviewed] DEFAULT(CAST(0 AS bit)),
                    CONSTRAINT [FK_FinancialPeriodExpenses_FinancialPeriods_FinancialPeriodId]
                        FOREIGN KEY ([FinancialPeriodId]) REFERENCES [dbo].[FinancialPeriods] ([Id]),
                    CONSTRAINT [FK_FinancialPeriodExpenses_ExpenseCategories_ExpenseCategoryId]
                        FOREIGN KEY ([ExpenseCategoryId]) REFERENCES [dbo].[ExpenseCategories] ([Id]),
                    CONSTRAINT [CK_FinancialPeriodExpenses_Amounts]
                        CHECK ([DefaultAmount] >= 0 AND [CarriedAmount] >= 0 AND [ExpectedAmount] >= 0 AND [UnpaidClosingAmount] >= 0)
                );
            IF COL_LENGTH('dbo.FinancialPeriodExpenses', 'IsReviewed') IS NULL
                ALTER TABLE [dbo].[FinancialPeriodExpenses] ADD [IsReviewed] bit NOT NULL
                        CONSTRAINT [DF_FinancialPeriodExpenses_IsReviewed] DEFAULT(CAST(0 AS bit)) WITH VALUES;
            IF OBJECT_ID(N'dbo.FinancialPeriodSupplierBalances', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialPeriodSupplierBalances] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialPeriodSupplierBalances] PRIMARY KEY,
                    [FinancialPeriodId] int NOT NULL,
                    [SupplierId] int NOT NULL,
                    [OpeningBalance] decimal(18,2) NOT NULL,
                    CONSTRAINT [FK_FinancialPeriodSupplierBalances_FinancialPeriods_FinancialPeriodId]
                        FOREIGN KEY ([FinancialPeriodId]) REFERENCES [dbo].[FinancialPeriods] ([Id]),
                    CONSTRAINT [FK_FinancialPeriodSupplierBalances_Suppliers_SupplierId]
                        FOREIGN KEY ([SupplierId]) REFERENCES [dbo].[Suppliers] ([Id]),
                    CONSTRAINT [CK_FinancialPeriodSupplierBalances_OpeningBalance] CHECK ([OpeningBalance] >= 0)
                );
            IF OBJECT_ID(N'dbo.FinancialPeriodCustomerBalances', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialPeriodCustomerBalances] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialPeriodCustomerBalances] PRIMARY KEY,
                    [FinancialPeriodId] int NOT NULL,
                    [CustomerId] int NOT NULL,
                    [OpeningBalance] decimal(18,2) NOT NULL,
                    CONSTRAINT [FK_FinancialPeriodCustomerBalances_FinancialPeriods_FinancialPeriodId]
                        FOREIGN KEY ([FinancialPeriodId]) REFERENCES [dbo].[FinancialPeriods] ([Id]),
                    CONSTRAINT [FK_FinancialPeriodCustomerBalances_Customers_CustomerId]
                        FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers] ([Id]),
                    CONSTRAINT [CK_FinancialPeriodCustomerBalances_OpeningBalance] CHECK ([OpeningBalance] >= 0)
                );
            IF OBJECT_ID(N'dbo.FinancialPeriodActions', N'U') IS NULL
                CREATE TABLE [dbo].[FinancialPeriodActions] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_FinancialPeriodActions] PRIMARY KEY,
                    [FinancialPeriodId] int NOT NULL,
                    [Action] nvarchar(32) NOT NULL,
                    [UserName] nvarchar(256) NOT NULL,
                    [OccurredAt] datetime2 NOT NULL,
                    [Reason] nvarchar(300) NULL,
                    CONSTRAINT [FK_FinancialPeriodActions_FinancialPeriods_FinancialPeriodId]
                        FOREIGN KEY ([FinancialPeriodId]) REFERENCES [dbo].[FinancialPeriods] ([Id]),
                    CONSTRAINT [CK_FinancialPeriodActions_Action_NotEmpty] CHECK (LTRIM(RTRIM([Action])) <> '')
                );
            IF COL_LENGTH('dbo.Operations', 'FinancialPeriodId') IS NULL
                ALTER TABLE [dbo].[Operations] ADD [FinancialPeriodId] int NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialYears_Year')
                CREATE UNIQUE INDEX [IX_FinancialYears_Year] ON [dbo].[FinancialYears] ([Year]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialYears_OnlyOneOpen')
                CREATE UNIQUE INDEX [IX_FinancialYears_OnlyOneOpen] ON [dbo].[FinancialYears] ([IsOpen]) WHERE [IsOpen] = 1;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriods_FinancialYearId_PeriodNumber')
                CREATE UNIQUE INDEX [IX_FinancialPeriods_FinancialYearId_PeriodNumber]
                    ON [dbo].[FinancialPeriods] ([FinancialYearId], [PeriodNumber]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriods_OnlyOneOpen')
                CREATE UNIQUE INDEX [IX_FinancialPeriods_OnlyOneOpen] ON [dbo].[FinancialPeriods] ([IsOpen]) WHERE [IsOpen] = 1;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriodExpenses_Period_Category')
                CREATE UNIQUE INDEX [IX_FinancialPeriodExpenses_Period_Category]
                    ON [dbo].[FinancialPeriodExpenses] ([FinancialPeriodId], [ExpenseCategoryId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriodSupplierBalances_Period_Supplier')
                CREATE UNIQUE INDEX [IX_FinancialPeriodSupplierBalances_Period_Supplier]
                    ON [dbo].[FinancialPeriodSupplierBalances] ([FinancialPeriodId], [SupplierId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriodCustomerBalances_Period_Customer')
                CREATE UNIQUE INDEX [IX_FinancialPeriodCustomerBalances_Period_Customer]
                    ON [dbo].[FinancialPeriodCustomerBalances] ([FinancialPeriodId], [CustomerId]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_FinancialPeriodActions_FinancialPeriodId_OccurredAt')
                CREATE INDEX [IX_FinancialPeriodActions_FinancialPeriodId_OccurredAt]
                    ON [dbo].[FinancialPeriodActions] ([FinancialPeriodId], [OccurredAt]);
            """,
            cancellationToken);
    }

    private static async Task EnsureCalendarAndAssignOperationsAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable,
            cancellationToken);

        var currentDate = DateTime.Today;
        var existingYears = await db.FinancialYears
            .Select(x => x.Year)
            .ToListAsync(cancellationToken);
        var operationYears = await db.Operations
            .Select(x => x.OperationDate.Year)
            .Distinct()
            .ToListAsync(cancellationToken);
        var yearsToCreate = existingYears.Count == 0
            ? operationYears.Append(currentDate.Year).Distinct().Order().ToList()
            : operationYears.Except(existingYears).Order().ToList();

        foreach (var yearNumber in yearsToCreate)
        {
            var isInitialCurrentYear = existingYears.Count == 0 && yearNumber == currentDate.Year;
            var financialYear = new FinancialYear
            {
                Year = yearNumber,
                IsOpen = isInitialCurrentYear,
                OpenedBy = isInitialCurrentYear ? "تهيئة النظام" : null,
                OpenedAt = isInitialCurrentYear ? DateTime.UtcNow : null
            };

            for (var month = 1; month <= 12; month++)
            {
                var start = new DateTime(yearNumber, month, 1);
                financialYear.Periods.Add(new FinancialPeriod
                {
                    PeriodNumber = month,
                    StartDate = start,
                    EndDate = start.AddMonths(1).AddDays(-1),
                    IsOpen = isInitialCurrentYear && month == currentDate.Month,
                    OpenedBy = isInitialCurrentYear && month == currentDate.Month ? "تهيئة النظام" : null,
                    OpenedAt = isInitialCurrentYear && month == currentDate.Month ? DateTime.UtcNow : null
                });
            }

            db.FinancialYears.Add(financialYear);
        }

        if (yearsToCreate.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            UPDATE operation
            SET [FinancialPeriodId] = period.[Id]
            FROM [dbo].[Operations] operation
            INNER JOIN [dbo].[FinancialYears] financialYear
                ON financialYear.[Year] = YEAR(operation.[OperationDate])
            INNER JOIN [dbo].[FinancialPeriods] period
                ON period.[FinancialYearId] = financialYear.[Id]
                AND period.[PeriodNumber] = MONTH(operation.[OperationDate])
            WHERE operation.[FinancialPeriodId] IS NULL;

            IF EXISTS (SELECT 1 FROM [dbo].[Operations] WHERE [FinancialPeriodId] IS NULL)
                THROW 51020, 'An operation could not be assigned to a financial period.', 1;

            IF EXISTS (
                SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID(N'dbo.Operations')
                    AND name = N'FinancialPeriodId'
                    AND is_nullable = 1
            )
                ALTER TABLE [dbo].[Operations] ALTER COLUMN [FinancialPeriodId] int NOT NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name='FK_Operations_FinancialPeriods_FinancialPeriodId')
                ALTER TABLE [dbo].[Operations] ADD CONSTRAINT [FK_Operations_FinancialPeriods_FinancialPeriodId]
                    FOREIGN KEY ([FinancialPeriodId]) REFERENCES [dbo].[FinancialPeriods] ([Id]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name='IX_Operations_FinancialPeriodId_OperationDate')
                CREATE INDEX [IX_Operations_FinancialPeriodId_OperationDate]
                    ON [dbo].[Operations] ([FinancialPeriodId], [OperationDate]);
            """,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
