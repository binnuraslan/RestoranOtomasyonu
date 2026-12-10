using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary><see cref="Para"/> değer nesnesi için testler.</summary>
public class ParaTestleri
{
    [Fact]
    public void Kurucu_NegatifTutariReddetmeli()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Para(-0.01m));
    }

    [Fact]
    public void Kurucu_IkidenFazlaOndaligiReddetmeli()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Para(10.005m));
    }

    [Fact]
    public void VarsayilanDeger_SifirOlmali()
    {
        Assert.Equal(Para.Sifir, default);
        Assert.True(default(Para).SifirMi);
    }

    [Fact]
    public void Esitlik_TutaraGoreOlmali()
    {
        Assert.Equal(new Para(12.5m), new Para(12.50m));
        Assert.NotEqual(new Para(12.5m), new Para(12.51m));
    }

    [Fact]
    public void Toplama_VeCikarma_DogruSonucVermeli()
    {
        var sonuc = new Para(100m) + new Para(25.75m) - new Para(5.25m);

        Assert.Equal(new Para(120.50m), sonuc);
    }

    [Fact]
    public void Cikarma_NegatifSonuctaHataVermeli()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Para(10m) - new Para(10.01m));
    }

    [Fact]
    public void AdetleCarpma_HerIkiYondeCalismali()
    {
        var birimFiyat = new Para(85.50m);

        Assert.Equal(new Para(256.50m), birimFiyat * 3);
        Assert.Equal(new Para(256.50m), 3 * birimFiyat);
    }

    [Theory]
    [InlineData(10.004, 10.00)]
    [InlineData(10.005, 10.01)]
    [InlineData(10.015, 10.02)]
    public void Yuvarla_KurusaYukariYuvarlamali(decimal ham, decimal beklenen)
    {
        Assert.Equal(new Para(beklenen), Para.Yuvarla(ham));
    }

    [Fact]
    public void Topla_ListeToplaminiVermeli_BosListedeSifir()
    {
        Assert.Equal(new Para(60m), Para.Topla([new Para(10m), new Para(20m), new Para(30m)]));
        Assert.Equal(Para.Sifir, Para.Topla([]));
    }

    [Fact]
    public void Karsilastirma_VeSiralama_TutaraGoreOlmali()
    {
        var liste = new List<Para> { new(30m), new(10m), new(20m) };
        liste.Sort();

        Assert.Equal([new Para(10m), new Para(20m), new Para(30m)], liste);
        Assert.True(new Para(5m) < new Para(6m));
        Assert.Equal(new Para(5m), Para.EnKucugu(new Para(5m), new Para(6m)));
    }

    [Theory]
    [InlineData("1250", 1250)]
    [InlineData(" 1.250 ", 1250)]
    [InlineData("1.250,50", 1250.50)]
    [InlineData("1250,5", 1250.5)]
    [InlineData("12.50", 12.50)]
    [InlineData("1.234.567,89", 1234567.89)]
    [InlineData("0", 0)]
    [InlineData("0,05", 0.05)]
    public void TryParse_YazilanTutariOkumali(string metin, decimal beklenen)
    {
        Assert.True(Para.TryParse(metin, out var para));
        Assert.Equal(beklenen, para.Tutar);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("-5")]
    [InlineData("on lira")]
    [InlineData("12,345")]
    [InlineData("1.25.0")]
    [InlineData("12,5,0")]
    [InlineData("1e3")]
    public void TryParse_GecersizMetniReddetmeli(string? metin)
    {
        Assert.False(Para.TryParse(metin, out _));
    }

    [Fact]
    public void ToString_TurkLirasiBiciminde()
    {
        Assert.Equal("₺1.234,50", new Para(1234.5m).ToString());
    }
}
