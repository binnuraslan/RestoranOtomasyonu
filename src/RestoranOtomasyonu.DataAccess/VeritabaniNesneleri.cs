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

    /// <summary>Kapanmış ve iptal edilmiş siparişlerin tutar, ödeme ve iptal özeti (bir sipariş bir satır).</summary>
    public const string SiparisRaporu = "vw_siparis_raporu";

    /// <summary>Kapanan siparişlerde ürünlerin günlük satış adedi ve tutarı.</summary>
    public const string UrunSatislari = "vw_urun_satislari";

    /// <summary>Malzemelerin günlük, türe göre toplanmış stok hareketleri.</summary>
    public const string StokHareketleriGunluk = "vw_stok_hareketleri_gunluk";

    /// <summary>Raporlarda günlerin ve saatlerin hesaplandığı saat dilimi.</summary>
    public const string RaporSaatDilimi = "Europe/Istanbul";
}
