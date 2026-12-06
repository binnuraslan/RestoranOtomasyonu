using System.Globalization;

namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// UTC olarak saklanan zamanları kullanıcıya gösterilecek Türkiye saatine çevirir.
/// </summary>
public static class YerelSaat
{
    private static readonly TimeZoneInfo Turkiye = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    public static DateTime Cevir(DateTime utc)
    {
        return TimeZoneInfo.ConvertTimeFromUtc(Kontrol.Utc(utc, "Zaman"), Turkiye);
    }

    /// <summary>Türkiye saatiyle verilen zamanı veritabanında saklanacak UTC zamana çevirir.</summary>
    public static DateTime UtcyeCevir(DateTime yerel)
    {
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(yerel, DateTimeKind.Unspecified), Turkiye);
    }

    /// <summary>Zaman aralığını "04.12.2026 19:00–21:00" biçiminde yazar.</summary>
    public static string AralikYaz(DateTime baslangicUtc, DateTime bitisUtc)
    {
        var baslangic = Cevir(baslangicUtc);
        var bitis = Cevir(bitisUtc);
        var bitisBicimi = baslangic.Date == bitis.Date ? "HH:mm" : "dd.MM.yyyy HH:mm";

        return $"{baslangic.ToString("dd.MM.yyyy HH:mm", TurkceKultur)}–{bitis.ToString(bitisBicimi, TurkceKultur)}";
    }
}
