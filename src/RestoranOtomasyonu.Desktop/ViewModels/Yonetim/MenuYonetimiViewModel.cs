using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Stok;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Menü: ürünler, kategoriler ve alerjenler üç sekmede.</summary>
public sealed class MenuYonetimiViewModel(UrunlerViewModel urunler, KategorilerViewModel kategoriler, AlerjenlerViewModel alerjenler)
    : SekmeliSayfaViewModel("Menü", new Sekme("Ürünler", urunler), new Sekme("Kategoriler", kategoriler), new Sekme("Alerjenler", alerjenler));

/// <summary>Ürün formundaki alerjen işaret kutusu; işaretlenince hemen kaydedilir.</summary>
public sealed partial class AlerjenSecimi(AlerjenModeli alerjen, bool secili) : ObservableObject
{
    public AlerjenModeli Alerjen { get; } = alerjen;

    [ObservableProperty]
    public partial bool SeciliMi { get; set; } = secili;
}

/// <summary>Ürün tablosundaki satır.</summary>
public sealed record UrunSatiri(UrunOzeti Model)
{
    public string Ad => Model.Ad;

    public string Kategori => Model.KategoriAdi;

    public string Fiyat => Model.Fiyat.ToString();

    public string Hazirlama => $"{Model.HazirlamaSuresiDakika} dk";

    public string Satis => Model.SatistaMi ? "Satışta" : "Satış dışı";

    public string Recete => Model.ReceteliMi ? "Var" : "Yok";

    public string Alerjenler => string.Join(", ", Model.Alerjenler);
}

/// <summary>
/// Ürünün bilgileri (ad, kategori, hazırlama süresi, açıklama) "Kaydet" ile kaydedilir. Fiyat, reçete, alerjenler
/// ve satış durumu ise kendi düğmeleriyle anında değişir; formdaki kaydedilmemiş yazıları etkilemez.
/// </summary>
public sealed partial class UrunFormu : KayitFormu
{
    public UrunFormu(UrunOzeti? urun, IReadOnlyList<Secenek> kategoriler, int? varsayilanKategoriId)
        : base(urun is null)
    {
        Urun = urun;
        Kategoriler = kategoriler;
        Ad = urun?.Ad ?? string.Empty;
        Kategori = kategoriler.FirstOrDefault(k => k.Id == (urun?.KategoriId ?? varsayilanKategoriId)) ?? kategoriler.FirstOrDefault();
        HazirlamaSuresi = urun?.HazirlamaSuresiDakika ?? 10;
        IlkHaliniKaydet();
    }

    public UrunOzeti? Urun { get; }

    public string Baslik => Urun?.Ad ?? "Yeni ürün";

    public IReadOnlyList<Secenek> Kategoriler { get; }

    [ObservableProperty]
    public partial string Ad { get; set; }

    [ObservableProperty]
    public partial Secenek? Kategori { get; set; }

    /// <summary>Ortalama hazırlama süresi; mutfakta bunu aşan ürün gecikmiş görünür.</summary>
    [ObservableProperty]
    public partial decimal? HazirlamaSuresi { get; set; }

    [ObservableProperty]
    public partial string Aciklama { get; set; } = string.Empty;

    /// <summary>Yalnızca yeni üründe; sonra "Fiyatı değiştir" ile değişir.</summary>
    [ObservableProperty]
    public partial string FiyatMetni { get; set; } = string.Empty;

    protected override object Degerler => (Ad, Kategori, HazirlamaSuresi, Aciklama, FiyatMetni);

    // ---- Ayrıntı (anında değişen bölümler)

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FiyatGosterimi), nameof(SatisMetni), nameof(SatisDugmesi), nameof(ReceteYok), nameof(FiyatGecmisi), nameof(FiyatGecmisiVar))]
    public partial UrunDetayi? Detay { get; private set; }

    [ObservableProperty]
    public partial IReadOnlyList<AlerjenSecimi> Alerjenler { get; private set; } = [];

    public IReadOnlyList<string> FiyatGecmisi => Detay?.FiyatGecmisi.Select(FiyatGecmisiBicimi.Yaz).ToList() ?? [];

    public bool FiyatGecmisiVar => FiyatGecmisi.Count > 0;

    public string FiyatGosterimi => Detay?.Ozet.Fiyat.ToString() ?? string.Empty;

    public string SatisMetni => Detay?.Ozet.SatistaMi == false ? "Satış dışı: sipariş ekranında görünmez." : "Satışta";

    public string SatisDugmesi => Detay?.Ozet.SatistaMi == false ? "Satışa aç" : "Satıştan kaldır";

    public bool ReceteYok => Detay is { Recete.Count: 0 };

    [ObservableProperty]
    public partial IReadOnlyList<MalzemeModeli> Malzemeler { get; private set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MiktarEtiketi))]
    public partial MalzemeModeli? EklenecekMalzeme { get; set; }

    [ObservableProperty]
    public partial decimal? EklenecekMiktar { get; set; }

    public string MiktarEtiketi => EklenecekMalzeme is { } m ? $"Porsiyon ({m.Birim.Kisaltma()})" : "Porsiyon";

    /// <summary>Ayrıntıyı (açılışta ve her anında değişiklikten sonra) gösterir.</summary>
    public void DetayiGoster(UrunDetayi detay, IReadOnlyList<AlerjenModeli> tumAlerjenler, IReadOnlyList<MalzemeModeli> malzemeler)
    {
        Detay = detay;
        var secili = detay.Alerjenler.Select(a => a.Id).ToHashSet();

        // İşaret kutuları yalnızca alerjen listesi değiştiyse yeniden oluşturulur; tıklanan kutu titremesin.
        if (Alerjenler.Select(a => a.Alerjen).SequenceEqual(tumAlerjenler))
        {
            foreach (var a in Alerjenler)
            {
                a.SeciliMi = secili.Contains(a.Alerjen.Id);
            }
        }
        else
        {
            Alerjenler = tumAlerjenler.Select(a => new AlerjenSecimi(a, secili.Contains(a.Id))).ToList();
        }
        Malzemeler = malzemeler;
    }

    public UrunBilgisi Bilgi() => new(Ad, Kategori?.Id ?? 0, (int)(HazirlamaSuresi ?? 0), string.IsNullOrWhiteSpace(Aciklama) ? null : Aciklama);
}

/// <summary>Ürünler: bilgiler, fiyat (geçmişiyle), reçete, alerjenler ve satış durumu.</summary>
public sealed partial class UrunlerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<UrunSatiri, UrunFormu>(baglam)
{
    private IReadOnlyList<Secenek> _kategoriler = [];

    [ObservableProperty]
    public partial IReadOnlyList<Secenek> KategoriSuzgeci { get; private set; } = [new(0, "Tüm kategoriler")];

    [ObservableProperty]
    public partial Secenek? SeciliKategori { get; set; }

    partial void OnSeciliKategoriChanged(Secenek? oldValue, Secenek? newValue)
    {
        if (oldValue is not null && newValue is not null)
        {
            YenileCommand.Execute(null);
        }
    }

    protected override async Task<IReadOnlyList<UrunSatiri>?> GetirAsync()
    {
        IReadOnlyList<KategoriModeli> kategoriler = [];
        IReadOnlyList<UrunOzeti> urunler = [];
        var kategoriId = SeciliKategori is { Id: > 0 } k ? k.Id : (int?)null;
        if (!await YurutAsync<MenuServisi>(async servis =>
            {
                kategoriler = await servis.KategorileriListeleAsync();
                urunler = await servis.UrunleriListeleAsync(kategoriId);
            }))
        {
            return null;
        }

        _kategoriler = kategoriler.Select(k => new Secenek(k.Id, k.Ad)).ToList();
        var seciliId = SeciliKategori?.Id ?? 0;
        KategoriSuzgeci = [new Secenek(0, "Tüm kategoriler"), .. _kategoriler];
        SeciliKategori = KategoriSuzgeci.FirstOrDefault(s => s.Id == seciliId) ?? KategoriSuzgeci[0];
        return urunler.Select(u => new UrunSatiri(u)).ToList();
    }

    protected override int Kimlik(UrunSatiri satir) => satir.Model.Id;

    protected override UrunFormu FormOlustur(UrunSatiri? satir)
    {
        var form = new UrunFormu(satir?.Model, _kategoriler, SeciliKategori is { Id: > 0 } k ? k.Id : null);
        if (satir is not null)
        {
            _ = DetayiGetirAsync(form);
        }

        return form;
    }

    private async Task DetayiGetirAsync(UrunFormu form)
    {
        UrunDetayi? detay = null;
        IReadOnlyList<AlerjenModeli> alerjenler = [];
        IReadOnlyList<MalzemeModeli> malzemeler = [];
        if (await YurutAsync<MenuServisi>(async servis =>
            {
                detay = await servis.UrunGetirAsync(form.Urun!.Id);
                alerjenler = await servis.AlerjenleriListeleAsync();
            })
            && await YurutAsync<StokServisi>(async servis => malzemeler = await servis.MalzemeleriListeleAsync()))
        {
            form.DetayiGoster(detay!, alerjenler, malzemeler);
        }
    }

    protected override async Task<int?> FormuKaydetAsync(UrunFormu form)
    {
        if (form.YeniMi && !Para.TryParse(form.FiyatMetni, out _))
        {
            HataMesaji = "Geçerli bir fiyat yazın (ör. 350 ya da 349,90).";
            return null;
        }

        UrunDetayi? sonuc = null;
        var basarili = await YurutAsync<MenuServisi>(async servis => sonuc = form.Urun is { } urun
            ? await servis.UrunGuncelleAsync(urun.Id, form.Bilgi())
            : await servis.UrunEkleAsync(form.Bilgi(), Para.TryParse(form.FiyatMetni, out var fiyat) ? fiyat : Para.Sifir));
        return basarili ? sonuc!.Ozet.Id : null;
    }

    // ---- Anında değişen bölümler: her biri sonrası ayrıntı (ve form temizse liste) yenilenir.

    private async Task AnindaAsync(Func<MenuServisi, Task> islem, string mesaj)
    {
        if (Form is not { Urun: not null } form || !await YurutAsync(islem, mesaj))
        {
            return;
        }

        await ListeyiYenileAsync();
        await DetayiGetirAsync(form);
    }

    [RelayCommand]
    private async Task FiyatDegistirAsync()
    {
        if (Form?.Detay is not { } detay)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new FiyatKartiViewModel(detay.Ozet.Ad, detay.Ozet.Fiyat));
        if (sonuc is not null)
        {
            await AnindaAsync(servis => servis.FiyatDegistirAsync(detay.Ozet.Id, sonuc.YeniFiyat), $"Yeni fiyat: {sonuc.YeniFiyat}");
        }
    }

    [RelayCommand]
    private Task SatisDurumuDegistirAsync()
    {
        if (Form?.Detay?.Ozet is not { } urun)
        {
            return Task.CompletedTask;
        }

        return AnindaAsync(
            servis => servis.SatisDurumunuDegistirAsync(urun.Id, !urun.SatistaMi),
            urun.SatistaMi ? $"{urun.Ad} satıştan kaldırıldı." : $"{urun.Ad} satışa açıldı.");
    }

    [RelayCommand]
    private Task AlerjenDegistiAsync()
    {
        if (Form is not { Urun: { } urun } form)
        {
            return Task.CompletedTask;
        }

        var idler = form.Alerjenler.Where(a => a.SeciliMi).Select(a => a.Alerjen.Id).ToList();
        return AnindaAsync(servis => servis.AlerjenleriAyarlaAsync(urun.Id, idler), "Alerjenler kaydedildi.");
    }

    [RelayCommand]
    private Task ReceteyeEkleAsync()
    {
        if (Form is not { Urun: { } urun, EklenecekMalzeme: { } malzeme, EklenecekMiktar: { } miktar })
        {
            HataMesaji = "Reçeteye eklemek için malzeme ve porsiyon miktarını seçin.";
            return Task.CompletedTask;
        }

        return AnindaAsync(servis => servis.ReceteyeEkleVeyaGuncelleAsync(urun.Id, malzeme.Id, miktar), $"Reçete: {malzeme.Ad} kaydedildi.");
    }

    /// <summary>Reçete satırını düzenlemek için ekleme alanına taşır.</summary>
    [RelayCommand]
    private void ReceteSatiriDuzenle(ReceteSatiri satir)
    {
        if (Form is { } form)
        {
            form.EklenecekMalzeme = form.Malzemeler.FirstOrDefault(m => m.Id == satir.MalzemeId);
            form.EklenecekMiktar = satir.Miktar;
        }
    }

    [RelayCommand]
    private Task RecetedenCikarAsync(ReceteSatiri satir)
    {
        return Form?.Urun is not { } urun
            ? Task.CompletedTask
            : AnindaAsync(servis => servis.RecetedenCikarAsync(urun.Id, satir.MalzemeId), $"Reçeteden çıkarıldı: {satir.MalzemeAdi}");
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Urun is not { } urun
            ? Task.CompletedTask
            : OnaylayipYapAsync<MenuServisi>(
                $"{urun.Ad} menüden kaldırılsın mı?",
                "Ürün menüden ve sipariş ekranından kalkar; geçmiş siparişlerde ve raporlarda adıyla görünmeye devam eder.",
                "Menüden kaldır",
                servis => servis.UrunSilAsync(urun.Id),
                $"{urun.Ad} menüden kaldırıldı.");
    }
}

/// <summary>Fiyat geçmişi satırının ekrandaki yazılışı.</summary>
public static class FiyatGecmisiBicimi
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Yaz(FiyatDegisikligi d) =>
        $"{YerelSaat.Cevir(d.Zaman).ToString("dd.MM.yyyy", Turkce)} · {d.EskiFiyat} → {d.YeniFiyat} ({(d.DegisimYuzdesi >= 0 ? "+" : "−")}%{Math.Abs(d.DegisimYuzdesi):0.#})";
}

public sealed partial class KategoriFormu : KayitFormu
{
    public KategoriFormu(KategoriModeli? kategori, int yeniSiraNo)
        : base(kategori is null)
    {
        Kategori = kategori;
        Ad = kategori?.Ad ?? string.Empty;
        SiraNo = kategori?.SiraNo ?? yeniSiraNo;
        Aciklama = kategori?.Aciklama ?? string.Empty;
        IlkHaliniKaydet();
    }

    public KategoriModeli? Kategori { get; }

    public string Baslik => Kategori?.Ad ?? "Yeni kategori";

    public string UrunMetni => Kategori is null ? string.Empty : $"Bu kategoride {Kategori.UrunSayisi} ürün var.";

    [ObservableProperty]
    public partial string Ad { get; set; }

    /// <summary>Sipariş ekranındaki sekme sırası.</summary>
    [ObservableProperty]
    public partial decimal? SiraNo { get; set; }

    [ObservableProperty]
    public partial string Aciklama { get; set; }

    protected override object Degerler => (Ad, SiraNo, Aciklama);
}

public sealed partial class KategorilerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<KategoriModeli, KategoriFormu>(baglam)
{
    protected override async Task<IReadOnlyList<KategoriModeli>?> GetirAsync()
    {
        IReadOnlyList<KategoriModeli>? liste = null;
        await YurutAsync<MenuServisi>(async servis => liste = await servis.KategorileriListeleAsync());
        return liste;
    }

    protected override int Kimlik(KategoriModeli satir) => satir.Id;

    protected override KategoriFormu FormOlustur(KategoriModeli? satir) =>
        new(satir, Satirlar.Count == 0 ? 1 : Satirlar.Max(k => k.SiraNo) + 1);

    protected override async Task<int?> FormuKaydetAsync(KategoriFormu form)
    {
        var aciklama = string.IsNullOrWhiteSpace(form.Aciklama) ? null : form.Aciklama;
        var siraNo = (int)(form.SiraNo ?? 0);
        int? id = form.Kategori?.Id;
        var basarili = await YurutAsync<MenuServisi>(async servis =>
        {
            if (id is { } varOlan)
            {
                await servis.KategoriGuncelleAsync(varOlan, form.Ad, siraNo, aciklama);
            }
            else
            {
                id = (await servis.KategoriEkleAsync(form.Ad, siraNo, aciklama)).Id;
            }
        });
        return basarili ? id : null;
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Kategori is not { } kategori
            ? Task.CompletedTask
            : OnaylayipYapAsync<MenuServisi>(
                $"{kategori.Ad} silinsin mi?",
                "Yalnızca ürünü olmayan kategori silinebilir.",
                "Sil",
                servis => servis.KategoriSilAsync(kategori.Id),
                $"{kategori.Ad} silindi.");
    }
}

public sealed partial class AlerjenFormu : KayitFormu
{
    public AlerjenFormu(AlerjenModeli? alerjen)
        : base(alerjen is null)
    {
        Alerjen = alerjen;
        Ad = alerjen?.Ad ?? string.Empty;
        IlkHaliniKaydet();
    }

    public AlerjenModeli? Alerjen { get; }

    public string Baslik => Alerjen?.Ad ?? "Yeni alerjen";

    [ObservableProperty]
    public partial string Ad { get; set; }

    protected override object Degerler => Ad;
}

public sealed partial class AlerjenlerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<AlerjenModeli, AlerjenFormu>(baglam)
{
    protected override async Task<IReadOnlyList<AlerjenModeli>?> GetirAsync()
    {
        IReadOnlyList<AlerjenModeli>? liste = null;
        await YurutAsync<MenuServisi>(async servis => liste = await servis.AlerjenleriListeleAsync());
        return liste;
    }

    protected override int Kimlik(AlerjenModeli satir) => satir.Id;

    protected override AlerjenFormu FormOlustur(AlerjenModeli? satir) => new(satir);

    protected override async Task<int?> FormuKaydetAsync(AlerjenFormu form)
    {
        int? id = form.Alerjen?.Id;
        var basarili = await YurutAsync<MenuServisi>(async servis =>
        {
            if (id is { } varOlan)
            {
                await servis.AlerjenAdiniDegistirAsync(varOlan, form.Ad);
            }
            else
            {
                id = (await servis.AlerjenEkleAsync(form.Ad)).Id;
            }
        });
        return basarili ? id : null;
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Alerjen is not { } alerjen
            ? Task.CompletedTask
            : OnaylayipYapAsync<MenuServisi>(
                $"{alerjen.Ad} silinsin mi?",
                "Bir üründe kullanılan alerjen silinemez; önce ürünlerden kaldırın.",
                "Sil",
                servis => servis.AlerjenSilAsync(alerjen.Id),
                $"{alerjen.Ad} silindi.");
    }
}
