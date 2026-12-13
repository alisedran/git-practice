using Microsoft.AspNetCore.Mvc.ModelBinding;
using Plant_Nursery.Models;

namespace Plant_Nursery.Services;

internal static class EmptyAmountModelStateNormalizer
{
    private static readonly string[] AmountPropertyNames =
    [
        nameof(Operation.CashAmount),
        nameof(Operation.BankAmount),
        nameof(Operation.Bank2Amount),
        nameof(Operation.CreditAmount),
        nameof(Operation.TabbyAmount),
        nameof(Operation.TamaraAmount),
        nameof(Product.Price)
    ];

    public static void Normalize(ModelStateDictionary modelState)
    {
        var emptyAmountKeys = modelState
            .Where(entry => AmountPropertyNames.Any(name =>
                entry.Key.Equals(name, StringComparison.OrdinalIgnoreCase)
                || entry.Key.EndsWith("." + name, StringComparison.OrdinalIgnoreCase))
                && entry.Value is not null
                && string.IsNullOrWhiteSpace(entry.Value.AttemptedValue))
            .Select(entry => entry.Key)
            .ToArray();

        foreach (var key in emptyAmountKeys)
        {
            modelState.Remove(key);
        }
    }

    public static void RemoveBank2Entries(ModelStateDictionary modelState)
    {
        var bank2Keys = modelState.Keys
            .Where(key => key.Equals(nameof(Operation.Bank2Amount), StringComparison.OrdinalIgnoreCase)
                || key.EndsWith("." + nameof(Operation.Bank2Amount), StringComparison.OrdinalIgnoreCase))
            .ToArray();

        foreach (var key in bank2Keys)
        {
            modelState.Remove(key);
        }
    }
}
