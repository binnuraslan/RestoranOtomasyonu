using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Sipariş, sipariş kalemi akışı ve stok düşümü için testler.</summary>
public class SiparisTestleri
{
    private static readonly DateTime Simdi = TestZamani.Simdi;

    private static Masa Masa(int no = 5)
    {
        return new Masa(no, 4, new Bolge("Salon", 1));
    }

    private static Siparis AcikSiparis()
    {
        return new Siparis(Masa(), TestVerisi.Garson(), kisiSayisi: 2, Simdi);
    }

    [Fact]
    public void YeniSiparis_AcikVeBosOlmali()
    {
        var siparis = AcikSiparis();

        Assert.True(siparis.AcikMi);
        Assert.Empty(siparis.Kalemler);
        Assert.Equal(Para.Sifir, siparis.ToplamTutar);
    }

    [Fact]
    public void Siparis_YalnizcaSiparisYetkisiOlanAcabilmeli()
    {
        Assert.Throws<YetkisizIslemIstisnasi>(() => new Siparis(Masa(), TestVerisi.Asci(), 2, Simdi));
    }

    [Fact]
    public void KalemEkle_FiyatinOAnkiKopyasiniAlmali()
    {
        var siparis = AcikSiparis();
        var urun = TestVerisi.Urun(fiyat: 320m);

        var kalem = siparis.KalemEkle(urun, 2, Simdi);
        urun.FiyatDegistir(new Para(400m), Simdi);

        Assert.Equal(new Para(320m), kalem.BirimFiyat);
        Assert.Equal(new Para(640m), siparis.ToplamTutar);
    }

    [Fact]
    public void KalemEkle_AyniUrunAyniNottaAdediArtirmali_FarkliNottaYeniSatirAcmali()
    {
        var siparis = AcikSiparis();
        var urun = TestVerisi.Urun();

        siparis.KalemEkle(urun, 1, Simdi);
        siparis.KalemEkle(urun, 1, Simdi);
        siparis.KalemEkle(urun, 1, Simdi, "acısız");

        Assert.Equal(2, siparis.Kalemler.Count);
        Assert.Equal(2, siparis.Kalemler.First().Adet);
    }

    [Fact]
    public void KalemEkle_SatistaOlmayanUrunuReddetmeli()
    {
        var siparis = AcikSiparis();
        var urun = TestVerisi.Urun();
        urun.SatistanKaldir();

        var hata = Assert.Throws<GecersizIslemIstisnasi>(() => siparis.KalemEkle(urun, 1, Simdi));
        Assert.Equal("Adana Kebap şu an satışta değil.", hata.Message);
    }

    [Fact]
    public void BekleyenKalem_AdediDegistirilebilir_VeCikarilabilir()
    {
        var siparis = AcikSiparis();
        var kalem = siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi);

        siparis.KalemAdediniDegistir(kalem, 3);
        Assert.Equal(3, kalem.Adet);

        siparis.KalemCikar(kalem);
        Assert.Empty(siparis.Kalemler);
    }

    [Fact]
    public void MutfagaGonder_StoguDusmeli_KalemleriSirayaAlmali()
    {
        var (siparis, kiyma, _) = ReceteliSiparis(kiymaStogu: 1000);

        var gonderilenler = siparis.MutfagaGonder(Simdi);

        Assert.Single(gonderilenler);
        Assert.Equal(KalemDurumu.MutfakSirasinda, gonderilenler[0].Durum);
        Assert.Equal(Simdi, gonderilenler[0].GonderilmeZamani);
        Assert.Equal(1000 - 2 * 180, kiyma.MevcutMiktar);

        var tuketim = kiyma.Hareketler.Last();
        Assert.Equal(StokHareketTuru.SiparisTuketimi, tuketim.Tur);
        Assert.Same(gonderilenler[0], tuketim.SiparisKalemi);
        Assert.Equal("Masa 5 – 2 × Adana Kebap", tuketim.Aciklama);
    }

    [Fact]
    public void MutfagaGonder_StokYetmezseHicbirSeyDegistirmemeli()
    {
        var (siparis, kiyma, lavas) = ReceteliSiparis(kiymaStogu: 300);

        var hata = Assert.Throws<StokYetersizIstisnasi>(() => siparis.MutfagaGonder(Simdi));

        Assert.Equal("Kıyma", hata.MalzemeAdi);
        Assert.Equal(360, hata.GerekenMiktar);
        Assert.Equal(300, kiyma.MevcutMiktar);
        Assert.Equal(50, lavas.MevcutMiktar);
        Assert.All(siparis.Kalemler, k => Assert.True(k.BeklemedeMi));
    }

    [Fact]
    public void MutfagaGonder_AyniMalzemeyiKullananKalemlerinToplamIhtiyaciniDenetlemeli()
    {
        var (siparis, kiyma, _) = ReceteliSiparis(kiymaStogu: 500);
        var kofte = new Urun("Izgara Köfte", new Kategori("Ana Yemekler", 2), new Para(280m), 15);
        kofte.ReceteyeEkleVeyaGuncelle(kiyma, 200);
        siparis.KalemEkle(kofte, 1, Simdi);

        // Adana tek başına 360 g, köfte tek başına 200 g ister; ikisi birlikte 560 g > 500 g.
        Assert.Throws<StokYetersizIstisnasi>(() => siparis.MutfagaGonder(Simdi));
        Assert.Equal(500, kiyma.MevcutMiktar);
    }

    [Fact]
    public void MutfagaGonder_BekleyenKalemYoksaHataVermeli()
    {
        Assert.Throws<GecersizIslemIstisnasi>(() => AcikSiparis().MutfagaGonder(Simdi));
    }

    [Fact]
    public void GonderilmisKalem_DegistirilemezVeCikarilamaz()
    {
        var (siparis, _, _) = ReceteliSiparis(kiymaStogu: 1000);
        var kalem = siparis.MutfagaGonder(Simdi)[0];

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.KalemAdediniDegistir(kalem, 5));
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.KalemCikar(kalem));
    }

    [Fact]
    public void MutfakAkisi_SiraylaIlerlemeli_AtlamaYapilamamali()
    {
        var (siparis, _, _) = ReceteliSiparis(kiymaStogu: 1000);
        var kalem = siparis.MutfagaGonder(Simdi)[0];

        Assert.Throws<GecersizIslemIstisnasi>(() => kalem.ServisEdildiOlarakIsaretle(Simdi));

        kalem.HazirlamayaBasla(Simdi.AddMinutes(2));
        kalem.HazirOlarakIsaretle(Simdi.AddMinutes(18));
        kalem.ServisEdildiOlarakIsaretle(Simdi.AddMinutes(20));

        Assert.Equal(KalemDurumu.ServisEdildi, kalem.Durum);
        Assert.Equal(TimeSpan.FromMinutes(18), kalem.MutfaktaGecenSure(Simdi.AddHours(1)));
        Assert.Throws<GecersizIslemIstisnasi>(() => kalem.HazirlamayaBasla(Simdi));
    }

    [Fact]
    public void MutfakAdiminiGeriAl_BirOncekiAsamayaDonmeli()
    {
        var kalem = GonderilmisSiparis().Kalemler.Single();
        kalem.HazirlamayaBasla(Simdi.AddMinutes(1));
        kalem.HazirOlarakIsaretle(Simdi.AddMinutes(2));

        kalem.MutfakAdiminiGeriAl(KalemDurumu.Hazir);
        Assert.Equal(KalemDurumu.Hazirlaniyor, kalem.Durum);
        Assert.Null(kalem.HazirOlmaZamani);

        kalem.MutfakAdiminiGeriAl(KalemDurumu.Hazirlaniyor);
        Assert.Equal(KalemDurumu.MutfakSirasinda, kalem.Durum);
        Assert.Null(kalem.HazirlanmaBaslangici);
        Assert.NotNull(kalem.GonderilmeZamani);
        Assert.Throws<GecersizIslemIstisnasi>(() => kalem.MutfakAdiminiGeriAl(KalemDurumu.MutfakSirasinda));
    }

    [Fact]
    public void MutfakAdiminiGeriAl_ServisEdilmisKalemdeReddedilmeli()
    {
        var kalem = GonderilmisSiparis().Kalemler.Single();
        kalem.HazirlamayaBasla(Simdi);
        kalem.HazirOlarakIsaretle(Simdi);
        kalem.ServisEdildiOlarakIsaretle(Simdi);

        var hata = Assert.Throws<GecersizIslemIstisnasi>(() => kalem.MutfakAdiminiGeriAl(KalemDurumu.Hazir));

        Assert.Contains("bu arada", hata.Message);
        Assert.Equal(KalemDurumu.ServisEdildi, kalem.Durum);
    }

    [Fact]
    public void HazirKalem_HazirlamayaBaslanarakGeriGoturulememeli()
    {
        var kalem = GonderilmisSiparis().Kalemler.Single();
        kalem.HazirlamayaBasla(Simdi);
        kalem.HazirOlarakIsaretle(Simdi);

        Assert.Throws<GecersizIslemIstisnasi>(() => kalem.HazirlamayaBasla(Simdi));
    }

    [Fact]
    public void GecikmisMi_HazirlamaSuresiAsilincaDogruOlmali()
    {
        var (siparis, _, _) = ReceteliSiparis(kiymaStogu: 1000);
        var kalem = siparis.MutfagaGonder(Simdi)[0];

        Assert.False(kalem.GecikmisMi(Simdi.AddMinutes(20)));
        Assert.True(kalem.GecikmisMi(Simdi.AddMinutes(21)));
    }

    [Fact]
    public void GonderilmisKalemIptali_YoneticiOnayiVeNedenIstemeli()
    {
        var (siparis, kiyma, _) = ReceteliSiparis(kiymaStogu: 1000);
        var kalem = siparis.MutfagaGonder(Simdi)[0];

        Assert.Throws<YetkisizIslemIstisnasi>(() => siparis.GonderilmisKalemiIptalEt(kalem, TestVerisi.Garson(), "yanlış sipariş"));
        Assert.Throws<GecersizDegerIstisnasi>(() => siparis.GonderilmisKalemiIptalEt(kalem, TestVerisi.Yonetici(), " "));

        siparis.GonderilmisKalemiIptalEt(kalem, TestVerisi.Yonetici(), "Yanlış masa");

        Assert.True(kalem.IptalEdildiMi);
        Assert.Equal("Yanlış masa", kalem.IptalNedeni);
        Assert.Equal(Para.Sifir, siparis.ToplamTutar);
        Assert.Equal(1000 - 360, kiyma.MevcutMiktar);
    }

    [Fact]
    public void BekleyenKalem_IptalYerineCikarilmali()
    {
        var siparis = AcikSiparis();
        var kalem = siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi);

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.GonderilmisKalemiIptalEt(kalem, TestVerisi.Yonetici(), "neden"));
    }

    [Fact]
    public void YuzdeIndirim_ToplamiDusurmeli()
    {
        var siparis = AcikSiparis();
        siparis.KalemEkle(TestVerisi.Urun(fiyat: 333.33m), 1, Simdi);

        siparis.IndirimUygula(new YuzdeIndirim(10), TestVerisi.Yonetici(), "Müdavim müşteri");

        Assert.Equal(new Para(333.33m), siparis.AraToplam);
        Assert.Equal(new Para(33.33m), siparis.IndirimTutari);
        Assert.Equal(new Para(300m), siparis.ToplamTutar);
        Assert.Equal(new YuzdeIndirim(10), siparis.Indirim);
        Assert.Equal("%10 indirim", siparis.Indirim!.Aciklama);
    }

    [Fact]
    public void TutarIndirimi_AraToplamiAsamaz()
    {
        var siparis = AcikSiparis();
        siparis.KalemEkle(TestVerisi.Urun(fiyat: 40m), 1, Simdi);

        siparis.IndirimUygula(new TutarIndirim(new Para(50m)), TestVerisi.Yonetici(), "Şikâyet");

        Assert.Equal(new Para(40m), siparis.IndirimTutari);
        Assert.Equal(Para.Sifir, siparis.ToplamTutar);
    }

    [Fact]
    public void Indirim_GarsonUygulayamaz_KaldirilinceToplamEskiHalineDonmeli()
    {
        var siparis = AcikSiparis();
        siparis.KalemEkle(TestVerisi.Urun(fiyat: 100m), 1, Simdi);

        Assert.Throws<YetkisizIslemIstisnasi>(() => siparis.IndirimUygula(new YuzdeIndirim(10), TestVerisi.Garson(), "neden"));

        siparis.IndirimUygula(new YuzdeIndirim(10), TestVerisi.Yonetici(), "neden");
        siparis.IndirimiKaldir(TestVerisi.Yonetici());

        Assert.Null(siparis.Indirim);
        Assert.Equal(new Para(100m), siparis.ToplamTutar);
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.IndirimiKaldir(TestVerisi.Yonetici()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100.01)]
    [InlineData(-5)]
    public void YuzdeIndirim_GecersizOraniReddetmeli(decimal oran)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new YuzdeIndirim(oran));
    }

    [Theory]
    [InlineData(IndirimTuru.Yuzde, 15, typeof(YuzdeIndirim))]
    [InlineData(IndirimTuru.Tutar, 50, typeof(TutarIndirim))]
    public void IndirimOlustur_DogruAltSinifiVermeli(IndirimTuru tur, decimal deger, Type beklenenTur)
    {
        var indirim = Indirim.Olustur(tur, deger);

        Assert.IsType(beklenenTur, indirim);
        Assert.Equal(deger, indirim.Deger);
    }

    [Fact]
    public void IptalEt_BekleyenleriCikarmali_GonderilenleriIptalEtmeli_SiparisiKapatmali()
    {
        var (siparis, _, _) = ReceteliSiparis(kiymaStogu: 1000);
        siparis.MutfagaGonder(Simdi);
        siparis.KalemEkle(TestVerisi.Urun("Ayran", 40m), 2, Simdi);

        siparis.IptalEt(TestVerisi.Yonetici(), "Müşteri ayrıldı", Simdi.AddMinutes(10));

        Assert.Equal(SiparisDurumu.IptalEdildi, siparis.Durum);
        Assert.Equal(Simdi.AddMinutes(10), siparis.KapanisZamani);
        var kalem = Assert.Single(siparis.Kalemler);
        Assert.True(kalem.IptalEdildiMi);
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi));
    }

    [Fact]
    public void MasaDegistir_AyniMasayaTasinamaz()
    {
        var siparis = AcikSiparis();
        var yeniMasa = Masa(8);

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.MasaDegistir(siparis.Masa));

        siparis.MasaDegistir(yeniMasa);
        Assert.Same(yeniMasa, siparis.Masa);
    }

    [Fact]
    public void HesapIste_IsaretlemeliVeGeriAlinabilmeli()
    {
        var siparis = GonderilmisSiparis();

        siparis.HesapIste(Simdi.AddMinutes(40));

        Assert.Equal(Simdi.AddMinutes(40), siparis.HesapIstendiZamani);
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.HesapIste(Simdi.AddMinutes(41)));

        siparis.HesapIsteginiGeriAl();

        Assert.False(siparis.HesapIstendiMi);
        Assert.Throws<GecersizIslemIstisnasi>(siparis.HesapIsteginiGeriAl);
    }

    [Fact]
    public void HesapIste_BosYaDaGonderilmemisKalemliSiparisteReddedilmeli()
    {
        var siparis = AcikSiparis();
        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.HesapIste(Simdi));

        siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi);
        var hata = Assert.Throws<GecersizIslemIstisnasi>(() => siparis.HesapIste(Simdi));

        Assert.StartsWith("Mutfağa gönderilmemiş kalemler var", hata.Message);
        Assert.False(siparis.HesapIstendiMi);
    }

    [Fact]
    public void HesapIstegi_YeniUrunEklenince_OdemeTamamlaninca_VeIptaldeKalkmali()
    {
        var urunEklenen = GonderilmisSiparis();
        urunEklenen.HesapIste(Simdi);
        urunEklenen.KalemEkle(TestVerisi.Urun("Çay", 20m), 1, Simdi);
        Assert.False(urunEklenen.HesapIstendiMi);

        var odenen = GonderilmisSiparis();
        odenen.HesapIste(Simdi);
        odenen.OdemeAl(new KartOdeme(new Para(100m), TestVerisi.Kasiyer(), Simdi));
        Assert.True(odenen.HesapIstendiMi); // kısmi ödeme: hesap hâlâ bekliyor
        odenen.OdemeAl(new KartOdeme(odenen.KalanTutar, TestVerisi.Kasiyer(), Simdi));
        Assert.False(odenen.AcikMi);
        Assert.False(odenen.HesapIstendiMi);

        var iptalEdilen = GonderilmisSiparis();
        iptalEdilen.HesapIste(Simdi);
        iptalEdilen.IptalEt(TestVerisi.Yonetici(), "Müşteri ayrıldı", Simdi);
        Assert.False(iptalEdilen.HesapIstendiMi);
    }

    [Fact]
    public void KalemNotunuDegistir_NotuGuncellemeli_BosNotuSilmeli()
    {
        var siparis = AcikSiparis();
        var kalem = siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi);

        siparis.KalemNotunuDegistir(kalem, "  acısız ");
        Assert.Equal("acısız", kalem.Not);

        siparis.KalemNotunuDegistir(kalem, " ");
        Assert.Null(kalem.Not);
    }

    [Fact]
    public void KalemNotunuDegistir_AyniNotluSatirlaBirlesmeli()
    {
        var siparis = AcikSiparis();
        var urun = TestVerisi.Urun();
        var acisiz = siparis.KalemEkle(urun, 2, Simdi, "acısız");
        var notsuz = siparis.KalemEkle(urun, 1, Simdi);

        siparis.KalemNotunuDegistir(notsuz, "acısız");

        Assert.Same(acisiz, Assert.Single(siparis.Kalemler));
        Assert.Equal(3, acisiz.Adet);
    }

    [Fact]
    public void KalemNotunuDegistir_FiyatiFarkliSatirlaBirlesmemeli()
    {
        var siparis = AcikSiparis();
        var urun = TestVerisi.Urun(fiyat: 320m);
        siparis.KalemEkle(urun, 1, Simdi, "acısız");
        urun.FiyatDegistir(new Para(400m), Simdi);
        var yeniFiyatli = siparis.KalemEkle(urun, 1, Simdi);

        siparis.KalemNotunuDegistir(yeniFiyatli, "acısız");

        Assert.Equal(2, siparis.Kalemler.Count);
        Assert.Equal(new Para(720m), siparis.ToplamTutar);
    }

    [Fact]
    public void KalemNotunuDegistir_GonderilmisKalemdeReddedilmeli()
    {
        var siparis = GonderilmisSiparis();

        Assert.Throws<GecersizIslemIstisnasi>(() => siparis.KalemNotunuDegistir(siparis.Kalemler.Single(), "acısız"));
    }

    private static Siparis GonderilmisSiparis()
    {
        var siparis = AcikSiparis();
        siparis.KalemEkle(TestVerisi.Urun(), 1, Simdi);
        siparis.MutfagaGonder(Simdi);
        return siparis;
    }

    private static (Siparis Siparis, Malzeme Kiyma, Malzeme Lavas) ReceteliSiparis(decimal kiymaStogu)
    {
        var kiyma = new Malzeme("Kıyma", OlcuBirimi.Gram, 2000);
        kiyma.Giris(kiymaStogu, Simdi);
        var lavas = new Malzeme("Lavaş", OlcuBirimi.Adet, 20);
        lavas.Giris(50, Simdi);

        var adana = TestVerisi.Urun();
        adana.ReceteyeEkleVeyaGuncelle(kiyma, 180);
        adana.ReceteyeEkleVeyaGuncelle(lavas, 1);

        var siparis = AcikSiparis();
        siparis.KalemEkle(adana, 2, Simdi);
        return (siparis, kiyma, lavas);
    }
}
