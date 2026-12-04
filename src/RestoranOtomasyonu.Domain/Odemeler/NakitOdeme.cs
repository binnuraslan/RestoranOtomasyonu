using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Domain.Odemeler;

/// <summary>Nakit ödeme. Müşteriden alınan para ve verilecek para üstü tutulur.</summary>
public sealed class NakitOdeme : Odeme
{
    private NakitOdeme()
    {
    }

    /// <param name="tutar">Hesaptan düşülecek tutar.</param>
    /// <param name="alinanTutar">Müşterinin verdiği para (tutardan az olamaz).</param>
    public NakitOdeme(Para tutar, Para alinanTutar, Personel alan, DateTime zaman)
        : base(tutar, alan, zaman)
    {
        if (alinanTutar < tutar)
        {
            throw new GecersizDegerIstisnasi("Alınan tutar", $"Alınan tutar ({alinanTutar}) ödenecek tutardan ({tutar}) az olamaz.");
        }

        AlinanTutar = alinanTutar;
    }

    public Para AlinanTutar { get; private set; }

    public Para ParaUstu => AlinanTutar - Tutar;

    public override OdemeYontemi Yontem => OdemeYontemi.Nakit;

    public override string FisAciklamasi()
    {
        return ParaUstu.SifirMi
            ? $"Nakit: {Tutar}"
            : $"Nakit: {Tutar} (alınan {AlinanTutar}, para üstü {ParaUstu})";
    }
}
