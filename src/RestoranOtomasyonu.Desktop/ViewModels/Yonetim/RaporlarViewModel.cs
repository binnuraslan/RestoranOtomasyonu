using System.Globalization;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using RestoranOtomasyonu.Business.Raporlar;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.DisaAktarma;
using RestoranOtomasyonu.Domain.Ortak;
using SkiaSharp;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Raporlar ekranının bölümleri.</summary>
public enum RaporBolumu
{
    Satis,
    Urunler,
    Personel,
    YogunlukVeStok,
}

/// <summary>Satış özetinin üstündeki gösterge kartı.</summary>
public sealed record GostergeKarti(string Baslik, string Deger, string? Ayrinti = null)
{
    public bool AyrintiVar => Ayrinti is not null;
}

/// <summary>Yoğunluk tablosunun bir hücresi; renk, o saatin en yoğun saate oranına göre koyulaşır.</summary>
public sealed record YogunlukHucresi(string Metin, IBrush Arkaplan, IBrush Yazi, string Ipucu);

/// <summary>Pasta grafiğinin altındaki açıklama satırı.</summary>
public sealed record GrafikAciklamasi(IBrush Renk, string Ad, string Deger);

public sealed record YogunlukSatiri(string Gun, IReadOnlyList<YogunlukHucresi> Hucreler);

/// <summary>
/// Yöneticinin raporları: satış özeti, ürün ve kategori satışları, personel performansı, saatlik yoğunluk ve stok.
/// Tarih aralığı tüm bölümler için ortaktır; "Göster" hepsini birlikte yeniler.
/// </summary>
public sealed partial class RaporlarViewModel : SayfaViewModel, ISayfaYasamDongusu
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // Grafik renkleri uygulama paletinden: bordo, zeytin ve krem tonları.
    private static readonly SKColor Bordo = SKColor.Parse("#6E2328");
    private static readonly SKColor Zeytin = SKColor.Parse("#45482C");
    private static readonly SKColor EksenYazisi = SKColor.Parse("#8A8470");
    private static readonly SKColor Izgara = SKColor.Parse("#33888470");
    private static readonly SKColor[] DilimRenkleri =
        [Bordo, Zeytin, SKColor.Parse("#A9875A"), SKColor.Parse("#8E9070"), SKColor.Parse("#CDBB98"), SKColor.Parse("#B5838A"), SKColor.Parse("#6B6E45"), SKColor.Parse("#5A1C20")];

    private readonly IDosyaKaydedici _kaydedici;
    private bool _yuklendi;

    public RaporlarViewModel(SayfaBaglami baglam, IDosyaKaydedici kaydedici, IEnumerable<IRaporYazici> yazicilar)
        : base(baglam)
    {
        _kaydedici = kaydedici;
        Yazicilar = yazicilar.ToList();
        AraligiSec("7");
    }

    /// <summary>Dışa aktarma biçimleri (Excel, PDF); her biri için bir düğme gösterilir.</summary>
    public IReadOnlyList<IRaporYazici> Yazicilar { get; }

    /// <summary>Ekrandaki raporun dışa aktarılacak içeriği; "Göster"e basılınca oluşur.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DisaAktarCommand))]
    public partial RaporIcerigi? Icerik { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DisaAktarCommand))]
    public partial bool Aktariliyor { get; private set; }

    private DateTime Bugun => YerelSaat.Cevir(Baglam.Saat.GetUtcNow().UtcDateTime).Date;

    // ----------------------------------------------------------- Tarih ve bölüm

    [ObservableProperty]
    public partial DateTime? IlkGun { get; set; }

    [ObservableProperty]
    public partial DateTime? SonGun { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SatisGorunur), nameof(UrunlerGorunur), nameof(PersonelGorunur), nameof(YogunlukGorunur))]
    public partial RaporBolumu Bolum { get; set; }

    public bool SatisGorunur => Bolum == RaporBolumu.Satis;

    public bool UrunlerGorunur => Bolum == RaporBolumu.Urunler;

    public bool PersonelGorunur => Bolum == RaporBolumu.Personel;

    public bool YogunlukGorunur => Bolum == RaporBolumu.YogunlukVeStok;

    /// <summary>Gösterilen raporun aralığı (ör. "7–13 Aralık 2026"); "Göster"e basılınca güncellenir.</summary>
    [ObservableProperty]
    public partial string AralikMetni { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool RaporVar { get; private set; }

    // ----------------------------------------------------------- Satış

    [ObservableProperty]
    public partial SatisOzeti? Satis { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<GostergeKarti> Gostergeler { get; private set; } = [];

    [ObservableProperty]
    public partial ISeries[] CiroSerisi { get; private set; } = [];

    [ObservableProperty]
    public partial Axis[] GunEkseni { get; private set; } = [];

    public Axis[] TutarEkseni { get; } = [TutarEkseniOlustur()];

    // ----------------------------------------------------------- Ürünler

    [ObservableProperty]
    public partial UrunRaporu? Urunler { get; private set; }

    [ObservableProperty]
    public partial ISeries[] KategoriDilimleri { get; private set; } = [];

    /// <summary>Grafiğin kendi açıklaması dar alanda dilimleri sıkıştırdığı için açıklama ayrı listelenir.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<GrafikAciklamasi> KategoriAciklamalari { get; private set; } = [];

    // ----------------------------------------------------------- Personel

    [ObservableProperty]
    public partial IReadOnlyList<PersonelPerformansi> Personel { get; private set; } = [];

    [ObservableProperty]
    public partial ISeries[] PersonelSerisi { get; private set; } = [];

    [ObservableProperty]
    public partial Axis[] PersonelEkseni { get; private set; } = [];

    // ----------------------------------------------------------- Yoğunluk ve stok

    [ObservableProperty]
    public partial IReadOnlyList<string> YogunlukSaatleri { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<YogunlukSatiri> Yogunluk { get; private set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<StokRaporSatiri> Stok { get; private set; } = [];

    public void Gosterildi()
    {
        if (!_yuklendi)
        {
            _yuklendi = true;
            GosterCommand.Execute(null);
        }
    }

    public void Gizlendi()
    {
    }

    [RelayCommand]
    private void BolumSec(RaporBolumu bolum) => Bolum = bolum;

    /// <summary>Hazır aralıklar: "0" bugün, "7"/"30"/"90" son günler, "ay" bu ayın başından bugüne.</summary>
    [RelayCommand]
    private void AraligiSec(string aralik)
    {
        var bugun = Bugun;
        SonGun = bugun;
        IlkGun = aralik switch
        {
            "0" => bugun,
            "ay" => new DateTime(bugun.Year, bugun.Month, 1),
            _ => bugun.AddDays(1 - int.Parse(aralik, CultureInfo.InvariantCulture)),
        };
    }

    [RelayCommand]
    private async Task GosterAsync()
    {
        if (IlkGun is not { } ilkTarih || SonGun is not { } sonTarih)
        {
            HataMesaji = "Başlangıç ve bitiş günlerini seçin.";
            return;
        }

        var (ilk, son) = (DateOnly.FromDateTime(ilkTarih), DateOnly.FromDateTime(sonTarih));
        SatisOzeti? satis = null;
        UrunRaporu? urunler = null;
        IReadOnlyList<PersonelPerformansi> personel = [];
        YogunlukRaporu? yogunluk = null;
        IReadOnlyList<StokRaporSatiri> stok = [];
        if (!await YurutAsync<RaporServisi>(async servis =>
            {
                satis = await servis.SatisOzetiAsync(ilk, son);
                urunler = await servis.UrunSatislariAsync(ilk, son);
                personel = await servis.PersonelPerformansiAsync(ilk, son);
                yogunluk = await servis.YogunlukAsync(ilk, son);
                stok = await servis.StokRaporuAsync(ilk, son);
            }))
        {
            return;
        }

        AralikMetni = ilk == son
            ? ilk.ToString("d MMMM yyyy dddd", Turkce)
            : $"{ilk.ToString("d MMMM yyyy", Turkce)} – {son.ToString("d MMMM yyyy", Turkce)}";
        SatisiGoster(satis!);
        UrunleriGoster(urunler!);
        PersoneliGoster(personel);
        YogunluguGoster(yogunluk!);
        Stok = stok;
        RaporVar = true;
        Icerik = new RaporIcerigi(
            Marka.RestoranAdi,
            ilk,
            son,
            AralikMetni,
            Kullanici is { } k ? $"{k.AdSoyad} ({k.RolAdi})" : string.Empty,
            YerelSaat.Cevir(Baglam.Saat.GetUtcNow().UtcDateTime),
            satis!,
            urunler!,
            personel,
            yogunluk!,
            stok);
    }

    private bool DisaAktarilabilirMi(IRaporYazici? yazici) => Icerik is not null && !Aktariliyor;

    /// <summary>Ekrandaki raporu (beş bölümün tamamını) seçilen biçimde, kullanıcının seçtiği dosyaya yazar.</summary>
    [RelayCommand(CanExecute = nameof(DisaAktarilabilirMi))]
    private async Task DisaAktarAsync(IRaporYazici yazici)
    {
        var icerik = Icerik!;
        HataMesaji = null;
        Aktariliyor = true;
        try
        {
            var dosya = await _kaydedici.SorAsync(icerik.DosyaAdi, yazici.BicimAdi, yazici.Uzanti);
            if (dosya is null)
            {
                return;
            }

            await using (var akis = await dosya.YazmayaAc())
            {
                // Büyük raporlar (ör. 90 gün) arayüzü dondurmasın diye dosya arka planda üretilir.
                await Task.Run(() => yazici.Yaz(icerik, akis));
            }

            Baglam.Bildirimler.Goster($"Rapor kaydedildi: {dosya.Ad}");
        }
        catch (Exception hata) when (hata is IOException or UnauthorizedAccessException)
        {
            HataMesaji = $"Rapor kaydedilemedi: {hata.Message} Dosya başka bir programda açıksa kapatıp yeniden deneyin.";
        }
        catch (Exception hata)
        {
            HataMesaji = $"Rapor {yazici.BicimAdi} olarak oluşturulamadı. Ayrıntı: {hata.GetType().Name}: {hata.Message}";
        }
        finally
        {
            Aktariliyor = false;
        }
    }

    private void SatisiGoster(SatisOzeti satis)
    {
        Satis = satis;
        Gostergeler =
        [
            new("Ciro", satis.Ciro.ToString(), $"{satis.SiparisSayisi} hesap"),
            new("Ortalama adisyon", satis.OrtalamaAdisyon.ToString(), $"Kişi başı {satis.KisiBasi}"),
            new("Misafir", satis.KisiSayisi.ToString("N0", Turkce), null),
            new("Nakit", satis.Nakit.ToString(), OranMetni(satis.Nakit, satis.Ciro)),
            new("Kart", satis.Kart.ToString(), OranMetni(satis.Kart, satis.Ciro)),
            new("İndirim", satis.IndirimToplami.ToString(), $"{satis.IndirimliSiparisSayisi} hesapta"),
            new("İptal", satis.IptalTutari.ToString(), $"{satis.IptalKalemSayisi} kalem · {satis.IptalSiparisSayisi} sipariş"),
        ];

        CiroSerisi =
        [
            new LineSeries<decimal>
            {
                Name = "Ciro",
                Values = satis.Gunler.Select(g => g.Ciro.Tutar).ToList(),
                Stroke = new SolidColorPaint(Bordo, 3),
                Fill = new SolidColorPaint(Bordo.WithAlpha(40)),
                GeometryStroke = new SolidColorPaint(Bordo, 3),
                GeometryFill = new SolidColorPaint(SKColors.White),
                GeometrySize = satis.Gunler.Count > 45 ? 0 : 8,
                LineSmoothness = 0.3,
                YToolTipLabelFormatter = n => new Para((decimal)n.Coordinate.PrimaryValue).ToString(),
            },
        ];
        GunEkseni =
        [
            new Axis
            {
                Labels = satis.Gunler.Select(g => g.Gun.ToString("d MMM", Turkce)).ToList(),
                LabelsPaint = new SolidColorPaint(EksenYazisi),
                TextSize = 12,
                LabelsRotation = satis.Gunler.Count > 14 ? 45 : 0,
            },
        ];
    }

    private void UrunleriGoster(UrunRaporu rapor)
    {
        Urunler = rapor;
        KategoriDilimleri = rapor.Kategoriler
            .Select((k, i) => (ISeries)new PieSeries<decimal>
            {
                Name = k.KategoriAdi,
                Values = [k.Tutar.Tutar],
                Fill = new SolidColorPaint(DilimRenkleri[i % DilimRenkleri.Length]),
                Stroke = new SolidColorPaint(SKColors.White, 2),
                ToolTipLabelFormatter = n => $"{k.Tutar} · {k.Adet} adet",
            })
            .ToArray();
        KategoriAciklamalari = rapor.Kategoriler
            .Select((k, i) =>
            {
                var r = DilimRenkleri[i % DilimRenkleri.Length];
                return new GrafikAciklamasi(new SolidColorBrush(Color.FromRgb(r.Red, r.Green, r.Blue)), k.KategoriAdi, $"%{k.Pay.ToString("0.#", Turkce)} · {k.Tutar}");
            })
            .ToList();
    }

    private void PersoneliGoster(IReadOnlyList<PersonelPerformansi> personel)
    {
        Personel = personel;
        PersonelSerisi =
        [
            new ColumnSeries<decimal>
            {
                Name = "Ciro",
                Values = personel.Select(p => p.Ciro.Tutar).ToList(),
                Fill = new SolidColorPaint(Zeytin),
                Rx = 4,
                Ry = 4,
                MaxBarWidth = 48,
                YToolTipLabelFormatter = n => new Para((decimal)n.Coordinate.PrimaryValue).ToString(),
            },
        ];
        PersonelEkseni =
        [
            new Axis
            {
                Labels = personel.Select(p => p.GarsonAdi).ToList(),
                LabelsPaint = new SolidColorPaint(EksenYazisi),
                TextSize = 12,
                LabelsRotation = personel.Count > 6 ? 30 : 0,
            },
        ];
    }

    private void YogunluguGoster(YogunlukRaporu rapor)
    {
        YogunlukSaatleri = rapor.Saatler.Select(s => $"{s:00}").ToList();
        var satirlar = new List<YogunlukSatiri>();
        for (var gun = 0; gun < 7; gun++)
        {
            var hucreler = new List<YogunlukHucresi>();
            for (var i = 0; i < rapor.Saatler.Count; i++)
            {
                var sayi = rapor.Sayilar[gun, i];
                var oran = rapor.EnYogun == 0 ? 0 : (double)sayi / rapor.EnYogun;
                var renk = Color.FromArgb((byte)(25 + oran * 230), 0x6E, 0x23, 0x28);
                hucreler.Add(new YogunlukHucresi(
                    sayi == 0 ? string.Empty : sayi.ToString(Turkce),
                    new SolidColorBrush(sayi == 0 ? Colors.Transparent : renk),
                    oran > 0.5 ? Brushes.White : new SolidColorBrush(Color.Parse("#33301F")),
                    $"{YogunlukRaporu.GunAdlari[gun]} {rapor.Saatler[i]:00}:00 – {rapor.Saatler[i] + 1:00}:00 · {sayi} masa açıldı"));
            }

            satirlar.Add(new YogunlukSatiri(YogunlukRaporu.GunAdlari[gun], hucreler));
        }

        Yogunluk = satirlar;
    }

    private static Axis TutarEkseniOlustur() => new()
    {
        Labeler = deger => deger.ToString("N0", Turkce) + " ₺",
        LabelsPaint = new SolidColorPaint(EksenYazisi),
        SeparatorsPaint = new SolidColorPaint(Izgara, 1),
        TextSize = 12,
        MinLimit = 0,
    };

    private static string? OranMetni(Para parca, Para butun) =>
        butun.SifirMi ? null : $"Cironun %{(parca.Tutar / butun.Tutar * 100).ToString("0", Turkce)}'i";
}
