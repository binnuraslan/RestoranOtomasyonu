using System.Reflection;

namespace RestoranOtomasyonu.Tests.Mimari;

/// <summary>
/// Katmanlı mimarinin bağımlılık kurallarını derleme düzeyinde denetler.
/// Bir katman, izin verilmeyen bir katmanın türünü kullanırsa bu testler başarısız olur.
/// </summary>
public class KatmanBagimlilikTestleri
{
    private const string Onek = "RestoranOtomasyonu.";

    private static IEnumerable<string> ProjeBagimliliklari(string katman) =>
        Assembly.Load(Onek + katman)
            .GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(ad => ad.StartsWith(Onek, StringComparison.Ordinal));

    [Fact]
    public void Domain_HicbirKatmanaBagimliOlmamali()
    {
        Assert.Empty(ProjeBagimliliklari("Domain"));
    }

    [Theory]
    [InlineData(Onek + "DataAccess")]
    [InlineData(Onek + "AI")]
    [InlineData(Onek + "Desktop")]
    public void Business_YalnizcaDomainKatmaninaBagimliOlmali(string yasakKatman)
    {
        Assert.DoesNotContain(yasakKatman, ProjeBagimliliklari("Business"));
    }
}
