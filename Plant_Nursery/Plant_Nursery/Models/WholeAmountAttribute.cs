using System.ComponentModel.DataAnnotations;

namespace Plant_Nursery.Models;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class WholeAmountAttribute : ValidationAttribute
{
    public WholeAmountAttribute()
        : base("يجب إدخال مبلغ صحيح دون كسور.")
    {
    }

    public override bool IsValid(object? value) =>
        value is null || value is decimal amount && decimal.Truncate(amount) == amount;
}
