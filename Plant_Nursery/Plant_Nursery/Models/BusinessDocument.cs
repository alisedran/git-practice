using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public enum BusinessDocumentType
{
    Invoice,
    Quotation
}

public sealed class BusinessDocument
{
    public int Id { get; set; }

    [Required]
    public BusinessDocumentType Type { get; set; }

    [Required]
    [MaxLength(40)]
    public string Number { get; set; } = string.Empty;

    public DateTime IssueDate { get; set; }

    public int? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    [Required]
    [MaxLength(200)]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(30)]
    public string? CustomerPhoneNumber { get; set; }

    public decimal TotalAmount { get; set; }

    [MaxLength(300)]
    public string? TotalInWords { get; set; }

    [MaxLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MaxLength(256)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public bool IsDeleted { get; set; }

    public ICollection<BusinessDocumentLine> Lines { get; set; } = new List<BusinessDocumentLine>();
}

public sealed class BusinessDocumentLine
{
    public int Id { get; set; }

    public int BusinessDocumentId { get; set; }

    public BusinessDocument BusinessDocument { get; set; } = null!;

    public int SortOrder { get; set; }

    [Required]
    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}
