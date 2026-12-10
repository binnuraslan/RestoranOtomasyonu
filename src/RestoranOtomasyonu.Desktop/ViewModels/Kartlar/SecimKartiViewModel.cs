using CommunityToolkit.Mvvm.Input;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Seçim kartındaki bir seçenek (ör. boş bir masa ya da bir garson).</summary>
public sealed record Secenek(int Id, string Baslik, string? Aciklama = null);

/// <summary>Bir listeden tek dokunuşla seçim yaptıran kart.</summary>
public sealed partial class SecimKartiViewModel(
    string baslik,
    string aciklama,
    IReadOnlyList<Secenek> secenekler,
    string bosMetni) : KartViewModel<Secenek>
{
    public string Baslik { get; } = baslik;

    public string Aciklama { get; } = aciklama;

    public IReadOnlyList<Secenek> Secenekler { get; } = secenekler;

    public bool BosMu => Secenekler.Count == 0;

    /// <summary>Seçenek yoksa gösterilen açıklama.</summary>
    public string BosMetni { get; } = bosMetni;

    [RelayCommand]
    private void Sec(Secenek secenek)
    {
        Tamamla(secenek);
    }
}
