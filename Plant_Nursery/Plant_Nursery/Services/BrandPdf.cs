using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Plant_Nursery.Services;

internal static class BrandPdf
{
    public const string FontFamily = "Noto Naskh Arabic";
    public static readonly Color Green = Color.FromHex("#405A40");
    private static readonly string Mark = ReadMark();

    public static void Compose(IContainer container)
    {
        container.AlignRight().Row(row =>
        {
            row.AutoItem().AlignMiddle().Text("مشتل حقول الجنوب")
                .FontSize(17)
                .SemiBold()
                .FontColor(Green);
            row.ConstantItem(48).Height(48).Svg(Mark);
        });
    }

    private static string ReadMark()
    {
        using var stream = typeof(BrandPdf).Assembly.GetManifestResourceStream("PlantNursery.BrandMark.svg")
            ?? throw new InvalidOperationException("تعذر تحميل شعار المشتل للتقارير.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
