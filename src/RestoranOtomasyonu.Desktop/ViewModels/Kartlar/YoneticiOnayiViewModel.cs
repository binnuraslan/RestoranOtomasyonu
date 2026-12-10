using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Yönetici onayı verildi ve işlem yapıldı.</summary>
public sealed record OnayVerildi;

/// <summary>
/// Yetkisi olmayan personelin (ör. garson) iptal ya da indirim gibi bir işlemi, oturumu kapatmadan,
/// yanına gelen yöneticinin kullanıcı adı ve parolasıyla onaylattığı kart. Pencerenin üstünde açılır.
/// </summary>
/// <remarks>
/// Diğer kartlardan farklı olarak işlemi kartın kendisi yürütür: hatalı parolada kart açık kalır ve yönetici
/// yeniden deneyebilir. Parola yalnızca işlemi yürütürken iş katmanına iletilir, saklanmaz.
/// Hatalı onay denemeleri girişteki gibi sayılır ve art arda hatalarda onaylayan hesap kilitlenir.
/// </remarks>
public sealed partial class YoneticiOnayiViewModel(
    string islemAdi,
    Yetki gerekenYetki,
    Func<YoneticiOnayi, Task> islem,
    Func<Exception, string?> hatayiEleAl) : KartViewModel<OnayVerildi>
{
    public string IslemAdi { get; } = islemAdi;

    public string Aciklama { get; } =
        $"Bu işlem \"{gerekenYetki.GorunenAd()}\" yetkisi gerektiriyor. Yetkili bir yönetici kendi bilgileriyle onaylayabilir; " +
        "oturumunuz açık kalır, işlem günlüğe ikinizin adıyla yazılır.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OnaylaCommand))]
    public partial string KullaniciAdi { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OnaylaCommand))]
    public partial string Parola { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HataVar))]
    public partial string? HataMesaji { get; private set; }

    public bool HataVar => HataMesaji is not null;

    private bool DoluMu()
    {
        return !string.IsNullOrWhiteSpace(KullaniciAdi) && Parola.Length > 0;
    }

    [RelayCommand(CanExecute = nameof(DoluMu))]
    private async Task OnaylaAsync()
    {
        HataMesaji = null;
        try
        {
            await islem(new YoneticiOnayi(KullaniciAdi, Parola));
        }
        catch (Exception hata)
        {
            Parola = string.Empty;
            HataMesaji = hatayiEleAl(hata);
            if (HataMesaji is null)
            {
                // Oturum kapandı ya da parola belirlenmeli: yönlendirme yapıldı, kart kapanır.
                Iptal();
            }

            return;
        }

        Parola = string.Empty;
        Tamamla(new OnayVerildi());
    }
}
