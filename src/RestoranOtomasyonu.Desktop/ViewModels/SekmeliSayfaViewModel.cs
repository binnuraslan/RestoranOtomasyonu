using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Sekmeli sayfanın bir sekmesi.</summary>
public sealed partial class Sekme(string baslik, ViewModelBase sayfa) : ObservableObject
{
    public string Baslik { get; } = baslik;

    public ViewModelBase Sayfa { get; } = sayfa;

    [ObservableProperty]
    public partial bool SeciliMi { get; set; }
}

/// <summary>
/// Birkaç alt sayfayı sekmelerle gösteren sayfa (ör. salon düzeni: masalar ve bölgeler). Sekme değiştirilirken
/// açık sayfanın kaydedilmemiş değişikliği varsa sorulur.
/// </summary>
public abstract partial class SekmeliSayfaViewModel : ViewModelBase, ISayfaYasamDongusu, IAyrilmaDenetimi
{
    private bool _gorunur;

    protected SekmeliSayfaViewModel(string baslik, params Sekme[] sekmeler)
    {
        Baslik = baslik;
        Sekmeler = sekmeler;
        SeciliSekme = sekmeler[0];
        SeciliSekme.SeciliMi = true;
    }

    public string Baslik { get; }

    public IReadOnlyList<Sekme> Sekmeler { get; }

    [ObservableProperty]
    public partial Sekme SeciliSekme { get; private set; }

    public void Gosterildi()
    {
        _gorunur = true;
        (SeciliSekme.Sayfa as ISayfaYasamDongusu)?.Gosterildi();
    }

    public void Gizlendi()
    {
        _gorunur = false;
        (SeciliSekme.Sayfa as ISayfaYasamDongusu)?.Gizlendi();
    }

    public Task<bool> AyrilabilirMiAsync()
    {
        return SeciliSekme.Sayfa is IAyrilmaDenetimi sayfa ? sayfa.AyrilabilirMiAsync() : Task.FromResult(true);
    }

    [RelayCommand]
    private async Task SekmeSecAsync(Sekme sekme)
    {
        if (sekme == SeciliSekme || !await AyrilabilirMiAsync())
        {
            return;
        }

        if (_gorunur)
        {
            (SeciliSekme.Sayfa as ISayfaYasamDongusu)?.Gizlendi();
        }

        SeciliSekme.SeciliMi = false;
        SeciliSekme = sekme;
        sekme.SeciliMi = true;
        if (_gorunur)
        {
            (sekme.Sayfa as ISayfaYasamDongusu)?.Gosterildi();
        }
    }
}
