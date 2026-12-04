namespace RestoranOtomasyonu.Domain.Stok;

/// <summary>Stok defterindeki bir hareketin nedeni.</summary>
public enum StokHareketTuru
{
    /// <summary>Tedarikçiden gelen mal (stok artar).</summary>
    Giris,

    /// <summary>Mutfağa gönderilen siparişin reçetesine göre otomatik düşüm (stok azalır).</summary>
    SiparisTuketimi,

    /// <summary>Bozulan, dökülen ya da kullanılamaz hâle gelen malzeme (stok azalır).</summary>
    Fire,

    /// <summary>Sayımda bulunan miktar ile sistemdeki miktar arasındaki fark (artı ya da eksi).</summary>
    SayimFarki,
}
