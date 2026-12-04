using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Domain.Stok;

/// <summary>
/// Stok defterinin (ledger) bir satırı. Stok miktarı hiçbir zaman doğrudan değiştirilmez;
/// her değişiklik bir hareket olarak kaydedilir. Böylece "bu domates nereye gitti?" sorusu
/// her zaman cevaplanabilir. Hareketler oluşturulduktan sonra değiştirilemez.
/// </summary>
public class StokHareketi : Varlik
{
    public const int AciklamaEnUzun = 250;

    private StokHareketi()
    {
    }

    /// <summary>Yalnızca <see cref="Malzeme"/> sınıfı hareket oluşturabilir.</summary>
    internal StokHareketi(Malzeme malzeme, StokHareketTuru tur, decimal miktar, DateTime zaman, string? aciklama, SiparisKalemi? siparisKalemi = null)
    {
        Malzeme = malzeme;
        MalzemeId = malzeme.Id;
        Tur = tur;
        Miktar = miktar;
        SonrakiMiktar = malzeme.MevcutMiktar + miktar;
        Zaman = Kontrol.Utc(zaman, "Hareket zamanı");
        Aciklama = Kontrol.IstegeBagliMetin(aciklama, "Açıklama", AciklamaEnUzun);
        SiparisKalemi = siparisKalemi;
        SiparisKalemiId = siparisKalemi?.Id;
    }

    public int MalzemeId { get; private set; }

    public Malzeme Malzeme { get; private set; } = null!;

    public StokHareketTuru Tur { get; private set; }

    /// <summary>İşaretli miktar: girişlerde artı, çıkışlarda eksi.</summary>
    public decimal Miktar { get; private set; }

    /// <summary>Hareketten sonra stokta kalan miktar (defterin yürüyen bakiyesi).</summary>
    public decimal SonrakiMiktar { get; private set; }

    public DateTime Zaman { get; private set; }

    public string? Aciklama { get; private set; }

    /// <summary>Sipariş tüketimiyse, düşüme yol açan sipariş kalemi; diğer hareketlerde <c>null</c>.</summary>
    public int? SiparisKalemiId { get; private set; }

    public SiparisKalemi? SiparisKalemi { get; private set; }
}
