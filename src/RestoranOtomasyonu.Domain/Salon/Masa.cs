using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Salon;

/// <summary>
/// Restorandaki bir masa. Doluluk bilgisi masada saklanmaz; masanın açık bir siparişi olup
/// olmamasından hesaplanır. Böylece "masa dolu görünüyor ama siparişi yok" gibi tutarsızlıklar oluşamaz.
/// </summary>
public class Masa : YumusakSilinebilirVarlik
{
    public const int EnBuyukNo = 999;
    public const int EnBuyukKapasite = 30;

    private Masa()
    {
    }

    public Masa(int no, int kapasite, Bolge bolge)
    {
        BilgileriGuncelle(no, kapasite, bolge);
    }

    /// <summary>Restoran genelinde benzersiz masa numarası.</summary>
    public int No { get; private set; }

    /// <summary>Masada oturabilecek en fazla kişi sayısı.</summary>
    public int Kapasite { get; private set; }

    public int BolgeId { get; private set; }

    public Bolge Bolge { get; private set; } = null!;

    public void BilgileriGuncelle(int no, int kapasite, Bolge bolge)
    {
        No = Kontrol.Aralikta(no, 1, EnBuyukNo, "Masa no");
        Kapasite = Kontrol.Aralikta(kapasite, 1, EnBuyukKapasite, "Kapasite");
        Bolge = bolge;
        BolgeId = bolge.Id;
    }

    public override string ToString()
    {
        return $"Masa {No}";
    }
}
