using RestoranOtomasyonu.Business.Raporlar;

namespace RestoranOtomasyonu.Desktop.DisaAktarma;

/// <summary>Dışa aktarılan raporun tamamı: ekranda gösterilen beş bölüm ve kimin, ne zaman oluşturduğu.</summary>
/// <param name="AralikMetni">"7 Aralık 2026 – 13 Aralık 2026"</param>
/// <param name="Olusturma">Türkiye saatiyle oluşturulma zamanı.</param>
public sealed record RaporIcerigi(
    string RestoranAdi,
    DateOnly IlkGun,
    DateOnly SonGun,
    string AralikMetni,
    string Olusturan,
    DateTime Olusturma,
    SatisOzeti Satis,
    UrunRaporu Urunler,
    IReadOnlyList<PersonelPerformansi> Personel,
    YogunlukRaporu Yogunluk,
    IReadOnlyList<StokRaporSatiri> Stok)
{
    /// <summary>Kaydetme penceresinde önerilen dosya adı (uzantısız): "Ruh-i Revan rapor 2026-12-07 - 2026-12-13".</summary>
    public string DosyaAdi => IlkGun == SonGun
        ? $"{RestoranAdi} rapor {IlkGun:yyyy-MM-dd}"
        : $"{RestoranAdi} rapor {IlkGun:yyyy-MM-dd} - {SonGun:yyyy-MM-dd}";
}

/// <summary>
/// Raporu bir dosya biçimine yazan sınıfların ortak arayüzü. Excel ve PDF yazıcıları aynı içeriği farklı biçimde
/// üretir; ekran hangisini kullandığını bilmeden yalnızca bu arayüzle çalışır (çok biçimlilik).
/// </summary>
public interface IRaporYazici
{
    /// <summary>Düğmede ve kaydetme penceresinde görünen ad (ör. "Excel").</summary>
    string BicimAdi { get; }

    /// <summary>Nokta olmadan dosya uzantısı (ör. "xlsx").</summary>
    string Uzanti { get; }

    void Yaz(RaporIcerigi rapor, Stream hedef);
}
