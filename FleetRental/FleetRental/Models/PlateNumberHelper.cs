using System.Text.RegularExpressions;

namespace FleetRental.Models;

public static class PlateNumberHelper
{
    public static bool IsStructured(string? plate) =>
        plate is not null && Regex.IsMatch(plate, @"\A[0-9٠-٩۰-۹]{1,4}\p{L}{3}\z");

    public static string Display(string? plate) =>
        IsStructured(plate) ? "\u2066" + string.Join(" ", plate!.ToCharArray()) + "\u2069" : plate ?? string.Empty;
}
