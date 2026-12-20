using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace FleetRental.Models;

public static class EnumExtensions
{
    /// <summary>يعيد الاسم العربي من <see cref="DisplayAttribute"/> أو اسم القيمة إن لم يوجد.</summary>
    public static string GetDisplayName(this Enum value)
    {
        var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return member?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }
}
