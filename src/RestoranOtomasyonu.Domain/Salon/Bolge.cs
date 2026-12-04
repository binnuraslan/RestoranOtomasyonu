using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Salon;

/// <summary>Restoranın masaların gruplandığı bölümü (Salon, Bahçe, Teras vb.).</summary>
public class Bolge : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 50;

    private readonly List<Masa> _masalar = [];

    private Bolge()
    {
    }

    public Bolge(string ad, int siraNo)
    {
        BilgileriGuncelle(ad, siraNo);
    }

    public string Ad { get; private set; } = null!;

    /// <summary>Masa planında bölümlerin gösterilme sırası.</summary>
    public int SiraNo { get; private set; }

    public IReadOnlyCollection<Masa> Masalar => _masalar.AsReadOnly();

    public void BilgileriGuncelle(string ad, int siraNo)
    {
        Ad = Kontrol.Metin(ad, "Bölge adı", AdEnUzun);
        SiraNo = Kontrol.Aralikta(siraNo, 0, 99, "Sıra no");
    }

    public override string ToString()
    {
        return Ad;
    }
}
