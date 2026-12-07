namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// Uygulamada o an oturum açmış personeli tutar. Arayüz bu arayüz üzerinden yalnızca okur ve
/// kullanıcı etkinliğini bildirir; oturumu açmak ve kapatmak <see cref="GirisServisi"/>'nin işidir.
/// </summary>
public interface IOturum
{
    /// <summary>Oturum açmış personel; oturum yoksa <c>null</c>.</summary>
    AktifKullanici? Kullanici { get; }

    bool AcikMi { get; }

    /// <summary>Bu kadar süre işlem yapılmazsa oturum kendiliğinden kapanır.</summary>
    TimeSpan ZamanAsimi { get; }

    /// <summary>Oturum kapandığında (çıkış, zaman aşımı ya da hesabın kapatılması) tetiklenir.</summary>
    event EventHandler<OturumKapanmaNedeni>? Kapandi;

    /// <summary>Kullanıcının etkin olduğunu bildirir (fare, klavye); zaman aşımı sayacı baştan başlar.</summary>
    void EtkinlikKaydet();

    /// <summary>
    /// Son etkinlikten bu yana <see cref="ZamanAsimi"/> kadar süre geçti mi? Zaman aşımına uğramayan
    /// personelde (aşçı) her zaman <c>false</c>.
    /// </summary>
    bool ZamanAsimiDolduMu();
}
