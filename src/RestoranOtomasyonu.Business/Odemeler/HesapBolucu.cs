using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Business.Odemeler;

/// <summary>Hesabı kişi sayısına eşit bölme önerisi.</summary>
public static class HesapBolucu
{
    public const int EnFazlaKisi = 50;

    /// <summary>
    /// Tutarı kuruşuna kadar eşit böler; bölünmeyen kuruşlar son kişinin payına eklenir
    /// (ör. 100,00 TL / 3 = 33,33 + 33,33 + 33,34). Payların toplamı her zaman tutara eşittir.
    /// </summary>
    /// <exception cref="GecersizDegerIstisnasi">Kişi sayısı 1–50 aralığında değilse ya da tutar sıfırsa.</exception>
    public static IReadOnlyList<Para> EsitBol(Para tutar, int kisiSayisi)
    {
        if (kisiSayisi < 1 || kisiSayisi > EnFazlaKisi)
        {
            throw new GecersizDegerIstisnasi("Kişi sayısı", $"Kişi sayısı 1 ile {EnFazlaKisi} arasında olmalıdır.");
        }

        if (tutar.SifirMi)
        {
            throw new GecersizDegerIstisnasi("Tutar", "Bölünecek bir tutar yok.");
        }

        var pay = Math.Floor(tutar.Tutar * 100m / kisiSayisi) / 100m;
        var paylar = Enumerable.Repeat(new Para(pay), kisiSayisi - 1).ToList();
        paylar.Add(tutar - new Para(pay * (kisiSayisi - 1)));
        return paylar;
    }
}
