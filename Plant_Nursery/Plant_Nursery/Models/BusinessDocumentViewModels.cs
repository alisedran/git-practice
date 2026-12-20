using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class BusinessDocumentFormViewModel
{
    [Display(Name = "نوع المستند")]
    [Required(ErrorMessage = "نوع المستند مطلوب")]
    public BusinessDocumentType Type { get; set; } = BusinessDocumentType.Invoice;

    [Display(Name = "رقم المستند")]
    [Required(ErrorMessage = "رقم المستند مطلوب")]
    [MaxLength(40, ErrorMessage = "رقم المستند يجب ألا يتجاوز 40 حرفًا")]
    public string Number { get; set; } = string.Empty;

    [Display(Name = "التاريخ الميلادي")]
    [Required(ErrorMessage = "التاريخ مطلوب")]
    [DataType(DataType.Date)]
    public DateTime IssueDate { get; set; } = DateTime.Today;

    [Display(Name = "العميل")]
    [Range(1, int.MaxValue, ErrorMessage = "اختر عميلًا مسجلًا")]
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "أضف بندًا واحدًا على الأقل")]
    public List<BusinessDocumentLineFormViewModel> Lines { get; set; } = [new()];

}

public sealed class BusinessDocumentLineFormViewModel
{
    public int? ProductId { get; set; }

    [MaxLength(200, ErrorMessage = "بيان البند يجب ألا يتجاوز 200 حرف")]
    public string? Description { get; set; }

    public decimal Quantity { get; set; }

    [WholeAmount]
    public decimal? UnitPrice { get; set; }
}

public sealed class BusinessDocumentIndexViewModel
{
    public string? Number { get; set; }

    public string? Customer { get; set; }

    public BusinessDocumentType? Type { get; set; }

    public List<BusinessDocumentListItemViewModel> Documents { get; set; } = [];
}

public sealed class BusinessDocumentListItemViewModel
{
    public int Id { get; set; }

    public BusinessDocumentType Type { get; set; }

    public string Number { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public decimal TotalAmount { get; set; }
}

public sealed class BusinessDocumentFormOptions
{
    public List<BusinessDocumentCustomerOption> Customers { get; set; } = [];

    public List<BusinessDocumentProductOption> Products { get; set; } = [];
}

public sealed class BusinessDocumentCustomerOption
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public sealed class BusinessDocumentProductOption
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }
}

public sealed class BusinessDocumentValidationError(string key, string message)
{
    public string Key { get; } = key;

    public string Message { get; } = message;
}

public sealed class BusinessDocumentCreationResult(
    BusinessDocument? document,
    IReadOnlyList<BusinessDocumentValidationError> errors)
{
    public BusinessDocument? Document { get; } = document;

    public IReadOnlyList<BusinessDocumentValidationError> Errors { get; } = errors;
}
