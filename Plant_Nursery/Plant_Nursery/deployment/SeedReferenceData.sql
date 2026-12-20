SET XACT_ABORT ON;

INSERT INTO [dbo].[OperationTypes] ([Code], [Name], [SortOrder], [LegacyValue])
SELECT seed.[Code], seed.[Name], seed.[SortOrder], seed.[LegacyValue]
FROM (VALUES
        (N'Purchase', N'مشتريات', 0, 0),
        (N'Sale', N'مبيعات', 1, 1),
        (N'Expense', N'مصروفات', 2, 2),
        (N'Withdrawal', N'سحوبات', 3, 3),
        (N'Repayment', N'تسديدات', 4, 4),
        (N'CustomerCollection', N'تحصيل المديونيات', 5, 5),
        (N'OwnerSupport', N'دعم المتجر', 6, 6)
) seed([Code], [Name], [SortOrder], [LegacyValue])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[OperationTypes] item WHERE item.[Code] = seed.[Code]);

UPDATE [dbo].[OperationTypes]
SET [Name] = N'تحصيل المديونيات'
WHERE [Code] = N'CustomerCollection'
    AND [Name] = N'تحصيل ديون العملاء';

INSERT INTO [dbo].[OperationCategories] ([Code], [OperationTypeCode], [Name], [SortOrder], [IsActive])
SELECT seed.[Code], seed.[OperationTypeCode], seed.[Name], seed.[SortOrder], 1
FROM (VALUES
        (N'owner-withdrawal', N'Withdrawal', N'سحوبات المالك', 0, 1),
        (N'worker-withdrawal', N'Withdrawal', N'سحب العامل', 1, 1),
        (N'bank-repayment', N'Repayment', N'تسديد للبنك', 0, 1),
        (N'supplier-repayment', N'Repayment', N'تسديد للمورد', 1, 1),
        (N'unspecified-repayment', N'Repayment', N'غير محدد', 2, 1),
        (N'customer-collection', N'CustomerCollection', N'تحصيل من العميل', 0, 1)
) seed([Code], [OperationTypeCode], [Name], [SortOrder], [IsActive])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[OperationCategories] item WHERE item.[Code] = seed.[Code]);

INSERT INTO [dbo].[Categories] ([Name], [SortOrder], [IsActive])
SELECT seed.[Name], seed.[SortOrder], seed.[IsActive]
FROM (VALUES
        (N'منتجات وخدمات متنوعه', 1, 1),
        (N'نباتات', 2, 1),
        (N'أسمدة', 3, 1),
        (N'أدوات زراعية', 4, 1),
        (N'بذور', 5, 1),
        (N'خدمات', 6, 1),
        (N'مبيدات', 7, 1)
) seed([Name], [SortOrder], [IsActive])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Categories] item WHERE item.[Name] = seed.[Name]);

INSERT INTO [dbo].[ExpenseCategories] ([Name], [SortOrder], [IsActive])
SELECT seed.[Name], seed.[SortOrder], seed.[IsActive]
FROM (VALUES
        (N'السيارات', 1, 1),
        (N'معيشة العاملين', 2, 1),
        (N'الصيانة', 3, 1),
        (N'الرواتب', 4, 1),
        (N'الرسوم الحكومية', 5, 1),
        (N'مصاريف المزرعة', 6, 1),
        (N'الإيجار', 7, 1),
        (N'المياه', 8, 1),
        (N'الكهرباء', 9, 1),
        (N'أخرى', 10, 1)
) seed([Name], [SortOrder], [IsActive])
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[ExpenseCategories] item WHERE item.[Name] = seed.[Name]);

IF NOT EXISTS (SELECT 1 FROM [dbo].[Products])
BEGIN
    CREATE TABLE #SeedProducts ([Name] nvarchar(200), [CategoryName] nvarchar(100));
    INSERT INTO #SeedProducts ([Name], [CategoryName])
    VALUES
        (N'نباتات الزينة', N'نباتات'),
        (N'شتلات الفاكهة', N'نباتات'),
        (N'أدوات الري', N'أدوات زراعية'),
        (N'سماد عضوي', N'أسمدة'),
        (N'مبيد زراعي', N'مبيدات'),
        (N'قص الزيل', N'خدمات'),
        (N'الزراعة', N'خدمات'),
        (N'مكافحة الآفات والأوبئة', N'خدمات'),
        (N'التسميد', N'خدمات'),
        (N'العناية بالحدائق', N'خدمات');

    IF COL_LENGTH('dbo.Products', 'IsService') IS NOT NULL
        EXEC(N'
            INSERT INTO [dbo].[Products] ([Name], [Category], [CategoryId], [Price], [IsService])
            SELECT seed.[Name], category.[Name], category.[Id], 0, 0
            FROM #SeedProducts seed
            INNER JOIN [dbo].[Categories] category ON category.[Name] = seed.[CategoryName];');
    ELSE
        INSERT INTO [dbo].[Products] ([Name], [Category], [CategoryId], [Price])
        SELECT seed.[Name], category.[Name], category.[Id], 0
        FROM #SeedProducts seed
        INNER JOIN [dbo].[Categories] category ON category.[Name] = seed.[CategoryName];

    DROP TABLE #SeedProducts;
END;
