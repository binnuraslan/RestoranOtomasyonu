using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Odemeler;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Kasanın solundaki listede bir açık hesap; seçilince sağda ayrıntısı gösterilir.</summary>
public sealed partial class HesapKarti(SiparisDetayi hesap, TimeProvider saat) : GuncellenenOge<SiparisDetayi>(hesap)
{
    [ObservableProperty]
    public partial bool SeciliMi { get; set; }

    public string MasaAdi => Model.MasaAdi;

    public string Baslik => $"{Model.MasaAdi} · {Model.BolgeAdi}";

    public string Kalan => Model.KalanTutar.ToString();

    public string KisiVeSure => $"{Model.KisiSayisi} kişi · {Sureler.Yaz(saat.GetUtcNow().UtcDateTime - Model.AcilisZamani)}";

    public string GarsonMetni => $"{Model.KisiSayisi} kişi · {Model.GarsonAdi} · açılış {Sureler.Saat(Model.AcilisZamani)}";

    public bool HesapIstendiMi => Model.HesapIstendiMi;

    public IReadOnlyList<HesapSatiri> Kalemler => Model.Kalemler
        .Where(k => k.Durum != KalemDurumu.IptalEdildi)
        .Select(k => new HesapSatiri($"{k.Adet} × {k.UrunAdi}", k.Tutar.ToString(), k.Durum == KalemDurumu.Beklemede))
        .ToList();

    public bool KalemYok => Kalemler.Count == 0;

    public string AraToplam => Model.AraToplam.ToString();

    public bool IndirimVar => Model.IndirimAciklamasi is not null;

    public string IndirimMetni => Model.IndirimAciklamasi ?? string.Empty;

    public string IndirimTutari => $"−{Model.IndirimTutari}";

    public string Toplam => Model.ToplamTutar.ToString();

    public IReadOnlyList<string> Odemeler => Model.Odemeler
        .Select(o => $"{Sureler.Saat(o.Zaman)} · {o.FisAciklamasi}")
        .ToList();

    public bool OdemeVar => Model.Odemeler.Count > 0;

    public bool GonderilmemisVar => Model.GonderilmemisKalemVarMi;

    /// <summary>Ödenecek tutar kaldı mı? Kalmadıysa (ör. tamamı ikram) hesap ödemesiz kapatılır.</summary>
    public bool OdenecekVar => !Model.KalanTutar.SifirMi;

    public bool OdemesizKapatilabilirMi => !OdenecekVar && !KalemYok;
}

/// <summary>Hesaptaki bir ürün satırı.</summary>
public sealed record HesapSatiri(string Metin, string Tutar, bool GonderilmediMi);

/// <summary>Az önce kapanan hesabın özeti; kasiyer para üstünü ve fişi buradan görür.</summary>
public sealed record KapananHesap(SiparisDetayi Hesap, Para? ParaUstu)
{
    public string Metin => ParaUstu is { SifirMi: false } ust
        ? $"{Hesap.MasaAdi} hesabı kapandı · Para üstü {ust}"
        : $"{Hesap.MasaAdi} hesabı kapandı.";
}

/// <summary>
/// Kasa: solda açık hesaplar (hesabı isteyenler üstte), sağda seçilen hesabın ayrıntısı ve ödeme paneli.
/// Hesap tek seferde, parça parça ya da kişi sayısına eşit bölünerek ödenebilir.
/// </summary>
public sealed partial class KasaViewModel(SayfaBaglami baglam) : HesapSayfasiViewModel(baglam)
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Kasiyer tutarı elle değiştirdi mi? Değiştirdiyse yenileme, yazdığının üstüne yazmaz.</summary>
    private bool _tutarElleYazildi;

    /// <summary>Tutarı program mı yazıyor (elle yazmadan ayırt etmek için)?</summary>
    private bool _tutarYaziliyor;

    public ObservableCollection<HesapKarti> Hesaplar { get; } = [];

    [ObservableProperty]
    public partial string Ozet { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool HesapYok { get; private set; }

    // ----------------------------------------------------------- Seçili hesap

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SeciliVar), nameof(SecimBekleniyor))]
    public partial HesapKarti? SeciliHesap { get; private set; }

    public bool SeciliVar => SeciliHesap is not null;

    public bool SecimBekleniyor => SeciliHesap is null && !HesapYok;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KapananVar))]
    public partial KapananHesap? SonKapanan { get; private set; }

    public bool KapananVar => SonKapanan is not null;

    // ----------------------------------------------------------- Ödeme alanları

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KartMi))]
    public partial bool NakitMi { get; private set; } = true;

    public bool KartMi => !NakitMi;

    /// <summary>Bu ödemeyle hesaptan düşülecek tutar.</summary>
    [ObservableProperty]
    public partial string TutarMetni { get; set; } = string.Empty;

    /// <summary>Müşterinin verdiği nakit; boşsa tam tutar verilmiş sayılır.</summary>
    [ObservableProperty]
    public partial string AlinanMetni { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int BolunecekKisi { get; private set; } = 2;

    /// <summary>Hesap bölünüyorsa ödemesi alınmamış kişi sayısı; bölünmüyorsa 0.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BolunuyorMu))]
    public partial int KalanKisi { get; private set; }

    public bool BolunuyorMu => KalanKisi > 0;

    public string BolmeMetni => $"Bölünüyor: ödeyecek {KalanKisi} kişi kaldı.";

    public IReadOnlyList<int> Banknotlar { get; } = [50, 100, 200, 500, 1000];

    public string ParaUstuMetni => OdemeyiOku() is { Hata: null, Alinan: var alinan, Tutar: var tutar } ? (alinan - tutar).ToString() : "—";

    /// <summary>Yazılan tutarlardaki hata; yoksa <c>null</c>.</summary>
    public string? OdemeHatasi => SeciliHesap is null ? null : OdemeyiOku().Hata;

    public string OdemeDugmesi => NakitMi ? "Nakit ödeme al" : "Kartla ödeme al";

    partial void OnTutarMetniChanged(string value)
    {
        if (!_tutarYaziliyor)
        {
            _tutarElleYazildi = true;
            KalanKisi = 0;
        }

        OdemeDegisti();
    }

    partial void OnAlinanMetniChanged(string value)
    {
        OdemeDegisti();
    }

    partial void OnNakitMiChanged(bool value)
    {
        OdemeDegisti();
    }

    partial void OnKalanKisiChanged(int value)
    {
        OnPropertyChanged(nameof(BolmeMetni));
    }

    // ----------------------------------------------------------- Yenileme

    protected override async Task<string?> VerileriGetirAsync()
    {
        IReadOnlyList<SiparisDetayi> liste = [];
        var (basarili, hata) = await DeneAsync<OdemeServisi>(async servis => liste = await servis.AcikHesaplariListeleAsync());
        if (!basarili)
        {
            return hata;
        }

        var secili = SeciliHesap;
        Hesaplar.Esitle(liste, h => h.Id, h => new HesapKarti(h, Baglam.Saat));
        OzetiYaz();
        if (secili is not null && !Hesaplar.Contains(secili))
        {
            // Başka bir kasada kapatıldı ya da garson siparişi iptal etti.
            Baglam.Kaplama.Kapat();
            Baglam.Bildirimler.Goster($"{secili.MasaAdi} hesabı artık açık değil.");
            Sec(null);
        }
        else
        {
            SeciliGuncellendi();
        }

        return null;
    }

    /// <summary>İndirim gibi bir işlemden dönen güncel hesabı gösterir.</summary>
    protected override void Goster(SiparisDetayi detay)
    {
        if (Hesaplar.FirstOrDefault(h => h.Model.Id == detay.Id) is not { } kart)
        {
            return;
        }

        if (detay.AcikMi)
        {
            kart.Guncelle(detay);
            SeciliGuncellendi();
        }
        else
        {
            Hesaplar.Remove(kart);
            Sec(null);
        }

        OzetiYaz();
    }

    private void OzetiYaz()
    {
        HesapYok = Hesaplar.Count == 0;
        OnPropertyChanged(nameof(SecimBekleniyor));
        Ozet = HesapYok
            ? string.Empty
            : $"{Hesaplar.Count} açık hesap · {Para.Topla(Hesaplar.Select(h => h.Model.KalanTutar))}";
    }

    // ----------------------------------------------------------- Seçim

    [RelayCommand]
    private void HesapSec(HesapKarti kart)
    {
        SonKapanan = null;
        HataMesaji = null;
        Sec(kart);
    }

    private void Sec(HesapKarti? kart)
    {
        foreach (var hesap in Hesaplar)
        {
            hesap.SeciliMi = hesap == kart;
        }

        SeciliHesap = kart;
        NakitMi = true;
        BolunecekKisi = Math.Clamp(kart?.Model.KisiSayisi ?? 2, 2, HesapBolucu.EnFazlaKisi);
        OdemeyiSifirla();
        KomutlariGuncelle();
    }

    /// <summary>Seçili hesabın tutarı değişmiş olabilir (ör. garson ürün ekledi).</summary>
    private void SeciliGuncellendi()
    {
        if (SeciliHesap is not null && !_tutarElleYazildi)
        {
            TutariYaz();
        }

        OdemeDegisti();
        KomutlariGuncelle();
    }

    // ----------------------------------------------------------- Ödeme paneli

    [RelayCommand]
    private void YontemSec(string yontem)
    {
        NakitMi = yontem == "Nakit";
    }

    /// <summary>Kalan tutarın tamamı ödenecek; bölme varsa kalkar.</summary>
    [RelayCommand]
    private void Tamami()
    {
        OdemeyiSifirla();
    }

    [RelayCommand]
    private void KisiArtir()
    {
        BolunecekKisi = Math.Min(BolunecekKisi + 1, HesapBolucu.EnFazlaKisi);
    }

    [RelayCommand]
    private void KisiAzalt()
    {
        BolunecekKisi = Math.Max(BolunecekKisi - 1, 2);
    }

    /// <summary>Kalan tutarı eşit böler; her ödemeden sonra sıradaki kişinin payı kendiliğinden yazılır.</summary>
    [RelayCommand]
    private void EsitBol()
    {
        OdemeyiSifirla();
        KalanKisi = BolunecekKisi;
        TutariYaz();
    }

    /// <summary>Müşterinin verdiği banknotu alınan paraya ekler (ör. 200 + 200 + 50).</summary>
    [RelayCommand]
    private void BanknotEkle(int deger)
    {
        Para.TryParse(AlinanMetni, out var onceki);
        AlinanMetni = Yaz(onceki + new Para(deger));
    }

    [RelayCommand]
    private void AlinaniTemizle()
    {
        AlinanMetni = string.Empty;
    }

    private bool OdemeAlinabilirMi()
    {
        return SeciliHesap is not null && OdemeyiOku().Hata is null;
    }

    [RelayCommand(CanExecute = nameof(OdemeAlinabilirMi))]
    private async Task OdemeAlAsync()
    {
        var hesap = SeciliHesap!.Model;
        var (tutar, alinan, _) = OdemeyiOku();
        var nakit = NakitMi;
        var kalan = hesap.KalanTutar - tutar;
        var satirlar = new List<string>();
        if (nakit)
        {
            satirlar.Add($"Alınan {alinan} · Para üstü {alinan - tutar}");
        }

        satirlar.Add(kalan.SifirMi ? "Hesap kapanacak ve masa boşalacak." : $"Hesapta {kalan} kalacak.");
        satirlar.Add("Alınan ödeme geri alınamaz.");
        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            $"{hesap.MasaAdi} · {(nakit ? "Nakit" : "Kart")} {tutar}",
            string.Join("\n", satirlar),
            "Ödemeyi al"));
        if (yanit is null)
        {
            return;
        }

        Para? paraUstu = null;
        var bolunuyordu = KalanKisi;
        SiparisDetayi? sonuc = null;
        var alindi = await IslemAsync<OdemeServisi>(async servis =>
        {
            var odeme = nakit
                ? await servis.NakitOdemeAlAsync(hesap.Id, tutar, alinan)
                : await servis.KartOdemeAlAsync(hesap.Id, tutar);
            paraUstu = odeme.ParaUstu;
            return sonuc = odeme.Siparis;
        });
        if (!alindi)
        {
            return;
        }

        if (!sonuc!.AcikMi)
        {
            SonKapanan = new KapananHesap(sonuc, paraUstu);
            return;
        }

        Baglam.Bildirimler.Goster(paraUstu is { SifirMi: false } ust ? $"{tutar} alındı · Para üstü {ust}" : $"{tutar} alındı.");
        OdemeyiSifirla();
        if (bolunuyordu > 1)
        {
            KalanKisi = bolunuyordu - 1;
            TutariYaz();
        }
    }

    [RelayCommand]
    private async Task OdemesizKapatAsync()
    {
        if (SeciliHesap?.Model is not { } hesap)
        {
            return;
        }

        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            $"{hesap.MasaAdi} · Ödemesiz kapat",
            $"Ödenecek tutar yok (toplam {hesap.ToplamTutar}). Hesap kapanacak ve masa boşalacak.",
            "Hesabı kapat"));
        SiparisDetayi? sonuc = null;
        if (yanit is not null && await IslemAsync<OdemeServisi>(async servis => sonuc = await servis.OdemesizKapatAsync(hesap.Id)))
        {
            SonKapanan = new KapananHesap(sonuc!, null);
        }
    }

    // ----------------------------------------------------------- İndirim ve fiş

    private bool IndirimUygulanabilirMi()
    {
        return SeciliHesap is { KalemYok: false };
    }

    [RelayCommand(CanExecute = nameof(IndirimUygulanabilirMi))]
    private Task IndirimUygulaAsync()
    {
        return IndirimSorVeUygulaAsync(SeciliHesap!.Model);
    }

    [RelayCommand]
    private Task IndirimiKaldirAsync()
    {
        return SeciliHesap is { IndirimVar: true } kart ? IndirimiKaldirAsync(kart.Model) : Task.CompletedTask;
    }

    [RelayCommand]
    private Task FisGosterAsync()
    {
        return SeciliHesap is null ? Task.CompletedTask : Baglam.Kaplama.SorAsync(new FisKartiViewModel(SeciliHesap.Model));
    }

    [RelayCommand]
    private Task KapananFisiGosterAsync()
    {
        return SonKapanan is null ? Task.CompletedTask : Baglam.Kaplama.SorAsync(new FisKartiViewModel(SonKapanan.Hesap));
    }

    [RelayCommand]
    private void KapananiKapat()
    {
        SonKapanan = null;
    }

    // ----------------------------------------------------------- Yardımcılar

    /// <summary>Ödeme alanlarını, kalan tutarın tamamı ödenecek şekilde baştan doldurur.</summary>
    private void OdemeyiSifirla()
    {
        _tutarElleYazildi = false;
        KalanKisi = 0;
        AlinanMetni = string.Empty;
        TutariYaz();
    }

    /// <summary>Tutar kutusuna kalan tutarı ya da hesap bölünüyorsa sıradaki kişinin payını yazar.</summary>
    private void TutariYaz()
    {
        var kalan = SeciliHesap?.Model.KalanTutar ?? Para.Sifir;
        var tutar = BolunuyorMu && !kalan.SifirMi ? HesapBolucu.EsitBol(kalan, KalanKisi)[0] : kalan;
        _tutarYaziliyor = true;
        TutarMetni = Yaz(tutar);
        _tutarYaziliyor = false;
        _tutarElleYazildi = false;
    }

    private static string Yaz(Para para)
    {
        return para.Tutar.ToString("0.00", Turkce);
    }

    private (Para Tutar, Para Alinan, string? Hata) OdemeyiOku()
    {
        var kalan = SeciliHesap?.Model.KalanTutar ?? Para.Sifir;
        if (!Para.TryParse(TutarMetni, out var tutar) || tutar.SifirMi)
        {
            return (default, default, "Geçerli bir tutar yazın.");
        }

        if (tutar > kalan)
        {
            return (tutar, default, $"Tutar, kalan hesaptan ({kalan}) fazla olamaz.");
        }

        if (tutar == kalan && SeciliHesap is { GonderilmemisVar: true })
        {
            return (tutar, default, "Mutfağa gönderilmemiş ürün var; hesap kapatılamaz.");
        }

        if (KartMi || string.IsNullOrWhiteSpace(AlinanMetni))
        {
            return (tutar, tutar, null);
        }

        if (!Para.TryParse(AlinanMetni, out var alinan))
        {
            return (tutar, default, "Alınan para geçerli bir tutar olmalı.");
        }

        return alinan < tutar ? (tutar, alinan, $"Alınan para {tutar - alinan} eksik.") : (tutar, alinan, null);
    }

    private void OdemeDegisti()
    {
        OnPropertyChanged(nameof(ParaUstuMetni));
        OnPropertyChanged(nameof(OdemeHatasi));
        OnPropertyChanged(nameof(OdemeDugmesi));
        OdemeAlCommand.NotifyCanExecuteChanged();
    }

    private void KomutlariGuncelle()
    {
        IndirimUygulaCommand.NotifyCanExecuteChanged();
        OdemeAlCommand.NotifyCanExecuteChanged();
    }
}
