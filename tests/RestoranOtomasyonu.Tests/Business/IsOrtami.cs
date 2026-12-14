using Microsoft.Extensions.Time.Testing;
using RestoranOtomasyonu.Business.Gunluk;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Mutfak;
using RestoranOtomasyonu.Business.Odemeler;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Personeller;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Business.Stok;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Tests.Sahteler;
using DomainSalon = RestoranOtomasyonu.Domain.Salon;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>
/// İş servisi testlerinin ortak ortamı: bellekte çalışan depolar, sabit saat, oturum ve küçük bir restoran
/// (dört rolden birer personel, iki bölgede üç masa, iki ürün, bir malzeme). Her test kendi örneğini oluşturur.
/// </summary>
internal sealed class IsOrtami
{
    /// <summary>Tüm örnek personelin parolası.</summary>
    public const string Parola = "Parola123";

    public IsOrtami()
    {
        UnitOfWork = new SahteUnitOfWork(
            Personeller.BekleyenleriKaydet,
            IslemKayitlari.BekleyenleriKaydet,
            Bolgeler.BekleyenleriKaydet,
            Masalar.BekleyenleriKaydet,
            Siparisler.BekleyenleriKaydet,
            Kategoriler.BekleyenleriKaydet,
            Urunler.BekleyenleriKaydet,
            Alerjenler.BekleyenleriKaydet,
            Malzemeler.BekleyenleriKaydet,
            Tedarikciler.BekleyenleriKaydet,
            StokHareketleri.BekleyenleriKaydet,
            Musteriler.BekleyenleriKaydet,
            Rezervasyonlar.BekleyenleriKaydet,
            StokHareketleriniEsitle);

        Sayac = new GirisDenemeSayaci(Saat);
        Oturum = new Oturum(Saat);
        Baglam = new IslemBaglami(Oturum, Personeller, IslemKayitlari, UnitOfWork, Ozetleyici, Sayac, Saat);
        Gelmeyenler = new GelmeyenRezervasyonTakibi(Rezervasyonlar, UnitOfWork, Saat);
        MasaUygunlugu = new MasaUygunlugu(Siparisler, Rezervasyonlar, Saat);

        var ozet = Ozetleyici.Ozetle(Parola);
        var iseGiris = new DateOnly(2025, 9, 1);
        Yonetici = Personeller.Kayitli(new Yonetici("Binnur", "Aslan", "binnur", ozet, iseGiris));
        Garson = Personeller.Kayitli(new Garson("Ayşe", "Yılmaz", "ayse", ozet, iseGiris));
        Asci = Personeller.Kayitli(new Asci("Mehmet", "Kaya", "mehmet", ozet, iseGiris));
        Kasiyer = Personeller.Kayitli(new Kasiyer("Zeynep", "Demir", "zeynep", ozet, iseGiris));

        Salon = Bolgeler.Kayitli(new DomainSalon.Bolge("Salon", 1));
        Bahce = Bolgeler.Kayitli(new DomainSalon.Bolge("Bahçe", 2));
        Masa1 = Masalar.Kayitli(new DomainSalon.Masa(1, 4, Salon));
        Masa2 = Masalar.Kayitli(new DomainSalon.Masa(2, 2, Salon));
        Masa3 = Masalar.Kayitli(new DomainSalon.Masa(3, 6, Bahce));

        Kiyma = Malzemeler.Kayitli(new Malzeme("Kuzu kıyma", OlcuBirimi.Gram, kritikSeviye: 1000));
        Kiyma.Giris(5000, Simdi.AddDays(-1));
        SahteKimlik.Ata(Kiyma);

        AnaYemekler = Kategoriler.Kayitli(new Kategori("Ana Yemekler", 2));
        Icecekler = Kategoriler.Kayitli(new Kategori("İçecekler", 5));
        Adana = Urunler.Kayitli(new Urun("Adana Kebap", AnaYemekler, new Para(400m), hazirlamaSuresiDakika: 20));
        Adana.ReceteyeEkleVeyaGuncelle(Kiyma, 200);
        SahteKimlik.Ata(Adana);
        Ayran = Urunler.Kayitli(new Urun("Ayran", Icecekler, new Para(50m), hazirlamaSuresiDakika: 1));
    }

    /// <summary>Türkiye saatiyle 7 Aralık 2026, 20:00.</summary>
    public FakeTimeProvider Saat { get; } = new(new DateTimeOffset(2026, 12, 7, 17, 0, 0, TimeSpan.Zero));

    public DateTime Simdi => Saat.GetUtcNow().UtcDateTime;

    public SahteParolaOzetleyici Ozetleyici { get; } = new();

    public SahteUnitOfWork UnitOfWork { get; }

    public SahteDepo<Personel> Personeller { get; } = new();

    public SahteDepo<IslemKaydi> IslemKayitlari { get; } = new();

    public SahteDepo<DomainSalon.Bolge> Bolgeler { get; } = new();

    public SahteDepo<DomainSalon.Masa> Masalar { get; } = new();

    public SahteDepo<Siparis> Siparisler { get; } = new();

    public SahteDepo<Kategori> Kategoriler { get; } = new();

    public SahteDepo<Urun> Urunler { get; } = new();

    public SahteDepo<Alerjen> Alerjenler { get; } = new();

    public SahteDepo<Malzeme> Malzemeler { get; } = new();

    public SahteDepo<Tedarikci> Tedarikciler { get; } = new();

    public SahteDepo<StokHareketi> StokHareketleri { get; } = new();

    public SahteDepo<Musteri> Musteriler { get; } = new();

    public SahteDepo<Rezervasyon> Rezervasyonlar { get; } = new();

    public GirisDenemeSayaci Sayac { get; }

    public Oturum Oturum { get; }

    public IslemBaglami Baglam { get; }

    public GelmeyenRezervasyonTakibi Gelmeyenler { get; }

    public MasaUygunlugu MasaUygunlugu { get; }

    public Yonetici Yonetici { get; }

    public Garson Garson { get; }

    public Asci Asci { get; }

    public Kasiyer Kasiyer { get; }

    public DomainSalon.Bolge Salon { get; }

    public DomainSalon.Bolge Bahce { get; }

    /// <summary>Salon, 4 kişilik.</summary>
    public DomainSalon.Masa Masa1 { get; }

    /// <summary>Salon, 2 kişilik.</summary>
    public DomainSalon.Masa Masa2 { get; }

    /// <summary>Bahçe, 6 kişilik.</summary>
    public DomainSalon.Masa Masa3 { get; }

    /// <summary>5 kg stok, kritik seviye 1 kg.</summary>
    public Malzeme Kiyma { get; }

    public Kategori AnaYemekler { get; }

    public Kategori Icecekler { get; }

    /// <summary>400 TL; porsiyonu 200 g kıyma.</summary>
    public Urun Adana { get; }

    /// <summary>50 TL; reçetesiz.</summary>
    public Urun Ayran { get; }

    public GirisServisi GirisServisi => new(Personeller, Baglam, Ozetleyici, Sayac, Oturum);

    public PersonelServisi PersonelServisi => new(Personeller, Baglam, Ozetleyici);

    public IslemGunluguServisi IslemGunluguServisi => new(IslemKayitlari, Baglam);

    public SalonServisi SalonServisi => new(Bolgeler, Masalar, Siparisler, Rezervasyonlar, MasaUygunlugu, Gelmeyenler, Baglam);

    public SiparisServisi SiparisServisi => new(Siparisler, Masalar, Urunler, Personeller, MasaUygunlugu, Gelmeyenler, Baglam);

    public MutfakServisi MutfakServisi => new(Siparisler, Baglam);

    public OdemeServisi OdemeServisi => new(Siparisler, Baglam);

    public SahteRaporKaynagi RaporKaynagi { get; } = new();

    public RestoranOtomasyonu.Business.Raporlar.RaporServisi RaporServisi => new(RaporKaynagi, Urunler, Malzemeler, Baglam);

    public MenuServisi MenuServisi => new(Kategoriler, Urunler, Alerjenler, Malzemeler, Baglam);

    public StokServisi StokServisi => new(Malzemeler, Tedarikciler, StokHareketleri, Urunler, Baglam);

    public RezervasyonServisi RezervasyonServisi => new(Musteriler, Rezervasyonlar, Masalar, Gelmeyenler, Baglam);

    public YoneticiOnayi YoneticiOnayi => new(Yonetici.KullaniciAdi, Parola);

    /// <summary>
    /// Malzemelere eklenen stok hareketlerini hareket deposuna da yansıtır (veritabanında ikisi aynı tablodur).
    /// </summary>
    private void StokHareketleriniEsitle()
    {
        foreach (var hareket in Malzemeler.Kayitlar.SelectMany(m => m.Hareketler))
        {
            if (!StokHareketleri.Kayitlar.Contains(hareket))
            {
                StokHareketleri.Kayitlar.Add(SahteKimlik.Ata(hareket));
            }
        }
    }

    /// <summary>Parola sormadan oturum açar.</summary>
    public void OturumAc(Personel personel)
    {
        Oturum.Baslat(AktifKullanici.Olustur(personel));
    }

    /// <summary>Garson oturumuyla Masa 1'i açar ve verilen ürünleri ekler (mutfağa göndermez).</summary>
    public async Task<SiparisDetayi> MasaAcVeEkleAsync(params (Urun Urun, int Adet)[] kalemler)
    {
        OturumAc(Garson);
        var siparis = await SiparisServisi.MasaAcAsync(Masa1.Id, 2);
        foreach (var (urun, adet) in kalemler)
        {
            siparis = await SiparisServisi.KalemEkleAsync(siparis.Id, urun.Id, adet);
        }

        return siparis;
    }

    /// <summary>Verilen türdeki günlük kayıtları.</summary>
    public IReadOnlyList<IslemKaydi> Gunluk(IslemTuru tur)
    {
        return IslemKayitlari.Kayitlar.Where(k => k.Tur == tur).ToList();
    }

    /// <summary>Yerel (Türkiye) saatini UTC'ye çevirir: bugün verilen saat.</summary>
    public DateTime BugunSaat(int saat, int dakika = 0)
    {
        return YerelSaat.UtcyeCevir(new DateTime(2026, 12, 7, saat, dakika, 0));
    }
}
