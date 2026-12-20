using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class DailyOperationSheet
{
    public int Id { get; set; }

    [Required]
    public DateTime OperationDate { get; set; }

    [Required]
    [MaxLength(256)]
    public string CreatedBy { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [MaxLength(256)]
    public string? UpdatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
