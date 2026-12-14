using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class Supplier
{
    public int Id { get; set; }

    [Display(Name = "اسم المورد")]
    [Required(ErrorMessage = "اسم المورد مطلوب")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
