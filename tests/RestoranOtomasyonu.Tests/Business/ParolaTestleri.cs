using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Parola özetleme ve parola kuralları için testler.</summary>
public class ParolaTestleri
{
    private readonly Pbkdf2ParolaOzetleyici _ozetleyici = new();

    [Fact]
    public void DogruParola_Dogrulanmali_YanlisParolaReddedilmeli()
    {
        var ozet = _ozetleyici.Ozetle("Gizli.2026");

        Assert.True(_ozetleyici.Dogrula("Gizli.2026", ozet));
        Assert.False(_ozetleyici.Dogrula("gizli.2026", ozet));
    }

    [Fact]
    public void AyniParola_HerSeferindeFarkliOzetUretmeli()
    {
        Assert.NotEqual(_ozetleyici.Ozetle("Gizli.2026"), _ozetleyici.Ozetle("Gizli.2026"));
    }

    [Fact]
    public void Ozet_ParolaninKendisiniIcermemeli_VeBicimliOlmali()
    {
        var ozet = _ozetleyici.Ozetle("Gizli.2026");

        Assert.DoesNotContain("Gizli", ozet);
        Assert.StartsWith("pbkdf2-sha512$210000$", ozet);
    }

    [Theory]
    [InlineData("")]
    [InlineData("duz-metin")]
    [InlineData("md5$1$abc$def")]
    [InlineData("pbkdf2-sha512$abc$tuz$ozet")]
    [InlineData("pbkdf2-sha512$1000$***$***")]
    public void BozukOzet_HataVermedenReddedilmeli(string ozet)
    {
        Assert.False(_ozetleyici.Dogrula("Gizli.2026", ozet));
    }

    [Theory]
    [InlineData("kisa1")]
    [InlineData("sadeceharf")]
    [InlineData("12345678")]
    public void ParolaKurali_ZayifParolalariReddetmeli(string parola)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => ParolaKurali.Denetle(parola));
    }

    [Fact]
    public void ParolaKurali_UygunParolayiKabulEtmeli()
    {
        ParolaKurali.Denetle("Ruhirevan2026");
    }
}
