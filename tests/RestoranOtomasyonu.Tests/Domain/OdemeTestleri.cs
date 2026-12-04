using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Ödeme hiyerarşisi ve siparişin ödemeyle kapanması için testler.</summary>
public class OdemeTestleri
{
    private static readonly DateTime Simdi = TestZamani.Simdi;

    /// <summary>Mutfağa gönderilmiş, 2 × 250 TL = 500 TL tutarlı sipariş.</summary>
    private static Siparis GonderilmisSiparis()
    {
        var siparis = new Siparis(new Masa(3, 4, new Bolge("Salon", 1)), TestVerisi.Garson(), 2, Simdi);
        siparis.KalemEkle(TestVerisi.Urun("Kuzu Şiş", 250m), 2, Simdi);
        siparis.MutfagaGonder(Simdi);
        return siparis;
    }

    private static NakitOdeme Nakit(decimal tutar, decimal? alinan = null)
    {
        return new NakitOdeme(new Para(tutar), new Para(alinan ?? tutar), TestVerisi.Kasiyer(), Simdi.AddHours(1));
    }

    private static KartOdeme Kart(decimal tutar, string? onayKodu = null)
    {
        return new KartOdeme(new Para(tutar), TestVerisi.Kasiyer(), Simdi.AddHours(1), onayKodu);
    }

    [Fact]
    public void NakitOdeme_ParaUstunuHesaplamali()
    {
        var odeme = Nakit(455m, alinan: 500m);

        Assert.Equal(new Para(45m), odeme.ParaUstu);
        Assert.Equal(OdemeYontemi.Nakit, odeme.Yontem);
        Assert.Equal("Nakit: ₺455,00 (alınan ₺500,00, para üstü ₺45,00)", odeme.FisAciklamasi());
    }

    [Fact]
    public void NakitOdeme_AlinanTutarOdenecektenAzOlamaz()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Nakit(500m, alinan: 450m));
    }

    [Fact]
    public void KartOdeme_OnayKodunuBuyukHarfeCevirmeli_GecersizKoduReddetmeli()
    {
        Assert.Equal("Kart: ₺100,00 (onay AB12C)", Kart(100m, "ab12c").FisAciklamasi());
        Assert.Equal("Kart: ₺100,00", Kart(100m).FisAciklamasi());
        Assert.Throws<GecersizDegerIstisnasi>(() => Kart(100m, "12-34"));
    }

    [Fact]
    public void Odeme_YalnizcaOdemeYetkisiOlanAlabilmeli()
    {
        Assert.Throws<YetkisizIslemIstisnasi>(() => new KartOdeme(new Para(100m), TestVerisi.Garson(), Simdi));
    }

    [Fact]
    public void Odeme_SifirTutarliOlamaz()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Kart(0m));
    }

    [Fact]
    public void FarkliOdemeTurleri_AyniListedeCokBicimliKullanilabilmeli()
    {
        List<Odeme> odemeler = [Nakit(100m), Kart(200m, "X1")];

        var satirlar = odemeler.Select(o => o.FisAciklamasi());

        Assert.Equal(["Nakit: ₺100,00", "Kart: ₺200,00 (onay X1)"], satirlar);
    }

    [Fact]
    public void KismiOdeme_KalaniAzaltmali_SiparisAcikKalmali()
    {
        var siparis = GonderilmisSiparis();

        siparis.OdemeAl(Kart(200m));

        Assert.Equal(new Para(200m), siparis.OdenenTutar);
        Assert.Equal(new Para(300m), siparis.KalanTutar);
        Assert.True(siparis.AcikMi);
    }

    [Fact]
    public void HesapBolme_SonOdemeSiparisiOtomatikKapatmali()
    {
        var siparis = GonderilmisSiparis();

        siparis.OdemeAl(Kart(200m));
        siparis.OdemeAl(Nakit(300m, alinan: 400m));

        Assert.Equal(SiparisDurumu.Kapandi, siparis.Durum);
        Assert.Equal(Simdi.AddHours(1), siparis.KapanisZamani);
        Assert.Equal(Para.Sifir, siparis.KalanTutar);
        Assert.Equal(2, siparis.Odemeler.Count);
    }

    [Fact]
    public void Odeme_KalanTutardanFazlaOlamaz()
    {
        var siparis = GonderilmisSiparis();

        var hata = Assert.Throws<OdemeTutariAsildiIstisnasi>(() => siparis.OdemeAl(Kart(500.01m)));

        Assert.Equal("Ödeme tutarı (₺500,01) kalan tutardan (₺500,00) fazla olamaz.", hata.Message);
    }

    [Fact]
    public void KapanmisSipariseOdemeAlinamaz()
    {
        var siparis = GonderilmisSiparis();
        siparis.OdemeAl(Kart(500m));

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.OdemeAl(Kart(1m)));
    }

    [Fact]
    public void GonderilmemisKalemVarkenHesapKapatilamaz_KismiOdemeAlinabilir()
    {
        var siparis = GonderilmisSiparis();
        siparis.KalemEkle(TestVerisi.Urun("Ayran", 40m), 1, Simdi);

        siparis.OdemeAl(Kart(500m));
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.OdemeAl(Kart(40m)));
    }

    [Fact]
    public void Indirim_HesabiOdenenTutarinAltinaDusuremez()
    {
        var siparis = GonderilmisSiparis();
        siparis.OdemeAl(Kart(480m));

        Assert.Throws<OdemeTutariAsildiIstisnasi>(() =>
            siparis.IndirimUygula(new YuzdeIndirim(10), TestVerisi.Yonetici(), "Şikâyet"));

        siparis.IndirimUygula(new TutarIndirim(new Para(20m)), TestVerisi.Yonetici(), "Şikâyet");
        Assert.Equal(SiparisDurumu.Acik, siparis.Durum);
        Assert.Equal(Para.Sifir, siparis.KalanTutar);
    }

    [Fact]
    public void KalemIptali_HesabiOdenenTutarinAltinaDusuremez()
    {
        var siparis = GonderilmisSiparis();
        var kalem = siparis.Kalemler.First();
        siparis.OdemeAl(Kart(100m));

        Assert.Throws<OdemeTutariAsildiIstisnasi>(() =>
            siparis.GonderilmisKalemiIptalEt(kalem, TestVerisi.Yonetici(), "Yanlış sipariş"));
        Assert.False(kalem.IptalEdildiMi);
    }

    [Fact]
    public void OdemeAlinmisSiparisIptalEdilemez()
    {
        var siparis = GonderilmisSiparis();
        siparis.OdemeAl(Kart(100m));

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.IptalEt(TestVerisi.Yonetici(), "Müşteri ayrıldı", Simdi));
    }

    [Fact]
    public void OdemesizKapat_YuzdeYuzIndirimliSiparisiKapatmali()
    {
        var siparis = GonderilmisSiparis();
        siparis.IndirimUygula(new YuzdeIndirim(100), TestVerisi.Yonetici(), "İkram");

        siparis.OdemesizKapat(TestVerisi.Kasiyer(), Simdi.AddHours(1));

        Assert.Equal(SiparisDurumu.Kapandi, siparis.Durum);
        Assert.Empty(siparis.Odemeler);
    }

    [Fact]
    public void OdemesizKapat_KalanTutarVarsaReddedilmeli()
    {
        Assert.Throws<GecersizIslemIstisnasi>(() => GonderilmisSiparis().OdemesizKapat(TestVerisi.Kasiyer(), Simdi));
    }
}
