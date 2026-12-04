namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Oluşturulma ve son güncellenme zamanı otomatik tutulan kayıtları tanımlar.
/// Zamanları elle atamak yerine veri erişim katmanındaki bir EF Core interceptor'ı,
/// kayıt sırasında bu arayüz üzerinden işaretler.
/// </summary>
public interface IDenetlenebilir
{
    /// <summary>Kaydın ilk kez veritabanına yazıldığı an (UTC).</summary>
    DateTime OlusturmaZamani { get; }

    /// <summary>Kaydın son güncellendiği an (UTC); hiç güncellenmediyse <c>null</c>.</summary>
    DateTime? GuncellemeZamani { get; }

    void OlusturulduOlarakIsaretle(DateTime zaman);

    void GuncellendiOlarakIsaretle(DateTime zaman);
}
