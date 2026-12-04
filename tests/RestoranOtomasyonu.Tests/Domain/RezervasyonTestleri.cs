using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Müşteri ve rezervasyon için testler.</summary>
public class RezervasyonTestleri
{
    private static readonly DateTime Simdi = TestZamani.Simdi;

    /// <summary>Test gününün akşamı 19:00 (Türkiye saati) = 16:00 UTC.</summary>
    private static readonly DateTime Aksam = new(2026, 12, 4, 16, 0, 0, DateTimeKind.Utc);

    private static readonly Masa DortKisilikMasa = new(7, 4, new Bolge("Teras", 3));

    private static Musteri Musteri()
    {
        return new Musteri("Ali", "Can", "0555 111 22 33");
    }

    private static Rezervasyon Rezervasyon(DateTime baslangic, double saat = 2, int kisi = 4, Masa? masa = null)
    {
        return new Rezervasyon(Musteri(), masa ?? DortKisilikMasa, baslangic, baslangic.AddHours(saat), kisi, Simdi);
    }

    [Fact]
    public void YeniRezervasyon_OnaylanmisOlmali_VeYerelSaatleYazilmali()
    {
        var rezervasyon = Rezervasyon(Aksam);

        Assert.Equal(RezervasyonDurumu.Onaylandi, rezervasyon.Durum);
        Assert.Equal("Ali Can – Masa 7, 04.12.2026 19:00–21:00", rezervasyon.ToString());
    }

    [Fact]
    public void GecmiseRezervasyonYapilamaz()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Rezervasyon(Simdi.AddMinutes(-1)));
    }

    [Theory]
    [InlineData(0.25)]
    [InlineData(6.5)]
    public void SureSinirlarinDisindaysaReddedilmeli(double saat)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Rezervasyon(Aksam, saat));
    }

    [Fact]
    public void KisiSayisiMasaKapasitesiniAsamaz()
    {
        var hata = Assert.Throws<GecersizDegerIstisnasi>(() => Rezervasyon(Aksam, kisi: 5));

        Assert.Equal("Masa 7 en fazla 4 kişiliktir.", hata.Message);
    }

    [Fact]
    public void CakismaKontrolEt_KesisenAraligiReddetmeli()
    {
        var mevcut = Rezervasyon(Aksam);
        var yeni = Rezervasyon(Aksam.AddHours(1));

        var hata = Assert.Throws<RezervasyonCakismasiIstisnasi>(() => yeni.CakismaKontrolEt([mevcut]));

        Assert.Equal("Masa 7, 04.12.2026 19:00–21:00 arasında başka bir rezervasyona ayrılmış.", hata.Message);
    }

    [Fact]
    public void CakismaKontrolEt_ArdArdaRezervasyonlaraIzinVermeli()
    {
        var mevcut = Rezervasyon(Aksam);
        var hemenArdindan = Rezervasyon(Aksam.AddHours(2));

        hemenArdindan.CakismaKontrolEt([mevcut]);
    }

    [Fact]
    public void CakismaKontrolEt_FarkliMasayiVeIptalEdileniDikkateAlmamali()
    {
        var baskaMasada = Rezervasyon(Aksam, masa: new Masa(8, 4, new Bolge("Teras", 3)));
        var iptalEdilen = Rezervasyon(Aksam);
        iptalEdilen.IptalEt("Müşteri aradı");
        var yeni = Rezervasyon(Aksam);

        yeni.CakismaKontrolEt([baskaMasada, iptalEdilen, yeni]);
    }

    [Fact]
    public void MusteriGeldi_MasayiMesgulEtmeyeDevamEtmeli()
    {
        var rezervasyon = Rezervasyon(Aksam);

        rezervasyon.MusteriGeldi();

        Assert.True(rezervasyon.MasayiMesgulEderMi);
        Assert.Throws<GecersizIslemIstisnasi>(() => rezervasyon.IptalEt("geç kaldı"));
    }

    [Fact]
    public void GelmediOlarakIsaretle_SaatGelmedenYapilamaz()
    {
        var rezervasyon = Rezervasyon(Aksam);

        Assert.Throws<GecersizIslemIstisnasi>(() => rezervasyon.GelmediOlarakIsaretle(Aksam.AddMinutes(-5)));

        rezervasyon.GelmediOlarakIsaretle(Aksam.AddMinutes(30));
        Assert.Equal(RezervasyonDurumu.Gelmedi, rezervasyon.Durum);
        Assert.False(rezervasyon.MasayiMesgulEderMi);
    }

    [Fact]
    public void IptalEt_NedenZorunlu()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Rezervasyon(Aksam).IptalEt(""));
    }

    [Fact]
    public void MasaDegistir_KapasiteyiDenetlemeli()
    {
        var rezervasyon = Rezervasyon(Aksam, kisi: 4);

        Assert.Throws<GecersizDegerIstisnasi>(() => rezervasyon.MasaDegistir(new Masa(2, 2, new Bolge("Salon", 1))));
        Assert.Same(DortKisilikMasa, rezervasyon.Masa);
    }

    [Fact]
    public void Musteri_TelefonZorunluVeBicimlendirilmeli()
    {
        Assert.Equal("05551112233", Musteri().Telefon);
        Assert.Throws<GecersizDegerIstisnasi>(() => new Musteri("Ali", "Can", " "));
    }

    [Fact]
    public void YerelSaat_UtcyiTurkiyeSaatineCevirmeli()
    {
        Assert.Equal(new DateTime(2026, 12, 4, 19, 0, 0), YerelSaat.Cevir(Aksam));
    }
}
