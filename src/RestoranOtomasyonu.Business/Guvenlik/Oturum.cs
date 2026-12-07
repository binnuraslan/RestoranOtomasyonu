namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// <see cref="IOturum"/>'un uygulaması. Uygulama boyunca tek örnek (singleton) olarak yaşar; iş servisleri
/// her işlem kapsamında (scope) yeniden oluşturulsa da hepsi aynı oturumu görür.
/// </summary>
/// <remarks>
/// Oturumu değiştiren metotlar <c>internal</c>'dır: arayüz oturumu yalnızca <see cref="GirisServisi"/>
/// üzerinden, parola doğrulanarak açabilir.
/// </remarks>
public sealed class Oturum(TimeProvider saat) : IOturum
{
    /// <summary>Ortak kullanılan kasa ve garson bilgisayarlarında başkasının adına işlem yapılmasını önler.</summary>
    public static readonly TimeSpan VarsayilanZamanAsimi = TimeSpan.FromMinutes(10);

    private readonly Lock _kilit = new();
    private AktifKullanici? _kullanici;
    private DateTimeOffset _sonEtkinlik;

    public AktifKullanici? Kullanici
    {
        get
        {
            lock (_kilit)
            {
                return _kullanici;
            }
        }
    }

    public bool AcikMi => Kullanici is not null;

    public TimeSpan ZamanAsimi => VarsayilanZamanAsimi;

    public event EventHandler<OturumKapanmaNedeni>? Kapandi;

    public void EtkinlikKaydet()
    {
        lock (_kilit)
        {
            _sonEtkinlik = saat.GetUtcNow();
        }
    }

    public bool ZamanAsimiDolduMu()
    {
        lock (_kilit)
        {
            return _kullanici is { ZamanAsiminaUgrarMi: true } && saat.GetUtcNow() - _sonEtkinlik >= ZamanAsimi;
        }
    }

    internal void Baslat(AktifKullanici kullanici)
    {
        lock (_kilit)
        {
            _kullanici = kullanici;
            _sonEtkinlik = saat.GetUtcNow();
        }
    }

    /// <summary>Oturumdaki kullanıcı bilgisini yeniler (ör. parola değiştirildikten sonra).</summary>
    internal void Guncelle(AktifKullanici kullanici)
    {
        lock (_kilit)
        {
            if (_kullanici?.PersonelId == kullanici.PersonelId)
            {
                _kullanici = kullanici;
            }
        }
    }

    /// <returns>Kapanan oturumun kullanıcısı; oturum zaten kapalıysa <c>null</c>.</returns>
    internal AktifKullanici? Kapat(OturumKapanmaNedeni neden)
    {
        AktifKullanici? kapanan;
        lock (_kilit)
        {
            kapanan = _kullanici;
            _kullanici = null;
        }

        if (kapanan is not null)
        {
            Kapandi?.Invoke(this, neden);
        }

        return kapanan;
    }
}
