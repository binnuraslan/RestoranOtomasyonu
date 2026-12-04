namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Oluşturma ve güncelleme zamanları tutulan varlıkların temel sınıfı.
/// </summary>
/// <remarks>
/// <see cref="IDenetlenebilir"/> metotları açık (explicit) uygulanmıştır: normal kullanımda
/// görünmezler, yalnızca nesne arayüz türüyle ele alındığında (interceptor'da) çağrılabilirler.
/// </remarks>
public abstract class DenetlenebilirVarlik : Varlik, IDenetlenebilir
{
    public DateTime OlusturmaZamani { get; private set; }

    public DateTime? GuncellemeZamani { get; private set; }

    void IDenetlenebilir.OlusturulduOlarakIsaretle(DateTime zaman)
    {
        OlusturmaZamani = Kontrol.Utc(zaman, "Oluşturma zamanı");
    }

    void IDenetlenebilir.GuncellendiOlarakIsaretle(DateTime zaman)
    {
        GuncellemeZamani = Kontrol.Utc(zaman, "Güncelleme zamanı");
    }
}
