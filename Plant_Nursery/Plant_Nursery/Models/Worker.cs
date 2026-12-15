using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

public sealed class Worker
{
    public int Id { get; set; }

    [Display(Name = "اسم العامل")]
    [Required(ErrorMessage = "اسم العامل مطلوب")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "رقم الجوال")]
    [MaxLength(30)]
    public string? PhoneNumber { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Operation> Operations { get; set; } = new List<Operation>();
}
