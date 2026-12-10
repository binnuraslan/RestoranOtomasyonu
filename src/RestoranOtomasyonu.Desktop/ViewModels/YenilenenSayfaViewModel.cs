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
/// <para>
/// Yenilemeler ve <see cref="SiradaAsync{T}"/> ile yapılan işlemler tek sırada yürür: art arda hızlı dokunuşlar
/// kaybolmaz, bir işlem sürerken gelen yenileme de ekrana eski veriyi yazamaz.
/// </para>
/// </remarks>
public abstract partial class YenilenenSayfaViewModel(SayfaBaglami baglam) : SayfaViewModel(baglam), ISayfaYasamDongusu
{
    public static readonly TimeSpan YenilemeAraligi = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _sira = new(1, 1);
    private DispatcherTimer? _zamanlayici;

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
        // Önceki yenileme ya da kullanıcının bir işlemi sürüyorsa bu tur atlanır.
        if (!await _sira.WaitAsync(0))
        {
            return;
        }

        try
        {
            YenilemeHatasi = await VerileriGetirAsync();
        }
        finally
        {
            _sira.Release();
        }
    }

    /// <summary>Kullanıcının başlattığı bir işlemi sıraya alır; öncekiler bitince çalıştırır.</summary>
    protected async Task<T> SiradaAsync<T>(Func<Task<T>> islem)
    {
        await _sira.WaitAsync();
        try
        {
            return await islem();
        }
        finally
        {
            _sira.Release();
        }
    }
}
