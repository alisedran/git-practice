using System.ComponentModel.DataAnnotations;

namespace FleetRental.Models;

/// <summary>يقبل أعداداً صحيحة فقط (بدون هلالات أو كسور عشرية) للمبالغ المالية.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
public sealed class WholeAmountAttribute : ValidationAttribute
{
    public WholeAmountAttribute() : base("المبلغ يجب أن يكون عدداً صحيحاً بدون كسور عشرية")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || (value is decimal amount && decimal.Truncate(amount) == amount);
}
