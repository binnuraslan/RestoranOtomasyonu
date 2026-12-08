using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.Altyapi;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>
/// Personelin kendi parolasını değiştirdiği sayfa. İki şekilde açılır:
/// <list type="bullet">
/// <item><b>Zorunlu:</b> Yöneticinin verdiği geçici parolayla ilk girişte, ana kabuktan önce tam ekran açılır;
/// parola belirlenmeden başka ekrana geçilemez (yalnızca çıkış yapılabilir).</item>
/// <item><b>İsteğe bağlı:</b> Üst şeritteki "Parolamı değiştir" ile kabuğun içinde açılır; vazgeçilebilir.</item>
/// </list>
/// </summary>
public sealed partial class ParolaDegistirViewModel(SayfaBaglami baglam) : SayfaViewModel(baglam)
{
    private Action<AktifKullanici>? _tamamlandi;
    private Action? _vazgec;

    public bool Zorunlu { get; private set; }

    public string Baslik => Zorunlu ? "Kendi parolanızı belirleyin" : "Parolamı değiştir";

    public string Aciklama => Zorunlu
        ? $"Merhaba {Kullanici?.AdSoyad}. Hesabınıza yönetici tarafından geçici bir parola verildi. " +
          "Devam etmeden önce yalnızca sizin bildiğiniz yeni bir parola belirleyin."
        : "Yeni parolanız bir sonraki girişinizden itibaren geçerli olur.";

    public string MevcutParolaEtiketi => Zorunlu ? "Size verilen geçici parola" : "Mevcut parola";

    public string KuralMetni => $"En az {ParolaKurali.EnKisaUzunluk} karakter; en az bir harf ve bir rakam.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(KaydetCommand))]
    public partial string MevcutParola { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(KaydetCommand))]
    public partial string YeniParola { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(KaydetCommand))]
    public partial string YeniParolaTekrar { get; set; } = string.Empty;

    /// <summary>Giriş sonrası zorunlu parola belirleme olarak açar.</summary>
    public void ZorunluOlarakAc(Action<AktifKullanici> tamamlandi)
    {
        Zorunlu = true;
        _tamamlandi = tamamlandi;
    }

    /// <summary>Kabuğun içinde, vazgeçilebilir olarak açar.</summary>
    public void IstegeBagliAc(Action vazgec)
    {
        Zorunlu = false;
        _vazgec = vazgec;
        _tamamlandi = _ => vazgec();
    }

    private bool DoluMu()
    {
        return MevcutParola.Length > 0 && YeniParola.Length > 0 && YeniParolaTekrar.Length > 0;
    }

    [RelayCommand(CanExecute = nameof(DoluMu))]
    private async Task KaydetAsync()
    {
        AktifKullanici? guncel = null;
        var basarili = await YurutAsync<GirisServisi>(
            async servis => guncel = await servis.ParolamiDegistirAsync(MevcutParola, YeniParola, YeniParolaTekrar),
            "Parolanız değiştirildi.");

        MevcutParola = string.Empty;
        YeniParola = string.Empty;
        YeniParolaTekrar = string.Empty;
        if (basarili && guncel is not null)
        {
            _tamamlandi?.Invoke(guncel);
        }
    }

    [RelayCommand]
    private void Vazgec()
    {
        _vazgec?.Invoke();
    }

    /// <summary>Zorunlu modda parolayı belirlemek istemeyen personel çıkış yapabilir.</summary>
    [RelayCommand]
    private Task CikisYapAsync()
    {
        return YurutAsync<GirisServisi>(servis => servis.CikisYapAsync());
    }
}
