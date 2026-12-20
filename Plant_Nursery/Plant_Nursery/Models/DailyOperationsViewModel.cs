using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Plant_Nursery.Models;

public sealed class DailyOperationsViewModel
{
    [Required(ErrorMessage = "التاريخ مطلوب")]
    [DataType(DataType.Date)]
    public DateTime OperationDate { get; set; } = DateTime.Today;

    public List<DailyOperationRowViewModel> Rows { get; set; } = [];
}

public sealed class DailyOperationRowViewModel
{
    public OperationType Type { get; set; }

    public string Label { get; set; } = string.Empty;

    [BindNever]
    public bool CanEdit { get; set; }

    public int? SupplierId { get; set; }

    public int? CustomerId { get; set; }

    public int? WorkerId { get; set; }

    public int? ExpenseCategoryId { get; set; }

    public int? OperationCategoryId { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ صفرًا أو أكبر")]
    [WholeAmount]
    public decimal CashAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ صفرًا أو أكبر")]
    [WholeAmount]
    public decimal BankAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون مبلغ بنك 2 صفرًا أو أكبر")]
    [WholeAmount]
    [BindNever]
    public decimal Bank2Amount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ صفرًا أو أكبر")]
    [WholeAmount]
    public decimal CreditAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "يجب أن يكون المبلغ صفرًا أو أكبر")]
    [WholeAmount]
    public decimal TabbyAmount { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337543950335", ErrorMessage = "يجب أن يكون المبلغ صفرًا أو أكبر")]
    [WholeAmount]
    public decimal TamaraAmount { get; set; }

    [MaxLength(300, ErrorMessage = "التفاصيل يجب ألا تتجاوز 300 حرف")]
    public string? Description { get; set; }

    public decimal Total => CashAmount + BankAmount + Bank2Amount + CreditAmount + TabbyAmount + TamaraAmount;
}
