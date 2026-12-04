using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Rezervasyonlar;

namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Aynı masaya, zaman aralığı başka bir rezervasyonla kesişen bir rezervasyon yapılmak istendiğinde fırlatılır.
/// </summary>
public class RezervasyonCakismasiIstisnasi : IsKuraliIstisnasi
{
    public RezervasyonCakismasiIstisnasi(Rezervasyon mevcut)
        : base($"{mevcut.Masa}, {YerelSaat.AralikYaz(mevcut.Baslangic, mevcut.Bitis)} arasında başka bir rezervasyona ayrılmış.")
    {
        CakisanRezervasyonId = mevcut.Id;
    }

    /// <summary>Çakışılan mevcut rezervasyonun kimliği.</summary>
    public int CakisanRezervasyonId { get; }
}
