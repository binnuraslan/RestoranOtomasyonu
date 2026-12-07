namespace RestoranOtomasyonu.DataAccess;

/// <summary>
/// EF Core modelinde karşılığı olmayan, migration'larda SQL ile oluşturulan veritabanı nesnelerinin adları.
/// </summary>
public static class VeritabaniNesneleri
{
    /// <summary>Bir siparişe alınan ödemelerin toplamının sipariş tutarını aşmasını engelleyen tetikleyicinin hata adı.</summary>
    public const string OdemeToplamiKisiti = "tg_odemeler_siparis_toplami";

    /// <summary>İşlem günlüğü satırlarının güncellenmesini ve silinmesini engelleyen tetikleyicinin adı.</summary>
    public const string IslemGunluguDegistirilemez = "tg_islem_kayitlari_degistirilemez";
}
