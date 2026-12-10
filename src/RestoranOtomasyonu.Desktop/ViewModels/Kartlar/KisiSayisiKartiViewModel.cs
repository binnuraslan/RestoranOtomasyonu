using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

public sealed record KisiSayisiSonucu(int KisiSayisi);

/// <summary>Masa açarken ya da sonradan düzeltirken kişi sayısını soran kart; dokunmatikte tek dokunuşla seçilir.</summary>
/// <param name="bilgi">Kartın üstünde gösterilen ek bilgi (ör. masanın rezervasyonu); yoksa <c>null</c>.</param>
public sealed partial class KisiSayisiKartiViewModel(
    string baslik,
    string onayMetni,
    int kapasite,
    int kisiSayisi,
    string? bilgi = null) : KartViewModel<KisiSayisiSonucu>
{
    public string Baslik { get; } = baslik;

    public string OnayMetni { get; } = onayMetni;

    public string? Bilgi { get; } = bilgi;

    public bool BilgiVar => Bilgi is not null;

    /// <summary>Hızlı seçim düğmeleri; daha kalabalık gruplar için + düğmesi kullanılır.</summary>
    public IReadOnlyList<int> HizliSecimler { get; } = Enumerable.Range(1, 8).ToList();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KapasiteAsildiMi))]
    public partial int KisiSayisi { get; private set; } = Math.Clamp(kisiSayisi, 1, Siparis.EnFazlaKisi);

    /// <summary>Uyarıdır, engel değildir: masaya sandalye eklenebilir.</summary>
    public bool KapasiteAsildiMi => KisiSayisi > kapasite;

    public string KapasiteMetni { get; } = $"Bu masa {kapasite} kişilik; ek sandalye gerekebilir.";

    [RelayCommand]
    private void Sec(int kisi)
    {
        KisiSayisi = kisi;
    }

    [RelayCommand]
    private void Artir()
    {
        KisiSayisi = Math.Min(KisiSayisi + 1, Siparis.EnFazlaKisi);
    }

    [RelayCommand]
    private void Azalt()
    {
        KisiSayisi = Math.Max(KisiSayisi - 1, 1);
    }

    [RelayCommand]
    private void Onayla()
    {
        Tamamla(new KisiSayisiSonucu(KisiSayisi));
    }
}
