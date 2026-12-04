using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Girdi doğrulama yardımcısı <see cref="Kontrol"/> için testler.</summary>
public class KontrolTestleri
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Metin_BosDegerde_AlanAdiyleHataVermeli(string? deger)
    {
        var hata = Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Metin(deger, "Ürün adı", 50));

        Assert.Equal("Ürün adı", hata.AlanAdi);
        Assert.Equal("Ürün adı boş olamaz.", hata.Message);
    }

    [Fact]
    public void Metin_BosluklariKirpmali()
    {
        Assert.Equal("Mercimek Çorbası", Kontrol.Metin("  Mercimek Çorbası ", "Ürün adı", 50));
    }

    [Fact]
    public void Metin_SiniriAsincaHataVermeli()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Metin(new string('a', 6), "Ad", 5));
    }

    [Fact]
    public void IstegeBagliMetin_BosDegerdeNullDondurmeli()
    {
        Assert.Null(Kontrol.IstegeBagliMetin("  ", "Açıklama", 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Pozitif_SifirVeNegatifiReddetmeli(int deger)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Pozitif(deger, "Adet"));
    }

    [Fact]
    public void Utc_YerelZamaniReddetmeli()
    {
        var yerel = new DateTime(2026, 12, 4, 12, 0, 0, DateTimeKind.Local);

        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Utc(yerel, "Zaman"));
    }

    [Theory]
    [InlineData("0532 123 45 67")]
    [InlineData("(532) 123-4567")]
    [InlineData("+90 532 123 45 67")]
    [InlineData("05321234567")]
    public void Telefon_FarkliYazimlariTekBicimeGetirmeli(string yazim)
    {
        Assert.Equal("05321234567", Kontrol.Telefon(yazim, "Telefon", zorunlu: true));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("00532 123 45 67")]
    [InlineData("0532 123 45 6")]
    public void Telefon_GecersizNumarayiReddetmeli(string yazim)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Telefon(yazim, "Telefon", zorunlu: true));
    }

    [Fact]
    public void Telefon_IstegeBagliyseBosDegerdeNullDondurmeli()
    {
        Assert.Null(Kontrol.Telefon(" ", "Telefon", zorunlu: false));
    }

    [Fact]
    public void Eposta_GecerliAdresiKucukHarfeCevirmeli()
    {
        Assert.Equal("siparis@restoran.com", Kontrol.Eposta(" Siparis@Restoran.com ", "E-posta"));
    }

    [Theory]
    [InlineData("restoran.com")]
    [InlineData("ad soyad@restoran.com")]
    [InlineData("Ad <ad@restoran.com>")]
    public void Eposta_GecersizAdresiReddetmeli(string adres)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.Eposta(adres, "E-posta"));
    }

    private enum OrnekSecim
    {
        Birinci,
    }

    [Fact]
    public void TanimliDeger_TanimsizEnumDegeriniReddetmeli()
    {
        Assert.Equal(OrnekSecim.Birinci, Kontrol.TanimliDeger(OrnekSecim.Birinci, "Seçim"));
        Assert.Throws<GecersizDegerIstisnasi>(() => Kontrol.TanimliDeger((OrnekSecim)7, "Seçim"));
    }
}
