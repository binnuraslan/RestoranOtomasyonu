using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.Business.Kurulum;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Veritabanında hiç personel yokken açılır ve iki seçenek sunar: örnek veriyle hazır bir restoran
/// ya da yalnızca bir yönetici hesabıyla boş başlangıç.
/// </summary>
public sealed partial class IlkKurulumViewModel(
    IServiceScopeFactory kapsamlar,
    IGezgin gezgin,
    OturumYonlendirici yonlendirici,
    ILogger<IlkKurulumViewModel> gunluk) : ViewModelBase
{
    public enum Adim
    {
        Secim,
        YoneticiFormu,
        OrnekVeriYukleniyor,
    }

    public string RestoranAdi => Marka.RestoranAdi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SecimAdimi), nameof(FormAdimi), nameof(YuklemeAdimi))]
    public partial Adim GecerliAdim { get; private set; } = Adim.Secim;

    public bool SecimAdimi => GecerliAdim == Adim.Secim;

    public bool FormAdimi => GecerliAdim == Adim.YoneticiFormu;

    public bool YuklemeAdimi => GecerliAdim == Adim.OrnekVeriYukleniyor;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HataVar))]
    public partial string? HataMesaji { get; private set; }

    public bool HataVar => HataMesaji is not null;

    // ----------------------------------------------------------- Örnek veri

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(YuzdeMetni))]
    public partial int Yuzde { get; private set; }

    /// <summary>Türkçede yüzde işareti sayıdan önce yazılır: "%45".</summary>
    public string YuzdeMetni => $"%{Yuzde}";

    [ObservableProperty]
    public partial string AsamaMetni { get; private set; } = string.Empty;

    [RelayCommand]
    private async Task OrnekVeriyleBaslaAsync()
    {
        HataMesaji = null;
        Yuzde = 0;
        AsamaMetni = "Hazırlanıyor";
        GecerliAdim = Adim.OrnekVeriYukleniyor;

        // Progress<T> arayüz iş parçacığında oluşturulduğu için bildirimleri oraya taşır.
        var ilerleme = new Progress<OrnekVeriIlerlemesi>(i =>
        {
            Yuzde = i.Yuzde;
            AsamaMetni = i.Asama;
        });

        try
        {
            // Simülasyon işlemci yoğun olduğundan arka planda çalışır; arayüz donmaz.
            await Task.Run(async () =>
            {
                await using var kapsam = kapsamlar.CreateAsyncScope();
                await kapsam.ServiceProvider.GetRequiredService<IlkKurulumServisi>().OrnekVeriyleKurAsync(ilerleme);
            });
            gezgin.Git(BilgiViewModel.OrnekVeriYuklendi(yonlendirici.Baslat));
        }
        catch (Exception hata)
        {
            gunluk.LogError(hata, "Örnek veri yüklenemedi");
            HataMesaji = hata is IsKuraliIstisnasi
                ? hata.Message
                : $"Örnek veri yüklenemedi; veritabanında değişiklik yapılmadı. ({hata.Message})";
            GecerliAdim = Adim.Secim;
        }
    }

    // ----------------------------------------------------------- Boş başlangıç

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YoneticiyiOlusturCommand))]
    public partial string Ad { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YoneticiyiOlusturCommand))]
    public partial string Soyad { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YoneticiyiOlusturCommand))]
    public partial string KullaniciAdi { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YoneticiyiOlusturCommand))]
    public partial string Parola { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YoneticiyiOlusturCommand))]
    public partial string ParolaTekrar { get; set; } = string.Empty;

    [RelayCommand]
    private void YoneticiFormunuAc()
    {
        HataMesaji = null;
        GecerliAdim = Adim.YoneticiFormu;
    }

    [RelayCommand]
    private void SecimeDon()
    {
        HataMesaji = null;
        GecerliAdim = Adim.Secim;
    }

    private bool FormDoluMu()
    {
        return !string.IsNullOrWhiteSpace(Ad)
            && !string.IsNullOrWhiteSpace(Soyad)
            && !string.IsNullOrWhiteSpace(KullaniciAdi)
            && Parola.Length > 0
            && ParolaTekrar.Length > 0;
    }

    /// <remarks>
    /// Kuralların hepsi (kullanıcı adı biçimi, parola gücü, parolaların eşleşmesi) iş katmanında denetlenir;
    /// arayüz yalnızca gelen hata mesajını gösterir. Böylece kurallar tek yerde kalır.
    /// </remarks>
    [RelayCommand(CanExecute = nameof(FormDoluMu))]
    private async Task YoneticiyiOlusturAsync()
    {
        HataMesaji = null;
        try
        {
            await using var kapsam = kapsamlar.CreateAsyncScope();
            var yonetici = await kapsam.ServiceProvider.GetRequiredService<IlkKurulumServisi>()
                .BosKurulumYapAsync(Ad, Soyad, KullaniciAdi, Parola, ParolaTekrar);
            gezgin.Git(BilgiViewModel.YoneticiOlusturuldu(yonetici.KullaniciAdi, yonlendirici.Baslat));
        }
        catch (IsKuraliIstisnasi hata)
        {
            HataMesaji = hata.Message;
        }
        catch (Exception hata)
        {
            gunluk.LogError(hata, "Yönetici hesabı oluşturulamadı");
            HataMesaji = $"Hesap oluşturulamadı: {hata.Message}";
        }
    }
}
