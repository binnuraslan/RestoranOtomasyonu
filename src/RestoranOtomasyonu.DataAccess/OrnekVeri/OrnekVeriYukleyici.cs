using System.Globalization;
using Bogus;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess.OrnekVeri;

/// <summary>
/// Boş veritabanını "Ruh-i Revan" restoranının son 90 gününü simüle ederek doldurur.
/// </summary>
/// <remarks>
/// <para>
/// Veri doğrudan tablolara yazılmaz; her sipariş, ödeme, stok hareketi ve rezervasyon Domain sınıflarının
/// kendi metotlarıyla oluşturulur (<c>Siparis.KalemEkle</c>, <c>MutfagaGonder</c>, <c>OdemeAl</c> ...).
/// Böylece örnek veri de iş kurallarına uyar: stok eksiye düşmez, ödeme hesabı aşmaz, rezervasyonlar çakışmaz.
/// </para>
/// <para>
/// Sabit tohum (<see cref="Tohum"/>) sayesinde aynı gün kurulan her veritabanında aynı veri oluşur.
/// Her gün ayrı kaydedilir ve izleyici (change tracker) temizlenir; tüm yükleme tek bir işlem (transaction)
/// içinde yapıldığından yarıda kesilirse veritabanı boş kalır.
/// </para>
/// </remarks>
public sealed class OrnekVeriYukleyici(RestoranDbContext baglam, TimeProvider saat) : IOrnekVeriYukleyici
{
    public const int Tohum = 2026;
    public const int GecmisGunSayisi = 90;

    private const int GelecekRezervasyonGunu = 7;
    private const int FiyatArtisGunu = 45;

    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Haftanın gününe göre ortalama sipariş sayısı (Pazar = 0).</summary>
    private static readonly int[] GunlukSiparisOrtalamasi = [85, 55, 58, 62, 68, 85, 95];

    private static readonly (int KisiSayisi, int Agirlik)[] KisiDagilimi = [(1, 10), (2, 40), (3, 15), (4, 22), (5, 6), (6, 7)];

    private static readonly string[] SicakIcecekler = ["Çay", "Türk Kahvesi"];
    private static readonly string[] FireyeAcikMalzemeler = ["Domates", "Maydanoz", "Salatalık", "Patlıcan", "Sivri biber"];
    private static readonly string[] KalemIptalNedenleri = ["Müşteri vazgeçti", "Yanlış sipariş girildi", "Ürün beğenilmedi", "Çok bekledi"];
    private static readonly string[] RezervasyonIptalNedenleri = ["Müşteri aradı, plan değişti", "Hastalık", "Kişi sayısı tutmadı"];

    /// <summary>
    /// Bogus'un Türkçe ad listesi çoğunlukla Eski Türkçe adlardan (ör. "Boylakutlu") oluştuğu için
    /// adlar günümüzde yaygın adlardan seçilir; soyadlar Bogus'tan gelir.
    /// </summary>
    private static readonly string[] Adlar =
    [
        "Ahmet", "Mehmet", "Mustafa", "Ali", "Hüseyin", "Hasan", "İbrahim", "Murat", "Emre", "Burak",
        "Can", "Cem", "Deniz", "Efe", "Emir", "Eren", "Furkan", "Gökhan", "Kaan", "Kerem",
        "Mert", "Oğuz", "Onur", "Ömer", "Selim", "Serkan", "Tolga", "Uğur", "Volkan", "Yusuf",
        "Ayşe", "Fatma", "Emine", "Hatice", "Zeynep", "Elif", "Merve", "Büşra", "Esra", "Gizem",
        "Ceren", "Derya", "Ebru", "Ece", "Melis", "Nur", "Özge", "Pınar", "Selin", "Sevgi",
        "Şule", "Tuğba", "Yasemin", "Damla", "Defne", "İrem", "Gamze", "Burcu", "Aslı", "Ezgi",
    ];

    private static readonly string[] MusteriNotlari =
    [
        "Fıstık alerjisi var", "Cam kenarı masayı tercih ediyor", "Glütensiz seçenek soruyor",
        "Acısız yemek istiyor", "Bebek sandalyesi gerekiyor", "Vejetaryen", "Doğum günlerini burada kutluyor",
    ];

    private readonly Random _rastgele = new(Tohum);
    private readonly Faker _sahte = new("tr") { Random = new Randomizer(Tohum) };
    private readonly Dictionary<string, MalzemeTanimi> _malzemeTanimlari = OrnekMenu.Malzemeler.ToDictionary(m => m.Ad);
    private readonly Dictionary<string, int> _populerlik = OrnekMenu.Urunler.ToDictionary(u => u.Ad, u => u.Populerlik);

    // Her günün sonunda izleyici temizlendiği için bu listeler veritabanından yeniden okunur.
    private Dictionary<string, Malzeme> _malzemeler = [];
    private Dictionary<string, List<(Urun Urun, int Agirlik)>> _kategoriUrunleri = [];
    private List<Masa> _masalar = [];
    private List<Garson> _garsonlar = [];
    private List<Kasiyer> _kasiyerler = [];
    private List<Yonetici> _yoneticiler = [];
    private List<Musteri> _musteriler = [];

    public async Task YukleAsync(Func<string> parolaOzetiUret, IProgress<OrnekVeriIlerlemesi>? ilerleme = null, CancellationToken iptal = default)
    {
        var simdi = saat.GetUtcNow().UtcDateTime;
        var bugun = YerelSaat.Cevir(simdi).Date;
        var ilkGun = bugun.AddDays(-GecmisGunSayisi);

        await using var islem = await baglam.Database.BeginTransactionAsync(iptal);

        ilerleme?.Report(new OrnekVeriIlerlemesi(0, "Menü, personel ve masalar oluşturuluyor"));
        TanimlariOlustur(parolaOzetiUret, ilkGun);
        await KaydetVeYenidenYukleAsync(iptal);

        for (var gun = 0; gun < GecmisGunSayisi; gun++)
        {
            var tarih = ilkGun.AddDays(gun);
            ilerleme?.Report(new OrnekVeriIlerlemesi(
                5 + (90 * gun / GecmisGunSayisi),
                $"Siparişler oluşturuluyor: {tarih.ToString("d MMMM yyyy", TurkceKultur)}"));

            if (gun == FiyatArtisGunu)
            {
                FiyatlariGuncelle(tarih);
            }

            GunuSimuleEt(tarih);
            await KaydetVeYenidenYukleAsync(iptal);
        }

        ilerleme?.Report(new OrnekVeriIlerlemesi(96, "Bugünün masaları ve gelecek rezervasyonlar hazırlanıyor"));
        var bugununDolulugu = GunuSimuleEt(bugun, sinir: simdi);
        BugununAcikSiparisleriniOlustur(simdi, bugununDolulugu);
        GelecekRezervasyonlariOlustur(bugun, simdi, bugununDolulugu);
        await KaydetVeYenidenYukleAsync(iptal);

        await islem.CommitAsync(iptal);
        ilerleme?.Report(new OrnekVeriIlerlemesi(100, "Tamamlandı"));
    }

    // ------------------------------------------------------------------ Tanımlar

    private void TanimlariOlustur(Func<string> parolaOzetiUret, DateTime ilkGun)
    {
        var alerjenler = OrnekMenu.Alerjenler.ToDictionary(ad => ad, ad => new Alerjen(ad));
        var tedarikciler = OrnekMenu.Tedarikciler.ToDictionary(
            t => t.Ad,
            t => new Tedarikci(t.Ad, t.Yetkili, t.Telefon, t.Eposta));
        var malzemeler = OrnekMenu.Malzemeler.ToDictionary(
            m => m.Ad,
            m => new Malzeme(m.Ad, m.Birim, m.KritikSeviye, tedarikciler[m.Tedarikci]));
        var kategoriler = OrnekMenu.Kategoriler
            .Select((k, sira) => new Kategori(k.Ad, sira + 1, k.Aciklama))
            .ToDictionary(k => k.Ad);

        foreach (var tanim in OrnekMenu.Urunler)
        {
            var urun = new Urun(tanim.Ad, kategoriler[tanim.Kategori], new Para(BaslangicFiyati(tanim.Fiyat)), tanim.HazirlamaDakika, tanim.Aciklama);
            foreach (var alerjen in tanim.Alerjenler)
            {
                urun.AlerjenEkle(alerjenler[alerjen]);
            }

            foreach (var (malzeme, miktar) in tanim.Recete)
            {
                urun.ReceteyeEkleVeyaGuncelle(malzemeler[malzeme], miktar);
            }

            baglam.Urunler.Add(urun);
        }

        baglam.Malzemeler.AddRange(malzemeler.Values);
        baglam.Alerjenler.AddRange(alerjenler.Values);
        MasalariOlustur();
        PersoneliOlustur(parolaOzetiUret, ilkGun);
        MusterileriOlustur();
    }

    /// <summary>Dönem başındaki fiyat: bugünkü fiyattan %10 düşük, 5 TL'ye yuvarlanmış.</summary>
    private static decimal BaslangicFiyati(decimal guncelFiyat)
    {
        return Math.Max(5, Math.Round(guncelFiyat * 0.9m / 5, MidpointRounding.AwayFromZero) * 5);
    }

    private void MasalariOlustur()
    {
        (string Bolge, int[] Kapasiteler)[] yerlesim =
        [
            ("Salon", [2, 2, 4, 4, 4, 4, 6, 6, 4, 8]),
            ("Bahçe", [4, 4, 4, 6, 6, 2]),
            ("Teras", [2, 2, 4, 4]),
        ];

        var masaNo = 1;
        for (var sira = 0; sira < yerlesim.Length; sira++)
        {
            var bolge = new Bolge(yerlesim[sira].Bolge, sira + 1);
            foreach (var kapasite in yerlesim[sira].Kapasiteler)
            {
                baglam.Masalar.Add(new Masa(masaNo++, kapasite, bolge));
            }
        }
    }

    private void PersoneliOlustur(Func<string> parolaOzetiUret, DateTime ilkGun)
    {
        var kullanilanAdlar = new HashSet<string>();

        void Ekle(string rolAdi, int adet, Func<string, string, string, string, DateOnly, string, Personel> olustur)
        {
            for (var i = 0; i < adet; i++)
            {
                var ad = _sahte.PickRandom(Adlar);
                var soyad = _sahte.Name.LastName();

                // Her rolün ilk hesabı demo girişi kolay olsun diye rolün adını taşır (ör. "garson").
                var kullaniciAdi = i == 0 ? rolAdi : BenzersizKullaniciAdi($"{Ascii(ad)}.{Ascii(soyad)}", kullanilanAdlar);
                kullanilanAdlar.Add(kullaniciAdi);
                var iseGiris = DateOnly.FromDateTime(ilkGun.AddDays(-_rastgele.Next(30, 1500)));

                baglam.Personeller.Add(olustur(ad, soyad, kullaniciAdi, parolaOzetiUret(), iseGiris, CepTelefonu()));
            }
        }

        Ekle("yonetici", 2, (a, s, k, p, t, tel) => new Yonetici(a, s, k, p, t, tel));
        Ekle("garson", 6, (a, s, k, p, t, tel) => new Garson(a, s, k, p, t, tel));
        Ekle("asci", 2, (a, s, k, p, t, tel) => new Asci(a, s, k, p, t, tel));
        Ekle("kasiyer", 2, (a, s, k, p, t, tel) => new Kasiyer(a, s, k, p, t, tel));
    }

    private void MusterileriOlustur()
    {
        var telefonlar = new HashSet<string>();
        for (var i = 0; i < 150; i++)
        {
            var ad = _sahte.PickRandom(Adlar);
            var soyad = _sahte.Name.LastName();
            string telefon;
            do
            {
                telefon = CepTelefonu();
            }
            while (!telefonlar.Add(telefon));

            var eposta = _rastgele.NextDouble() < 0.4 ? $"{Ascii(ad)}.{Ascii(soyad)}{i}@example.com" : null;
            var not = _rastgele.NextDouble() < 0.12 ? Sec(MusteriNotlari) : null;
            baglam.Musteriler.Add(new Musteri(ad, soyad, telefon, eposta, not));
        }
    }

    // ------------------------------------------------------------------ Günlük simülasyon

    /// <summary>Bir günü simüle eder ve masaların o gün dolu olduğu aralıkları döndürür.</summary>
    /// <param name="sinir">
    /// Verilirse (bugün için şu an) yalnızca bu andan önce tamamlanmış olaylar oluşturulur;
    /// şu an masada oturanları <see cref="BugununAcikSiparisleriniOlustur"/> ekler.
    /// </param>
    private Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> GunuSimuleEt(DateTime tarih, DateTime? sinir = null)
    {
        bool GecmisteMi(DateTime utc) => sinir is null || utc <= sinir;

        if (GecmisteMi(YerelSaat.UtcyeCevir(tarih.AddHours(9.5))))
        {
            // Bugün, dünden kritik seviyenin altında kalan üç malzemenin teslimatı gelmemiştir;
            // böylece demoda stok uyarıları da görülebilir.
            SabahTeslimati(tarih.AddHours(9.5), gelmeyenSayisi: sinir is null ? 0 : 3);
        }

        if (tarih.DayOfWeek == DayOfWeek.Monday && GecmisteMi(YerelSaat.UtcyeCevir(tarih.AddHours(10))))
        {
            HaftalikFire(tarih.AddHours(10));
        }

        if (tarih.Day == 1 && GecmisteMi(YerelSaat.UtcyeCevir(tarih.AddHours(8))))
        {
            AylikSayim(tarih.AddHours(8));
        }

        var doluluk = BosDoluluk();
        var rezervasyonluSiparis = AksamRezervasyonlari(tarih, doluluk, olusturmaZamani: null, sinir);

        var siparisSayisi = (int)Math.Round(GunlukSiparisOrtalamasi[(int)tarih.DayOfWeek] * Aralik(0.85, 1.15)) - rezervasyonluSiparis;
        var gelisler = Enumerable.Range(0, Math.Max(0, siparisSayisi))
            .Select(_ => GelisZamani(tarih))
            .Order()
            .ToList();

        foreach (var gelis in gelisler)
        {
            var kisi = Agirlikli(KisiDagilimi);
            var sure = 35 + (10 * kisi) + _rastgele.Next(0, 30);
            if (!GecmisteMi(gelis.AddMinutes(sure + 2)))
            {
                continue; // Henüz kalkmamış ya da gelmemiş müşteri
            }

            var masa = BosMasaBul(doluluk, kisi, gelis, gelis.AddMinutes(sure + 10));
            if (masa is null)
            {
                continue; // Restoran dolu; müşteri başka yere gitti.
            }

            doluluk[masa].Add((gelis, gelis.AddMinutes(sure + 10)));
            SiparisSimuleEt(masa, kisi, gelis, sure);
        }

        return doluluk;
    }

    private Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> BosDoluluk()
    {
        return _masalar.ToDictionary(m => m, _ => new List<(DateTime Bas, DateTime Bit)>());
    }

    private void SabahTeslimati(DateTime yerelZaman, int gelmeyenSayisi = 0)
    {
        var zaman = YerelSaat.UtcyeCevir(yerelZaman);
        var gelmeyenler = _malzemeler.Values
            .Where(m => m.KritikSeviyedeMi)
            .OrderBy(m => m.MevcutMiktar / m.KritikSeviye)
            .Take(gelmeyenSayisi)
            .Select(m => m.Ad)
            .ToHashSet();

        foreach (var tanim in OrnekMenu.Malzemeler.Where(t => !gelmeyenler.Contains(t.Ad)))
        {
            var malzeme = _malzemeler[tanim.Ad];
            if (malzeme.MevcutMiktar < tanim.GunlukHedef)
            {
                malzeme.Giris(tanim.GunlukHedef - malzeme.MevcutMiktar, zaman, $"Günlük teslimat – {tanim.Tedarikci}");
            }
        }
    }

    private void HaftalikFire(DateTime yerelZaman)
    {
        foreach (var ad in FireyeAcikMalzemeler.OrderBy(_ => _rastgele.Next()).Take(2))
        {
            var malzeme = _malzemeler[ad];
            var miktar = Math.Min(malzeme.MevcutMiktar, _rastgele.Next(100, 600));
            if (miktar > 0)
            {
                malzeme.FireKaydet(miktar, YerelSaat.UtcyeCevir(yerelZaman), "Bozulma (haftalık kontrol)");
            }
        }
    }

    private void AylikSayim(DateTime yerelZaman)
    {
        foreach (var malzeme in _malzemeler.Values.OrderBy(_ => _rastgele.Next()).Take(5))
        {
            var sayilan = Math.Max(0, Math.Round(malzeme.MevcutMiktar * (decimal)Aralik(0.97, 1.01)));
            malzeme.SayimSonucuGir(sayilan, YerelSaat.UtcyeCevir(yerelZaman), "Aylık sayım");
        }
    }

    private void FiyatlariGuncelle(DateTime tarih)
    {
        var zaman = YerelSaat.UtcyeCevir(tarih.AddHours(9));
        foreach (var tanim in OrnekMenu.Urunler)
        {
            var urun = _kategoriUrunleri[tanim.Kategori].First(u => u.Urun.Ad == tanim.Ad).Urun;
            urun.FiyatDegistir(new Para(tanim.Fiyat), zaman);
        }
    }

    /// <summary>
    /// Akşam rezervasyonlarını oluşturur; müşterisi gelenler için masada sipariş açar.
    /// </summary>
    /// <param name="olusturmaZamani">
    /// Rezervasyonun alındığı an; <c>null</c> ise geçmiş bir gün simüle ediliyordur ve sonuç (geldi/gelmedi/iptal) da belirlenir.
    /// </param>
    /// <returns>Rezervasyonla açılan sipariş sayısı.</returns>
    /// <param name="sinir">Geçmiş gün simülasyonunda, sonucu bu andan sonra belli olacak rezervasyonlar atlanır.</param>
    private int AksamRezervasyonlari(
        DateTime tarih, Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> doluluk, DateTime? olusturmaZamani, DateTime? sinir = null)
    {
        var acilanSiparis = 0;
        var adet = olusturmaZamani is null ? _rastgele.Next(4, 10) : _rastgele.Next(3, 7);

        for (var i = 0; i < adet; i++)
        {
            var baslangic = YerelSaat.UtcyeCevir(tarih.AddHours(18).AddMinutes(30 * _rastgele.Next(0, 8)));
            var bitis = baslangic.AddHours(2);
            if (olusturmaZamani is { } simdi && baslangic <= simdi)
            {
                continue;
            }

            // Gelen müşterinin hesabı en geç başlangıçtan 125 dakika sonra kapanır.
            if (sinir is { } son && baslangic.AddMinutes(130) > son)
            {
                continue;
            }

            var kisi = Math.Max(2, Agirlikli(KisiDagilimi));
            var masa = BosMasaBul(doluluk, kisi, baslangic, bitis);
            if (masa is null)
            {
                continue;
            }

            var alinma = olusturmaZamani ?? baslangic.AddDays(-_rastgele.Next(1, 10)).AddHours(-_rastgele.Next(0, 8));
            var rezervasyon = new Rezervasyon(Sec(_musteriler), masa, baslangic, bitis, kisi, alinma);
            baglam.Rezervasyonlar.Add(rezervasyon);

            if (olusturmaZamani is not null)
            {
                doluluk[masa].Add((baslangic, bitis));
                continue;
            }

            var sonuc = _rastgele.NextDouble();
            if (sonuc < 0.80)
            {
                rezervasyon.MusteriGeldi();
                doluluk[masa].Add((baslangic, bitis));
                SiparisSimuleEt(masa, kisi, baslangic.AddMinutes(_rastgele.Next(0, 15)), _rastgele.Next(80, 110));
                acilanSiparis++;
            }
            else if (sonuc < 0.88)
            {
                rezervasyon.GelmediOlarakIsaretle(baslangic.AddMinutes(30));
            }
            else
            {
                rezervasyon.IptalEt(Sec(RezervasyonIptalNedenleri));
            }
        }

        return acilanSiparis;
    }

    private Masa? BosMasaBul(Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> doluluk, int kisi, DateTime bas, DateTime bit)
    {
        return _masalar
            .Where(m => m.Kapasite >= kisi && m.Kapasite <= kisi + 2)
            .OrderBy(m => m.Kapasite)
            .ThenBy(_ => _rastgele.Next())
            .FirstOrDefault(m => !doluluk[m].Exists(a => bas < a.Bit && a.Bas < bit));
    }

    // ------------------------------------------------------------------ Bir masanın siparişi

    private void SiparisSimuleEt(Masa masa, int kisi, DateTime acilis, int sureDakika)
    {
        var siparis = new Siparis(masa, Sec(_garsonlar), kisi, acilis);
        baglam.Siparisler.Add(siparis);
        var ekleme = acilis.AddMinutes(3);

        IlkTuruEkle(siparis, kisi, ekleme);
        MutfakAkisi(Gonder(siparis, ekleme.AddMinutes(2)));

        // Yemekten sonra tatlı ve çay/kahve turu
        var ikinciTur = acilis.AddMinutes(sureDakika * 0.65);
        for (var i = 0; i < kisi; i++)
        {
            if (_rastgele.NextDouble() < 0.30)
            {
                UrunEkle(siparis, "Tatlılar", ikinciTur);
            }

            if (_rastgele.NextDouble() < 0.45)
            {
                siparis.KalemEkle(UrunBul("İçecekler", _rastgele.NextDouble() < 0.7 ? "Çay" : "Türk Kahvesi"), 1, ikinciTur);
            }
        }

        if (siparis.GonderilmemisKalemVarMi)
        {
            MutfakAkisi(Gonder(siparis, ikinciTur.AddMinutes(1)));
        }

        var yonetici = Sec(_yoneticiler);
        foreach (var kalem in siparis.Kalemler.Where(k => !k.IptalEdildiMi).ToList())
        {
            if (_rastgele.NextDouble() < 0.012)
            {
                siparis.GonderilmisKalemiIptalEt(kalem, yonetici, Sec(KalemIptalNedenleri));
            }
        }

        var kapanis = acilis.AddMinutes(sureDakika);
        if (siparis.ToplamTutar.SifirMi || _rastgele.NextDouble() < 0.004)
        {
            siparis.IptalEt(yonetici, siparis.ToplamTutar.SifirMi ? "Tüm kalemler iptal edildi" : "Müşteri beklemeden ayrıldı", kapanis);
            return;
        }

        var indirimSansi = _rastgele.NextDouble();
        if (indirimSansi < 0.035)
        {
            siparis.IndirimUygula(new YuzdeIndirim(10), yonetici, "Müdavim müşteri");
        }
        else if (indirimSansi < 0.05 && siparis.ToplamTutar.Tutar > 250)
        {
            // Sabit tutarlı indirim yalnızca hesabın küçük bir kısmıysa uygulanır; küçük hesabı sıfırlamasın.
            siparis.IndirimUygula(new TutarIndirim(new Para(50)), yonetici, "Gecikme için özür");
        }

        OdemeAl(siparis, kapanis);
    }

    private void IlkTuruEkle(Siparis siparis, int kisi, DateTime zaman)
    {
        for (var i = 0; i < kisi; i++)
        {
            if (_rastgele.NextDouble() < 0.35)
            {
                UrunEkle(siparis, "Çorbalar", zaman);
            }

            if (_rastgele.NextDouble() < 0.88)
            {
                UrunEkle(siparis, _rastgele.NextDouble() < 0.75 ? "Kebap ve Izgaralar" : "Pide ve Lahmacun", zaman);
            }

            if (_rastgele.NextDouble() < 0.9)
            {
                UrunEkle(siparis, "İçecekler", zaman, haric: SicakIcecekler);
            }
        }

        var mezeSayisi = _rastgele.Next(0, (kisi / 2) + 2);
        for (var i = 0; i < mezeSayisi; i++)
        {
            UrunEkle(siparis, "Mezeler ve Salatalar", zaman);
        }

        if (siparis.Kalemler.Count == 0)
        {
            UrunEkle(siparis, "Kebap ve Izgaralar", zaman);
        }
    }

    /// <summary>Bekleyen kalemleri mutfağa gönderir; stok yetmezse önce acil alım yapar.</summary>
    private IReadOnlyList<SiparisKalemi> Gonder(Siparis siparis, DateTime zaman)
    {
        try
        {
            return siparis.MutfagaGonder(zaman);
        }
        catch (StokYetersizIstisnasi)
        {
            AcilAlim(siparis, zaman.AddMinutes(-1));
            return siparis.MutfagaGonder(zaman);
        }
    }

    private void AcilAlim(Siparis siparis, DateTime zaman)
    {
        var ihtiyac = siparis.Kalemler
            .Where(k => k.BeklemedeMi)
            .SelectMany(k => k.Urun.MalzemeIhtiyaci(k.Adet))
            .GroupBy(i => i.Key, i => i.Value)
            .Select(g => (Malzeme: g.Key, Miktar: g.Sum()));

        foreach (var (malzeme, miktar) in ihtiyac.Where(i => !i.Malzeme.YeterliMi(i.Miktar)))
        {
            var tanim = _malzemeTanimlari[malzeme.Ad];
            malzeme.Giris(miktar - malzeme.MevcutMiktar + Math.Round(tanim.GunlukHedef * 0.3m), zaman, $"Acil alım – {tanim.Tedarikci}");
        }
    }

    private void MutfakAkisi(IEnumerable<SiparisKalemi> kalemler, int asama = 3)
    {
        foreach (var kalem in kalemler)
        {
            var gonderilme = kalem.GonderilmeZamani!.Value;
            var baslama = gonderilme.AddMinutes(_rastgele.Next(1, 5));
            if (asama < 1)
            {
                continue;
            }

            kalem.HazirlamayaBasla(baslama);
            if (asama < 2)
            {
                continue;
            }

            var hazir = baslama.AddMinutes(kalem.Urun.HazirlamaSuresiDakika * Aralik(0.7, 1.35));
            kalem.HazirOlarakIsaretle(hazir);
            if (asama < 3)
            {
                continue;
            }

            kalem.ServisEdildiOlarakIsaretle(hazir.AddMinutes(_rastgele.Next(1, 4)));
        }
    }

    private void OdemeAl(Siparis siparis, DateTime zaman)
    {
        var kasiyer = Sec(_kasiyerler);
        var kalan = siparis.KalanTutar;
        var yontem = _rastgele.NextDouble();

        if (yontem < 0.55)
        {
            siparis.OdemeAl(new KartOdeme(kalan, kasiyer, zaman, OnayKodu()));
        }
        else if (yontem < 0.90)
        {
            siparis.OdemeAl(new NakitOdeme(kalan, NakitAlinan(kalan), kasiyer, zaman));
        }
        else
        {
            // Hesap bölme: bir kısmı kartla, kalanı nakit.
            var kartKismi = Para.Yuvarla(kalan.Tutar * (decimal)Aralik(0.3, 0.7));
            siparis.OdemeAl(new KartOdeme(kartKismi, kasiyer, zaman, OnayKodu()));
            var nakitKismi = siparis.KalanTutar;
            siparis.OdemeAl(new NakitOdeme(nakitKismi, NakitAlinan(nakitKismi), kasiyer, zaman.AddMinutes(1)));
        }
    }

    private Para NakitAlinan(Para tutar)
    {
        decimal[] katlar = [0, 50, 100, 200];
        var kat = Sec(katlar);
        return kat == 0 ? tutar : new Para(Math.Ceiling(tutar.Tutar / kat) * kat);
    }

    // ------------------------------------------------------------------ Bugün ve gelecek

    private void GelecekRezervasyonlariOlustur(DateTime bugun, DateTime simdi, Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> bugununDolulugu)
    {
        for (var gun = 0; gun <= GelecekRezervasyonGunu; gun++)
        {
            var doluluk = gun == 0 ? bugununDolulugu : BosDoluluk();
            AksamRezervasyonlari(bugun.AddDays(gun), doluluk, olusturmaZamani: simdi.AddDays(-_rastgele.Next(0, 3)).AddHours(-1));
        }
    }

    /// <summary>
    /// Demo açıldığında masa planı ve mutfak ekranı boş görünmesin diye şu an açık dört masa oluşturur:
    /// biri henüz mutfağa gönderilmemiş, biri mutfak sırasında, biri hazırlanıyor, biri yemeğini bitirmiş ve hesabın bir kısmını ödemiş.
    /// </summary>
    private void BugununAcikSiparisleriniOlustur(DateTime simdi, Dictionary<Masa, List<(DateTime Bas, DateTime Bit)>> doluluk)
    {
        (int DakikaOnce, int MutfakAsamasi)[] durumlar = [(10, -1), (25, 0), (40, 1), (75, 3)];

        foreach (var (dakikaOnce, asama) in durumlar)
        {
            var acilis = simdi.AddMinutes(-dakikaOnce);
            var kisi = _rastgele.Next(2, 5);

            // Bugün daha önce kalkan müşterilerle çakışmayan, en az bir saat daha dolu kalacak bir masa
            var masa = BosMasaBul(doluluk, kisi, acilis, simdi.AddHours(1));
            if (masa is null)
            {
                continue;
            }

            doluluk[masa].Add((acilis, simdi.AddHours(1)));
            var siparis = new Siparis(masa, Sec(_garsonlar), kisi, acilis);
            baglam.Siparisler.Add(siparis);
            IlkTuruEkle(siparis, kisi, acilis.AddMinutes(3));

            if (asama < 0)
            {
                continue;
            }

            var gonderilenler = Gonder(siparis, acilis.AddMinutes(5));
            if (asama == 3)
            {
                // Bu masa yemeğini bitirmiş: kalemler 30 dakika önce servis edilmiş sayılır.
                foreach (var kalem in gonderilenler)
                {
                    kalem.HazirlamayaBasla(acilis.AddMinutes(7));
                    kalem.HazirOlarakIsaretle(acilis.AddMinutes(25));
                    kalem.ServisEdildiOlarakIsaretle(acilis.AddMinutes(27));
                }

                siparis.OdemeAl(new KartOdeme(Para.Yuvarla(siparis.ToplamTutar.Tutar * 0.4m), Sec(_kasiyerler), simdi.AddMinutes(-5), OnayKodu()));
            }
            else
            {
                MutfakAkisi(gonderilenler, asama);
            }
        }
    }

    // ------------------------------------------------------------------ Yardımcılar

    private async Task KaydetVeYenidenYukleAsync(CancellationToken iptal)
    {
        await baglam.SaveChangesAsync(iptal);
        baglam.ChangeTracker.Clear();

        _malzemeler = await baglam.Malzemeler.ToDictionaryAsync(m => m.Ad, iptal);
        var urunler = await baglam.Urunler
            .Include(u => u.ReceteKalemleri).ThenInclude(r => r.Malzeme)
            .Include(u => u.Kategori)
            .ToListAsync(iptal);
        _kategoriUrunleri = urunler
            .GroupBy(u => u.Kategori.Ad)
            .ToDictionary(g => g.Key, g => g.Select(u => (u, _populerlik[u.Ad])).ToList());
        _masalar = await baglam.Masalar.OrderBy(m => m.No).ToListAsync(iptal);

        var personeller = await baglam.Personeller.OrderBy(p => p.Id).ToListAsync(iptal);
        _garsonlar = personeller.OfType<Garson>().ToList();
        _kasiyerler = personeller.OfType<Kasiyer>().ToList();
        _yoneticiler = personeller.OfType<Yonetici>().ToList();
        _musteriler = await baglam.Musteriler.OrderBy(m => m.Id).ToListAsync(iptal);
    }

    private void UrunEkle(Siparis siparis, string kategori, DateTime zaman, string[]? haric = null)
    {
        var adaylar = _kategoriUrunleri[kategori]
            .Where(u => haric is null || !haric.Contains(u.Urun.Ad))
            .ToArray();
        siparis.KalemEkle(Agirlikli(adaylar), 1, zaman);
    }

    private Urun UrunBul(string kategori, string ad)
    {
        return _kategoriUrunleri[kategori].First(u => u.Urun.Ad == ad).Urun;
    }

    /// <summary>Öğle (11:30–15:30) ya da akşam (17:30–22:30) yoğunluğuna göre bir geliş zamanı (UTC).</summary>
    private DateTime GelisZamani(DateTime tarih)
    {
        var ogle = _rastgele.NextDouble() < 0.38;
        var (ortalama, sapma, enErken, enGec) = ogle ? (13.0, 0.75, 11.5, 15.5) : (20.0, 1.25, 17.5, 22.5);
        var saatDegeri = Math.Clamp(Normal(ortalama, sapma), enErken, enGec);
        return YerelSaat.UtcyeCevir(tarih.AddMinutes(Math.Round(saatDegeri * 60)));
    }

    private double Normal(double ortalama, double sapma)
    {
        // Box–Muller dönüşümü
        var u1 = 1.0 - _rastgele.NextDouble();
        var u2 = _rastgele.NextDouble();
        return ortalama + (sapma * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2));
    }

    private double Aralik(double enKucuk, double enBuyuk)
    {
        return enKucuk + (_rastgele.NextDouble() * (enBuyuk - enKucuk));
    }

    private T Sec<T>(IReadOnlyList<T> liste)
    {
        return liste[_rastgele.Next(liste.Count)];
    }

    private T Agirlikli<T>(IReadOnlyList<(T Deger, int Agirlik)> secenekler)
    {
        var hedef = _rastgele.Next(secenekler.Sum(s => s.Agirlik));
        foreach (var (deger, agirlik) in secenekler)
        {
            hedef -= agirlik;
            if (hedef < 0)
            {
                return deger;
            }
        }

        return secenekler[^1].Deger;
    }

    private string CepTelefonu()
    {
        return $"05{_rastgele.Next(30, 60)}{_rastgele.Next(1_000_000, 10_000_000)}";
    }

    private string OnayKodu()
    {
        return _rastgele.Next(100_000, 1_000_000).ToString(CultureInfo.InvariantCulture);
    }

    private static string BenzersizKullaniciAdi(string aday, HashSet<string> kullanilanlar)
    {
        var sonuc = aday.Length > Personel.KullaniciAdiEnUzun ? aday[..Personel.KullaniciAdiEnUzun] : aday;
        for (var ek = 2; kullanilanlar.Contains(sonuc); ek++)
        {
            sonuc = $"{aday[..Math.Min(aday.Length, Personel.KullaniciAdiEnUzun - 2)]}{ek}";
        }

        return sonuc;
    }

    /// <summary>Türkçe karakterleri İngilizce karşılıklarına çevirip yalnızca harf bırakır (kullanıcı adı ve e-posta için).</summary>
    private static string Ascii(string metin)
    {
        var donusum = metin.ToLower(TurkceKultur)
            .Replace('ç', 'c').Replace('ğ', 'g').Replace('ı', 'i').Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u');
        return new string(donusum.Where(char.IsAsciiLetterLower).ToArray());
    }
}
