using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Menu;

/// <summary>
/// Menü tanımları (kategori, ürün, fiyat, alerjen, reçete) ve garsonun sipariş ekranındaki menü.
/// Fiyat değişiklikleri ürünün fiyat geçmişine ve işlem günlüğüne yazılır; eski siparişlerin tutarı değişmez.
/// </summary>
public sealed class MenuServisi(
    IDepo<Kategori> kategoriler,
    IDepo<Urun> urunler,
    IDepo<Alerjen> alerjenler,
    IDepo<Malzeme> malzemeler,
    IslemBaglami baglam)
{
    /// <summary>Sipariş ekranındaki menü: sıralı kategoriler ve satıştaki ürünleri (boş kategoriler gösterilmez).</summary>
    public async Task<IReadOnlyList<MenuKategorisi>> SiparisMenusuAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync([Yetki.SiparisYonetimi, Yetki.MenuYonetimi], iptal);
        var satistakiler = await urunler.ListeleAsync(u => u.SatistaMi, iptal);
        return satistakiler
            .GroupBy(u => u.Kategori)
            .OrderBy(g => g.Key.SiraNo).ThenBy(g => g.Key.Ad, TurkceSiralama.Karsilastirici)
            .Select(g => new MenuKategorisi(g.Key.Id, g.Key.Ad, g.OrderBy(u => u.Ad, TurkceSiralama.Karsilastirici).Select(MenuUrunu.Olustur).ToList()))
            .ToList();
    }

    // ---- Kategoriler ----

    public async Task<IReadOnlyList<KategoriModeli>> KategorileriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urunSayilari = (await urunler.ListeleAsync(iptal)).CountBy(u => u.KategoriId).ToDictionary();
        return (await kategoriler.ListeleAsync(iptal))
            .OrderBy(k => k.SiraNo).ThenBy(k => k.Ad, TurkceSiralama.Karsilastirici)
            .Select(k => new KategoriModeli(k.Id, k.Ad, k.SiraNo, k.Aciklama, urunSayilari.GetValueOrDefault(k.Id)))
            .ToList();
    }

    public async Task<KategoriModeli> KategoriEkleAsync(string ad, int siraNo, string? aciklama = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var kategori = new Kategori(ad, siraNo, aciklama);
        kategoriler.Ekle(kategori);
        await baglam.KaydetAsync(iptal);
        return new KategoriModeli(kategori.Id, kategori.Ad, kategori.SiraNo, kategori.Aciklama, 0);
    }

    public async Task KategoriGuncelleAsync(int id, string ad, int siraNo, string? aciklama = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var kategori = await KategoriBulAsync(id, iptal);
        kategori.BilgileriGuncelle(ad, siraNo, aciklama);
        await baglam.KaydetAsync(iptal);
    }

    /// <exception cref="GecersizIslemIstisnasi">Kategoride ürün varsa.</exception>
    public async Task KategoriSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var kategori = await KategoriBulAsync(id, iptal);
        if (await urunler.VarMiAsync(u => u.KategoriId == id, iptal))
        {
            throw new GecersizIslemIstisnasi($"{kategori.Ad} kategorisinde ürünler var; önce ürünleri başka kategoriye taşıyın ya da silin.");
        }

        kategoriler.Sil(kategori);
        await baglam.KaydetAsync(iptal);
    }

    // ---- Alerjenler ----

    public async Task<IReadOnlyList<AlerjenModeli>> AlerjenleriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync([Yetki.MenuYonetimi, Yetki.SiparisYonetimi], iptal);
        return (await alerjenler.ListeleAsync(iptal)).OrderBy(a => a.Ad, TurkceSiralama.Karsilastirici).Select(a => new AlerjenModeli(a.Id, a.Ad)).ToList();
    }

    public async Task<AlerjenModeli> AlerjenEkleAsync(string ad, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var alerjen = new Alerjen(ad);
        alerjenler.Ekle(alerjen);
        await baglam.KaydetAsync(iptal);
        return new AlerjenModeli(alerjen.Id, alerjen.Ad);
    }

    public async Task AlerjenAdiniDegistirAsync(int id, string ad, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var alerjen = await AlerjenBulAsync(id, iptal);
        alerjen.AdDegistir(ad);
        await baglam.KaydetAsync(iptal);
    }

    /// <exception cref="GecersizIslemIstisnasi">Alerjen bir üründe kullanılıyorsa.</exception>
    public async Task AlerjenSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var alerjen = await AlerjenBulAsync(id, iptal);
        var kullanan = (await urunler.ListeleAsync(u => u.Alerjenler.Any(a => a.Id == id), iptal)).FirstOrDefault();
        if (kullanan is not null)
        {
            throw new GecersizIslemIstisnasi($"{alerjen.Ad}, {kullanan.Ad} gibi ürünlerde kullanılıyor; önce ürünlerden çıkarın.");
        }

        alerjenler.Sil(alerjen);
        await baglam.KaydetAsync(iptal);
    }

    // ---- Ürünler ----

    /// <param name="kategoriId">Yalnızca bu kategorinin ürünleri; <c>null</c> ise tümü.</param>
    public async Task<IReadOnlyList<UrunOzeti>> UrunleriListeleAsync(int? kategoriId = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var liste = await urunler.ListeleAsync(u => kategoriId == null || u.KategoriId == kategoriId, iptal);
        return liste.OrderBy(u => u.Kategori.SiraNo).ThenBy(u => u.Ad, TurkceSiralama.Karsilastirici).Select(UrunOzeti.Olustur).ToList();
    }

    public async Task<UrunDetayi> UrunGetirAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        return UrunDetayi.Olustur(await UrunBulAsync(id, iptal));
    }

    /// <summary>Yeni ürün ekler; ürün hemen satışa açılır.</summary>
    public async Task<UrunDetayi> UrunEkleAsync(UrunBilgisi bilgi, Para fiyat, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var kategori = await KategoriBulAsync(bilgi.KategoriId, iptal);
        var urun = new Urun(bilgi.Ad, kategori, fiyat, bilgi.HazirlamaSuresiDakika, bilgi.Aciklama);
        urunler.Ekle(urun);
        await baglam.KaydetAsync(iptal);
        return UrunDetayi.Olustur(urun);
    }

    public async Task<UrunDetayi> UrunGuncelleAsync(int id, UrunBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(id, iptal);
        var kategori = await KategoriBulAsync(bilgi.KategoriId, iptal);
        urun.BilgileriGuncelle(bilgi.Ad, kategori, bilgi.HazirlamaSuresiDakika, bilgi.Aciklama);
        await baglam.KaydetAsync(iptal);
        return UrunDetayi.Olustur(urun);
    }

    /// <summary>
    /// Fiyatı değiştirir; değişiklik fiyat geçmişine ve işlem günlüğüne yazılır. Açık siparişlerdeki
    /// kalemler eklendikleri andaki fiyatla kalır.
    /// </summary>
    public async Task<UrunDetayi> FiyatDegistirAsync(int id, Para yeniFiyat, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(id, iptal);
        var eskiFiyat = urun.Fiyat;
        var degisiklik = urun.FiyatDegistir(yeniFiyat, baglam.Simdi);
        if (degisiklik is not null)
        {
            baglam.Gunluge(
                IslemTuru.FiyatDegistirildi,
                yonetici,
                $"{urun.Ad}: {eskiFiyat} → {yeniFiyat} (%{degisiklik.DegisimYuzdesi:+0.#;-0.#})");
            await baglam.KaydetAsync(iptal);
        }

        return UrunDetayi.Olustur(urun);
    }

    /// <param name="satista"><c>true</c> satışa açar, <c>false</c> satıştan kaldırır (ör. günün malzemesi bitti).</param>
    public async Task SatisDurumunuDegistirAsync(int id, bool satista, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(id, iptal);
        if (satista)
        {
            urun.SatisaAc();
        }
        else
        {
            urun.SatistanKaldir();
        }

        await baglam.KaydetAsync(iptal);
    }

    /// <summary>Ürünün alerjenlerini verilen listeyle aynı yapar (eksikler eklenir, fazlalar çıkarılır).</summary>
    public async Task<UrunDetayi> AlerjenleriAyarlaAsync(int id, IReadOnlyCollection<int> alerjenIdleri, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(id, iptal);
        var istenen = alerjenIdleri.ToHashSet();
        var secilenler = await alerjenler.ListeleAsync(a => istenen.Contains(a.Id), iptal);
        if (secilenler.Count != istenen.Count)
        {
            throw new GecersizDegerIstisnasi("Alerjenler", "Seçilen alerjenlerden biri bulunamadı.");
        }

        foreach (var fazla in urun.Alerjenler.Where(a => !istenen.Contains(a.Id)).ToList())
        {
            urun.AlerjenCikar(fazla);
        }

        foreach (var alerjen in secilenler)
        {
            urun.AlerjenEkle(alerjen);
        }

        await baglam.KaydetAsync(iptal);
        return UrunDetayi.Olustur(urun);
    }

    /// <summary>Malzemeyi reçeteye ekler ya da porsiyon miktarını günceller.</summary>
    /// <param name="porsiyonMiktari">Bir porsiyon için gereken miktar (malzemenin biriminde: g, ml ya da adet).</param>
    public async Task<UrunDetayi> ReceteyeEkleVeyaGuncelleAsync(int urunId, int malzemeId, decimal porsiyonMiktari, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(urunId, iptal);
        var malzeme = await malzemeler.GetirAsync(malzemeId, iptal) ?? throw new KayitBulunamadiIstisnasi("Malzeme", malzemeId);
        urun.ReceteyeEkleVeyaGuncelle(malzeme, porsiyonMiktari);
        await baglam.KaydetAsync(iptal);
        return UrunDetayi.Olustur(urun);
    }

    public async Task<UrunDetayi> RecetedenCikarAsync(int urunId, int malzemeId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        var urun = await UrunBulAsync(urunId, iptal);
        var kalem = urun.ReceteKalemleri.FirstOrDefault(r => r.MalzemeId == malzemeId)
            ?? throw new GecersizIslemIstisnasi("Bu malzeme ürünün reçetesinde yok.");
        urun.RecetedenCikar(kalem.Malzeme);
        await baglam.KaydetAsync(iptal);
        return UrunDetayi.Olustur(urun);
    }

    /// <summary>Ürünü menüden kaldırır (yumuşak silme); geçmiş siparişlerde adıyla görünmeye devam eder.</summary>
    public async Task UrunSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MenuYonetimi, iptal);
        urunler.Sil(await UrunBulAsync(id, iptal));
        await baglam.KaydetAsync(iptal);
    }

    private async Task<Kategori> KategoriBulAsync(int id, CancellationToken iptal)
    {
        return await kategoriler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Kategori", id);
    }

    private async Task<Urun> UrunBulAsync(int id, CancellationToken iptal)
    {
        return await urunler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Ürün", id);
    }

    private async Task<Alerjen> AlerjenBulAsync(int id, CancellationToken iptal)
    {
        return await alerjenler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Alerjen", id);
    }
}
