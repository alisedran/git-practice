using Microsoft.EntityFrameworkCore;

namespace Plant_Nursery.Data;

public static class BusinessDocumentBootstrapper
{
    public static Task InitializeAsync(
        PlantNurseryDbContext db,
        CancellationToken cancellationToken = default)
    {
        return db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'dbo.BusinessDocuments', N'U') IS NULL
                CREATE TABLE [dbo].[BusinessDocuments] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_BusinessDocuments] PRIMARY KEY,
                    [Type] nvarchar(20) NOT NULL,
                    [Number] nvarchar(40) NOT NULL,
                    [IssueDate] date NOT NULL,
                    [CustomerId] int NULL,
                    [CustomerName] nvarchar(200) NOT NULL,
                    [CustomerPhoneNumber] nvarchar(30) NULL,
                    [TotalAmount] decimal(18,2) NOT NULL,
                    [TotalInWords] nvarchar(300) NULL,
                    [Notes] nvarchar(500) NULL,
                    [CreatedBy] nvarchar(256) NOT NULL,
                    [CreatedAt] datetime2 NOT NULL,
                    [IsDeleted] bit NOT NULL CONSTRAINT [DF_BusinessDocuments_IsDeleted] DEFAULT (0),
                    CONSTRAINT [FK_BusinessDocuments_Customers_CustomerId]
                        FOREIGN KEY ([CustomerId]) REFERENCES [dbo].[Customers] ([Id]) ON DELETE SET NULL,
                    CONSTRAINT [CK_BusinessDocuments_Type]
                        CHECK ([Type] IN (N'Invoice', N'Quotation')),
                    CONSTRAINT [CK_BusinessDocuments_Number_NotEmpty]
                        CHECK (LTRIM(RTRIM([Number])) <> ''),
                    CONSTRAINT [CK_BusinessDocuments_TotalAmount]
                        CHECK ([TotalAmount] >= 0)
                );

            IF COL_LENGTH(N'dbo.BusinessDocuments', N'IsDeleted') IS NULL
                ALTER TABLE [dbo].[BusinessDocuments]
                    ADD [IsDeleted] bit NOT NULL CONSTRAINT [DF_BusinessDocuments_IsDeleted] DEFAULT (0);

            IF OBJECT_ID(N'dbo.BusinessDocumentLines', N'U') IS NULL
                CREATE TABLE [dbo].[BusinessDocumentLines] (
                    [Id] int IDENTITY(1,1) NOT NULL CONSTRAINT [PK_BusinessDocumentLines] PRIMARY KEY,
                    [BusinessDocumentId] int NOT NULL,
                    [SortOrder] int NOT NULL,
                    [Description] nvarchar(200) NOT NULL,
                    [Quantity] decimal(18,3) NOT NULL,
                    [UnitPrice] decimal(18,2) NOT NULL,
                    [LineTotal] decimal(18,2) NOT NULL,
                    CONSTRAINT [FK_BusinessDocumentLines_BusinessDocuments_BusinessDocumentId]
                        FOREIGN KEY ([BusinessDocumentId]) REFERENCES [dbo].[BusinessDocuments] ([Id]) ON DELETE CASCADE,
                    CONSTRAINT [CK_BusinessDocumentLines_Quantity] CHECK ([Quantity] > 0),
                    CONSTRAINT [CK_BusinessDocumentLines_UnitPrice] CHECK ([UnitPrice] >= 0),
                    CONSTRAINT [CK_BusinessDocumentLines_LineTotal] CHECK ([LineTotal] >= 0),
                    CONSTRAINT [CK_BusinessDocumentLines_SortOrder] CHECK ([SortOrder] >= 0)
                );

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BusinessDocuments_Type_Number')
                CREATE UNIQUE INDEX [IX_BusinessDocuments_Type_Number]
                    ON [dbo].[BusinessDocuments] ([Type], [Number]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BusinessDocuments_IssueDate')
                CREATE INDEX [IX_BusinessDocuments_IssueDate]
                    ON [dbo].[BusinessDocuments] ([IssueDate]);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name=N'IX_BusinessDocumentLines_Document_SortOrder')
                CREATE INDEX [IX_BusinessDocumentLines_Document_SortOrder]
                    ON [dbo].[BusinessDocumentLines] ([BusinessDocumentId], [SortOrder]);
            """,
            cancellationToken);
    }
}
