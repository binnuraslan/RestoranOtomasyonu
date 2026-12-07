using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Personel hiyerarşisi ve yetki kontrolü için testler.</summary>
public class PersonelTestleri
{
    public static TheoryData<Personel, string> RolAdlari => new()
    {
        { TestVerisi.Garson(), "Garson" },
        { TestVerisi.Asci(), "Aşçı" },
        { TestVerisi.Kasiyer(), "Kasiyer" },
        { TestVerisi.Yonetici(), "Yönetici" },
    };

    [Theory]
    [MemberData(nameof(RolAdlari))]
    public void RolAdi_HerTurKendiAdiniVermeli(Personel personel, string beklenen)
    {
        Assert.Equal(beklenen, personel.RolAdi);
    }

    [Fact]
    public void Yetkiler_TureGoreFarkliOlmali()
    {
        var garson = TestVerisi.Garson();
        var asci = TestVerisi.Asci();
        var kasiyer = TestVerisi.Kasiyer();

        Assert.True(garson.YetkisiVarMi(Yetki.SiparisYonetimi));
        Assert.False(garson.YetkisiVarMi(Yetki.OdemeAlma));
        Assert.True(asci.YetkisiVarMi(Yetki.MutfakIslemleri));
        Assert.False(asci.YetkisiVarMi(Yetki.SiparisYonetimi));
        Assert.True(kasiyer.YetkisiVarMi(Yetki.OdemeAlma));
        Assert.False(kasiyer.YetkisiVarMi(Yetki.IptalVeIndirim));
    }

    [Fact]
    public void Yonetici_TumYetkilereSahipOlmali()
    {
        var yonetici = TestVerisi.Yonetici();

        Assert.All(Enum.GetValues<Yetki>(), yetki => Assert.True(yonetici.YetkisiVarMi(yetki)));
        Assert.True(yonetici.OturumZamanAsiminaUgrarMi);
        Assert.False(TestVerisi.Asci().OturumZamanAsiminaUgrarMi);
    }

    [Fact]
    public void YetkiKontrolEt_YetkiYoksaAnlasilirMesajlaHataVermeli()
    {
        var garson = TestVerisi.Garson();

        var hata = Assert.Throws<YetkisizIslemIstisnasi>(() => garson.YetkiKontrolEt(Yetki.IptalVeIndirim));

        Assert.Equal(Yetki.IptalVeIndirim, hata.GerekenYetki);
        Assert.Equal("Ayşe Yılmaz (Garson) bu işlem için yetkili değil. Gereken yetki: İptal ve indirim.", hata.Message);
    }

    [Fact]
    public void PasifPersonel_HicbirIsleminYetkilisiOlmamali()
    {
        var yonetici = TestVerisi.Yonetici();

        yonetici.Pasiflestir();

        Assert.False(yonetici.YetkisiVarMi(Yetki.Raporlar));
        var hata = Assert.Throws<YetkisizIslemIstisnasi>(() => yonetici.YetkiKontrolEt(Yetki.Raporlar));
        Assert.Contains("aktif değil", hata.Message);
    }

    [Fact]
    public void Pasiflestir_VeAktiflestir_TekrarlanamazOlmali()
    {
        var garson = TestVerisi.Garson();

        Assert.Throws<GecersizIslemIstisnasi>(garson.Aktiflestir);
        garson.Pasiflestir();
        Assert.Throws<GecersizIslemIstisnasi>(garson.Pasiflestir);
        garson.Aktiflestir();
        Assert.True(garson.AktifMi);
    }

    [Fact]
    public void Sil_PersoneliPasiflestirmeli_GeriYuklemeAktiflestirmemeli()
    {
        var garson = TestVerisi.Garson();

        garson.Sil(TestZamani.Simdi);
        Assert.False(garson.AktifMi);
        Assert.Throws<GecersizIslemIstisnasi>(garson.Aktiflestir);

        garson.GeriYukle();
        Assert.False(garson.AktifMi);
        garson.Aktiflestir();
        Assert.True(garson.AktifMi);
    }

    [Theory]
    [InlineData("  Ayse.Garson ", "ayse.garson")]
    [InlineData("mehmet_01", "mehmet_01")]
    public void KullaniciAdi_KucukHarfeCevrilmeli(string girilen, string beklenen)
    {
        Assert.Equal(beklenen, TestVerisi.Garson(girilen).KullaniciAdi);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("ayşe")]
    [InlineData("ayse garson")]
    public void KullaniciAdi_KuralDisiyseReddedilmeli(string kullaniciAdi)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => TestVerisi.Garson(kullaniciAdi));
    }

    [Fact]
    public void BilgileriGuncelle_AdlariKirpipTelefonuBicimlendirmeli()
    {
        var garson = TestVerisi.Garson();

        garson.BilgileriGuncelle(" Ayşe ", " Kaya ", "0532 123 45 67");

        Assert.Equal("Ayşe Kaya", garson.AdSoyad);
        Assert.Equal("05321234567", garson.Telefon);
        Assert.Equal("Ayşe Kaya (Garson)", garson.ToString());
    }
}
