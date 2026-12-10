using CommunityToolkit.Mvvm.Input;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Soru kartında kullanıcının verdiği yanıt.</summary>
public enum SoruYaniti
{
    /// <summary>Önerilen (bordo) düğme.</summary>
    Birincil,

    /// <summary>İkinci seçenek.</summary>
    Ikincil,
}

/// <summary><see cref="SoruYaniti"/>'nın kart yanıtı olarak taşınması için sarmalayıcı.</summary>
public sealed record SoruSonucu(SoruYaniti Yanit);

/// <summary>Kullanıcıya iki seçenekli bir soru soran kart; "Vazgeç" ile yanıtsız kapatılabilir.</summary>
public sealed partial class SoruKartiViewModel(
    string baslik,
    string aciklama,
    string birincilMetin,
    string? ikincilMetin = null) : KartViewModel<SoruSonucu>
{
    public string Baslik { get; } = baslik;

    public string Aciklama { get; } = aciklama;

    public string BirincilMetin { get; } = birincilMetin;

    public string? IkincilMetin { get; } = ikincilMetin;

    public bool IkincilVar => IkincilMetin is not null;

    [RelayCommand]
    private void Yanitla(SoruYaniti yanit)
    {
        Tamamla(new SoruSonucu(yanit));
    }
}
