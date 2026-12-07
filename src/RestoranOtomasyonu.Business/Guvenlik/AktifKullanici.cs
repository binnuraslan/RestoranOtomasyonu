using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// Oturum açmış personelin arayüzün ihtiyaç duyduğu özeti. Arayüz menüleri ve butonları
/// <see cref="Yetkiler"/>'e göre gösterir; asıl yetki denetimi yine de her işlemde iş katmanında yapılır.
/// </summary>
public sealed record AktifKullanici(
    int PersonelId,
    string KullaniciAdi,
    string AdSoyad,
    string RolAdi,
    IReadOnlySet<Yetki> Yetkiler,
    bool ParolaDegistirilmeli,
    bool ZamanAsiminaUgrarMi)
{
    public bool YetkisiVarMi(Yetki yetki)
    {
        return Yetkiler.Contains(yetki);
    }

    internal static AktifKullanici Olustur(Personel personel)
    {
        return new AktifKullanici(
            personel.Id,
            personel.KullaniciAdi,
            personel.AdSoyad,
            personel.RolAdi,
            personel.Yetkiler,
            personel.ParolaDegistirilmeli,
            personel.OturumZamanAsiminaUgrarMi);
    }
}

/// <summary>Garsonun oturumundayken yönetici onayı gereken bir işlemi onaylayan yöneticinin bilgileri.</summary>
/// <param name="KullaniciAdi">Onaylayan yöneticinin kullanıcı adı.</param>
/// <param name="Parola">Onaylayan yöneticinin parolası; saklanmaz, yalnızca doğrulanır.</param>
public sealed record YoneticiOnayi(string KullaniciAdi, string Parola);

/// <summary>Oturumun neden kapandığı.</summary>
public enum OturumKapanmaNedeni
{
    /// <summary>Personel "Çıkış" dedi.</summary>
    Cikis,

    /// <summary>Uzun süre işlem yapılmadı.</summary>
    ZamanAsimi,

    /// <summary>Personel bu arada pasifleştirildi ya da silindi.</summary>
    HesapKapatildi,
}
