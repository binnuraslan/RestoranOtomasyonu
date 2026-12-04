namespace RestoranOtomasyonu.Domain.Personeller;

/// <summary>
/// Uygulamadaki işlem grupları. Her personel türü kendi yetki kümesini tanımlar;
/// arayüz, menüleri ve butonları bu yetkilere göre gösterir ya da gizler.
/// </summary>
public enum Yetki
{
    /// <summary>Masa açma, siparişe ürün ekleme ve mutfağa gönderme.</summary>
    SiparisYonetimi,

    /// <summary>Mutfak ekranında kalemleri hazırlamaya alma ve hazır işaretleme.</summary>
    MutfakIslemleri,

    /// <summary>Nakit ya da kartla ödeme alma.</summary>
    OdemeAlma,

    /// <summary>Mutfağa gitmiş kalemi ya da siparişi iptal etme, indirim uygulama.</summary>
    IptalVeIndirim,

    /// <summary>Kategori, ürün, fiyat, alerjen ve reçete tanımları.</summary>
    MenuYonetimi,

    /// <summary>Malzeme, tedarikçi, stok girişi, fire ve sayım.</summary>
    StokYonetimi,

    /// <summary>Personel ekleme, düzenleme ve pasifleştirme.</summary>
    PersonelYonetimi,

    /// <summary>Müşteri ve rezervasyon işlemleri.</summary>
    RezervasyonYonetimi,

    /// <summary>Satış, stok ve personel raporları, dışa aktarma.</summary>
    Raporlar,

    /// <summary>Yapay zeka yönetici asistanı ve gün sonu yorumu.</summary>
    YapayZekaAsistani,
}

/// <summary><see cref="Yetki"/> için yardımcı (extension) metotlar.</summary>
public static class YetkiUzantilari
{
    /// <summary>Yetkinin kullanıcıya gösterilecek Türkçe adı.</summary>
    public static string GorunenAd(this Yetki yetki)
    {
        return yetki switch
        {
            Yetki.SiparisYonetimi => "Sipariş yönetimi",
            Yetki.MutfakIslemleri => "Mutfak işlemleri",
            Yetki.OdemeAlma => "Ödeme alma",
            Yetki.IptalVeIndirim => "İptal ve indirim",
            Yetki.MenuYonetimi => "Menü yönetimi",
            Yetki.StokYonetimi => "Stok yönetimi",
            Yetki.PersonelYonetimi => "Personel yönetimi",
            Yetki.RezervasyonYonetimi => "Rezervasyon yönetimi",
            Yetki.Raporlar => "Raporlar",
            Yetki.YapayZekaAsistani => "Yapay zeka asistanı",
            _ => throw new ArgumentOutOfRangeException(nameof(yetki), yetki, "Tanımsız yetki."),
        };
    }
}
