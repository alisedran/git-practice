using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class OperationCategory
{
    public int Id { get; set; }

    [Required]
    [MaxLength(32)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(32)]
    public string OperationTypeCode { get; set; } = string.Empty;

    public OperationTypeDefinition OperationType { get; set; } = null!;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
