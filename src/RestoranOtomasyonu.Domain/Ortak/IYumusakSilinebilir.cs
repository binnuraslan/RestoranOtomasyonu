namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Silindiğinde veritabanından kaldırılmayıp yalnızca "silindi" olarak işaretlenen kayıtları tanımlar.
/// Böylece silinen bir ürün geçmiş siparişlerde ve raporlarda görünmeye devam eder.
/// Silinmiş kayıtlar listeleme ve aramalarda gizlenir (bkz. <see cref="Veri.IDepo{T}"/>).
/// </summary>
public interface IYumusakSilinebilir
{
    bool SilindiMi { get; }

    /// <summary>Kaydın silindiği an (UTC); silinmediyse <c>null</c>.</summary>
    DateTime? SilinmeZamani { get; }

    void Sil(DateTime zaman);

    void GeriYukle();
}
