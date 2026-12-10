using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Siparisler;

/// <summary>Garsonun masa ve sipariş işlemleri: masa açma, ürün ekleme, mutfağa gönderme, servis, iptal ve indirim.</summary>
/// <remarks>
/// Her garson her masada işlem yapabilir; masayı açan garson siparişte kayıtlı kalır ve yalnızca masa devriyle
/// değişir. Gönderilmiş kalem ya da sipariş iptali ve indirim yönetici onayı ister: oturumdaki personelin yetkisi
/// yoksa yönetici, garsonun oturumu kapanmadan kendi kullanıcı adı ve parolasıyla onaylar (<see cref="YoneticiOnayi"/>).
/// </remarks>
public sealed class SiparisServisi(
    IDepo<Siparis> siparisler,
    IDepo<Masa> masalar,
    IDepo<Urun> urunler,
    IDepo<Personel> personeller,
    MasaUygunlugu masaUygunlugu,
    GelmeyenRezervasyonTakibi gelmeyenler,
    IslemBaglami baglam)
{
    /// <summary>Siparişi görüntüleyebilenler: garson (sipariş) ve kasiyer (ödeme).</summary>
    private static readonly Yetki[] GoruntulemeYetkileri = [Yetki.SiparisYonetimi, Yetki.OdemeAlma];

    /// <summary>
    /// Masayı açar. Masanın yaklaşan bir rezervasyonu varsa masa yalnızca o rezervasyon seçilerek açılabilir;
    /// bu durumda rezervasyon aynı işlemde "Geldi" olur.
    /// </summary>
    /// <param name="rezervasyonId">Rezervasyonlu müşteri geldiyse rezervasyonu; kapıdan gelen müşteri için <c>null</c>.</param>
    /// <exception cref="GecersizIslemIstisnasi">Masa doluysa, ayrılmışsa ya da seçilen rezervasyon bu masada şu an karşılanamıyorsa.</exception>
    public async Task<SiparisDetayi> MasaAcAsync(int masaId, int kisiSayisi, int? rezervasyonId = null, CancellationToken iptal = default)
    {
        var garson = await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        await gelmeyenler.IsaretleAsync(iptal);
        var masa = await masalar.GetirAsync(masaId, iptal) ?? throw new KayitBulunamadiIstisnasi("Masa", masaId);
        await masaUygunlugu.BosOlmaliAsync(masa, iptal);

        if (rezervasyonId is null)
        {
            await masaUygunlugu.RezervasyonsuzAcilabilirOlmaliAsync(masa, iptal);
        }
        else
        {
            var rezervasyon = (await masaUygunlugu.KorunanRezervasyonlarAsync(masa.Id, iptal)).FirstOrDefault(r => r.Id == rezervasyonId)
                ?? throw new GecersizIslemIstisnasi(
                    $"Seçilen rezervasyon {masa} için şu an karşılanamaz; rezervasyon başka bir masaya ait, iptal edilmiş ya da saati uygun değil.");
            rezervasyon.MusteriGeldi();
        }

        var siparis = new Siparis(masa, garson, kisiSayisi, baglam.Simdi);
        siparisler.Ekle(siparis);
        await baglam.KaydetAsync(iptal);
        return Detay(siparis);
    }

    public async Task<SiparisDetayi> GetirAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        return Detay(await BulAsync(siparisId, iptal));
    }

    /// <returns>Masanın açık siparişi; masa boşsa <c>null</c>.</returns>
    public async Task<SiparisDetayi?> MasaninAcikSiparisiAsync(int masaId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        var siparis = (await siparisler.ListeleAsync(s => s.MasaId == masaId && s.Durum == SiparisDurumu.Acik, iptal)).FirstOrDefault();
        return siparis is null ? null : Detay(siparis);
    }

    /// <summary>
    /// Ürünü siparişe ekler (henüz mutfağa gönderilmez). Aynı ürün aynı notla zaten bekliyorsa adedi artar.
    /// </summary>
    public async Task<SiparisDetayi> KalemEkleAsync(int siparisId, int urunId, int adet = 1, string? not = null, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var urun = await urunler.GetirAsync(urunId, iptal) ?? throw new KayitBulunamadiIstisnasi("Ürün", urunId);
        siparis.KalemEkle(urun, adet, baglam.Simdi, not);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Mutfağa gönderilmemiş kalemin adedini değiştirir.</summary>
    public async Task<SiparisDetayi> KalemAdediniDegistirAsync(int siparisId, int kalemId, int adet, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.KalemAdediniDegistir(KalemBul(siparis, kalemId), adet);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Mutfağa gönderilmemiş kalemi siparişten çıkarır.</summary>
    public async Task<SiparisDetayi> KalemCikarAsync(int siparisId, int kalemId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.KalemCikar(KalemBul(siparis, kalemId));
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Mutfağa gönderilmemiş kalemin notunu değiştirir (ör. "acısız"); aynı notla bekleyen satır varsa birleşir.</summary>
    public async Task<SiparisDetayi> KalemNotunuDegistirAsync(int siparisId, int kalemId, string? not, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.KalemNotunuDegistir(KalemBul(siparis, kalemId), not);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Müşterinin hesabı istediğini işaretler; masa salon planında ve kasada öne çıkar.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Hesap zaten istenmişse ya da sipariş hesaba hazır değilse.</exception>
    public async Task<SiparisDetayi> HesapIsteAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.HesapIste(baglam.Simdi);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Yanlışlıkla işaretlenen hesap isteğini geri alır.</summary>
    public async Task<SiparisDetayi> HesapIsteginiGeriAlAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.HesapIsteginiGeriAl();
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Bekleyen kalemleri mutfağa gönderir ve reçetelerindeki malzemeleri stoktan düşer.</summary>
    /// <exception cref="StokYetersizIstisnasi">Bir malzeme yetmiyorsa; bu durumda hiçbir kalem gönderilmez.</exception>
    public async Task<SiparisDetayi> MutfagaGonderAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        siparis.MutfagaGonder(baglam.Simdi);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Mutfakta hazırlanan kalemi servis edildi olarak işaretler (hesap ödenmiş olsa bile).</summary>
    public async Task<SiparisDetayi> ServisEdildiAsync(int siparisId, int kalemId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        KalemBul(siparis, kalemId).ServisEdildiOlarakIsaretle(baglam.Simdi);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Siparişin hazır olan tüm kalemlerini servis edildi olarak işaretler.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Hazır kalem yoksa.</exception>
    public async Task<SiparisDetayi> HazirlariServisEtAsync(int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var hazirlar = siparis.Kalemler.Where(k => k.Durum == KalemDurumu.Hazir).ToList();
        if (hazirlar.Count == 0)
        {
            throw new GecersizIslemIstisnasi("Servis edilmeyi bekleyen hazır kalem yok.");
        }

        foreach (var kalem in hazirlar)
        {
            kalem.ServisEdildiOlarakIsaretle(baglam.Simdi);
        }

        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Mutfağa gönderilmiş kalemi yönetici onayıyla iptal eder; malzeme stoğa dönmez (fire sayılır).</summary>
    public async Task<SiparisDetayi> GonderilmisKalemiIptalEtAsync(
        int siparisId,
        int kalemId,
        string neden,
        YoneticiOnayi? onay = null,
        CancellationToken iptal = default)
    {
        var isteyen = await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var kalem = KalemBul(siparis, kalemId);
        var onaylayan = await baglam.OnaylayanAsync(isteyen, Yetki.IptalVeIndirim, onay, iptal);

        siparis.GonderilmisKalemiIptalEt(kalem, onaylayan, neden);
        baglam.Gunluge(IslemTuru.KalemIptalEdildi, onaylayan, $"{siparis.Masa}: {kalem} ({kalem.Tutar}) iptal edildi. Neden: {kalem.IptalNedeni}", isteyen);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Siparişe yüzde ya da tutar indirimi uygular (önceki indirimin yerine geçer).</summary>
    public async Task<SiparisDetayi> IndirimUygulaAsync(
        int siparisId,
        IndirimTuru tur,
        decimal deger,
        string neden,
        YoneticiOnayi? onay = null,
        CancellationToken iptal = default)
    {
        var isteyen = await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var indirim = Indirim.Olustur(tur, deger);
        var onaylayan = await baglam.OnaylayanAsync(isteyen, Yetki.IptalVeIndirim, onay, iptal);

        siparis.IndirimUygula(indirim, onaylayan, neden);
        baglam.Gunluge(
            IslemTuru.IndirimUygulandi,
            onaylayan,
            $"{siparis.Masa}: {indirim.Aciklama} uygulandı ({siparis.IndirimTutari} düşüldü). Neden: {siparis.IndirimNedeni}",
            isteyen);
        return await KaydetAsync(siparis, iptal);
    }

    public async Task<SiparisDetayi> IndirimiKaldirAsync(int siparisId, YoneticiOnayi? onay = null, CancellationToken iptal = default)
    {
        var isteyen = await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var onaylayan = await baglam.OnaylayanAsync(isteyen, Yetki.IptalVeIndirim, onay, iptal);

        var aciklama = siparis.Indirim?.Aciklama;
        siparis.IndirimiKaldir(onaylayan);
        baglam.Gunluge(IslemTuru.IndirimKaldirildi, onaylayan, $"{siparis.Masa}: {aciklama} kaldırıldı.", isteyen);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>
    /// Siparişin tamamını yönetici onayıyla iptal eder ve masayı boşaltır. Ödeme alınmış sipariş iptal edilemez.
    /// </summary>
    public async Task<SiparisDetayi> SiparisiIptalEtAsync(int siparisId, string neden, YoneticiOnayi? onay = null, CancellationToken iptal = default)
    {
        var isteyen = await baglam.PersonelAsync(GoruntulemeYetkileri, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var onaylayan = await baglam.OnaylayanAsync(isteyen, Yetki.IptalVeIndirim, onay, iptal);

        var tutar = siparis.AraToplam;
        siparis.IptalEt(onaylayan, neden, baglam.Simdi);
        baglam.Gunluge(IslemTuru.SiparisIptalEdildi, onaylayan, $"{siparis.Masa} siparişi ({tutar}) iptal edildi. Neden: {siparis.IptalNedeni}", isteyen);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Siparişi başka bir boş masaya taşır. Hedef masa yaklaşan bir rezervasyon için ayrılmışsa taşınamaz.</summary>
    public async Task<SiparisDetayi> MasaDegistirAsync(int siparisId, int yeniMasaId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        await gelmeyenler.IsaretleAsync(iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var yeniMasa = await masalar.GetirAsync(yeniMasaId, iptal) ?? throw new KayitBulunamadiIstisnasi("Masa", yeniMasaId);
        if (!yeniMasa.AyniKayitMi(siparis.Masa))
        {
            await masaUygunlugu.BosOlmaliAsync(yeniMasa, iptal);
            await masaUygunlugu.RezervasyonsuzAcilabilirOlmaliAsync(yeniMasa, iptal);
        }

        siparis.MasaDegistir(yeniMasa);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Masayı başka bir garsona devreder (yönetici onayıyla).</summary>
    public async Task<SiparisDetayi> GarsonDevretAsync(int siparisId, int yeniGarsonId, YoneticiOnayi? onay = null, CancellationToken iptal = default)
    {
        var isteyen = await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        var yeniGarson = await personeller.GetirAsync(yeniGarsonId, iptal) ?? throw new KayitBulunamadiIstisnasi("Personel", yeniGarsonId);
        var onaylayan = await baglam.OnaylayanAsync(isteyen, Yetki.MasaDevri, onay, iptal);

        var eskiGarson = siparis.Garson.AdSoyad;
        siparis.GarsonDegistir(yeniGarson, onaylayan);
        baglam.Gunluge(IslemTuru.MasaDevredildi, onaylayan, $"{siparis.Masa}: {eskiGarson} → {yeniGarson.AdSoyad}", isteyen);
        return await KaydetAsync(siparis, iptal);
    }

    /// <summary>Masanın devredilebileceği aktif garsonlar (sipariş yetkisi olanlar).</summary>
    public async Task<IReadOnlyList<PersonelSecenegi>> DevredilebilirGarsonlarAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var liste = await personeller.ListeleAsync(p => p.AktifMi, iptal);
        return liste
            .Where(p => p.YetkisiVarMi(Yetki.SiparisYonetimi))
            .OrderBy(p => p.Ad, TurkceSiralama.Karsilastirici).ThenBy(p => p.Soyad, TurkceSiralama.Karsilastirici)
            .Select(p => new PersonelSecenegi(p.Id, p.AdSoyad))
            .ToList();
    }

    public async Task<SiparisDetayi> KisiSayisiniDegistirAsync(int siparisId, int kisiSayisi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        if (!siparis.AcikMi)
        {
            throw new GecersizIslemIstisnasi("Kapanmış siparişin kişi sayısı değiştirilemez.");
        }

        siparis.KisiSayisiniDegistir(kisiSayisi);
        return await KaydetAsync(siparis, iptal);
    }

    public async Task<SiparisDetayi> NotGuncelleAsync(int siparisId, string? not, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await BulAsync(siparisId, iptal);
        if (!siparis.AcikMi)
        {
            throw new GecersizIslemIstisnasi("Kapanmış siparişin notu değiştirilemez.");
        }

        siparis.NotGuncelle(not);
        return await KaydetAsync(siparis, iptal);
    }

    private async Task<Siparis> BulAsync(int siparisId, CancellationToken iptal)
    {
        return await siparisler.GetirAsync(siparisId, iptal) ?? throw new KayitBulunamadiIstisnasi("Sipariş", siparisId);
    }

    private static SiparisKalemi KalemBul(Siparis siparis, int kalemId)
    {
        return siparis.Kalemler.FirstOrDefault(k => k.Id == kalemId) ?? throw new KayitBulunamadiIstisnasi("Sipariş kalemi", kalemId);
    }

    private async Task<SiparisDetayi> KaydetAsync(Siparis siparis, CancellationToken iptal)
    {
        await baglam.KaydetAsync(iptal);
        return Detay(siparis);
    }

    private SiparisDetayi Detay(Siparis siparis)
    {
        return SiparisDetayi.Olustur(siparis, baglam.Simdi);
    }
}
