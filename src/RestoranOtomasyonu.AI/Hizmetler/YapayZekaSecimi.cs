using RestoranOtomasyonu.AI.Saglayicilar;

namespace RestoranOtomasyonu.AI.Hizmetler;

/// <summary>
/// Uygulamadaki sağlayıcılar ve o an seçili olanı (uygulama boyunca tek). Yapay zeka ekranında değiştirilir;
/// garsonun menü önerisi de seçili sağlayıcıyı kullanır.
/// </summary>
public sealed class YapayZekaSecimi
{
    public YapayZekaSecimi(IEnumerable<IYapayZekaSaglayici> saglayicilar)
    {
        Saglayicilar = saglayicilar.ToList();

        // Varsayılan: anahtarı olan ilk sağlayıcı (kayıt sırası: önce Gemini, sonra Claude).
        Secili = Saglayicilar.FirstOrDefault(s => s.HazirMi);
    }

    public IReadOnlyList<IYapayZekaSaglayici> Saglayicilar { get; }

    /// <summary>Seçili sağlayıcı; hiçbirinin anahtarı yoksa <c>null</c>.</summary>
    public IYapayZekaSaglayici? Secili { get; private set; }

    public event EventHandler? Degisti;

    /// <exception cref="InvalidOperationException">Sağlayıcının anahtarı yoksa.</exception>
    public void Sec(IYapayZekaSaglayici saglayici)
    {
        if (!saglayici.HazirMi)
        {
            throw new InvalidOperationException($"{saglayici.Ad} için API anahtarı girilmemiş.");
        }

        if (Secili != saglayici)
        {
            Secili = saglayici;
            Degisti?.Invoke(this, EventArgs.Empty);
        }
    }
}
