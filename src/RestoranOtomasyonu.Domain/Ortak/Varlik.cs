namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Veritabanında kendi tablosu ve kimliği olan tüm sınıfların soyut temel sınıfı.
/// </summary>
public abstract class Varlik
{
    /// <summary>
    /// Veritabanının otomatik verdiği kimlik. Kayıt henüz kaydedilmemişse 0'dır.
    /// Yalnızca veritabanı (EF Core) tarafından atanır; bu yüzden dışarıya kapalıdır.
    /// </summary>
    public int Id { get; protected set; }

    /// <summary>Kaydın henüz veritabanına yazılmadığını gösterir.</summary>
    public bool YeniMi => Id == 0;

    /// <summary>
    /// İki nesnenin aynı kaydı temsil edip etmediğini söyler: aynı nesne ya da
    /// kaydedilmiş ve kimlikleri eşit iki nesne (aynı tür olmak şartıyla).
    /// </summary>
    public bool AyniKayitMi(Varlik? diger)
    {
        if (diger is null)
        {
            return false;
        }

        if (ReferenceEquals(this, diger))
        {
            return true;
        }

        return !YeniMi && Id == diger.Id && GetType() == diger.GetType();
    }
}
