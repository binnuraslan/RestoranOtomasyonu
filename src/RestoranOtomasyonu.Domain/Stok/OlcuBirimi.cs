using System.Globalization;

namespace RestoranOtomasyonu.Domain.Stok;

/// <summary>
/// Malzemelerin stokta tutulduğu temel birim. Reçete ve stok miktarları hep bu birimle yazılır;
/// kilogram/litre gibi büyük birimler yalnızca gösterimde kullanılır.
/// </summary>
public enum OlcuBirimi
{
    Gram,
    Mililitre,
    Adet,
}

/// <summary><see cref="OlcuBirimi"/> için yardımcı (extension) metotlar.</summary>
public static class OlcuBirimiUzantilari
{
    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    public static string Kisaltma(this OlcuBirimi birim)
    {
        return birim switch
        {
            OlcuBirimi.Gram => "g",
            OlcuBirimi.Mililitre => "ml",
            OlcuBirimi.Adet => "adet",
            _ => throw new ArgumentOutOfRangeException(nameof(birim), birim, "Tanımsız ölçü birimi."),
        };
    }

    /// <summary>
    /// Miktarı okunaklı biçimde yazar: 1000 ve üzeri gram/mililitre kilogram/litreye çevrilir
    /// (ör. 1500 g → "1,5 kg", 250 ml → "250 ml", 12 adet → "12 adet").
    /// </summary>
    public static string MiktarYaz(this OlcuBirimi birim, decimal miktar)
    {
        var (deger, kisaltma) = birim switch
        {
            OlcuBirimi.Gram when Math.Abs(miktar) >= 1000 => (miktar / 1000, "kg"),
            OlcuBirimi.Mililitre when Math.Abs(miktar) >= 1000 => (miktar / 1000, "L"),
            _ => (miktar, birim.Kisaltma()),
        };

        return $"{deger.ToString("0.###", TurkceKultur)} {kisaltma}";
    }
}
