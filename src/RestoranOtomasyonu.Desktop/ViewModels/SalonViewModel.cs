using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Mutfak;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Salon planındaki bir masa kartı.</summary>
public sealed class MasaKarti(MasaDurumu durum, TimeProvider saat) : GuncellenenOge<MasaDurumu>(durum)
{
    public string MasaAdi => Model.MasaAdi;

    public bool BosMu => Model.Doluluk == MasaDoluluk.Bos;

    public bool RezerveMi => Model.Doluluk == MasaDoluluk.Ayrilmis;

    public bool HesapMi => Model.Siparis is { HesapIstendiMi: true };

    /// <summary>Dolu ve hesabı henüz istenmemiş; hesap isteyen masa ayrı (bordo çerçeveli) gösterilir.</summary>
    public bool DoluMu => Model.Doluluk == MasaDoluluk.Dolu && !HesapMi;

    /// <summary>Kartın en belirgin satırı: tutar, rezervasyon saati ya da "Boş".</summary>
    public string AnaMetin => Model switch
    {
        { Siparis: { } s } => s.KalanTutar.ToString(),
        { Rezervasyon: { } r } => $"Rezerve {Sureler.Saat(r.Baslangic)}",
        _ => "Boş",
    };

    public string AltMetin => Model switch
    {
        { Siparis: { } s } => $"{s.KisiSayisi} kişi · {Sureler.Yaz(saat.GetUtcNow().UtcDateTime - s.AcilisZamani)}",
        { Rezervasyon: { } r } => $"{r.MusteriAdi} · {r.KisiSayisi} kişi",
        _ => $"{Model.Kapasite} kişilik",
    };

    public string? KimMetni => Model.Siparis?.GarsonAdi;

    /// <summary>Garsonun ilgilenmesi gereken en önemli şey; yoksa <c>null</c>.</summary>
    public string? Etiket => Model.Siparis switch
    {
        null => null,
        { ServisBekleyenSayisi: > 0 and var hazir } => $"{hazir} hazır",
        { HesapIstendiMi: true } => "Hesap istendi",
        { GonderilmemisKalemVarMi: true } => "Gönderilmedi",
        _ when Model.Rezervasyon is { } r => $"Rez. {Sureler.Saat(r.Baslangic)}",
        { MutfaktakiSayisi: > 0 and var mutfakta } => $"{mutfakta} mutfakta",
        _ => null,
    };

    public bool EtiketVar => Etiket is not null;
}

/// <summary>Salon planının üstündeki bölge sekmesi ve o bölgenin masaları.</summary>
public sealed partial class BolgeSekmesi(int id, string ad) : ObservableObject
{
    public int Id { get; } = id;

    public string Ad { get; } = ad;

    public ObservableCollection<MasaKarti> Masalar { get; } = [];

    /// <summary>"3/8 dolu"</summary>
    [ObservableProperty]
    public partial string Ozet { get; set; } = string.Empty;
}

/// <summary>
/// Salon planı: bölge sekmeleri ve duruma göre renklenen masa kartları. Dolu masaya dokununca siparişi açılır;
/// boş masada kişi sayısı sorulup masa açılır; rezervasyonlu masa yalnızca rezervasyonuyla açılabilir.
/// </summary>
public sealed partial class SalonViewModel(SayfaBaglami baglam, IKabuk kabuk) : YenilenenSayfaViewModel(baglam)
{
    public ObservableCollection<BolgeSekmesi> Bolgeler { get; } = [];

    [ObservableProperty]
    public partial BolgeSekmesi? SeciliBolge { get; set; }

    /// <summary>Masalar geldi ama hiç masa tanımlı değil (ör. boş kurulumdan sonra).</summary>
    [ObservableProperty]
    public partial bool MasaYok { get; private set; }

    [ObservableProperty]
    public partial string DurumOzeti { get; private set; } = string.Empty;

    private ServisKartiViewModel? _servisKarti;

    /// <summary>Mutfakta hazırlanmış, masaya götürülmeyi bekleyen ürünler (hesabı kapanmış masalarınkiler de).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ServisVar), nameof(ServisMetni))]
    public partial IReadOnlyList<MutfakKalemi> ServisBekleyenler { get; private set; } = [];

    public bool ServisVar => ServisBekleyenler.Count > 0;

    public string ServisMetni => $"Servis bekleyen ({ServisBekleyenler.Count})";

    protected override async Task<string?> VerileriGetirAsync()
    {
        IReadOnlyList<MasaDurumu> durumlar = [];
        var (basarili, hata) = await DeneAsync<SalonServisi>(async servis => durumlar = await servis.MasaDurumlariAsync());
        if (!basarili)
        {
            return hata;
        }

        Goster(durumlar);

        IReadOnlyList<MutfakKalemi> hazirlar = [];
        (basarili, hata) = await DeneAsync<MutfakServisi>(async servis => hazirlar = await servis.ServisBekleyenleriListeleAsync());
        if (!basarili)
        {
            return hata;
        }

        ServisBekleyenler = hazirlar;
        _servisKarti?.Guncelle(hazirlar);
        return null;
    }

    /// <summary>Hazır ürünlerin listesini açar; kart açıkken liste kendiliğinden güncellenir.</summary>
    [RelayCommand]
    private async Task ServisBekleyenleriGosterAsync()
    {
        _servisKarti = new ServisKartiViewModel(ServisEtAsync, Baglam.Saat);
        _servisKarti.Guncelle(ServisBekleyenler);
        await Baglam.Kaplama.SorAsync(_servisKarti);
        _servisKarti = null;
        YenileCommand.Execute(null);
    }

    /// <returns>Hata mesajı; işlem başarılıysa <c>null</c>.</returns>
    private Task<string?> ServisEtAsync(MutfakKalemi kalem)
    {
        return SiradaAsync(async () =>
            (await DeneAsync<SiparisServisi>(servis => servis.ServisEdildiAsync(kalem.SiparisId, kalem.KalemId))).Hata);
    }

    /// <remarks>Aynı anda iki masaya dokunulmasın diye eşzamanlı çalışmaz.</remarks>
    [RelayCommand]
    private async Task MasaSecAsync(MasaKarti kart)
    {
        var masa = kart.Model;
        if (masa.Siparis is { } acik)
        {
            SiparisiAc(acik.SiparisId);
            return;
        }

        var rezervasyon = masa.Rezervasyon;
        var kisiSayisi = await Baglam.Kaplama.SorAsync(rezervasyon is null
            ? new KisiSayisiKartiViewModel($"{masa.MasaAdi} · Kaç kişi?", "Masayı aç", masa.Kapasite, Math.Min(2, masa.Kapasite))
            : new KisiSayisiKartiViewModel(
                $"{masa.MasaAdi} · Rezervasyon",
                "Müşteri geldi, masayı aç",
                masa.Kapasite,
                rezervasyon.KisiSayisi,
                $"Saat {Sureler.Saat(rezervasyon.Baslangic)} · {rezervasyon.MusteriAdi} · {rezervasyon.KisiSayisi} kişi · {rezervasyon.Telefon}\n" +
                "Bu masa rezervasyon sahibine ayrılmıştır; kapıdan gelen müşteriye açılamaz."));
        if (kisiSayisi is null)
        {
            return;
        }

        SiparisDetayi? siparis = null;
        if (await YurutAsync<SiparisServisi>(async servis => siparis = await servis.MasaAcAsync(masa.MasaId, kisiSayisi.KisiSayisi, rezervasyon?.Id)))
        {
            SiparisiAc(siparis!.Id);
        }
        else
        {
            // Masa bu arada başkası tarafından açılmış olabilir; ekran hemen güncellensin.
            await VerileriGetirAsync();
        }
    }

    /// <summary>Siparişten dönünce aynı bölge sekmesi açık kalsın diye bu sayfa saklanır.</summary>
    private void SiparisiAc(int siparisId)
    {
        kabuk.Git(new SiparisViewModel(Baglam, siparisId, geriDon: () => kabuk.Git(this)));
    }

    private void Goster(IReadOnlyList<MasaDurumu> durumlar)
    {
        var gruplar = durumlar.GroupBy(d => (d.BolgeId, d.BolgeAdi)).ToList();
        if (!gruplar.Select(g => (g.Key.BolgeId, g.Key.BolgeAdi)).SequenceEqual(Bolgeler.Select(b => (b.Id, b.Ad))))
        {
            var seciliId = SeciliBolge?.Id;
            Bolgeler.Clear();
            foreach (var grup in gruplar)
            {
                Bolgeler.Add(new BolgeSekmesi(grup.Key.BolgeId, grup.Key.BolgeAdi));
            }

            SeciliBolge = Bolgeler.FirstOrDefault(b => b.Id == seciliId) ?? Bolgeler.FirstOrDefault();
        }

        for (var i = 0; i < gruplar.Count; i++)
        {
            var masalar = gruplar[i].ToList();
            Bolgeler[i].Masalar.Esitle(masalar, m => m.MasaId, m => new MasaKarti(m, Baglam.Saat));
            Bolgeler[i].Ozet = $"{masalar.Count(m => m.Doluluk == MasaDoluluk.Dolu)}/{masalar.Count} dolu";
        }

        MasaYok = durumlar.Count == 0;
        DurumOzeti =
            $"{durumlar.Count(d => d.Doluluk == MasaDoluluk.Bos)} boş · " +
            $"{durumlar.Count(d => d.Doluluk == MasaDoluluk.Dolu)} dolu · " +
            $"{durumlar.Count(d => d.Doluluk == MasaDoluluk.Ayrilmis)} rezerve";
    }
}
