using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Giriş ekranı. Kullanıcı adı/parola denetimi, hatalı deneme sayımı ve kilit iş katmanındadır;
/// bu sayfa yalnızca bilgileri iletir ve sonuca göre yönlendirir.
/// </summary>
public sealed partial class GirisViewModel(SayfaBaglami baglam) : SayfaViewModel(baglam)
{
    public string RestoranAdi => Marka.RestoranAdi;

    /// <summary>Ekranın üstünde gösterilen bilgi (ör. "oturumunuz zaman aşımıyla kapatıldı").</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BilgiVar))]
    public partial string? Bilgi { get; set; }

    public bool BilgiVar => Bilgi is not null;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GirisYapCommand))]
    public partial string KullaniciAdi { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GirisYapCommand))]
    public partial string Parola { get; set; } = string.Empty;

    private bool DoluMu()
    {
        return !string.IsNullOrWhiteSpace(KullaniciAdi) && Parola.Length > 0;
    }

    [RelayCommand(CanExecute = nameof(DoluMu))]
    private async Task GirisYapAsync()
    {
        Bilgi = null;
        AktifKullanici? kullanici = null;
        var basarili = await YurutAsync<GirisServisi>(async servis => kullanici = await servis.GirisYapAsync(KullaniciAdi, Parola));

        // Parola başarılı ya da başarısız her durumda ekranda bırakılmaz.
        Parola = string.Empty;
        if (basarili && kullanici is not null)
        {
            Baglam.Yonlendirici.OturumAcildi(kullanici);
        }
    }
}
