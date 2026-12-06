using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Uygulamanın tek penceresi. İçeriği, o an gösterilen sayfanın ViewModel'idir;
/// ViewModel'e karşılık gelen görünümü <see cref="ViewLocator"/> bulur.
/// </summary>
public sealed partial class AnaPencereViewModel(IServiceProvider servisler) : ViewModelBase, IGezgin
{
    public string Baslik => $"{Marka.RestoranAdi} · Restoran Otomasyonu";

    [ObservableProperty]
    public partial ViewModelBase? Icerik { get; private set; }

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
}
