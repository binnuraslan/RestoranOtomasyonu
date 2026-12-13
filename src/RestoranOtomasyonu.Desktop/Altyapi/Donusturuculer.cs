using Avalonia.Data.Converters;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Görünümlerde verinin ekrandaki yazılışını belirleyen dönüştürücüler.</summary>
public static class Donusturuculer
{
    /// <summary>"Alerjen: gluten, süt"</summary>
    public static IValueConverter AlerjenMetni { get; } =
        new FuncValueConverter<IReadOnlyList<string>, string>(alerjenler => $"Alerjen: {string.Join(", ", alerjenler ?? [])}");

    public static IValueConverter AktifPasif { get; } = new FuncValueConverter<bool, string>(aktif => aktif ? "Aktif" : "Pasif");

    /// <summary>UTC zamanı Türkiye saatiyle yazar: "13.12.2026 19:30".</summary>
    public static IValueConverter YerelTarihSaat { get; } =
        new FuncValueConverter<DateTime, string>(utc => YerelSaat.Cevir(utc).ToString("dd.MM.yyyy HH:mm"));

    /// <summary>Rakamlarıyla saklanan telefonu okunur yazar: "05321112233" → "0532 111 22 33".</summary>
    public static IValueConverter Telefon { get; } = new FuncValueConverter<string?, string>(telefon =>
        telefon is { Length: 11 } t && t.All(char.IsAsciiDigit)
            ? $"{t[..4]} {t[4..7]} {t[7..9]} {t[9..]}"
            : telefon ?? string.Empty);
}
