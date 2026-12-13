namespace RestoranOtomasyonu.Domain.Veri;

/// <summary>Kapanmış ya da iptal edilmiş bir siparişin rapor satırı (veritabanındaki <c>vw_siparis_raporu</c>).</summary>
/// <param name="AcilisGunu">Masanın açıldığı gün, Türkiye saatiyle.</param>
/// <param name="AcilisSaati">Masanın açıldığı saat (0–23), Türkiye saatiyle; yoğunluk raporu için.</param>
/// <param name="AcilisHaftaGunu">1 = pazartesi … 7 = pazar.</param>
/// <param name="KapanisGunu">Hesabın kapandığı (ya da siparişin iptal edildiği) gün; ciro bu güne yazılır.</param>
/// <param name="IptalMi">Siparişin tamamı iptal edildi mi?</param>
/// <param name="IptalKalemTutari">Mutfağa gönderildikten sonra iptal edilen kalemlerin tutarı.</param>
public sealed record SiparisRaporSatiri(
    int SiparisId,
    DateOnly AcilisGunu,
    int AcilisSaati,
    int AcilisHaftaGunu,
    DateOnly KapanisGunu,
    int GarsonId,
    string GarsonAdi,
    bool IptalMi,
    int KisiSayisi,
    decimal AraToplam,
    decimal IndirimTutari,
    decimal Toplam,
    decimal Nakit,
    decimal Kart,
    int IptalKalemSayisi,
    decimal IptalKalemTutari);

/// <summary>Bir ürünün bir günde kapanan siparişlerdeki satışı (<c>vw_urun_satislari</c>); indirim öncesi tutar.</summary>
public sealed record UrunSatisSatiri(DateOnly Gun, int UrunId, string UrunAdi, int KategoriId, string KategoriAdi, int Adet, decimal Tutar);

/// <summary>Bir malzemenin bir gündeki, türe göre toplanmış stok hareketi (<c>vw_stok_hareketleri_gunluk</c>).</summary>
/// <param name="Tur">Hareket türünün adı (Giris, SiparisTuketimi, Fire, SayimFarki).</param>
/// <param name="Miktar">Toplam etki: giriş artı, tüketim ve fire eksi.</param>
public sealed record StokHareketSatiri(DateOnly Gun, int MalzemeId, string Tur, decimal Miktar);

/// <summary>
/// Raporların veritabanındaki görünümlerden (view) okunması. Hesaplar SQL'de bir kez tanımlanır; iş katmanı satırları
/// tarih aralığına göre alıp özetler.
/// </summary>
public interface IRaporKaynagi
{
    /// <summary>Kapanış günü verilen aralıkta (ikisi de dahil) olan siparişler.</summary>
    Task<IReadOnlyList<SiparisRaporSatiri>> SiparislerAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default);

    Task<IReadOnlyList<UrunSatisSatiri>> UrunSatislariAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default);

    Task<IReadOnlyList<StokHareketSatiri>> StokHareketleriAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default);
}
