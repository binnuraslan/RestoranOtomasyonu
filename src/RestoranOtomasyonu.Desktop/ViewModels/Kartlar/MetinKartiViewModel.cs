using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

public sealed record MetinSonucu(string Metin);

/// <summary>Metin kartındaki dokunmalı hazır seçenek (ör. "acısız").</summary>
public sealed partial class HazirMetin(string metin) : ObservableObject
{
    public string Metin { get; } = metin;

    [ObservableProperty]
    public partial bool SeciliMi { get; set; }
}

/// <summary>
/// Kullanıcıdan kısa bir metin isteyen kart: kalem notu, sipariş notu, iptal nedeni. Hazır seçeneklere
/// dokunarak klavyesiz doldurulabilir; serbest yazı da yazılabilir.
/// </summary>
/// <param name="cokluSecim">
/// Hazır seçenekler birlikte seçilebilir mi (notlar: "acısız, soğansız") yoksa tek mi seçilir (iptal nedeni)?
/// </param>
/// <param name="zorunlu">Metin boş bırakılabilir mi? Boş not, notu siler; iptal nedeni ise zorunludur.</param>
public sealed partial class MetinKartiViewModel : KartViewModel<MetinSonucu>
{
    private static readonly StringComparer Karsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: true);

    private readonly bool _cokluSecim;
    private readonly bool _zorunlu;

    public MetinKartiViewModel(
        string baslik,
        string aciklama,
        string onayMetni,
        int enFazlaUzunluk,
        IReadOnlyList<string> hazirMetinler,
        bool cokluSecim,
        bool zorunlu,
        string? metin = null)
    {
        Baslik = baslik;
        Aciklama = aciklama;
        OnayMetni = onayMetni;
        EnFazlaUzunluk = enFazlaUzunluk;
        _cokluSecim = cokluSecim;
        _zorunlu = zorunlu;
        HazirMetinler = hazirMetinler.Select(h => new HazirMetin(h)).ToList();
        Metin = metin ?? string.Empty;
    }

    public string Baslik { get; }

    public string Aciklama { get; }

    public string OnayMetni { get; }

    public int EnFazlaUzunluk { get; }

    public IReadOnlyList<HazirMetin> HazirMetinler { get; }

    public bool HazirMetinlerVar => HazirMetinler.Count > 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OnaylaCommand))]
    public partial string Metin { get; set; }

    /// <summary>Seçili düğmeler her zaman kutudaki metinle aynıdır; kutuya elle yazılınca da güncellenir.</summary>
    partial void OnMetinChanged(string value)
    {
        var parcalar = Parcala(value);
        foreach (var hazir in HazirMetinler)
        {
            hazir.SeciliMi = parcalar.Contains(hazir.Metin, Karsilastirici);
        }
    }

    [RelayCommand]
    private void HazirSec(HazirMetin hazir)
    {
        if (!_cokluSecim)
        {
            Metin = hazir.SeciliMi ? string.Empty : hazir.Metin;
            return;
        }

        var parcalar = Parcala(Metin);
        var yeni = hazir.SeciliMi
            ? parcalar.Where(p => !Karsilastirici.Equals(p, hazir.Metin))
            : parcalar.Append(hazir.Metin);
        var birlesik = string.Join(", ", yeni);
        if (birlesik.Length <= EnFazlaUzunluk)
        {
            Metin = birlesik;
        }
    }

    private bool OnaylanabilirMi()
    {
        return !_zorunlu || !string.IsNullOrWhiteSpace(Metin);
    }

    [RelayCommand(CanExecute = nameof(OnaylanabilirMi))]
    private void Onayla()
    {
        Tamamla(new MetinSonucu(Metin.Trim()));
    }

    private static List<string> Parcala(string metin)
    {
        return metin.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }
}
