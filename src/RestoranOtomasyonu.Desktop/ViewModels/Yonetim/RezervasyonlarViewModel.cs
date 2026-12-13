using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Rezervasyonlar;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Rezervasyonlar: günlük liste ve müşteriler iki sekmede.</summary>
public sealed class RezervasyonlarViewModel(GunlukRezervasyonlarViewModel gunluk, MusterilerViewModel musteriler)
    : SekmeliSayfaViewModel("Rezervasyonlar", new Sekme("Günlük liste", gunluk), new Sekme("Müşteriler", musteriler));

/// <summary>Günlük listedeki bir rezervasyon, Türkiye saatiyle.</summary>
public sealed record RezervasyonSatiri(RezervasyonModeli Model)
{
    public string Saat => $"{Sureler.Saat(Model.Baslangic)}–{Sureler.Saat(Model.Bitis)}";

    public string Musteri => Model.MusteriAdi;

    public string Telefon => Model.Telefon;

    public int Kisi => Model.KisiSayisi;

    public string Masa => $"{Model.MasaAdi} · {Model.BolgeAdi}";

    public string Durum => Model.DurumAdi;

    public string Not => Model.Not ?? string.Empty;

    public bool BekleniyorMu => Model.Durum == RezervasyonDurumu.Onaylandi;
}

/// <summary>Yeni rezervasyon ya da rezervasyon değiştirme adımı.</summary>
public enum SihirbazAdimi
{
    Musteri,
    Zaman,
    Masa,
}

/// <summary>
/// Adım adım rezervasyon: müşteriyi bul ya da ekle → gün, saat ve kişi sayısı → uygun masalardan birini seç.
/// Değiştirmede müşteri adımı atlanır.
/// </summary>
public sealed partial class RezervasyonSihirbazi : ObservableObject
{
    public RezervasyonSihirbazi(RezervasyonModeli? degisecek, MusteriModeli? musteri, DateTime gun)
    {
        Degisecek = degisecek;
        Musteri = musteri;
        if (degisecek is null)
        {
            Gun = gun;
            Saat = new TimeSpan(19, 0, 0);
            SureSaat = (decimal)RezervasyonKurallari.VarsayilanSure.TotalHours;
            KisiSayisi = 2;
            Adim = musteri is null ? SihirbazAdimi.Musteri : SihirbazAdimi.Zaman;
        }
        else
        {
            var baslangic = YerelSaat.Cevir(degisecek.Baslangic);
            Gun = baslangic.Date;
            Saat = baslangic.TimeOfDay;
            SureSaat = (decimal)(degisecek.Bitis - degisecek.Baslangic).TotalHours;
            KisiSayisi = degisecek.KisiSayisi;
            Not = degisecek.Not ?? string.Empty;
            Adim = SihirbazAdimi.Zaman;
        }
    }

    public RezervasyonModeli? Degisecek { get; }

    public string Baslik => Degisecek is null ? "Yeni rezervasyon" : $"Rezervasyonu değiştir · {Degisecek.MusteriAdi}";

    public IReadOnlyList<decimal> HazirSureler { get; } = [1.5m, 2m, 2.5m, 3m];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MusteriAdimi), nameof(ZamanAdimi), nameof(MasaAdimi), nameof(AdimMetni))]
    public partial SihirbazAdimi Adim { get; set; }

    public bool MusteriAdimi => Adim == SihirbazAdimi.Musteri;

    public bool ZamanAdimi => Adim == SihirbazAdimi.Zaman;

    public bool MasaAdimi => Adim == SihirbazAdimi.Masa;

    public string AdimMetni => Degisecek is null
        ? $"Adım {(int)Adim + 1}/3 · {Adim switch { SihirbazAdimi.Musteri => "Müşteri", SihirbazAdimi.Zaman => "Saat ve kişi", _ => "Masa" }}"
        : Adim == SihirbazAdimi.Zaman ? "Adım 1/2 · Saat ve kişi" : "Adım 2/2 · Masa";

    // ---- Müşteri adımı

    [ObservableProperty]
    public partial string Aranan { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SonucYok))]
    public partial IReadOnlyList<MusteriModeli>? Sonuclar { get; set; }

    public bool SonucYok => Sonuclar is { Count: 0 };

    [ObservableProperty]
    public partial bool YeniMusteriMi { get; set; }

    [ObservableProperty]
    public partial string YeniAd { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string YeniSoyad { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string YeniTelefon { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MusteriMetni))]
    public partial MusteriModeli? Musteri { get; set; }

    public string MusteriMetni => Musteri is null
        ? string.Empty
        : Musteri.GelmemeSayisi > 0
            ? $"{Musteri.AdSoyad} · {Musteri.Telefon} · daha önce {Musteri.GelmemeSayisi} kez gelmedi"
            : $"{Musteri.AdSoyad} · {Musteri.Telefon}";

    // ---- Zaman adımı

    [ObservableProperty]
    public partial DateTime? Gun { get; set; }

    [ObservableProperty]
    public partial TimeSpan? Saat { get; set; }

    [ObservableProperty]
    public partial decimal? SureSaat { get; set; }

    [ObservableProperty]
    public partial decimal? KisiSayisi { get; set; }

    [ObservableProperty]
    public partial string Not { get; set; } = string.Empty;

    // ---- Masa adımı

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MasaYok))]
    public partial IReadOnlyList<UygunMasa> UygunMasalar { get; set; } = [];

    public bool MasaYok => UygunMasalar.Count == 0;

    public string ZamanMetni => Aralik() is var (baslangic, bitis)
        ? $"{YerelSaat.AralikYaz(baslangic, bitis)} · {KisiSayisi} kişi"
        : string.Empty;

    /// <summary>Seçilen gün, saat ve süreden UTC aralık; eksik alan varsa <c>null</c>.</summary>
    public (DateTime Baslangic, DateTime Bitis)? Aralik()
    {
        if (Gun is not { } gun || Saat is not { } saat || SureSaat is not { } sure || sure <= 0)
        {
            return null;
        }

        var baslangic = YerelSaat.UtcyeCevir(gun.Date + saat);
        return (baslangic, baslangic + TimeSpan.FromHours((double)sure));
    }

    public void ZamanMetniDegisti() => OnPropertyChanged(nameof(ZamanMetni));
}

/// <summary>
/// Seçilen günün rezervasyonları; sağda seçilen rezervasyonun ayrıntısı (iptal, gelmedi, değiştir) ya da yeni
/// rezervasyon sihirbazı.
/// </summary>
public sealed partial class GunlukRezervasyonlarViewModel : SayfaViewModel, ISayfaYasamDongusu, IAyrilmaDenetimi
{
    private static readonly IReadOnlyList<string> HazirIptalNedenleri =
        ["Müşteri iptal etti", "Müşteri tarihi değiştirdi", "Restoran kapalı", "Yanlış kayıt"];

    /// <summary>Bir sonraki yenilemede seçilecek rezervasyon (ör. az önce kaydedilen).</summary>
    private int? _secilecekId;

    public GunlukRezervasyonlarViewModel(SayfaBaglami baglam)
        : base(baglam)
    {
        Gun = Bugun;
    }

    private DateTime Bugun => YerelSaat.Cevir(Baglam.Saat.GetUtcNow().UtcDateTime).Date;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GunMetni))]
    public partial DateTime? Gun { get; set; }

    public string GunMetni => Gun?.ToString("d MMMM dddd", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) ?? string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Ozet), nameof(ListeBos))]
    public partial IReadOnlyList<RezervasyonSatiri> Rezervasyonlar { get; private set; } = [];

    public bool ListeBos => Rezervasyonlar.Count == 0;

    public string Ozet => $"{Rezervasyonlar.Count(r => r.BekleniyorMu)} bekleniyor · {Rezervasyonlar.Count} rezervasyon";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AyrintiVar))]
    public partial RezervasyonSatiri? Secili { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AyrintiVar), nameof(SihirbazVar), nameof(PanelBos))]
    public partial RezervasyonSihirbazi? Sihirbaz { get; private set; }

    public bool SihirbazVar => Sihirbaz is not null;

    public bool AyrintiVar => Secili is not null && Sihirbaz is null;

    public bool PanelBos => !AyrintiVar && !SihirbazVar;

    partial void OnGunChanged(DateTime? value)
    {
        if (value is not null)
        {
            YenileCommand.Execute(null);
        }
    }

    partial void OnSeciliChanged(RezervasyonSatiri? value)
    {
        OnPropertyChanged(nameof(PanelBos));
    }

    public void Gosterildi()
    {
        YenileCommand.Execute(null);
    }

    public void Gizlendi()
    {
    }

    /// <summary>Yarım kalmış bir rezervasyon girişi varsa ayrılmadan önce sorar.</summary>
    public async Task<bool> AyrilabilirMiAsync()
    {
        if (Sihirbaz is null)
        {
            return true;
        }

        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            "Rezervasyon tamamlanmadı",
            "Yarım kalan rezervasyon kaydedilmeyecek.",
            "Kaydetmeden devam et"));
        if (yanit is not null)
        {
            Sihirbaz = null;
        }

        return yanit is not null;
    }

    [RelayCommand]
    private async Task YenileAsync()
    {
        if (Gun is not { } gun)
        {
            return;
        }

        var seciliId = _secilecekId ?? Secili?.Model.Id;
        _secilecekId = null;
        IReadOnlyList<RezervasyonModeli> liste = [];
        if (await YurutAsync<RezervasyonServisi>(async servis => liste = await servis.GunlukListeAsync(DateOnly.FromDateTime(gun))))
        {
            Rezervasyonlar = liste.Select(r => new RezervasyonSatiri(r)).ToList();
            Secili = Rezervasyonlar.FirstOrDefault(r => r.Model.Id == seciliId);
        }
    }

    [RelayCommand]
    private void GunDegistir(string yon)
    {
        Gun = yon switch
        {
            "geri" => (Gun ?? Bugun).AddDays(-1),
            "ileri" => (Gun ?? Bugun).AddDays(1),
            _ => Bugun,
        };
    }

    // ---- Ayrıntı panelindeki işlemler

    [RelayCommand]
    private async Task IptalEtAsync()
    {
        if (Secili?.Model is not { } rezervasyon)
        {
            return;
        }

        var neden = await Baglam.Kaplama.SorAsync(new MetinKartiViewModel(
            $"{rezervasyon.MusteriAdi} · {Secili.Saat} rezervasyonunu iptal et",
            "Masa bu saat için yeniden rezerve edilebilir.",
            "Rezervasyonu iptal et",
            Rezervasyon.NedenEnUzun,
            HazirIptalNedenleri,
            cokluSecim: false,
            zorunlu: true));
        if (neden is not null
            && await YurutAsync<RezervasyonServisi>(servis => servis.IptalEtAsync(rezervasyon.Id, neden.Metin), "Rezervasyon iptal edildi."))
        {
            await YenileAsync();
        }
    }

    [RelayCommand]
    private async Task GelmediAsync()
    {
        if (Secili?.Model is not { } rezervasyon)
        {
            return;
        }

        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            $"{rezervasyon.MusteriAdi} gelmeyecek mi?",
            "Rezervasyon \"Gelmedi\" olarak işaretlenir ve masa hemen serbest kalır. Bu, müşterinin geçmişinde görünür.",
            "Gelmedi olarak işaretle"));
        if (yanit is not null
            && await YurutAsync<RezervasyonServisi>(servis => servis.GelmediAsync(rezervasyon.Id), "Rezervasyon \"Gelmedi\" olarak işaretlendi."))
        {
            await YenileAsync();
        }
    }

    // ---- Sihirbaz

    [RelayCommand]
    private void YeniRezervasyon()
    {
        HataMesaji = null;
        Sihirbaz = new RezervasyonSihirbazi(null, null, Gun ?? Bugun);
    }

    [RelayCommand]
    private void Degistir()
    {
        if (Secili?.Model is { } rezervasyon)
        {
            HataMesaji = null;
            Sihirbaz = new RezervasyonSihirbazi(rezervasyon, null, rezervasyon.Baslangic);
        }
    }

    [RelayCommand]
    private void SihirbaziKapat()
    {
        HataMesaji = null;
        Sihirbaz = null;
    }

    [RelayCommand]
    private async Task MusteriAraAsync()
    {
        if (Sihirbaz is not { } s)
        {
            return;
        }

        IReadOnlyList<MusteriModeli> sonuclar = [];
        if (await YurutAsync<RezervasyonServisi>(async servis => sonuclar = await servis.MusteriAraAsync(s.Aranan)))
        {
            s.Sonuclar = sonuclar;
            s.YeniMusteriMi = false;
        }
    }

    [RelayCommand]
    private void MusteriSec(MusteriModeli musteri)
    {
        if (Sihirbaz is { } s)
        {
            s.Musteri = musteri;
            s.Adim = SihirbazAdimi.Zaman;
        }
    }

    [RelayCommand]
    private void YeniMusteriFormu()
    {
        if (Sihirbaz is { } s)
        {
            s.YeniMusteriMi = true;

            // Aranan metin telefon gibi görünüyorsa telefon alanına, değilse ad alanına taşınır.
            if (s.Aranan.Any(char.IsAsciiDigit))
            {
                s.YeniTelefon = s.Aranan.Trim();
            }
            else if (s.Aranan.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries) is [var ad, .. var kalan])
            {
                s.YeniAd = ad;
                s.YeniSoyad = kalan.FirstOrDefault() ?? string.Empty;
            }
        }
    }

    [RelayCommand]
    private async Task YeniMusteriEkleAsync()
    {
        if (Sihirbaz is not { } s)
        {
            return;
        }

        MusteriModeli? musteri = null;
        if (await YurutAsync<RezervasyonServisi>(
                async servis => musteri = await servis.MusteriEkleAsync(new MusteriBilgisi(s.YeniAd, s.YeniSoyad, s.YeniTelefon)),
                "Müşteri eklendi."))
        {
            MusteriSec(musteri!);
        }
    }

    [RelayCommand]
    private void SureSec(decimal saat)
    {
        if (Sihirbaz is { } s)
        {
            s.SureSaat = saat;
        }
    }

    [RelayCommand]
    private async Task UygunMasalariBulAsync()
    {
        if (Sihirbaz is not { } s)
        {
            return;
        }

        if (s.Aralik() is not var (baslangic, bitis) || s.KisiSayisi is not { } kisi)
        {
            HataMesaji = "Gün, saat, süre ve kişi sayısını girin.";
            return;
        }

        IReadOnlyList<UygunMasa> masalar = [];
        if (await YurutAsync<RezervasyonServisi>(async servis =>
                masalar = await servis.UygunMasalariBulAsync(baslangic, bitis, (int)kisi, s.Degisecek?.Id)))
        {
            s.UygunMasalar = masalar;
            s.ZamanMetniDegisti();
            s.Adim = SihirbazAdimi.Masa;
        }
    }

    [RelayCommand]
    private void GeriAdim()
    {
        if (Sihirbaz is { } s)
        {
            s.Adim = s.Adim == SihirbazAdimi.Masa || s.Degisecek is not null ? SihirbazAdimi.Zaman : SihirbazAdimi.Musteri;
        }
    }

    [RelayCommand]
    private async Task MasaSecAsync(UygunMasa masa)
    {
        if (Sihirbaz is not { } s || s.Aralik() is not var (baslangic, bitis))
        {
            return;
        }

        var bilgi = new RezervasyonBilgisi(masa.MasaId, baslangic, bitis, (int)(s.KisiSayisi ?? 0), string.IsNullOrWhiteSpace(s.Not) ? null : s.Not);
        RezervasyonModeli? sonuc = null;
        var basarili = await YurutAsync<RezervasyonServisi>(
            async servis => sonuc = s.Degisecek is { } eski
                ? await servis.GuncelleAsync(eski.Id, bilgi)
                : await servis.OlusturAsync(s.Musteri!.Id, bilgi),
            s.Degisecek is null ? $"Rezervasyon kaydedildi: {masa.MasaAdi}." : "Rezervasyon değiştirildi.");
        if (!basarili)
        {
            return;
        }

        Sihirbaz = null;
        _secilecekId = sonuc!.Id;
        var gun = YerelSaat.Cevir(sonuc.Baslangic).Date;
        if (Gun == gun)
        {
            await YenileAsync();
        }
        else
        {
            // Gün değişince liste kendiliğinden yenilenir ve kaydedilen rezervasyon seçilir.
            Gun = gun;
        }
    }
}

public sealed partial class MusteriFormu : KayitFormu
{
    public MusteriFormu(MusteriModeli? musteri)
        : base(musteri is null)
    {
        Musteri = musteri;
        Ad = musteri?.Ad ?? string.Empty;
        Soyad = musteri?.Soyad ?? string.Empty;
        Telefon = musteri?.Telefon ?? string.Empty;
        Eposta = musteri?.Eposta ?? string.Empty;
        Notlar = musteri?.Notlar ?? string.Empty;
        IlkHaliniKaydet();
    }

    public MusteriModeli? Musteri { get; }

    public string Baslik => Musteri?.AdSoyad ?? "Yeni müşteri";

    public string GecmisOzeti => Musteri is null
        ? string.Empty
        : $"{Musteri.RezervasyonSayisi} rezervasyon · {Musteri.GelmemeSayisi} kez gelmedi";

    [ObservableProperty]
    public partial string Ad { get; set; }

    [ObservableProperty]
    public partial string Soyad { get; set; }

    [ObservableProperty]
    public partial string Telefon { get; set; }

    [ObservableProperty]
    public partial string Eposta { get; set; }

    [ObservableProperty]
    public partial string Notlar { get; set; }

    /// <summary>Müşterinin rezervasyon geçmişi (form açılınca doldurulur).</summary>
    [ObservableProperty]
    public partial IReadOnlyList<RezervasyonSatiri> Gecmis { get; set; } = [];

    protected override object Degerler => (Ad, Soyad, Telefon, Eposta, Notlar);

    public MusteriBilgisi Bilgi() => new(
        Ad,
        Soyad,
        Telefon,
        string.IsNullOrWhiteSpace(Eposta) ? null : Eposta,
        string.IsNullOrWhiteSpace(Notlar) ? null : Notlar);
}

/// <summary>Müşteri arama, bilgilerini düzenleme ve rezervasyon geçmişi.</summary>
public sealed partial class MusterilerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<MusteriModeli, MusteriFormu>(baglam)
{
    [ObservableProperty]
    public partial string Aranan { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool AramaYapildi { get; private set; }

    /// <summary>Müşteriler tümüyle listelenmez; ad, soyad ya da telefonla aranır.</summary>
    protected override async Task<IReadOnlyList<MusteriModeli>?> GetirAsync()
    {
        if (Aranan.Trim().Length < 2)
        {
            return [];
        }

        IReadOnlyList<MusteriModeli>? liste = null;
        await YurutAsync<RezervasyonServisi>(async servis => liste = await servis.MusteriAraAsync(Aranan));
        AramaYapildi = liste is not null;
        return liste;
    }

    protected override int Kimlik(MusteriModeli satir) => satir.Id;

    protected override MusteriFormu FormOlustur(MusteriModeli? satir)
    {
        var form = new MusteriFormu(satir);
        if (satir is not null)
        {
            _ = GecmisiGetirAsync(form, satir.Id);
        }

        return form;
    }

    private async Task GecmisiGetirAsync(MusteriFormu form, int musteriId)
    {
        IReadOnlyList<RezervasyonModeli> gecmis = [];
        var (basarili, _) = await DeneAsync<RezervasyonServisi>(async servis => gecmis = await servis.MusterininRezervasyonlariAsync(musteriId));
        if (basarili)
        {
            form.Gecmis = gecmis.Select(r => new RezervasyonSatiri(r)).ToList();
        }
    }

    protected override async Task<int?> FormuKaydetAsync(MusteriFormu form)
    {
        MusteriModeli? sonuc = null;
        var basarili = await YurutAsync<RezervasyonServisi>(async servis => sonuc = form.Musteri is { } musteri
            ? await servis.MusteriGuncelleAsync(musteri.Id, form.Bilgi())
            : await servis.MusteriEkleAsync(form.Bilgi()));
        if (!basarili)
        {
            return null;
        }

        // Yeni eklenen müşteri listede görünsün diye onu bulacak bir arama yapılır.
        if (form.YeniMi)
        {
            Aranan = sonuc!.Telefon;
        }

        return sonuc!.Id;
    }

    [RelayCommand]
    private async Task AraAsync()
    {
        if (await AyrilabilirMiAsync())
        {
            await YukleAsync(null);
        }
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Musteri is not { } musteri
            ? Task.CompletedTask
            : OnaylayipYapAsync<RezervasyonServisi>(
                $"{musteri.AdSoyad} silinsin mi?",
                "Müşteri aramalarda çıkmaz; geçmiş rezervasyonları raporlarda korunur. Bekleyen rezervasyonu olan müşteri silinemez.",
                "Sil",
                servis => servis.MusteriSilAsync(musteri.Id),
                $"{musteri.AdSoyad} silindi.");
    }
}
