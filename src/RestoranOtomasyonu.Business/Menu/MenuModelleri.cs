using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Business.Menu;

public sealed record KategoriModeli(int Id, string Ad, int SiraNo, string? Aciklama, int UrunSayisi);

public sealed record AlerjenModeli(int Id, string Ad);

/// <summary>Menü yönetimi listesindeki bir ürün.</summary>
public sealed record UrunOzeti(
    int Id,
    string Ad,
    int KategoriId,
    string KategoriAdi,
    Para Fiyat,
    int HazirlamaSuresiDakika,
    bool SatistaMi,
    bool ReceteliMi,
    IReadOnlyList<string> Alerjenler)
{
    internal static UrunOzeti Olustur(Urun urun)
    {
        return new UrunOzeti(
            urun.Id,
            urun.Ad,
            urun.KategoriId,
            urun.Kategori.Ad,
            urun.Fiyat,
            urun.HazirlamaSuresiDakika,
            urun.SatistaMi,
            urun.ReceteKalemleri.Count > 0,
            urun.Alerjenler.Select(a => a.Ad).Order(TurkceSiralama.Karsilastirici).ToList());
    }
}

/// <summary>Ürün düzenleme ekranının tüm bilgileri.</summary>
public sealed record UrunDetayi(
    UrunOzeti Ozet,
    string? Aciklama,
    IReadOnlyList<AlerjenModeli> Alerjenler,
    IReadOnlyList<ReceteSatiri> Recete,
    IReadOnlyList<FiyatDegisikligi> FiyatGecmisi)
{
    internal static UrunDetayi Olustur(Urun urun)
    {
        return new UrunDetayi(
            UrunOzeti.Olustur(urun),
            urun.Aciklama,
            urun.Alerjenler.OrderBy(a => a.Ad, TurkceSiralama.Karsilastirici).Select(a => new AlerjenModeli(a.Id, a.Ad)).ToList(),
            urun.ReceteKalemleri.OrderBy(r => r.Malzeme.Ad, TurkceSiralama.Karsilastirici).Select(ReceteSatiri.Olustur).ToList(),
            urun.FiyatGecmisi.OrderByDescending(f => f.DegisimZamani)
                .Select(f => new FiyatDegisikligi(f.DegisimZamani, f.EskiFiyat, f.YeniFiyat, f.DegisimYuzdesi))
                .ToList());
    }
}

/// <param name="Miktar">Bir porsiyon için gereken miktar (malzemenin biriminde).</param>
public sealed record ReceteSatiri(int MalzemeId, string MalzemeAdi, OlcuBirimi Birim, decimal Miktar, string MiktarMetni)
{
    internal static ReceteSatiri Olustur(ReceteKalemi kalem)
    {
        return new ReceteSatiri(kalem.MalzemeId, kalem.Malzeme.Ad, kalem.Malzeme.Birim, kalem.Miktar, kalem.Malzeme.Birim.MiktarYaz(kalem.Miktar));
    }
}

public sealed record FiyatDegisikligi(DateTime Zaman, Para EskiFiyat, Para YeniFiyat, decimal DegisimYuzdesi);

/// <summary>Ürün ekleme ve güncelleme formunun bilgileri (fiyat ayrıca değiştirilir; geçmişe yazılsın diye).</summary>
public sealed record UrunBilgisi(string Ad, int KategoriId, int HazirlamaSuresiDakika, string? Aciklama = null);

/// <summary>Garsonun sipariş ekranındaki menü: kategoriler sırasıyla, satıştaki ürünleriyle.</summary>
public sealed record MenuKategorisi(int Id, string Ad, IReadOnlyList<MenuUrunu> Urunler);

/// <param name="StoktaVarMi">
/// Reçetedeki malzemeler bir porsiyon için yetiyor mu? Yetmiyorsa garson ürünü ekleyebilir ama
/// mutfağa gönderirken stok uyarısı alır; arayüz ürünü soluk gösterir.
/// </param>
public sealed record MenuUrunu(
    int Id,
    string Ad,
    string? Aciklama,
    Para Fiyat,
    int HazirlamaSuresiDakika,
    IReadOnlyList<string> Alerjenler,
    bool StoktaVarMi)
{
    internal static MenuUrunu Olustur(Urun urun)
    {
        return new MenuUrunu(
            urun.Id,
            urun.Ad,
            urun.Aciklama,
            urun.Fiyat,
            urun.HazirlamaSuresiDakika,
            urun.Alerjenler.Select(a => a.Ad).Order(TurkceSiralama.Karsilastirici).ToList(),
            urun.ReceteKalemleri.All(r => r.Malzeme.YeterliMi(r.Miktar)));
    }
}
