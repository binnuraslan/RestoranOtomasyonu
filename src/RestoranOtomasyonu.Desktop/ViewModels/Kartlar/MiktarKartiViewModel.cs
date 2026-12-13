using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

public sealed record MiktarSonucu(decimal Miktar, string? Aciklama);

/// <summary>Stok girişi ve fire gibi bir miktar ile açıklama isteyen kart.</summary>
/// <param name="birim">Miktarın birimi (ör. "g", "ml", "adet").</param>
/// <param name="aciklamaZorunlu">Fire nedeni zorunludur; girişte açıklama isteğe bağlıdır.</param>
public sealed partial class MiktarKartiViewModel(
    string baslik,
    string aciklama,
    string birim,
    string aciklamaEtiketi,
    bool aciklamaZorunlu,
    IReadOnlyList<string> hazirAciklamalar,
    string onayMetni) : KartViewModel<MiktarSonucu>
{
    public string Baslik { get; } = baslik;

    public string Aciklama { get; } = aciklama;

    public string MiktarEtiketi { get; } = $"Miktar ({birim})";

    public string AciklamaEtiketi { get; } = aciklamaEtiketi;

    public IReadOnlyList<string> HazirAciklamalar { get; } = hazirAciklamalar;

    public bool HazirVar => HazirAciklamalar.Count > 0;

    public string OnayMetni { get; } = onayMetni;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OnaylaCommand))]
    public partial string MiktarMetni { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OnaylaCommand))]
    public partial string AciklamaMetni { get; set; } = string.Empty;

    [RelayCommand]
    private void HazirSec(string metin) => AciklamaMetni = metin;

    /// <summary>Miktar da tutar gibi en fazla iki ondalıklı, eksi olmayan bir sayıdır; aynı okuma kuralları kullanılır.</summary>
    private bool Oku(out decimal miktar)
    {
        var okundu = Para.TryParse(MiktarMetni, out var deger);
        miktar = deger.Tutar;
        return okundu && miktar > 0;
    }

    private bool Onaylanabilir() => Oku(out _) && (!aciklamaZorunlu || !string.IsNullOrWhiteSpace(AciklamaMetni));

    [RelayCommand(CanExecute = nameof(Onaylanabilir))]
    private void Onayla()
    {
        if (Oku(out var miktar))
        {
            Tamamla(new MiktarSonucu(miktar, string.IsNullOrWhiteSpace(AciklamaMetni) ? null : AciklamaMetni.Trim()));
        }
    }
}
