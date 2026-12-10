using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Başka bilgisayarlarda yapılan değişiklikleri de gösteren sayfaların temeli: ekranda olduğu sürece
/// <see cref="YenilemeAraligi"/>'nda bir kendiliğinden yenilenir, ekrandan kalkınca durur.
/// </summary>
/// <remarks>
/// Yenileme sessizdir: kullanıcının okuduğu hata kartını silmez, başarısız olursa yalnızca "Yenile" düğmesinin
/// yanında kısa bir uyarı gösterir. Oturumun zaman aşımı sayacını da etkilemez.
/// </remarks>
public abstract partial class YenilenenSayfaViewModel(SayfaBaglami baglam) : SayfaViewModel(baglam), ISayfaYasamDongusu
{
    public static readonly TimeSpan YenilemeAraligi = TimeSpan.FromSeconds(5);

    private DispatcherTimer? _zamanlayici;
    private bool _yenileniyor;

    /// <summary>Son yenileme başarısız olduysa nedeni; ekrandaki bilgiler güncel olmayabilir.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(YenilemeHatasiVar))]
    public partial string? YenilemeHatasi { get; private set; }

    public bool YenilemeHatasiVar => YenilemeHatasi is not null;

    /// <summary>Sayfa şu an ekranda mı?</summary>
    protected bool Gorunur => _zamanlayici is not null;

    public void Gosterildi()
    {
        if (_zamanlayici is null)
        {
            _zamanlayici = new DispatcherTimer(YenilemeAraligi, DispatcherPriority.Background, async (_, _) => await YenileAsync());
            _zamanlayici.Start();
        }

        YenileCommand.Execute(null);
    }

    public void Gizlendi()
    {
        _zamanlayici?.Stop();
        _zamanlayici = null;
    }

    /// <summary>Sayfanın verilerini getirip gösterir. <see cref="SayfaViewModel.DeneAsync{TServis}"/> kullanmalıdır.</summary>
    /// <returns>Yenileme başarısızsa hata mesajı.</returns>
    protected abstract Task<string?> VerileriGetirAsync();

    [RelayCommand]
    private async Task YenileAsync()
    {
        // Önceki yenileme sürüyorsa (ör. veritabanı yavaşsa) üst üste binmesin.
        if (_yenileniyor)
        {
            return;
        }

        _yenileniyor = true;
        try
        {
            YenilemeHatasi = await VerileriGetirAsync();
        }
        finally
        {
            _yenileniyor = false;
        }
    }
}
