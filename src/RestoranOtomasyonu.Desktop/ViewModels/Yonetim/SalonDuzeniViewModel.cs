using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Salon düzeni: masalar ve bölgeler iki sekmede.</summary>
public sealed class SalonDuzeniViewModel(MasalarViewModel masalar, BolgelerViewModel bolgeler)
    : SekmeliSayfaViewModel("Salon düzeni", new Sekme("Masalar", masalar), new Sekme("Bölgeler", bolgeler));

public sealed partial class BolgeFormu : KayitFormu
{
    public BolgeFormu(BolgeModeli? bolge, int yeniSiraNo)
        : base(bolge is null)
    {
        Bolge = bolge;
        Ad = bolge?.Ad ?? string.Empty;
        SiraNo = bolge?.SiraNo ?? yeniSiraNo;
        IlkHaliniKaydet();
    }

    public BolgeModeli? Bolge { get; }

    public string Baslik => Bolge?.Ad ?? "Yeni bölge";

    public string MasaMetni => Bolge is null ? string.Empty : $"Bu bölgede {Bolge.Masalar.Count} masa var.";

    [ObservableProperty]
    public partial string Ad { get; set; }

    /// <summary>Salon planındaki sekme sırası.</summary>
    [ObservableProperty]
    public partial decimal? SiraNo { get; set; }

    protected override object Degerler => (Ad, SiraNo);
}

/// <summary>Bölgeler (Salon, Bahçe, Teras...) ve salon planındaki sıraları.</summary>
public sealed partial class BolgelerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<BolgeModeli, BolgeFormu>(baglam)
{
    protected override async Task<IReadOnlyList<BolgeModeli>?> GetirAsync()
    {
        IReadOnlyList<BolgeModeli>? liste = null;
        await YurutAsync<SalonServisi>(async servis => liste = await servis.BolgeleriListeleAsync());
        return liste;
    }

    protected override int Kimlik(BolgeModeli satir) => satir.Id;

    protected override BolgeFormu FormOlustur(BolgeModeli? satir) =>
        new(satir, Satirlar.Count == 0 ? 1 : Satirlar.Max(b => b.SiraNo) + 1);

    protected override async Task<int?> FormuKaydetAsync(BolgeFormu form)
    {
        var siraNo = (int)(form.SiraNo ?? 0);
        var id = form.Bolge?.Id;
        var basarili = await YurutAsync<SalonServisi>(async servis =>
        {
            if (id is { } varOlan)
            {
                await servis.BolgeGuncelleAsync(varOlan, form.Ad, siraNo);
            }
            else
            {
                id = (await servis.BolgeEkleAsync(form.Ad, siraNo)).Id;
            }
        });
        return basarili ? id : null;
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Bolge is not { } bolge
            ? Task.CompletedTask
            : OnaylayipYapAsync<SalonServisi>(
                $"{bolge.Ad} silinsin mi?",
                "Yalnızca masası olmayan bölge silinebilir.",
                "Sil",
                servis => servis.BolgeSilAsync(bolge.Id),
                $"{bolge.Ad} silindi.");
    }
}

public sealed partial class MasaFormu : KayitFormu
{
    public MasaFormu(MasaModeli? masa, IReadOnlyList<Secenek> bolgeler, int yeniNo)
        : base(masa is null)
    {
        Masa = masa;
        Bolgeler = bolgeler;
        No = masa?.No ?? yeniNo;
        Kapasite = masa?.Kapasite ?? 4;
        Bolge = bolgeler.FirstOrDefault(b => b.Id == masa?.BolgeId) ?? bolgeler.FirstOrDefault();
        IlkHaliniKaydet();
    }

    public MasaModeli? Masa { get; }

    public string Baslik => Masa?.MasaAdi ?? "Yeni masa";

    public IReadOnlyList<Secenek> Bolgeler { get; }

    [ObservableProperty]
    public partial decimal? No { get; set; }

    [ObservableProperty]
    public partial decimal? Kapasite { get; set; }

    [ObservableProperty]
    public partial Secenek? Bolge { get; set; }

    protected override object Degerler => (No, Kapasite, Bolge);
}

/// <summary>Masaların numarası, kapasitesi ve bölgesi.</summary>
public sealed partial class MasalarViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<MasaModeli, MasaFormu>(baglam)
{
    private IReadOnlyList<Secenek> _bolgeler = [];

    protected override async Task<IReadOnlyList<MasaModeli>?> GetirAsync()
    {
        IReadOnlyList<BolgeModeli>? bolgeler = null;
        if (!await YurutAsync<SalonServisi>(async servis => bolgeler = await servis.BolgeleriListeleAsync()))
        {
            return null;
        }

        _bolgeler = bolgeler!.Select(b => new Secenek(b.Id, b.Ad)).ToList();
        return bolgeler!.SelectMany(b => b.Masalar).ToList();
    }

    protected override int Kimlik(MasaModeli satir) => satir.Id;

    protected override MasaFormu FormOlustur(MasaModeli? satir) =>
        new(satir, _bolgeler, Satirlar.Count == 0 ? 1 : Satirlar.Max(m => m.No) + 1);

    protected override async Task<int?> FormuKaydetAsync(MasaFormu form)
    {
        var (no, kapasite, bolgeId) = ((int)(form.No ?? 0), (int)(form.Kapasite ?? 0), form.Bolge?.Id ?? 0);
        int? id = null;
        var basarili = await YurutAsync<SalonServisi>(async servis => id = form.Masa is { } masa
            ? (await servis.MasaGuncelleAsync(masa.Id, no, kapasite, bolgeId)).Id
            : (await servis.MasaEkleAsync(no, kapasite, bolgeId)).Id);
        return basarili ? id : null;
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Masa is not { } masa
            ? Task.CompletedTask
            : OnaylayipYapAsync<SalonServisi>(
                $"{masa.MasaAdi} kaldırılsın mı?",
                "Masa salon planından kalkar; geçmiş siparişleri raporlarda görünmeye devam eder. " +
                "Açık siparişi ya da ileri tarihli rezervasyonu olan masa kaldırılamaz.",
                "Kaldır",
                servis => servis.MasaSilAsync(masa.Id),
                $"{masa.MasaAdi} kaldırıldı.");
    }
}
