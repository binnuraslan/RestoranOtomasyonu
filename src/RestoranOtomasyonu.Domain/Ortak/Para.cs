using System.Globalization;
using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Türk lirası cinsinden bir para tutarını temsil eden değer nesnesi (value object).
/// </summary>
/// <remarks>
/// <para>
/// Değişmezdir (immutable): oluşturulduktan sonra tutarı değişmez, her işlem yeni bir <see cref="Para"/> döndürür.
/// Kimliği yoktur; iki <see cref="Para"/> tutarları eşitse eşittir (record struct eşitliği).
/// </para>
/// <para>
/// Kurallar tek yerde korunur: tutar negatif olamaz ve en fazla iki ondalık basamak taşır.
/// Bu yüzden uygulamanın hiçbir yerinde "−5 TL" ya da "10,005 TL" gibi bir tutar oluşamaz.
/// </para>
/// </remarks>
public readonly record struct Para : IComparable<Para>
{
    private static readonly CultureInfo TurkceKultur = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>0,00 TL.</summary>
    public static readonly Para Sifir = new(0m);

    /// <param name="tutar">Negatif olmayan, en fazla iki ondalık basamaklı tutar.</param>
    /// <exception cref="GecersizDegerIstisnasi">Tutar negatifse ya da ikiden fazla ondalık içeriyorsa.</exception>
    public Para(decimal tutar)
    {
        Kontrol.NegatifOlmayan(tutar, "Tutar");
        if (decimal.Round(tutar, 2) != tutar)
        {
            throw new GecersizDegerIstisnasi("Tutar", "Tutar en fazla iki ondalık basamak içerebilir.");
        }

        Tutar = tutar;
    }

    /// <summary>Tutarın ondalık değeri.</summary>
    public decimal Tutar { get; }

    public bool SifirMi => Tutar == 0m;

    /// <summary>Hesaplama sonucu ortaya çıkan tutarı kuruşa yuvarlayarak (0,005 yukarı) <see cref="Para"/> oluşturur.</summary>
    public static Para Yuvarla(decimal tutar)
    {
        return new Para(decimal.Round(tutar, 2, MidpointRounding.AwayFromZero));
    }

    /// <summary>Tutarların toplamını döndürür; liste boşsa <see cref="Sifir"/>.</summary>
    public static Para Topla(IEnumerable<Para> tutarlar)
    {
        return tutarlar.Aggregate(Sifir, (toplam, tutar) => toplam + tutar);
    }

    public static Para EnKucugu(Para a, Para b)
    {
        return a <= b ? a : b;
    }

    public static Para operator +(Para a, Para b)
    {
        return new Para(a.Tutar + b.Tutar);
    }

    /// <exception cref="GecersizDegerIstisnasi">Sonuç negatif olacaksa.</exception>
    public static Para operator -(Para a, Para b)
    {
        if (b.Tutar > a.Tutar)
        {
            throw new GecersizDegerIstisnasi("Tutar", $"{a} tutarından {b} çıkarılamaz; sonuç negatif olur.");
        }

        return new Para(a.Tutar - b.Tutar);
    }

    /// <summary>Birim fiyatı adetle çarpar (ör. 2 × 85,50 TL).</summary>
    public static Para operator *(Para birimFiyat, int adet)
    {
        return new Para(birimFiyat.Tutar * Kontrol.NegatifOlmayan(adet, "Adet"));
    }

    public static Para operator *(int adet, Para birimFiyat)
    {
        return birimFiyat * adet;
    }

    public static bool operator <(Para a, Para b)
    {
        return a.Tutar < b.Tutar;
    }

    public static bool operator >(Para a, Para b)
    {
        return a.Tutar > b.Tutar;
    }

    public static bool operator <=(Para a, Para b)
    {
        return a.Tutar <= b.Tutar;
    }

    public static bool operator >=(Para a, Para b)
    {
        return a.Tutar >= b.Tutar;
    }

    public int CompareTo(Para other)
    {
        return Tutar.CompareTo(other.Tutar);
    }

    /// <summary>Tutarı Türk lirası biçiminde yazar (ör. "₺1.234,50").</summary>
    public override string ToString()
    {
        return Tutar.ToString("C2", TurkceKultur);
    }
}
