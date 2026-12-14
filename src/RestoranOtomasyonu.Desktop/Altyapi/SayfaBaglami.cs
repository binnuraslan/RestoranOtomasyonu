using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.AI.Hizmetler;
using RestoranOtomasyonu.Business.Guvenlik;

namespace RestoranOtomasyonu.Desktop.Altyapi;

/// <summary>
/// Her sayfanın ihtiyaç duyduğu ortak arayüz servisleri. Sayfaların kurucuları bunları tek tek
/// almak yerine bu nesneyi alır; böylece yeni bir ortak servis eklemek tüm sayfaları değiştirmez.
/// </summary>
public sealed class SayfaBaglami(
    IServiceScopeFactory kapsamlar,
    IOturum oturum,
    Bildirimler bildirimler,
    IKaplama kaplama,
    OturumYonlendirici yonlendirici,
    TimeProvider saat,
    YapayZekaSecimi yapayZeka,
    ILoggerFactory gunlukler)
{
    public IServiceScopeFactory Kapsamlar { get; } = kapsamlar;

    public IOturum Oturum { get; } = oturum;

    public Bildirimler Bildirimler { get; } = bildirimler;

    public IKaplama Kaplama { get; } = kaplama;

    public OturumYonlendirici Yonlendirici { get; } = yonlendirici;

    public TimeProvider Saat { get; } = saat;

    /// <summary>Uygulamadaki yapay zeka sağlayıcıları ve seçili olanı.</summary>
    public YapayZekaSecimi YapayZeka { get; } = yapayZeka;

    public ILoggerFactory Gunlukler { get; } = gunlukler;
}
