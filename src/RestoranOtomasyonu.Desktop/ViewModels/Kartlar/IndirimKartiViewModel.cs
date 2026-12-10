using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

public sealed record IndirimSonucu(IndirimTuru Tur, decimal Deger, string Neden);

/// <summary>İndirimin türünü, değerini ve nedenini soran kart; sonucu uygulanmadan önce gösterir.</summary>
public sealed partial class IndirimKartiViewModel(string masaAdi, Para araToplam) : KartViewModel<IndirimSonucu>
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public string Baslik { get; } = $"{masaAdi} · İndirim";

    public string AraToplamMetni { get; } = $"Ara toplam: {araToplam}";

    public IReadOnlyList<int> HizliYuzdeler { get; } = [5, 10, 15, 20, 50, 100];

    public IReadOnlyList<string> HazirNedenler { get; } = ["İkram", "Müşteri memnuniyeti", "Sadık müşteri", "Personel indirimi"];

    public int NedenEnUzun => Siparis.NedenEnUzun;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TutarMi), nameof(DegerEtiketi), nameof(SonucMetni))]
    [NotifyCanExecuteChangedFor(nameof(UygulaCommand))]
    public partial bool YuzdeMi { get; set; } = true;

    public bool TutarMi
    {
        get => !YuzdeMi;
        set => YuzdeMi = !value;
    }

    public string DegerEtiketi => YuzdeMi ? "Yüzde" : "Tutar (TL)";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SonucMetni))]
    [NotifyCanExecuteChangedFor(nameof(UygulaCommand))]
    public partial string Deger { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(UygulaCommand))]
    public partial string Neden { get; set; } = string.Empty;

    /// <summary>İndirimin etkisi (ör. "%10 indirim: −₺64,00 → ₺576,00") ya da değerdeki hata.</summary>
    public string SonucMetni
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Deger))
            {
                return string.Empty;
            }

            var (indirim, hata) = IndirimiOku();
            if (indirim is null)
            {
                return hata!;
            }

            var tutar = indirim.Hesapla(araToplam);
            return $"{indirim.Aciklama}: −{tutar} → {araToplam - tutar}";
        }
    }

    [RelayCommand]
    private void YuzdeSec(int yuzde)
    {
        YuzdeMi = true;
        Deger = yuzde.ToString(Turkce);
    }

    [RelayCommand]
    private void NedenSec(string neden)
    {
        Neden = neden;
    }

    private bool UygulanabilirMi()
    {
        return IndirimiOku().Indirim is not null && !string.IsNullOrWhiteSpace(Neden);
    }

    [RelayCommand(CanExecute = nameof(UygulanabilirMi))]
    private void Uygula()
    {
        if (IndirimiOku().Indirim is { } indirim)
        {
            Tamamla(new IndirimSonucu(indirim.Tur, indirim.Deger, Neden.Trim()));
        }
    }

    /// <summary>Yazılan değeri indirime çevirir; sınırlar (ör. en fazla %100) domain'deki kurallarla denetlenir.</summary>
    private (Indirim? Indirim, string? Hata) IndirimiOku()
    {
        // Ondalık ayırıcı olarak nokta da kabul edilir. Binlik ayırıcıya izin verilmez: Türkçede "12.5" yanlışlıkla
        // 125 olarak okunabilirdi.
        if (!decimal.TryParse(Deger.Trim().Replace('.', ','), NumberStyles.AllowDecimalPoint, Turkce, out var deger))
        {
            return (null, "Geçerli bir sayı yazın.");
        }

        try
        {
            return (Indirim.Olustur(YuzdeMi ? IndirimTuru.Yuzde : IndirimTuru.Tutar, deger), null);
        }
        catch (IsKuraliIstisnasi hata)
        {
            return (null, hata.Message);
        }
    }
}
