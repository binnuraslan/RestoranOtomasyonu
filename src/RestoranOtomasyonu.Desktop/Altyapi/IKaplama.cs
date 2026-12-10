using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Pencerenin tamamını soluk bir katmanla örtüp ortasında bir kart gösterir (ör. yönetici onayı, kişi sayısı).
/// Ayrı bir pencere açılmaz; kart kapanana kadar arkadaki ekranla etkileşim engellenir.
/// </summary>
public interface IKaplama
{
    /// <summary>Kartı açar ve kullanıcı yanıtlayana kadar bekler.</summary>
    /// <returns>Kullanıcının yanıtı; vazgeçtiyse ya da oturum kapandığı için kart kapatıldıysa <c>null</c>.</returns>
    Task<TSonuc?> SorAsync<TSonuc>(KartViewModel<TSonuc> kart)
        where TSonuc : class;

    /// <summary>Açık kart varsa yanıtsız kapatır (ör. oturum zaman aşımına uğradığında).</summary>
    void Kapat();
}
