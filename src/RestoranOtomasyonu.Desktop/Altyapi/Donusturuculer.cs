using Avalonia.Data.Converters;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Görünümlerde verinin ekrandaki yazılışını belirleyen dönüştürücüler.</summary>
public static class Donusturuculer
{
    /// <summary>"Alerjen: gluten, süt"</summary>
    public static IValueConverter AlerjenMetni { get; } =
        new FuncValueConverter<IReadOnlyList<string>, string>(alerjenler => $"Alerjen: {string.Join(", ", alerjenler ?? [])}");
}
