using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.AI.Hizmetler;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.Baslangic;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Sağlayıcı seçim düğmesi.</summary>
public sealed partial class SaglayiciSecenegi(IYapayZekaSaglayici saglayici) : ObservableObject
{
    public IYapayZekaSaglayici Saglayici { get; } = saglayici;

    public string Baslik => Saglayici.Ad;

    public string Ipucu => Saglayici.HazirMi
        ? $"{Saglayici.Ad} · model: {Saglayici.Model}"
        : $"{Saglayici.Ad} için API anahtarı girilmemiş.";

    public bool HazirMi => Saglayici.HazirMi;

    [ObservableProperty]
    public partial bool SeciliMi { get; set; }
}

/// <summary>Sohbetteki bir balon.</summary>
/// <param name="Veriler">Yanıt için okunan veriler (ör. "Satış özeti · Stok durumu"); yoksa <c>null</c>.</param>
public sealed record SohbetBalonu(bool KullaniciMi, string Metin, string? Veriler, string Kimden)
{
    public bool VeriVar => Veriler is not null;
}

/// <summary>Yapay zeka ekranının bölümleri.</summary>
public enum YapayZekaBolumu
{
    Asistan,
    GunSonu,
}

/// <summary>
/// Yöneticinin yapay zeka ekranı: üstte sağlayıcı seçimi (Claude / Gemini), altında iki bölüm: verileri okuyarak
/// soruları yanıtlayan asistan ve seçilen günün yapay zekayla yazılmış değerlendirmesi. Sohbet ve yorumlar saklanmaz.
/// </summary>
public sealed partial class YapayZekaViewModel : SayfaViewModel
{
    private readonly IPano _pano;

    /// <summary>Sağlayıcıya gönderilen sohbet (araç çağrıları dahil); ekrandaki balonlar bunun sade halidir.</summary>
    private readonly List<SohbetMesaji> _sohbet = [];

    public YapayZekaViewModel(SayfaBaglami baglam, IPano pano)
        : base(baglam)
    {
        _pano = pano;
        Saglayicilar = baglam.YapayZeka.Saglayicilar.Select(s => new SaglayiciSecenegi(s)).ToList();
        Isaretle();
        Gun = YerelSaat.Cevir(baglam.Saat.GetUtcNow().UtcDateTime).Date;
    }

    public IReadOnlyList<SaglayiciSecenegi> Saglayicilar { get; }

    /// <summary>Hiçbir sağlayıcının anahtarı yoksa ekranda kurulum bilgisi gösterilir.</summary>
    public bool AnahtarYok => Baglam.YapayZeka.Secili is null;

    public bool Kullanilabilir => !AnahtarYok;

    public string KurulumKomutlari =>
        $"dotnet user-secrets set \"{UygulamaSunucusu.GeminiAnahtariAdi}\" \"<Gemini anahtarı>\" --project src/RestoranOtomasyonu.Desktop\n" +
        $"dotnet user-secrets set \"{UygulamaSunucusu.ClaudeAnahtariAdi}\" \"<Claude anahtarı>\" --project src/RestoranOtomasyonu.Desktop";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AsistanGorunur), nameof(GunSonuGorunur))]
    public partial YapayZekaBolumu Bolum { get; set; }

    public bool AsistanGorunur => Kullanilabilir && Bolum == YapayZekaBolumu.Asistan;

    public bool GunSonuGorunur => Kullanilabilir && Bolum == YapayZekaBolumu.GunSonu;

    /// <summary>Model yanıt yazarken (ör. "Gemini düşünüyor…").</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CalismiyorMu))]
    [NotifyCanExecuteChangedFor(nameof(GonderCommand), nameof(YorumlaCommand), nameof(SaglayiciSecCommand), nameof(YeniSohbetCommand))]
    public partial string? Calisiyor { get; private set; }

    public bool CalismiyorMu => Calisiyor is null;

    // ---------------------------------------------------------------- Asistan

    public ObservableCollection<SohbetBalonu> Balonlar { get; } = [];

    public IReadOnlyList<string> OrnekSorular => YoneticiAsistani.OrnekSorular;

    public bool SohbetBos => Balonlar.Count == 0;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GonderCommand))]
    public partial string Soru { get; set; } = string.Empty;

    // ---------------------------------------------------------------- Gün sonu

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(YorumlaCommand))]
    public partial DateTime? Gun { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(YorumVar), nameof(YorumBasligi))]
    public partial GunSonuYorumu? Yorum { get; private set; }

    public bool YorumVar => Yorum is not null;

    public string YorumBasligi => Yorum is null
        ? string.Empty
        : $"{Yorum.Gun.ToString("d MMMM yyyy dddd", CultureInfo.GetCultureInfo("tr-TR"))} · {Yorum.SaglayiciAdi}";

    [RelayCommand]
    private void BolumSec(YapayZekaBolumu bolum) => Bolum = bolum;

    private bool Bos() => Calisiyor is null;

    /// <summary>Sağlayıcı değişince sohbet yeniden başlar: her sağlayıcı yalnızca kendi mesajlarını okuyabilir.</summary>
    [RelayCommand(CanExecute = nameof(Bos))]
    private void SaglayiciSec(SaglayiciSecenegi secenek)
    {
        if (!secenek.HazirMi || Baglam.YapayZeka.Secili == secenek.Saglayici)
        {
            return;
        }

        Baglam.YapayZeka.Sec(secenek.Saglayici);
        Isaretle();
        if (_sohbet.Count > 0)
        {
            SohbetiTemizle();
            Baglam.Bildirimler.Goster($"{secenek.Baslik} seçildi; yeni bir sohbet başladı.");
        }
    }

    private bool Gonderilebilir() => Calisiyor is null && !string.IsNullOrWhiteSpace(Soru);

    [RelayCommand(CanExecute = nameof(Gonderilebilir))]
    private async Task GonderAsync()
    {
        var saglayici = Baglam.YapayZeka.Secili!;
        var soru = Soru.Trim();
        Soru = string.Empty;
        Balonlar.Add(new SohbetBalonu(true, soru, null, "Sen"));
        OnPropertyChanged(nameof(SohbetBos));
        Calisiyor = $"{saglayici.Ad} düşünüyor…";
        try
        {
            AsistanYaniti? yanit = null;
            if (await YurutAsync<YoneticiAsistani>(async asistan => yanit = await asistan.SorAsync(saglayici, _sohbet, soru)))
            {
                _sohbet.AddRange(yanit!.YeniMesajlar);
                // Sistem metni biçimlendirmeyi yasaklasa da model bazen **kalın** yazar; balonda işaretler görünmesin.
                var temiz = yanit.Metin.Replace("**", string.Empty).Replace("__", string.Empty);
                var metin = yanit.KesildiMi ? $"{temiz}\n\n(Yanıt uzun olduğu için yarıda kesildi.)" : temiz;
                Balonlar.Add(new SohbetBalonu(
                    false,
                    string.IsNullOrWhiteSpace(metin) ? "(Boş yanıt geldi; soruyu yeniden sormayı deneyin.)" : metin,
                    yanit.KullanilanVeriler.Count > 0 ? $"Okunan veriler: {string.Join(" · ", yanit.KullanilanVeriler)}" : null,
                    saglayici.Ad));
            }
            else
            {
                // Soru, yanıtlanamayınca kutuya geri konur; yeniden yazmak gerekmesin.
                Balonlar.RemoveAt(Balonlar.Count - 1);
                Soru = soru;
                OnPropertyChanged(nameof(SohbetBos));
            }
        }
        finally
        {
            Calisiyor = null;
        }
    }

    [RelayCommand]
    private void OrnekSor(string soru)
    {
        Soru = soru;
        GonderCommand.Execute(null);
    }

    [RelayCommand(CanExecute = nameof(Bos))]
    private void YeniSohbet() => SohbetiTemizle();

    // ---------------------------------------------------------------- Gün sonu

    private bool Yorumlanabilir() => Calisiyor is null && Gun is not null;

    [RelayCommand(CanExecute = nameof(Yorumlanabilir))]
    private async Task YorumlaAsync()
    {
        var saglayici = Baglam.YapayZeka.Secili!;
        var gun = DateOnly.FromDateTime(Gun!.Value);
        Calisiyor = $"{saglayici.Ad} günü değerlendiriyor…";
        try
        {
            GunSonuYorumu? yorum = null;
            if (await YurutAsync<GunSonuYorumcusu>(async yorumcu => yorum = await yorumcu.YorumlaAsync(saglayici, gun)))
            {
                Yorum = yorum;
            }
        }
        finally
        {
            Calisiyor = null;
        }
    }

    [RelayCommand]
    private async Task YorumuKopyalaAsync()
    {
        if (Yorum is not { } y)
        {
            return;
        }

        var metin = new StringBuilder()
            .AppendLine($"{Marka.RestoranAdi} · Gün sonu değerlendirmesi · {YorumBasligi}")
            .AppendLine()
            .AppendLine(y.GenelDurum);
        foreach (var (baslik, maddeler) in new[] { ("Öne çıkanlar", y.OneCikanlar), ("Dikkat edilecekler", y.DikkatEdilecekler), ("Yarın için öneriler", y.Oneriler) })
        {
            if (maddeler.Count > 0)
            {
                metin.AppendLine().AppendLine(baslik);
                foreach (var madde in maddeler)
                {
                    metin.AppendLine($"• {madde}");
                }
            }
        }

        await _pano.KopyalaAsync(metin.ToString().TrimEnd());
        Baglam.Bildirimler.Goster("Değerlendirme panoya kopyalandı.");
    }

    private void SohbetiTemizle()
    {
        _sohbet.Clear();
        Balonlar.Clear();
        OnPropertyChanged(nameof(SohbetBos));
    }

    private void Isaretle()
    {
        foreach (var s in Saglayicilar)
        {
            s.SeciliMi = s.Saglayici == Baglam.YapayZeka.Secili;
        }
    }
}
