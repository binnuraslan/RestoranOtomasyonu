using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Salon;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Bölge ve masa için testler.</summary>
public class SalonTestleri
{
    [Fact]
    public void Masa_BolgeyeBaglanmali()
    {
        var bahce = new Bolge("Bahçe", 2);

        var masa = new Masa(12, 4, bahce);

        Assert.Same(bahce, masa.Bolge);
        Assert.Equal("Masa 12", masa.ToString());
    }

    [Theory]
    [InlineData(0, 4)]
    [InlineData(1000, 4)]
    [InlineData(5, 0)]
    [InlineData(5, 31)]
    public void Masa_NoVeKapasiteSinirlariDenetlenmeli(int no, int kapasite)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Masa(no, kapasite, new Bolge("Salon", 1)));
    }

    [Fact]
    public void Bolge_AdBosOlamaz()
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => new Bolge(" ", 1));
    }
}
