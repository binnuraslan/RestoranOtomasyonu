using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Kabuğun içindeki sayfaların, kabuğun içerik alanında başka bir sayfaya geçmek için kullandığı arayüz.</summary>
public interface IKabuk
{
    /// <summary>İçerik alanında <paramref name="sayfa"/>'yı gösterir (ör. salon planından bir masanın siparişine).</summary>
    void Git(ViewModelBase sayfa);

    /// <summary>Menüde seçili bölümün ana sayfasına döner (ör. siparişten salon planına).</summary>
    void BolumeDon();
}

/// <summary>Sol menüdeki bir bölüm. Yalnızca <see cref="Yetki"/>'si olan personele gösterilir.</summary>
public sealed record MenuOgesi(string Baslik, Yetki Yetki, Func<IServiceProvider, IKabuk, ViewModelBase> Olustur);

/// <summary>
/// Girişten sonraki ana ekran: üstte bordo şerit (restoran adı, saat, personel, parola, çıkış), solda personelin
/// yetkilerine göre süzülmüş menü, sağda seçilen bölümün sayfası.
/// </summary>
/// <remarks>
/// Menünün yetkiye göre süzülmesi yalnızca kolaylık içindir; asıl yetki denetimi her işlemde iş katmanında yapılır.
/// </remarks>
public sealed partial class KabukViewModel : SayfaViewModel, IKabuk
{
    private readonly IServiceProvider _servisler;

    public KabukViewModel(SayfaBaglami baglam, IServiceProvider servisler, SaatGostergesi saat, AktifKullanici personel)
        : base(baglam)
    {
        _servisler = servisler;
        Saat = saat;
        Personel = personel;
        MenuOgeleri = TumBolumler.Where(oge => personel.YetkisiVarMi(oge.Yetki)).ToList();
        SeciliOge = MenuOgeleri.FirstOrDefault();
    }

    /// <summary>Menüdeki bölümler, görünme sırasıyla. Personel yalnızca yetkisi olanları görür.</summary>
    public static IReadOnlyList<MenuOgesi> TumBolumler { get; } =
    [
        Yapimda("Salon", Yetki.SiparisYonetimi, "Masa durumları ve sipariş ekranı"),
        Yapimda("Mutfak", Yetki.MutfakIslemleri, "Mutfağa gelen siparişlerin fişleri"),
        Yapimda("Kasa", Yetki.OdemeAlma, "Açık hesaplar ve ödeme alma"),
        Yapimda("Rezervasyonlar", Yetki.RezervasyonYonetimi, "Günlük rezervasyon listesi ve müşteriler"),
        Yapimda("Menü", Yetki.MenuYonetimi, "Kategori, ürün, fiyat, alerjen ve reçeteler"),
        Yapimda("Stok", Yetki.StokYonetimi, "Malzemeler, stok girişi, fire, sayım ve tedarikçiler"),
        Yapimda("Personel", Yetki.PersonelYonetimi, "Personel hesapları ve geçici parolalar"),
        Yapimda("Salon düzeni", Yetki.SalonYonetimi, "Bölge ve masa tanımları"),
        Yapimda("İşlem günlüğü", Yetki.IslemGunlugu, "Kritik işlemlerin kaydı"),
        Yapimda("Raporlar", Yetki.Raporlar, "Satış, stok ve personel raporları"),
        Yapimda("Yapay zeka asistanı", Yetki.YapayZekaAsistani, "Yönetici asistanı ve gün sonu yorumu"),
    ];

    public SaatGostergesi Saat { get; }

    public AktifKullanici Personel { get; }

    public string RestoranAdi => Marka.RestoranAdi;

    public string PersonelBilgisi => $"{Personel.AdSoyad} · {Personel.RolAdi}";

    public IReadOnlyList<MenuOgesi> MenuOgeleri { get; }

    [ObservableProperty]
    public partial MenuOgesi? SeciliOge { get; set; }

    [ObservableProperty]
    public partial ViewModelBase? Icerik { get; private set; }

    partial void OnSeciliOgeChanged(MenuOgesi? value)
    {
        if (value is not null)
        {
            Icerik = value.Olustur(_servisler, this);
        }
    }

    public void Git(ViewModelBase sayfa)
    {
        Icerik = sayfa;
    }

    public void BolumeDon()
    {
        if (SeciliOge is { } oge)
        {
            Icerik = oge.Olustur(_servisler, this);
        }
    }

    [RelayCommand]
    private void ParolamiDegistir()
    {
        var onceki = SeciliOge;
        var sayfa = ActivatorUtilities.CreateInstance<ParolaDegistirViewModel>(_servisler);
        sayfa.IstegeBagliAc(() =>
        {
            SeciliOge = null;
            SeciliOge = onceki;
        });

        // Menüde hiçbir bölüm seçili görünmesin; vazgeçince ya da kaydedince önceki bölüme dönülür.
        SeciliOge = null;
        Icerik = sayfa;
    }

    /// <summary>Oturum kapanınca <see cref="OturumYonlendirici"/> giriş ekranını açar.</summary>
    [RelayCommand]
    private Task CikisYapAsync()
    {
        return YurutAsync<GirisServisi>(servis => servis.CikisYapAsync());
    }

    private static MenuOgesi Yapimda(string baslik, Yetki yetki, string aciklama)
    {
        return new MenuOgesi(baslik, yetki, (_, _) => new YapimdaViewModel(baslik, aciklama));
    }
}
