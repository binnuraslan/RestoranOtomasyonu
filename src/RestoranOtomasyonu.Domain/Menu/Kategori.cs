using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Menu;

/// <summary>Menüdeki ürün grubu (Çorbalar, Ana Yemekler, İçecekler vb.).</summary>
public class Kategori : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 50;
    public const int AciklamaEnUzun = 250;

    private readonly List<Urun> _urunler = [];

    private Kategori()
    {
    }

    public Kategori(string ad, int siraNo, string? aciklama = null)
    {
        BilgileriGuncelle(ad, siraNo, aciklama);
    }

    public string Ad { get; private set; } = null!;

    public string? Aciklama { get; private set; }

    /// <summary>Menüde ve sipariş ekranında kategorilerin gösterilme sırası (küçük olan önce).</summary>
    public int SiraNo { get; private set; }

    public IReadOnlyCollection<Urun> Urunler => _urunler.AsReadOnly();

    public void BilgileriGuncelle(string ad, int siraNo, string? aciklama)
    {
        Ad = Kontrol.Metin(ad, "Kategori adı", AdEnUzun);
        SiraNo = Kontrol.Aralikta(siraNo, 0, 999, "Sıra no");
        Aciklama = Kontrol.IstegeBagliMetin(aciklama, "Açıklama", AciklamaEnUzun);
    }

    public override string ToString()
    {
        return Ad;
    }
}
