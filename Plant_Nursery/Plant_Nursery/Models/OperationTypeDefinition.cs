using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class OperationTypeDefinition
{
    [Key]
    [MaxLength(32)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public int? LegacyValue { get; set; }

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();

    public ICollection<OperationCategory> Categories { get; set; } = new List<OperationCategory>();
}
