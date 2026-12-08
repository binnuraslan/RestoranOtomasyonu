using RestoranOtomasyonu.Desktop.ViewModels;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Pencerenin tamamını soluk bir katmanla örtüp ortasında bir kart gösterir (ör. yönetici onayı).
/// Ayrı bir pencere açılmaz; kart kapanana kadar arkadaki ekranla etkileşim engellenir.
/// </summary>
public interface IKaplama
{
    void Goster(ViewModelBase kart);

    void Kapat();
}
