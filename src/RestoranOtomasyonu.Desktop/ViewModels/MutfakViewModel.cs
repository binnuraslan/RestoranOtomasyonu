using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Mutfak;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Bir masanın mutfağa tek seferde gönderdiği ürünler; mutfak ekranında bir fiş olarak görünür.</summary>
public sealed record MutfakFisi(int SiparisId, DateTime GonderilmeZamani, IReadOnlyList<MutfakKalemi> Kalemler)
{
    public MutfakKalemi Ilk => Kalemler[0];
}

/// <summary>Fişteki bir ürün; aşçı dokununca bir sonraki aşamaya geçer.</summary>
public sealed class MutfakFisKalemi(MutfakKalemi kalem) : GuncellenenOge<MutfakKalemi>(kalem)
{
    public string AdetMetni => $"{Model.Adet} ×";

    public string UrunAdi => Model.UrunAdi;

    public string? Not => Model.Not;

    public bool NotVar => Not is not null;

    public bool GecikmisMi => Model.GecikmisMi;
}

/// <summary>Mutfak ekranındaki bir fiş. Ürünlerinden biri geciktiyse bordo kenarlı görünür.</summary>
public sealed class MutfakFisKarti : GuncellenenOge<MutfakFisi>
{
    private readonly TimeProvider _saat;

    public MutfakFisKarti(MutfakFisi fis, TimeProvider saat)
        : base(fis)
    {
        _saat = saat;
        ModelDegisti();
    }

    public string MasaAdi => Model.Ilk.MasaAdi;

    public string GarsonMetni => $"{Model.Ilk.GarsonAdi} · {Sureler.Saat(Model.GonderilmeZamani)}";

    /// <summary>Mutfağa gönderilmesinden bu yana geçen süre.</summary>
    public string SureMetni => Sureler.Yaz(_saat.GetUtcNow().UtcDateTime - Model.GonderilmeZamani);

    public bool GecikmisMi => Model.Kalemler.Any(k => k.GecikmisMi);

    public ObservableCollection<MutfakFisKalemi> Kalemler { get; } = [];

    protected override void ModelDegisti()
    {
        Kalemler.Esitle(Model.Kalemler, k => k.KalemId, k => new MutfakFisKalemi(k));
    }
}

/// <summary>Mutfak ekranının sütunu: bekleyen ya da hazırlanan ürünlerin fişleri.</summary>
public sealed partial class MutfakSutunu(string ad, string bosMetni) : ObservableObject
{
    public string BosMetni { get; } = bosMetni;

    public ObservableCollection<MutfakFisKarti> Fisler { get; } = [];

    /// <summary>"Bekliyor (5)"; sayı, sütundaki satır sayısıdır.</summary>
    [ObservableProperty]
    public partial string Baslik { get; private set; } = string.Empty;

    [ObservableProperty]
    public partial bool BosMu { get; private set; }

    public void Goster(IReadOnlyList<MutfakKalemi> kalemler, TimeProvider saat)
    {
        var fisler = kalemler
            .GroupBy(k => (k.SiparisId, k.GonderilmeZamani))
            .OrderBy(g => g.Key.GonderilmeZamani).ThenBy(g => g.Key.SiparisId)
            .Select(g => new MutfakFisi(g.Key.SiparisId, g.Key.GonderilmeZamani, g.OrderBy(k => k.KalemId).ToList()))
            .ToList();
        Fisler.Esitle(fisler, f => (f.SiparisId, f.GonderilmeZamani), f => new MutfakFisKarti(f, saat));
        Baslik = $"{ad} ({kalemler.Count})";
        BosMu = kalemler.Count == 0;
    }
}

/// <summary>Geri alınabilecek son dokunuş.</summary>
public sealed record SonDokunus(MutfakKalemi Kalem, KalemDurumu YeniDurum)
{
    public string Metin => $"Geri al: {Kalem.MasaAdi} · {Kalem.Adet} × {Kalem.UrunAdi}";
}

/// <summary>
/// Aşçının mutfak ekranı: gönderilen ürünler masa fişleri halinde "Bekliyor" sütununa düşer; dokunulan ürün
/// "Hazırlanıyor"a, yeniden dokununca hazır olup garsonun servis listesine geçer.
/// </summary>
public sealed partial class MutfakViewModel(SayfaBaglami baglam) : YenilenenSayfaViewModel(baglam)
{
    private IReadOnlyList<MutfakKalemi> _kalemler = [];

    public MutfakSutunu Bekleyen { get; } = new("Bekliyor", "Bekleyen sipariş yok.");

    public MutfakSutunu Hazirlanan { get; } = new("Hazırlanıyor", "Hazırlanan ürün yok.");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GeriAlinabilirMi))]
    [NotifyCanExecuteChangedFor(nameof(GeriAlCommand))]
    public partial SonDokunus? SonDokunus { get; private set; }

    public bool GeriAlinabilirMi => SonDokunus is not null;

    protected override async Task<string?> VerileriGetirAsync()
    {
        IReadOnlyList<MutfakKalemi> kalemler = [];
        var (basarili, hata) = await DeneAsync<MutfakServisi>(async servis => kalemler = await servis.MutfaktakileriListeleAsync());
        if (!basarili)
        {
            return hata;
        }

        _kalemler = kalemler;
        Bekleyen.Goster(kalemler.Where(k => k.Durum == KalemDurumu.MutfakSirasinda).ToList(), Baglam.Saat);
        Hazirlanan.Goster(kalemler.Where(k => k.Durum == KalemDurumu.Hazirlaniyor).ToList(), Baglam.Saat);
        return null;
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task IlerletAsync(MutfakFisKalemi dokunulan)
    {
        var gorulen = dokunulan.Model;
        return SiradaAsync(async () =>
        {
            // Aynı ürüne istemeden çift dokunulduysa ikinci dokunuş yok sayılır; ürün iki aşama birden atlamaz.
            if (!_kalemler.Any(k => k.KalemId == gorulen.KalemId && k.Durum == gorulen.Durum))
            {
                return false;
            }

            MutfakKalemi? yeni = null;
            var basarili = await YurutAsync<MutfakServisi>(async servis => yeni = gorulen.Durum == KalemDurumu.MutfakSirasinda
                ? await servis.HazirlamayaBaslaAsync(gorulen.KalemId)
                : await servis.HazirOlarakIsaretleAsync(gorulen.KalemId));
            if (basarili)
            {
                SonDokunus = new SonDokunus(yeni!, yeni!.Durum);
            }

            await VerileriGetirAsync();
            return basarili;
        });
    }

    [RelayCommand(CanExecute = nameof(GeriAlinabilirMi))]
    private Task GeriAlAsync()
    {
        var son = SonDokunus!;
        return SiradaAsync(async () =>
        {
            SonDokunus = null;
            var basarili = await YurutAsync<MutfakServisi>(servis => servis.GeriAlAsync(son.Kalem.KalemId, son.YeniDurum));
            await VerileriGetirAsync();
            return basarili;
        });
    }
}
