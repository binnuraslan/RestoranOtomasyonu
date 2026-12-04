using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Domain.Menu;

/// <summary>
/// Bir ürünün bir porsiyonunda kullanılan malzeme ve miktarı (ör. Adana Kebap: 180 g kıyma).
/// Sipariş mutfağa gönderildiğinde stoktan bu miktar × adet kadar düşülür.
/// </summary>
public class ReceteKalemi : Varlik
{
    private ReceteKalemi()
    {
    }

    internal ReceteKalemi(Malzeme malzeme, decimal miktar)
    {
        Malzeme = malzeme;
        MalzemeId = malzeme.Id;
        MiktarDegistir(miktar);
    }

    public int UrunId { get; private set; }

    public int MalzemeId { get; private set; }

    public Malzeme Malzeme { get; private set; } = null!;

    /// <summary>Bir porsiyon için gereken miktar (malzemenin ölçü biriminde).</summary>
    public decimal Miktar { get; private set; }

    internal void MiktarDegistir(decimal miktar)
    {
        Miktar = Kontrol.EnFazlaOndalik(Kontrol.Pozitif(miktar, "Reçete miktarı"), Malzeme.MiktarOndalikBasamak, "Reçete miktarı");
    }

    public override string ToString()
    {
        return $"{Malzeme.Ad}: {Malzeme.Birim.MiktarYaz(Miktar)}";
    }
}
