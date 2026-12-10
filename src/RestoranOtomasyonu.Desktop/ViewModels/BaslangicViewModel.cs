using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.Baslangic;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Açılış sayfası: veritabanını hazırlar, sorun varsa çözüm yolunu gösterir; sorun yoksa
/// ilk kuruluma ya da (kurulum yapılmışsa) giriş ekranına geçer.
/// </summary>
public sealed partial class BaslangicViewModel(
    VeritabaniHazirlayici hazirlayici,
    IGezgin gezgin,
    OturumYonlendirici yonlendirici) : ViewModelBase
{
    public string RestoranAdi => Marka.RestoranAdi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HataVar))]
    public partial BaslangicHatasi? Hata { get; private set; }

    public bool HataVar => Hata is not null;

    [RelayCommand]
    private async Task BaslatAsync()
    {
        Hata = null;

        // Migration ve ilk sorgu arayüz iş parçacığını bekletmesin.
        var sonuc = await Task.Run(() => hazirlayici.HazirlaAsync());
        if (sonuc.Hata is not null)
        {
            Hata = sonuc.Hata;
            return;
        }

        if (sonuc.KurulumGerekli)
        {
            gezgin.Git<IlkKurulumViewModel>();
        }
        else
        {
            yonlendirici.Baslat();
        }
    }
}
