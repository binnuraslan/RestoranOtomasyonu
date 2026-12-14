using System.Globalization;
using System.Text.Json;
using RestoranOtomasyonu.AI.Sohbet;

namespace RestoranOtomasyonu.AI.Araclar;

/// <summary>
/// Yönetici asistanının çağırabildiği, yalnızca okuyan bir araç. Her araç bir iş servisini çağırıp sonucunu
/// modele verilecek sade bir nesneye çevirir. Araçlar hiçbir kaydı değiştirmez ve müşteri bilgisi döndürmez.
/// </summary>
public interface IAsistanAraci
{
    AracTanimi Tanim { get; }

    /// <summary>Ekranda "kullanılan veriler" altında gösterilen ad (ör. "Satış özeti").</summary>
    string GorunenAd { get; }

    /// <returns>JSON'a çevrilecek sonuç nesnesi.</returns>
    /// <exception cref="ArgumentException">Model geçersiz bir parametre verdiyse; mesajı modele geri gönderilir.</exception>
    Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal);
}

/// <summary>Araçların ortak temeli: tanımı oluşturur ve tarih gibi parametreleri okur.</summary>
public abstract class AsistanAraci : IAsistanAraci
{
    /// <summary>Tarih parametrelerinin biçimi; şemalarda modele de bu söylenir.</summary>
    protected const string TarihBicimi = "yyyy-MM-dd";

    protected static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    protected AsistanAraci(string ad, string gorunenAd, string aciklama, string parametreSemasi)
    {
        Tanim = new AracTanimi(ad, aciklama, JsonDocument.Parse(parametreSemasi).RootElement.Clone());
        GorunenAd = gorunenAd;
    }

    public AracTanimi Tanim { get; }

    public string GorunenAd { get; }

    public abstract Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal);

    /// <summary>İki tarihli araçların ortak parametre şeması.</summary>
    protected const string AralikSemasi = """
        {"type":"object","properties":{
          "ilk_gun":{"type":"string","description":"Başlangıç günü, YYYY-MM-DD (Türkiye saatiyle)"},
          "son_gun":{"type":"string","description":"Bitiş günü, YYYY-MM-DD (dahil)"}},
         "required":["ilk_gun","son_gun"]}
        """;

    protected static DateOnly Gun(JsonElement girdi, string ad)
    {
        if (!girdi.TryGetProperty(ad, out var deger) || deger.ValueKind != JsonValueKind.String
            || !DateOnly.TryParseExact(deger.GetString(), TarihBicimi, CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
        {
            throw new ArgumentException($"'{ad}' parametresi {TarihBicimi} biçiminde bir tarih olmalı.");
        }

        return gun;
    }

    protected static (DateOnly Ilk, DateOnly Son) Aralik(JsonElement girdi) => (Gun(girdi, "ilk_gun"), Gun(girdi, "son_gun"));

    protected static string? Metin(JsonElement girdi, string ad) =>
        girdi.TryGetProperty(ad, out var deger) && deger.ValueKind == JsonValueKind.String ? deger.GetString() : null;

    protected static bool Mantiksal(JsonElement girdi, string ad) =>
        girdi.TryGetProperty(ad, out var deger) && deger.ValueKind == JsonValueKind.True;

    protected static int Sayi(JsonElement girdi, string ad, int varsayilan, int enAz, int enCok) =>
        girdi.TryGetProperty(ad, out var deger) && deger.TryGetInt32(out var sayi) ? Math.Clamp(sayi, enAz, enCok) : varsayilan;
}
