using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Stok;

/// <summary>
/// Malzeme ve tedarikçi tanımları ile stok defteri işlemleri: mal girişi, fire ve sayım.
/// Siparişlerin stok düşümü burada değil, mutfağa gönderirken sipariş servisinde yapılır.
/// </summary>
public sealed class StokServisi(
    IDepo<Malzeme> malzemeler,
    IDepo<Tedarikci> tedarikciler,
    IDepo<StokHareketi> hareketler,
    IDepo<Urun> urunler,
    IslemBaglami baglam)
{
    // ---- Malzemeler ----

    /// <param name="yalnizcaKritikler">Yalnızca kritik seviyedeki (sipariş verilmesi gereken) malzemeler.</param>
    public async Task<IReadOnlyList<MalzemeModeli>> MalzemeleriListeleAsync(bool yalnizcaKritikler = false, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var liste = await malzemeler.ListeleAsync(iptal);
        return liste
            .Where(m => !yalnizcaKritikler || m.KritikSeviyedeMi)
            .OrderByDescending(m => m.KritikSeviyedeMi).ThenBy(m => m.Ad, TurkceSiralama.Karsilastirici)
            .Select(MalzemeModeli.Olustur)
            .ToList();
    }

    public async Task<MalzemeModeli> MalzemeEkleAsync(string ad, OlcuBirimi birim, decimal kritikSeviye, int? tedarikciId = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = new Malzeme(ad, birim, kritikSeviye, await TedarikciBulAsync(tedarikciId, iptal));
        malzemeler.Ekle(malzeme);
        await baglam.KaydetAsync(iptal);
        return MalzemeModeli.Olustur(malzeme);
    }

    public async Task<MalzemeModeli> MalzemeGuncelleAsync(int id, string ad, decimal kritikSeviye, int? tedarikciId = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = await MalzemeBulAsync(id, iptal);
        malzeme.BilgileriGuncelle(ad, kritikSeviye, await TedarikciBulAsync(tedarikciId, iptal));
        await baglam.KaydetAsync(iptal);
        return MalzemeModeli.Olustur(malzeme);
    }

    /// <exception cref="GecersizIslemIstisnasi">Malzeme bir ürünün reçetesinde kullanılıyorsa.</exception>
    public async Task MalzemeSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = await MalzemeBulAsync(id, iptal);
        var kullananlar = await urunler.ListeleAsync(u => u.ReceteKalemleri.Any(r => r.MalzemeId == id), iptal);
        if (kullananlar.Count > 0)
        {
            throw new GecersizIslemIstisnasi(
                $"{malzeme.Ad} şu ürünlerin reçetesinde kullanılıyor: {string.Join(", ", kullananlar.Select(u => u.Ad).Order(TurkceSiralama.Karsilastirici).Take(5))}. Önce reçetelerden çıkarın.");
        }

        malzemeler.Sil(malzeme);
        await baglam.KaydetAsync(iptal);
    }

    // ---- Stok defteri ----

    /// <summary>Tedarikçiden gelen malı stoğa ekler.</summary>
    public async Task<MalzemeModeli> GirisYapAsync(int malzemeId, decimal miktar, string? aciklama = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = await MalzemeBulAsync(malzemeId, iptal);
        malzeme.Giris(miktar, baglam.Simdi, aciklama);
        await baglam.KaydetAsync(iptal);
        return MalzemeModeli.Olustur(malzeme);
    }

    /// <summary>Bozulan ya da kullanılamaz hâle gelen malzemeyi nedeniyle birlikte stoktan düşer.</summary>
    public async Task<MalzemeModeli> FireKaydetAsync(int malzemeId, decimal miktar, string neden, CancellationToken iptal = default)
    {
        var personel = await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = await MalzemeBulAsync(malzemeId, iptal);
        var hareket = malzeme.FireKaydet(miktar, baglam.Simdi, neden);
        baglam.Gunluge(IslemTuru.FireKaydedildi, personel, $"{malzeme.Ad}: {malzeme.Birim.MiktarYaz(-hareket.Miktar)} fire. Neden: {hareket.Aciklama}");
        await baglam.KaydetAsync(iptal);
        return MalzemeModeli.Olustur(malzeme);
    }

    /// <summary>
    /// Sayımda bulunan gerçek miktarları girer. Sistemle farklı çıkan her malzeme için fark kadar
    /// düzeltme hareketi oluşturulur; tümü tek işlemde kaydedilir ve günlüğe özet yazılır.
    /// </summary>
    public async Task<SayimSonucu> SayimGirAsync(IReadOnlyCollection<SayimSatiri> satirlar, string? aciklama = null, CancellationToken iptal = default)
    {
        var personel = await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        if (satirlar.Count == 0)
        {
            throw new GecersizDegerIstisnasi("Sayım", "Sayım için en az bir malzeme girilmelidir.");
        }

        if (satirlar.DistinctBy(s => s.MalzemeId).Count() != satirlar.Count)
        {
            throw new GecersizDegerIstisnasi("Sayım", "Aynı malzeme sayımda birden fazla kez girilmiş.");
        }

        var idler = satirlar.Select(s => s.MalzemeId).ToHashSet();
        var sayilanlar = (await malzemeler.ListeleAsync(m => idler.Contains(m.Id), iptal)).ToDictionary(m => m.Id);
        var farklar = new List<string>();
        foreach (var satir in satirlar)
        {
            var malzeme = sayilanlar.GetValueOrDefault(satir.MalzemeId) ?? throw new KayitBulunamadiIstisnasi("Malzeme", satir.MalzemeId);
            if (malzeme.SayimSonucuGir(satir.SayilanMiktar, baglam.Simdi, aciklama) is { } hareket)
            {
                farklar.Add($"{malzeme.Ad} {(hareket.Miktar > 0 ? "+" : string.Empty)}{malzeme.Birim.MiktarYaz(hareket.Miktar)}");
            }
        }

        var ozet = farklar.Count == 0
            ? $"{satirlar.Count} malzeme sayıldı; fark yok."
            : $"{satirlar.Count} malzeme sayıldı, {farklar.Count} farklı: {string.Join(", ", farklar)}";
        baglam.Gunluge(IslemTuru.SayimYapildi, personel, ozet);
        await baglam.KaydetAsync(iptal);

        var sonuc = sayilanlar.Values.OrderBy(m => m.Ad, TurkceSiralama.Karsilastirici).Select(MalzemeModeli.Olustur).ToList();
        return new SayimSonucu(satirlar.Count, farklar.Count, sonuc);
    }

    /// <summary>Malzemenin verilen günler arasındaki (Türkiye saatiyle, ikisi de dahil) hareketleri, en yeniden eskiye.</summary>
    public async Task<IReadOnlyList<StokHareketiModeli>> HareketleriListeleAsync(int malzemeId, DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzeme = await MalzemeBulAsync(malzemeId, iptal);
        var (baslangic, bitis) = TarihAraligi.Utc(ilkGun, sonGun);
        var liste = await hareketler.ListeleAsync(h => h.MalzemeId == malzemeId && h.Zaman >= baslangic && h.Zaman < bitis, iptal);
        return liste.OrderByDescending(h => h.Zaman).ThenByDescending(h => h.Id).Select(h => StokHareketiModeli.Olustur(h, malzeme.Birim)).ToList();
    }

    // ---- Tedarikçiler ----

    public async Task<IReadOnlyList<TedarikciModeli>> TedarikcileriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var malzemeSayilari = (await malzemeler.ListeleAsync(m => m.TedarikciId != null, iptal)).CountBy(m => m.TedarikciId!.Value).ToDictionary();
        return (await tedarikciler.ListeleAsync(iptal))
            .OrderBy(t => t.Ad, TurkceSiralama.Karsilastirici)
            .Select(t => new TedarikciModeli(t.Id, t.Ad, t.YetkiliKisi, t.Telefon, t.Eposta, malzemeSayilari.GetValueOrDefault(t.Id)))
            .ToList();
    }

    public async Task<TedarikciModeli> TedarikciEkleAsync(TedarikciBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var tedarikci = new Tedarikci(bilgi.Ad, bilgi.YetkiliKisi, bilgi.Telefon, bilgi.Eposta);
        tedarikciler.Ekle(tedarikci);
        await baglam.KaydetAsync(iptal);
        return new TedarikciModeli(tedarikci.Id, tedarikci.Ad, tedarikci.YetkiliKisi, tedarikci.Telefon, tedarikci.Eposta, 0);
    }

    public async Task TedarikciGuncelleAsync(int id, TedarikciBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var tedarikci = await TedarikciBulAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Tedarikçi", id);
        tedarikci.BilgileriGuncelle(bilgi.Ad, bilgi.YetkiliKisi, bilgi.Telefon, bilgi.Eposta);
        await baglam.KaydetAsync(iptal);
    }

    /// <exception cref="GecersizIslemIstisnasi">Tedarikçiye bağlı malzeme varsa.</exception>
    public async Task TedarikciSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.StokYonetimi, iptal);
        var tedarikci = await TedarikciBulAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Tedarikçi", id);
        if (await malzemeler.VarMiAsync(m => m.TedarikciId == id, iptal))
        {
            throw new GecersizIslemIstisnasi($"{tedarikci.Ad} malzemelere tedarikçi olarak atanmış; önce malzemelerin tedarikçisini değiştirin.");
        }

        tedarikciler.Sil(tedarikci);
        await baglam.KaydetAsync(iptal);
    }

    private async Task<Malzeme> MalzemeBulAsync(int id, CancellationToken iptal)
    {
        return await malzemeler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Malzeme", id);
    }

    private async Task<Tedarikci?> TedarikciBulAsync(int? id, CancellationToken iptal)
    {
        if (id is null)
        {
            return null;
        }

        return await tedarikciler.GetirAsync(id.Value, iptal) ?? throw new KayitBulunamadiIstisnasi("Tedarikçi", id.Value);
    }
}
