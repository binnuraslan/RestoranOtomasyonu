using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Kategori, ürün, fiyat geçmişi, alerjen ve reçete için testler.</summary>
public class MenuTestleri
{
    [Fact]
    public void YeniUrun_SatistaOlmali_VeKategoriyeBaglanmali()
    {
        var kategori = new Kategori("Çorbalar", 1);

        var urun = new Urun("Mercimek Çorbası", kategori, new Para(95m), hazirlamaSuresiDakika: 5);

        Assert.True(urun.SatistaMi);
        Assert.True(urun.SiparisVerilebilirMi);
        Assert.Same(kategori, urun.Kategori);
    }

    [Fact]
    public void YeniUrun_SifirFiyatlaOlusturulamaz()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => TestVerisi.Urun(fiyat: 0m));
    }

    [Fact]
    public void FiyatDegistir_GecmiseKaydetmeli()
    {
        var urun = TestVerisi.Urun(fiyat: 320m);

        var kayit = urun.FiyatDegistir(new Para(360m), TestZamani.Simdi);

        Assert.NotNull(kayit);
        Assert.Equal(new Para(360m), urun.Fiyat);
        Assert.Equal(new Para(320m), kayit.EskiFiyat);
        Assert.Equal(new Para(360m), kayit.YeniFiyat);
        Assert.Equal(12.5m, kayit.DegisimYuzdesi);
        Assert.Single(urun.FiyatGecmisi);
    }

    [Fact]
    public void FiyatDegistir_AyniFiyattaKayitOlusturmamali()
    {
        var urun = TestVerisi.Urun(fiyat: 320m);

        Assert.Null(urun.FiyatDegistir(new Para(320m), TestZamani.Simdi));
        Assert.Empty(urun.FiyatGecmisi);
    }

    [Fact]
    public void SatistanKaldir_SiparisVerilemezYapmali_TekrarEdilemez()
    {
        var urun = TestVerisi.Urun();

        urun.SatistanKaldir();

        Assert.False(urun.SiparisVerilebilirMi);
        Assert.Throws<GecersizIslemIstisnasi>(urun.SatistanKaldir);
        urun.SatisaAc();
        Assert.True(urun.SiparisVerilebilirMi);
    }

    [Fact]
    public void SilinenUrun_SiparisVerilemez()
    {
        var urun = TestVerisi.Urun();

        urun.Sil(TestZamani.Simdi);

        Assert.False(urun.SiparisVerilebilirMi);
    }

    [Fact]
    public void Alerjenler_TekrarEklenmemeli_VeSorgulanabilmeli()
    {
        var urun = TestVerisi.Urun("Lahmacun", 120m);
        var gluten = new Alerjen("Gluten");

        urun.AlerjenEkle(gluten);
        urun.AlerjenEkle(gluten);

        Assert.Single(urun.Alerjenler);

        urun.AlerjenCikar(gluten);
        Assert.Empty(urun.Alerjenler);
    }

    [Fact]
    public void AlerjenIceriyorMu_KimlikListesineGoreKarsilastirmali()
    {
        var urun = TestVerisi.Urun();
        urun.AlerjenEkle(KayitliAlerjen(1, "Gluten"));
        urun.AlerjenEkle(KayitliAlerjen(3, "Süt"));

        Assert.True(urun.AlerjenIceriyorMu([3, 7]));
        Assert.False(urun.AlerjenIceriyorMu([2, 7]));
        Assert.False(urun.AlerjenIceriyorMu([]));
    }

    [Fact]
    public void Recete_AyniMalzemeIkinciKezEklenirseMiktariGuncellemeli()
    {
        var urun = TestVerisi.Urun();
        var kiyma = new Malzeme("Kıyma", OlcuBirimi.Gram, 2000);

        urun.ReceteyeEkleVeyaGuncelle(kiyma, 150);
        var kalem = urun.ReceteyeEkleVeyaGuncelle(kiyma, 180);

        Assert.Single(urun.ReceteKalemleri);
        Assert.Equal(180, kalem.Miktar);
        Assert.Equal("Kıyma: 180 g", kalem.ToString());
    }

    [Fact]
    public void Recete_OlmayanMalzemeCikarilamaz()
    {
        var urun = TestVerisi.Urun();

        Assert.Throws<GecersizIslemIstisnasi>(() => urun.RecetedenCikar(new Malzeme("Tuz", OlcuBirimi.Gram, 0)));
    }

    [Fact]
    public void MalzemeIhtiyaci_AdetleCarpilmali()
    {
        var urun = TestVerisi.Urun();
        var kiyma = new Malzeme("Kıyma", OlcuBirimi.Gram, 2000);
        var lavas = new Malzeme("Lavaş", OlcuBirimi.Adet, 20);
        urun.ReceteyeEkleVeyaGuncelle(kiyma, 180);
        urun.ReceteyeEkleVeyaGuncelle(lavas, 1);

        var ihtiyac = urun.MalzemeIhtiyaci(adet: 3);

        Assert.Equal(540, ihtiyac[kiyma]);
        Assert.Equal(3, ihtiyac[lavas]);
    }

    [Fact]
    public void Kategori_SiraNoSinirDisindaysaReddedilmeli()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Kategori("Tatlılar", -1));
    }

    private static Alerjen KayitliAlerjen(int id, string ad)
    {
        var alerjen = new Alerjen(ad);
        typeof(Varlik).GetProperty(nameof(Varlik.Id))!.SetValue(alerjen, id);
        return alerjen;
    }
}
