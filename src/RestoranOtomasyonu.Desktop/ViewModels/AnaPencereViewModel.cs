using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Uygulamanın tek penceresi. İçeriği, o an gösterilen sayfanın ViewModel'idir; ViewModel'e karşılık gelen
/// görünümü <see cref="ViewLocator"/> bulur. Sayfanın üstünde, gerektiğinde pencereyi örten bir kart
/// (<see cref="Kaplama"/>) ve sağ altta kısa bildirimler gösterilir.
/// </summary>
public sealed partial class AnaPencereViewModel(IServiceProvider servisler) : ViewModelBase, IGezgin, IKaplama
{
    public string Baslik => $"{Marka.RestoranAdi} · Restoran Otomasyonu";

    [ObservableProperty]
    public partial ViewModelBase? Icerik { get; private set; }

    /// <summary>Pencereyi örten kart (ör. yönetici onayı); yoksa <c>null</c>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KaplamaVar))]
    public partial ViewModelBase? Kaplama { get; private set; }

    public bool KaplamaVar => Kaplama is not null;

    public Bildirimler Bildirimler { get; } = servisler.GetRequiredService<Bildirimler>();

    public void Git(ViewModelBase sayfa)
    {
        Icerik = sayfa;
    }

    public TSayfa Git<TSayfa>() where TSayfa : ViewModelBase
    {
        var sayfa = servisler.GetRequiredService<TSayfa>();
        Git(sayfa);
        return sayfa;
    }

    void IKaplama.Goster(ViewModelBase kart)
    {
        Kaplama = kart;
    }

    void IKaplama.Kapat()
    {
        Kaplama = null;
    }

    /// <summary>
    /// Pencerede fare ya da klavye kullanıldığında görünüm tarafından çağrılır; oturumun zaman aşımı sayacını
    /// baştan başlatır.
    /// </summary>
    public void KullaniciEtkinligi()
    {
        servisler.GetRequiredService<IOturum>().EtkinlikKaydet();
    }
}
