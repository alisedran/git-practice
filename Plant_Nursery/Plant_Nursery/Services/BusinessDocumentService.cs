using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Services;

public sealed class BusinessDocumentService(
    PlantNurseryDbContext db,
    ILogger<BusinessDocumentService> logger)
{
    private const decimal MaximumAmount = 9999999999999999.99m;
    private const decimal MaximumQuantity = 999999999999999.999m;

    public async Task<BusinessDocumentFormOptions> GetFormOptionsAsync(
        int? currentCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        return new BusinessDocumentFormOptions
        {
            Customers = await db.Customers.AsNoTracking()
                .Where(x => x.IsActive || x.Id == currentCustomerId)
                .OrderBy(x => x.Name)
                .Select(x => new BusinessDocumentCustomerOption { Id = x.Id, Name = x.Name })
                .ToListAsync(cancellationToken),
            Products = await db.Products.AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new BusinessDocumentProductOption { Id = x.Id, Name = x.Name, Price = x.Price })
                .ToListAsync(cancellationToken)
        };
    }

    public async Task<List<BusinessDocumentListItemViewModel>> GetDocumentsAsync(
        BusinessDocumentIndexViewModel filters,
        CancellationToken cancellationToken = default)
    {
        var query = db.BusinessDocuments.AsNoTracking().Where(x => !x.IsDeleted);

        if (!string.IsNullOrWhiteSpace(filters.Number))
        {
            var number = filters.Number.Trim();
            query = query.Where(x => x.Number.Contains(number));
        }

        if (!string.IsNullOrWhiteSpace(filters.Customer))
        {
            var customer = filters.Customer.Trim();
            query = query.Where(x => x.CustomerName.Contains(customer));
        }

        if (filters.Type.HasValue && Enum.IsDefined(filters.Type.Value))
        {
            query = query.Where(x => x.Type == filters.Type.Value);
        }

        return await query
            .OrderByDescending(x => x.IssueDate)
            .ThenByDescending(x => x.Id)
            .Select(x => new BusinessDocumentListItemViewModel
            {
                Id = x.Id,
                Type = x.Type,
                Number = x.Number,
                IssueDate = x.IssueDate,
                CustomerName = x.CustomerName,
                TotalAmount = x.TotalAmount
            })
            .ToListAsync(cancellationToken);
    }

    public Task<BusinessDocument?> GetForPrintingAsync(int id, CancellationToken cancellationToken = default)
    {
        return db.BusinessDocuments.AsNoTracking()
            .Include(x => x.Lines.OrderBy(line => line.SortOrder))
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
    }

    public async Task<BusinessDocumentFormViewModel?> GetForEditingAsync(int id, CancellationToken cancellationToken = default)
    {
        var document = await GetForPrintingAsync(id, cancellationToken);
        if (document is null)
        {
            return null;
        }

        return new BusinessDocumentFormViewModel
        {
            Type = document.Type,
            Number = document.Number,
            IssueDate = document.IssueDate,
            CustomerId = document.CustomerId ?? 0,
            Lines = document.Lines.OrderBy(x => x.SortOrder).Select(x => new BusinessDocumentLineFormViewModel
            {
                Description = x.Description,
                Quantity = x.Quantity,
                UnitPrice = x.UnitPrice
            }).ToList()
        };
    }

    public async Task<BusinessDocumentCreationResult> SaveAsync(
        BusinessDocumentFormViewModel input,
        string createdBy,
        int? documentId = null,
        CancellationToken cancellationToken = default)
    {
        var document = documentId.HasValue
            ? await db.BusinessDocuments.Include(x => x.Lines)
                .SingleOrDefaultAsync(x => x.Id == documentId.Value && !x.IsDeleted, cancellationToken)
            : null;
        if (documentId.HasValue && document is null)
        {
            return new BusinessDocumentCreationResult(null, []);
        }

        var errors = new List<BusinessDocumentValidationError>();
        var number = input.Number?.Trim() ?? string.Empty;
        var inputLines = input.Lines ?? [];

        if (!Enum.IsDefined(input.Type))
        {
            errors.Add(new(nameof(input.Type), "نوع المستند غير صحيح"));
        }

        if (input.IssueDate == default)
        {
            errors.Add(new(nameof(input.IssueDate), "التاريخ مطلوب"));
        }

        if (string.IsNullOrWhiteSpace(number))
        {
            errors.Add(new(nameof(input.Number), "رقم المستند مطلوب"));
        }
        else if (await db.BusinessDocuments.AsNoTracking()
                     .AnyAsync(x => x.Type == input.Type && x.Number == number && x.Id != documentId, cancellationToken))
        {
            errors.Add(new(nameof(input.Number), "رقم المستند مستخدم مسبقًا لهذا النوع"));
        }

        var currentCustomerId = document?.CustomerId;
        var customer = await db.Customers.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == input.CustomerId
                && (x.IsActive || x.Id == currentCustomerId), cancellationToken);
        if (customer is null)
        {
            errors.Add(new(nameof(input.CustomerId), "اختر عميلًا مسجلًا ونشطًا"));
        }

        if (inputLines.Count > 50)
        {
            errors.Add(new(nameof(input.Lines), "لا يمكن أن يتجاوز المستند 50 بندًا"));
        }

        var lines = new List<BusinessDocumentLine>();
        decimal total = 0;
        var sourceLines = inputLines.Take(50).ToList();
        var productIds = sourceLines
            .Where(x => x.ProductId.HasValue)
            .Select(x => x.ProductId!.Value)
            .Distinct()
            .ToList();
        var products = await db.Products.AsNoTracking()
            .Where(x => productIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => new { x.Name, x.Price }, cancellationToken);

        for (var index = 0; index < sourceLines.Count; index++)
        {
            var source = sourceLines[index];
            var hasContent = source.ProductId.HasValue
                || !string.IsNullOrWhiteSpace(source.Description)
                || source.Quantity != 0
                || source.UnitPrice.HasValue;
            if (!hasContent)
            {
                continue;
            }

            var productName = (string?)null;
            decimal? productPrice = null;
            if (source.ProductId.HasValue)
            {
                if (!products.TryGetValue(source.ProductId.Value, out var product))
                {
                    errors.Add(new($"Lines[{index}].ProductId", "المنتج المحدد غير موجود"));
                    continue;
                }

                productName = product.Name;
                productPrice = product.Price;
            }

            if (source.Quantity <= 0 || source.Quantity > MaximumQuantity)
            {
                errors.Add(new($"Lines[{index}].Quantity", "أدخل كمية أكبر من صفر وضمن الحد المقبول"));
            }

            var unitPrice = source.UnitPrice ?? productPrice;
            if (!source.ProductId.HasValue && !unitPrice.HasValue)
            {
                errors.Add(new($"Lines[{index}].UnitPrice", "أدخل السعر الإفرادي"));
            }
            else if (unitPrice < 0 || unitPrice > MaximumAmount)
            {
                errors.Add(new($"Lines[{index}].UnitPrice", "أدخل سعرًا غير سالب وضمن الحد المقبول"));
            }

            unitPrice ??= 0;
            if (source.Quantity != decimal.Round(source.Quantity, 3))
            {
                errors.Add(new($"Lines[{index}].Quantity", "الكمية تقبل حتى ثلاث خانات عشرية"));
            }

            if (unitPrice != decimal.Round(unitPrice.Value, 2))
            {
                errors.Add(new($"Lines[{index}].UnitPrice", "السعر يقبل حتى خانتين عشريتين"));
            }

            var description = productName ?? source.Description?.Trim();
            if (string.IsNullOrWhiteSpace(description))
            {
                errors.Add(new($"Lines[{index}].Description", "بيان البند مطلوب"));
            }

            if (source.Quantity <= 0 || source.Quantity > MaximumQuantity
                || unitPrice < 0 || unitPrice > MaximumAmount
                || source.Quantity != decimal.Round(source.Quantity, 3)
                || unitPrice != decimal.Round(unitPrice.Value, 2)
                || (!source.ProductId.HasValue && !source.UnitPrice.HasValue)
                || string.IsNullOrWhiteSpace(description))
            {
                continue;
            }

            decimal lineTotal;
            try
            {
                lineTotal = decimal.Round(source.Quantity * unitPrice.Value, 2, MidpointRounding.AwayFromZero);
                total = checked(total + lineTotal);
            }
            catch (OverflowException)
            {
                errors.Add(new($"Lines[{index}].UnitPrice", "تعذر حساب قيمة هذا البند بسبب كبر المبلغ"));
                continue;
            }

            if (lineTotal > MaximumAmount || total > MaximumAmount)
            {
                errors.Add(new($"Lines[{index}].UnitPrice", "إجمالي المستند يتجاوز الحد المقبول"));
                continue;
            }

            lines.Add(new BusinessDocumentLine
            {
                SortOrder = lines.Count,
                Description = description,
                Quantity = source.Quantity,
                UnitPrice = unitPrice.Value,
                LineTotal = lineTotal
            });
        }

        if (lines.Count == 0 && errors.All(x => x.Key != nameof(input.Lines)))
        {
            errors.Add(new(nameof(input.Lines), "أضف بندًا واحدًا على الأقل"));
        }

        if (errors.Count > 0 || customer is null)
        {
            return new BusinessDocumentCreationResult(null, errors);
        }

        if (document is null)
        {
            document = new BusinessDocument { CreatedBy = createdBy, CreatedAt = DateTime.UtcNow };
            db.BusinessDocuments.Add(document);
        }
        else
        {
            db.BusinessDocumentLines.RemoveRange(document.Lines);
            db.Entry(document).Property(x => x.IsDeleted).IsModified = true;
        }

        document.Type = input.Type;
        document.Number = number;
        document.IssueDate = input.IssueDate.Date;
        if (document.CustomerId != customer.Id)
        {
            document.CustomerName = customer.Name;
            document.CustomerPhoneNumber = customer.PhoneNumber;
        }
        document.CustomerId = customer.Id;
        document.TotalAmount = total;
        document.Lines = lines;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new BusinessDocumentCreationResult(document, []);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            logger.LogWarning(exception, "تعذر تعديل مستند تم تغييره أو حذفه");
            return new BusinessDocumentCreationResult(
                null,
                [new BusinessDocumentValidationError(string.Empty, "تعذر الحفظ لأن المستند تغيّر أو حُذف. أعد فتحه وحاول مجددًا")]);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "تعذر حفظ مستند أعمال");
            return new BusinessDocumentCreationResult(
                null,
                [new BusinessDocumentValidationError(string.Empty, "تعذر حفظ المستند. تحقق من رقم المستند ثم حاول مجددًا")]);
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var document = await db.BusinessDocuments
            .SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (document is null)
        {
            return false;
        }

        document.IsDeleted = true;
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
