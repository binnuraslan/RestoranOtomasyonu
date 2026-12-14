using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Stok;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Yonetim;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Kabuğun içindeki sayfaların, kabuğun içerik alanında başka bir sayfaya geçmek için kullandığı arayüz.</summary>
public interface IKabuk
{
    /// <summary>İçerik alanında <paramref name="sayfa"/>'yı gösterir (ör. salon planından bir masanın siparişine).</summary>
    void Git(ViewModelBase sayfa);

    /// <summary>Menüde seçili bölümün ana sayfasına döner (ör. siparişten salon planına).</summary>
    void BolumeDon();

    /// <summary>Menüdeki "Stok" yanındaki kritik malzeme sayısını yeniler (ör. mal girişinden sonra).</summary>
    void StokUyarisiniYenile();
}

/// <summary>Sol menüdeki bir bölüm. Yalnızca <see cref="Yetki"/>'si olan personele gösterilir.</summary>
public sealed record MenuOgesi(string Baslik, Yetki Yetki, Func<IServiceProvider, IKabuk, ViewModelBase> Olustur);

/// <summary>Menüdeki bir bölümün düğmesi.</summary>
public sealed partial class MenuDugmesi(MenuOgesi oge) : ObservableObject
{
    public MenuOgesi Oge { get; } = oge;

    public string Baslik => Oge.Baslik;

    [ObservableProperty]
    public partial bool SeciliMi { get; set; }

    /// <summary>Başlığın yanında gösterilen sayı (ör. kritik malzeme sayısı); yoksa <c>null</c>.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RozetVar))]
    public partial string? Rozet { get; set; }

    public bool RozetVar => Rozet is not null;
}

/// <summary>
/// Girişten sonraki ana ekran: üstte bordo şerit (restoran adı, saat, personel, parola, çıkış), solda personelin
/// yetkilerine göre süzülmüş menü, sağda seçilen bölümün sayfası.
/// </summary>
/// <remarks>
/// Menünün yetkiye göre süzülmesi yalnızca kolaylık içindir; asıl yetki denetimi her işlemde iş katmanında yapılır.
/// </remarks>
public sealed partial class KabukViewModel : SayfaViewModel, IKabuk, ISayfaYasamDongusu
{
    private readonly IServiceProvider _servisler;
    private readonly MenuDugmesi? _stokDugmesi;
    private DispatcherTimer? _stokZamanlayici;
    private bool _stokSorgulaniyor;
    private bool _gorunur;

    public KabukViewModel(SayfaBaglami baglam, IServiceProvider servisler, SaatGostergesi saat, AktifKullanici personel)
        : base(baglam)
    {
        _servisler = servisler;
        Saat = saat;
        Personel = personel;
        MenuDugmeleri = TumBolumler.Where(oge => personel.YetkisiVarMi(oge.Yetki)).Select(oge => new MenuDugmesi(oge)).ToList();
        _stokDugmesi = MenuDugmeleri.FirstOrDefault(d => d.Oge.Yetki == Yetki.StokYonetimi);
        BolumAc(MenuDugmeleri.FirstOrDefault());
    }

    /// <summary>Menüdeki bölümler, görünme sırasıyla. Personel yalnızca yetkisi olanları görür.</summary>
    public static IReadOnlyList<MenuOgesi> TumBolumler { get; } =
    [
        new("Salon", Yetki.SiparisYonetimi, (servisler, kabuk) => ActivatorUtilities.CreateInstance<SalonViewModel>(servisler, kabuk)),
        new("Mutfak", Yetki.MutfakIslemleri, (servisler, _) => ActivatorUtilities.CreateInstance<MutfakViewModel>(servisler)),
        new("Kasa", Yetki.OdemeAlma, (servisler, _) => ActivatorUtilities.CreateInstance<KasaViewModel>(servisler)),
        new("Rezervasyonlar", Yetki.RezervasyonYonetimi, (servisler, _) => new RezervasyonlarViewModel(
            Olustur<GunlukRezervasyonlarViewModel>(servisler), Olustur<MusterilerViewModel>(servisler))),
        new("Menü", Yetki.MenuYonetimi, (servisler, _) => new MenuYonetimiViewModel(
            Olustur<UrunlerViewModel>(servisler), Olustur<KategorilerViewModel>(servisler), Olustur<AlerjenlerViewModel>(servisler))),
        new("Stok", Yetki.StokYonetimi, (servisler, kabuk) => new StokYonetimiViewModel(
            Olustur<MalzemelerViewModel>(servisler, kabuk), Olustur<SayimViewModel>(servisler, kabuk), Olustur<TedarikcilerViewModel>(servisler))),
        new("Personel", Yetki.PersonelYonetimi, (servisler, _) => Olustur<PersonelViewModel>(servisler)),
        new("Salon düzeni", Yetki.SalonYonetimi, (servisler, _) => new SalonDuzeniViewModel(
            Olustur<MasalarViewModel>(servisler), Olustur<BolgelerViewModel>(servisler))),
        new("İşlem günlüğü", Yetki.IslemGunlugu, (servisler, _) => Olustur<IslemGunluguViewModel>(servisler)),
        new("Raporlar", Yetki.Raporlar, (servisler, _) => Olustur<RaporlarViewModel>(servisler)),
        Yapimda("Yapay zeka asistanı", Yetki.YapayZekaAsistani, "Yönetici asistanı ve gün sonu yorumu"),
    ];

    public SaatGostergesi Saat { get; }

    public AktifKullanici Personel { get; }

    public string RestoranAdi => Marka.RestoranAdi;

    public string PersonelBilgisi => $"{Personel.AdSoyad} · {Personel.RolAdi}";

    public IReadOnlyList<MenuDugmesi> MenuDugmeleri { get; }

    /// <summary>Seçili bölüm; menü dışı bir sayfada (parola değiştirme) <c>null</c>.</summary>
    public MenuDugmesi? SeciliBolum { get; private set; }

    [ObservableProperty]
    public partial ViewModelBase? Icerik { get; private set; }

    partial void OnIcerikChanged(ViewModelBase? oldValue, ViewModelBase? newValue)
    {
        if (_gorunur)
        {
            (oldValue as ISayfaYasamDongusu)?.Gizlendi();
            (newValue as ISayfaYasamDongusu)?.Gosterildi();
        }
    }

    public void Gosterildi()
    {
        _gorunur = true;
        (Icerik as ISayfaYasamDongusu)?.Gosterildi();
        if (_stokDugmesi is not null)
        {
            _stokZamanlayici ??= new DispatcherTimer(StokUyariAraligi, DispatcherPriority.Background, (_, _) => StokUyarisiniYenile());
            _stokZamanlayici.Start();
            StokUyarisiniYenile();
        }
    }

    public void Gizlendi()
    {
        _gorunur = false;
        _stokZamanlayici?.Stop();
        (Icerik as ISayfaYasamDongusu)?.Gizlendi();
    }

    /// <summary>Siparişler stoğu düşürdüğü için kritik malzeme sayısı bu aralıkla da yenilenir.</summary>
    public static readonly TimeSpan StokUyariAraligi = TimeSpan.FromMinutes(1);

    public async void StokUyarisiniYenile()
    {
        if (_stokDugmesi is not { } dugme || _stokSorgulaniyor)
        {
            return;
        }

        _stokSorgulaniyor = true;
        try
        {
            IReadOnlyList<MalzemeModeli> kritikler = [];
            var (basarili, _) = await DeneAsync<StokServisi>(async servis => kritikler = await servis.MalzemeleriListeleAsync(yalnizcaKritikler: true));
            if (basarili)
            {
                dugme.Rozet = kritikler.Count > 0 ? kritikler.Count.ToString() : null;
            }
        }
        finally
        {
            _stokSorgulaniyor = false;
        }
    }

    public void Git(ViewModelBase sayfa)
    {
        Icerik = sayfa;
    }

    public void BolumeDon()
    {
        BolumAc(SeciliBolum);
    }

    /// <summary>Menüden bölüm seçer. Zaten seçili bölüme basılırsa o bölümün ana sayfasına dönülür.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task BolumSecAsync(MenuDugmesi dugme)
    {
        if (await AyrilabilirMiAsync())
        {
            BolumAc(dugme);
        }
    }

    [RelayCommand]
    private async Task ParolamiDegistirAsync()
    {
        if (Icerik is ParolaDegistirViewModel || !await AyrilabilirMiAsync())
        {
            return;
        }

        var onceki = SeciliBolum;
        var sayfa = ActivatorUtilities.CreateInstance<ParolaDegistirViewModel>(_servisler);
        sayfa.IstegeBagliAc(() => BolumAc(onceki));

        // Menüde hiçbir bölüm seçili görünmesin; vazgeçince ya da kaydedince önceki bölüme dönülür.
        Isaretle(null);
        Icerik = sayfa;
    }

    /// <summary>Oturum kapanınca <see cref="OturumYonlendirici"/> giriş ekranını açar.</summary>
    [RelayCommand]
    private async Task CikisYapAsync()
    {
        if (await AyrilabilirMiAsync())
        {
            await YurutAsync<GirisServisi>(servis => servis.CikisYapAsync());
        }
    }

    private Task<bool> AyrilabilirMiAsync()
    {
        return Icerik is IAyrilmaDenetimi sayfa ? sayfa.AyrilabilirMiAsync() : Task.FromResult(true);
    }

    private void BolumAc(MenuDugmesi? dugme)
    {
        if (dugme is not null)
        {
            Isaretle(dugme);
            Icerik = dugme.Oge.Olustur(_servisler, this);
        }
    }

    private void Isaretle(MenuDugmesi? secili)
    {
        SeciliBolum = secili;
        foreach (var dugme in MenuDugmeleri)
        {
            dugme.SeciliMi = dugme == secili;
        }
    }

    private static T Olustur<T>(IServiceProvider servisler, params object[] ekler)
        where T : notnull
    {
        return ActivatorUtilities.CreateInstance<T>(servisler, ekler);
    }

    private static MenuOgesi Yapimda(string baslik, Yetki yetki, string aciklama)
    {
        return new MenuOgesi(baslik, yetki, (_, _) => new YapimdaViewModel(baslik, aciklama));
    }
}
