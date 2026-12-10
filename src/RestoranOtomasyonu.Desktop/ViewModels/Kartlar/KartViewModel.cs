using CommunityToolkit.Mvvm.Input;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Pencerenin üstünde açılan, dışarıdan kapatılabilen kart.</summary>
public interface IKart
{
    /// <summary>Kartı yanıtsız kapatır; kartı açan sayfa "vazgeçildi" yanıtı alır.</summary>
    void Iptal();
}

/// <summary>
/// Kullanıcıdan bir bilgi ya da onay isteyen kartların ortak temeli. Kart yalnızca yanıtı toplar; işlemi,
/// kartı açan sayfa yapar ve hata olursa kendi kırmızı kartında gösterir.
/// </summary>
/// <typeparam name="TSonuc">Kartın yanıtı; vazgeçilirse <c>null</c> döner.</typeparam>
public abstract partial class KartViewModel<TSonuc> : ViewModelBase, IKart
    where TSonuc : class
{
    private readonly TaskCompletionSource<TSonuc?> _sonuc = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<TSonuc?> Sonuc => _sonuc.Task;

    public void Iptal()
    {
        _sonuc.TrySetResult(null);
    }

    protected void Tamamla(TSonuc sonuc)
    {
        _sonuc.TrySetResult(sonuc);
    }

    [RelayCommand]
    private void Vazgec()
    {
        Iptal();
    }
}
