using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.ViewModels;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Oturumun yaşam döngüsüne göre ana pencerede hangi sayfanın görüneceğine karar verir:
/// giriş → (gerekirse) parola belirleme → ana kabuk; oturum kapanınca (çıkış, zaman aşımı, hesabın
/// pasifleştirilmesi) yeniden giriş. Zaman aşımını da düzenli aralıklarla o denetler.
/// </summary>
public sealed class OturumYonlendirici
{
    /// <summary>Zaman aşımının ne sıklıkla denetlendiği; oturum en geç bu kadar gecikmeyle kapanır.</summary>
    public static readonly TimeSpan DenetimAraligi = TimeSpan.FromSeconds(15);

    private readonly IOturum _oturum;
    private readonly IServiceProvider _servisler;
    private readonly IGezgin _gezgin;
    private readonly IKaplama _kaplama;
    private readonly ILogger<OturumYonlendirici> _gunluk;
    private DispatcherTimer? _zamanlayici;

    public OturumYonlendirici(
        IOturum oturum,
        IServiceProvider servisler,
        IGezgin gezgin,
        IKaplama kaplama,
        ILogger<OturumYonlendirici> gunluk)
    {
        _oturum = oturum;
        _servisler = servisler;
        _gezgin = gezgin;
        _kaplama = kaplama;
        _gunluk = gunluk;

        // Olay, oturumu kapatan işlemin çalıştığı iş parçacığında tetiklenir; sayfa değişikliği arayüz
        // iş parçacığında yapılmalıdır.
        _oturum.Kapandi += (_, neden) => Dispatcher.UIThread.Post(() => GiriseDon(KapanmaMesaji(neden)));
    }

    /// <summary>Kurulum tamamlandıktan sonra giriş ekranını açar ve zaman aşımı denetimini başlatır.</summary>
    public void Baslat()
    {
        if (_zamanlayici is null)
        {
            _zamanlayici = new DispatcherTimer(DenetimAraligi, DispatcherPriority.Background, async (_, _) => await ZamanAsiminiDenetleAsync());
            _zamanlayici.Start();
        }

        GiriseDon(null);
    }

    /// <summary>Giriş ekranını açar; <paramref name="bilgi"/> varsa (ör. "oturum kapandı") ekranın üstünde gösterir.</summary>
    public void GiriseDon(string? bilgi)
    {
        _kaplama.Kapat();
        var giris = _servisler.GetRequiredService<GirisViewModel>();
        giris.Bilgi = bilgi;
        _gezgin.Git(giris);
    }

    /// <summary>
    /// Oturum kapandıktan sonra bir işlem denendiğinde çağrılır. Kullanıcı zaten giriş ekranındaysa (ör. çıkış
    /// anında arkada süren bir yenileme başarısız olduysa) ekrana dokunulmaz; yazmakta olduğu bilgiler silinmez.
    /// </summary>
    public void OturumGerekli(string mesaj)
    {
        if (_gezgin.Icerik is not GirisViewModel)
        {
            GiriseDon(mesaj);
        }
    }

    /// <summary>Giriş başarılı olduktan sonra çağrılır.</summary>
    public void OturumAcildi(AktifKullanici kullanici)
    {
        if (kullanici.ParolaDegistirilmeli)
        {
            ParolaBelirlemeyeGit();
            return;
        }

        _gezgin.Git(ActivatorUtilities.CreateInstance<KabukViewModel>(_servisler, kullanici));
    }

    /// <summary>
    /// Yönetici tarafından belirlenmiş geçici parolayla giren personelin kendi parolasını belirlediği ekran.
    /// Parola belirlenmeden başka bir ekrana geçilemez.
    /// </summary>
    public void ParolaBelirlemeyeGit()
    {
        _kaplama.Kapat();
        var sayfa = ActivatorUtilities.CreateInstance<ParolaDegistirViewModel>(_servisler);
        sayfa.ZorunluOlarakAc(OturumAcildi);
        _gezgin.Git(sayfa);
    }

    private async Task ZamanAsiminiDenetleAsync()
    {
        if (!_oturum.AcikMi)
        {
            return;
        }

        try
        {
            await using var kapsam = _servisler.CreateAsyncScope();
            await kapsam.ServiceProvider.GetRequiredService<GirisServisi>().ZamanAsiminiDenetleAsync();
        }
        catch (Exception hata)
        {
            // Günlüğe yazılamasa bile (ör. veritabanı bağlantısı koptu) oturum bellekte kapanmış olur;
            // kullanıcı giriş ekranına döner. Yalnızca kayıt eksik kalır.
            _gunluk.LogWarning(hata, "Oturum zaman aşımı denetimi tamamlanamadı");
        }
    }

    private string? KapanmaMesaji(OturumKapanmaNedeni neden)
    {
        return neden switch
        {
            OturumKapanmaNedeni.ZamanAsimi =>
                $"{(int)_oturum.ZamanAsimi.TotalMinutes} dakika işlem yapılmadığı için oturumunuz kapatıldı.",
            OturumKapanmaNedeni.HesapKapatildi => "Hesabınız kapatıldığı için oturumunuz sonlandırıldı.",
            _ => null,
        };
    }
}
