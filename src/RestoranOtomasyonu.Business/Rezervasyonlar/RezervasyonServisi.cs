using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Rezervasyonlar;

/// <summary>
/// Müşteri kayıtları ve rezervasyonlar: uygun masa bulma, oluşturma, değiştirme, iptal ve gelmeyen müşteriler.
/// Müşterinin gelişi masa açılırken işaretlenir (bkz. <c>SiparisServisi.MasaAcAsync</c>).
/// </summary>
/// <remarks>
/// Aynı masada saatleri kesişen iki rezervasyon olamaz: kural burada denetlenir ve veritabanındaki
/// EXCLUDE kısıtıyla da güvence altındadır (iki kasada aynı anda yapılan rezervasyonlar bile çakışamaz).
/// </remarks>
public sealed class RezervasyonServisi(
    IDepo<Musteri> musteriler,
    IDepo<Rezervasyon> rezervasyonlar,
    IDepo<Masa> masalar,
    GelmeyenRezervasyonTakibi gelmeyenler,
    IslemBaglami baglam)
{
    /// <summary>Müşteri aramasında en fazla bu kadar sonuç döner.</summary>
    public const int EnFazlaAramaSonucu = 50;

    // ---- Müşteriler ----

    /// <summary>Ad, soyad ya da telefon numarasının bir parçasıyla müşteri arar.</summary>
    /// <param name="aranan">En az 2 karakter; telefon "0532 123" gibi boşluklu yazılabilir.</param>
    public async Task<IReadOnlyList<MusteriModeli>> MusteriAraAsync(string aranan, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var metin = (aranan ?? string.Empty).Trim();
        if (metin.Length < 2)
        {
            throw new GecersizDegerIstisnasi("Arama", "Aramak için en az 2 karakter girin.");
        }

        var kucuk = metin.ToLower();
        var rakamlar = new string(metin.Where(char.IsAsciiDigit).ToArray());
        var telefonMu = rakamlar.Length >= 3 && metin.All(c => char.IsAsciiDigit(c) || c is ' ' or '(' or ')' or '-' or '+');
        var bulunanlar = telefonMu
            ? await musteriler.ListeleAsync(m => m.Telefon.Contains(rakamlar), iptal)
            : await musteriler.ListeleAsync(m => (m.Ad + " " + m.Soyad).ToLower().Contains(kucuk), iptal);

        var secilenler = bulunanlar.OrderBy(m => m.Ad, TurkceSiralama.Karsilastirici).ThenBy(m => m.Soyad, TurkceSiralama.Karsilastirici).Take(EnFazlaAramaSonucu).ToList();
        return await MusteriModelleriAsync(secilenler, iptal);
    }

    public async Task<MusteriModeli> MusteriGetirAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        return (await MusteriModelleriAsync([await MusteriBulAsync(id, iptal)], iptal))[0];
    }

    /// <exception cref="GecersizDegerIstisnasi">Bilgiler geçersizse ya da telefon başka müşteride kayıtlıysa.</exception>
    public async Task<MusteriModeli> MusteriEkleAsync(MusteriBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var musteri = new Musteri(bilgi.Ad, bilgi.Soyad, bilgi.Telefon, bilgi.Eposta, bilgi.Notlar);
        await TelefonBosOlmaliAsync(musteri.Telefon, haricId: null, iptal);
        musteriler.Ekle(musteri);
        await baglam.KaydetAsync(iptal);
        return MusteriModeli.Olustur(musteri, []);
    }

    public async Task<MusteriModeli> MusteriGuncelleAsync(int id, MusteriBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var musteri = await MusteriBulAsync(id, iptal);
        musteri.BilgileriGuncelle(bilgi.Ad, bilgi.Soyad, bilgi.Telefon, bilgi.Eposta, bilgi.Notlar);
        await TelefonBosOlmaliAsync(musteri.Telefon, haricId: id, iptal);
        await baglam.KaydetAsync(iptal);
        return (await MusteriModelleriAsync([musteri], iptal))[0];
    }

    /// <exception cref="GecersizIslemIstisnasi">Müşterinin bekleyen rezervasyonu varsa.</exception>
    public async Task MusteriSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var musteri = await MusteriBulAsync(id, iptal);
        var simdi = baglam.Simdi;
        if (await rezervasyonlar.VarMiAsync(r => r.MusteriId == id && r.Durum == RezervasyonDurumu.Onaylandi && r.Bitis > simdi, iptal))
        {
            throw new GecersizIslemIstisnasi($"{musteri.AdSoyad} adına bekleyen rezervasyon var; önce rezervasyonu iptal edin.");
        }

        musteriler.Sil(musteri);
        await baglam.KaydetAsync(iptal);
    }

    // ---- Rezervasyonlar ----

    /// <summary>Bir günün (Türkiye saatiyle) tüm rezervasyonları, başlangıç saatine göre.</summary>
    public async Task<IReadOnlyList<RezervasyonModeli>> GunlukListeAsync(DateOnly gun, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        await gelmeyenler.IsaretleAsync(iptal);
        var (baslangic, bitis) = TarihAraligi.Utc(gun, gun);
        var liste = await rezervasyonlar.ListeleAsync(r => r.Baslangic >= baslangic && r.Baslangic < bitis, iptal);
        return liste.OrderBy(r => r.Baslangic).ThenBy(r => r.Masa.No).Select(RezervasyonModeli.Olustur).ToList();
    }

    /// <summary>Müşterinin rezervasyon geçmişi, en yeniden eskiye.</summary>
    public async Task<IReadOnlyList<RezervasyonModeli>> MusterininRezervasyonlariAsync(int musteriId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        await gelmeyenler.IsaretleAsync(iptal);
        var liste = await rezervasyonlar.ListeleAsync(r => r.MusteriId == musteriId, iptal);
        return liste.OrderByDescending(r => r.Baslangic).Select(RezervasyonModeli.Olustur).ToList();
    }

    /// <summary>
    /// Verilen saat aralığında boş olan ve kişi sayısına yeten masalar; en küçük uygun masa önce
    /// (büyük masalar kalabalık gruplara kalsın diye).
    /// </summary>
    /// <param name="haricRezervasyonId">Rezervasyon değiştirilirken kendisiyle çakışma sayılmasın diye.</param>
    public async Task<IReadOnlyList<UygunMasa>> UygunMasalariBulAsync(
        DateTime baslangic,
        DateTime bitis,
        int kisiSayisi,
        int? haricRezervasyonId = null,
        CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        if (bitis <= baslangic)
        {
            throw new GecersizDegerIstisnasi("Bitiş", "Bitiş saati başlangıçtan sonra olmalıdır.");
        }

        var doluMasalar = (await CakisanlarAsync(null, baslangic, bitis, haricRezervasyonId, iptal)).Select(r => r.MasaId).ToHashSet();
        var uygunlar = await masalar.ListeleAsync(m => m.Kapasite >= kisiSayisi, iptal);
        return uygunlar
            .Where(m => !doluMasalar.Contains(m.Id))
            .OrderBy(m => m.Kapasite).ThenBy(m => m.Bolge.SiraNo).ThenBy(m => m.No)
            .Select(m => new UygunMasa(m.Id, m.ToString(), m.Kapasite, m.Bolge.Ad))
            .ToList();
    }

    /// <exception cref="RezervasyonCakismasiIstisnasi">Masa o saatlerde başka bir rezervasyona ayrılmışsa.</exception>
    /// <exception cref="GecersizDegerIstisnasi">Saatler geçmişteyse, süre uygun değilse ya da kişi sayısı masaya sığmıyorsa.</exception>
    public async Task<RezervasyonModeli> OlusturAsync(int musteriId, RezervasyonBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var musteri = await MusteriBulAsync(musteriId, iptal);
        var masa = await MasaBulAsync(bilgi.MasaId, iptal);

        var rezervasyon = new Rezervasyon(musteri, masa, bilgi.Baslangic, bilgi.Bitis, bilgi.KisiSayisi, baglam.Simdi, bilgi.Not);
        rezervasyon.CakismaKontrolEt(await CakisanlarAsync(masa.Id, bilgi.Baslangic, bilgi.Bitis, null, iptal));
        rezervasyonlar.Ekle(rezervasyon);
        await baglam.KaydetAsync(iptal);
        return RezervasyonModeli.Olustur(rezervasyon);
    }

    /// <summary>Bekleyen (onaylı) rezervasyonun masasını, saatini, kişi sayısını ve notunu değiştirir.</summary>
    public async Task<RezervasyonModeli> GuncelleAsync(int id, RezervasyonBilgisi bilgi, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var rezervasyon = await RezervasyonBulAsync(id, iptal);
        var masa = await MasaBulAsync(bilgi.MasaId, iptal);

        // Masa kapasitesi her adımda denetlendiği için sıra önemli: kişi sayısı azalıyorsa önce o,
        // artıyorsa önce (daha büyük olabilecek) yeni masa atanır.
        if (bilgi.KisiSayisi <= rezervasyon.KisiSayisi)
        {
            rezervasyon.KisiSayisiniDegistir(bilgi.KisiSayisi);
            MasaDegistir(rezervasyon, masa);
        }
        else
        {
            MasaDegistir(rezervasyon, masa);
            rezervasyon.KisiSayisiniDegistir(bilgi.KisiSayisi);
        }

        if (bilgi.Baslangic != rezervasyon.Baslangic || bilgi.Bitis != rezervasyon.Bitis)
        {
            rezervasyon.ZamanDegistir(bilgi.Baslangic, bilgi.Bitis, baglam.Simdi);
        }

        rezervasyon.NotGuncelle(bilgi.Not);
        rezervasyon.CakismaKontrolEt(await CakisanlarAsync(masa.Id, rezervasyon.Baslangic, rezervasyon.Bitis, rezervasyon.Id, iptal));
        await baglam.KaydetAsync(iptal);
        return RezervasyonModeli.Olustur(rezervasyon);
    }

    public async Task<RezervasyonModeli> IptalEtAsync(int id, string neden, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var rezervasyon = await RezervasyonBulAsync(id, iptal);
        rezervasyon.IptalEt(neden);
        await baglam.KaydetAsync(iptal);
        return RezervasyonModeli.Olustur(rezervasyon);
    }

    /// <summary>
    /// Müşterinin gelmeyeceği belli olduysa (ör. arayıp haber verdi) tolerans süresini beklemeden
    /// "Gelmedi" olarak işaretler ve masayı serbest bırakır.
    /// </summary>
    public async Task<RezervasyonModeli> GelmediAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.RezervasyonYonetimi, iptal);
        var rezervasyon = await RezervasyonBulAsync(id, iptal);
        rezervasyon.GelmediOlarakIsaretle(baglam.Simdi);
        await baglam.KaydetAsync(iptal);
        return RezervasyonModeli.Olustur(rezervasyon);
    }

    /// <summary>Verilen aralıkla kesişen ve masayı meşgul eden rezervasyonlar.</summary>
    private async Task<IReadOnlyList<Rezervasyon>> CakisanlarAsync(int? masaId, DateTime baslangic, DateTime bitis, int? haricId, CancellationToken iptal)
    {
        return await rezervasyonlar.ListeleAsync(
            r => (r.Durum == RezervasyonDurumu.Onaylandi || r.Durum == RezervasyonDurumu.Geldi)
                && r.Baslangic < bitis && baslangic < r.Bitis
                && (masaId == null || r.MasaId == masaId)
                && r.Id != haricId,
            iptal);
    }

    private static void MasaDegistir(Rezervasyon rezervasyon, Masa masa)
    {
        if (!masa.AyniKayitMi(rezervasyon.Masa))
        {
            rezervasyon.MasaDegistir(masa);
        }
    }

    private async Task<IReadOnlyList<MusteriModeli>> MusteriModelleriAsync(IReadOnlyList<Musteri> liste, CancellationToken iptal)
    {
        var idler = liste.Select(m => m.Id).ToHashSet();
        var gecmis = (await rezervasyonlar.ListeleAsync(r => idler.Contains(r.MusteriId), iptal)).ToLookup(r => r.MusteriId);
        return liste.Select(m => MusteriModeli.Olustur(m, gecmis[m.Id].ToList())).ToList();
    }

    private async Task TelefonBosOlmaliAsync(string telefon, int? haricId, CancellationToken iptal)
    {
        if (await musteriler.VarMiAsync(m => m.Telefon == telefon && m.Id != haricId, iptal))
        {
            throw new GecersizDegerIstisnasi("Telefon", "Bu telefon numarasıyla kayıtlı başka bir müşteri var.");
        }
    }

    private async Task<Musteri> MusteriBulAsync(int id, CancellationToken iptal)
    {
        return await musteriler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Müşteri", id);
    }

    private async Task<Masa> MasaBulAsync(int id, CancellationToken iptal)
    {
        return await masalar.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Masa", id);
    }

    private async Task<Rezervasyon> RezervasyonBulAsync(int id, CancellationToken iptal)
    {
        return await rezervasyonlar.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Rezervasyon", id);
    }
}
