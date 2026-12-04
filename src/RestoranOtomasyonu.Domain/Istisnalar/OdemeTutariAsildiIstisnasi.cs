using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Siparişin kalan tutarından fazla ödeme alınmak istendiğinde ya da bir değişiklik
/// (iptal, indirim) hesabı daha önce alınmış ödemenin altına düşüreceğinde fırlatılır.
/// </summary>
public class OdemeTutariAsildiIstisnasi : IsKuraliIstisnasi
{
    public OdemeTutariAsildiIstisnasi(string mesaj)
        : base(mesaj)
    {
    }

    /// <summary>Kalan tutardan fazla ödeme denemesi için standart mesajı oluşturur.</summary>
    public static OdemeTutariAsildiIstisnasi FazlaOdeme(Para istenen, Para kalan)
    {
        return new OdemeTutariAsildiIstisnasi($"Ödeme tutarı ({istenen}) kalan tutardan ({kalan}) fazla olamaz.");
    }

    /// <summary>Hesabı alınan ödemenin altına düşürecek değişiklik için standart mesajı oluşturur.</summary>
    public static OdemeTutariAsildiIstisnasi OdenenAltinaDusme(Para yeniToplam, Para odenen)
    {
        return new OdemeTutariAsildiIstisnasi(
            $"Bu değişiklikle hesap {yeniToplam} olur; ancak {odenen} ödeme zaten alınmış.");
    }
}
