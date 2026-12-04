using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Menu;

/// <summary>
/// Ürünlerde bulunabilecek alerjen madde (gluten, süt, yumurta, fıstık vb.).
/// Garson, müşterinin alerjilerine göre menü önerisi alırken bu bilgiyi kullanır.
/// </summary>
public class Alerjen : Varlik
{
    public const int AdEnUzun = 50;

    private Alerjen()
    {
    }

    public Alerjen(string ad)
    {
        AdDegistir(ad);
    }

    public string Ad { get; private set; } = null!;

    public void AdDegistir(string ad)
    {
        Ad = Kontrol.Metin(ad, "Alerjen adı", AdEnUzun);
    }

    public override string ToString()
    {
        return Ad;
    }
}
