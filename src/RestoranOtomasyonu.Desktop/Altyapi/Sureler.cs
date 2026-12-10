using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>Süre ve saatlerin ekrandaki yazılışı.</summary>
internal static class Sureler
{
    /// <summary>"şimdi", "45 dk" ya da "1 sa 20 dk".</summary>
    public static string Yaz(TimeSpan sure)
    {
        var dakika = (int)sure.TotalMinutes;
        return dakika switch
        {
            < 1 => "şimdi",
            < 60 => $"{dakika} dk",
            _ when dakika % 60 == 0 => $"{dakika / 60} sa",
            _ => $"{dakika / 60} sa {dakika % 60} dk",
        };
    }

    /// <summary>"şimdi", "45 dk önce" ya da "1 sa 20 dk önce".</summary>
    public static string Once(TimeSpan sure)
    {
        return sure.TotalMinutes < 1 ? Yaz(sure) : $"{Yaz(sure)} önce";
    }

    /// <summary>UTC zamanın Türkiye saatiyle yazılışı: "19:30".</summary>
    public static string Saat(DateTime utc)
    {
        return YerelSaat.Cevir(utc).ToString("HH:mm");
    }
}
