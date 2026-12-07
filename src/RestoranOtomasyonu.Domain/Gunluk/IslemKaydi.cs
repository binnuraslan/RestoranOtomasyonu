using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Domain.Gunluk;

/// <summary>
/// İşlem günlüğünün bir satırı: kimin, ne zaman, hangi kritik işlemi yaptığı (iptal, indirim,
/// fiyat değişikliği, giriş denemeleri vb.). Kayıtlar yalnızca eklenir; değiştirilemez ve silinemez.
/// </summary>
public class IslemKaydi : Varlik
{
    public const int AciklamaEnUzun = 500;
    public const int KullaniciAdiEnUzun = 50;

    private IslemKaydi()
    {
    }

    /// <param name="personel">İşlemi yapan personel; bilinmeyen kullanıcı adıyla giriş denemesinde <c>null</c>.</param>
    /// <param name="kullaniciAdi">
    /// İşlemde kullanılan kullanıcı adı. Personel sonradan silinse ya da adı değişse bile
    /// kaydın kime ait olduğu okunabilsin diye ayrıca saklanır.
    /// </param>
    public IslemKaydi(IslemTuru tur, Personel? personel, string kullaniciAdi, string aciklama, DateTime zaman)
    {
        Tur = Kontrol.TanimliDeger(tur, "İşlem türü");
        Personel = personel;
        PersonelId = personel?.Id;
        KullaniciAdi = Kontrol.Metin(kullaniciAdi, "Kullanıcı adı", KullaniciAdiEnUzun);
        Aciklama = Kontrol.Metin(aciklama, "Açıklama", AciklamaEnUzun);
        Zaman = Kontrol.Utc(zaman, "Zaman");
    }

    public IslemTuru Tur { get; private set; }

    public int? PersonelId { get; private set; }

    public Personel? Personel { get; private set; }

    public string KullaniciAdi { get; private set; } = null!;

    public string Aciklama { get; private set; } = null!;

    public DateTime Zaman { get; private set; }

    public override string ToString()
    {
        return $"{YerelSaat.Cevir(Zaman):dd.MM.yyyy HH:mm} {KullaniciAdi}: {Tur.GorunenAd()} – {Aciklama}";
    }
}
