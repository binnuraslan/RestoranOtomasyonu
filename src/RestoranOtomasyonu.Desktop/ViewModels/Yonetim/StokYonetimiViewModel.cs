using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Stok;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Stok: malzemeler, sayım ve tedarikçiler üç sekmede.</summary>
public sealed class StokYonetimiViewModel(MalzemelerViewModel malzemeler, SayimViewModel sayim, TedarikcilerViewModel tedarikciler)
    : SekmeliSayfaViewModel("Stok", new Sekme("Malzemeler", malzemeler), new Sekme("Sayım", sayim), new Sekme("Tedarikçiler", tedarikciler));

/// <summary>Birim seçim kutusundaki seçenek.</summary>
public sealed record BirimSecenegi(OlcuBirimi Birim, string Ad)
{
    public static IReadOnlyList<BirimSecenegi> Hepsi { get; } =
    [
        new(OlcuBirimi.Gram, "Gram (g)"),
        new(OlcuBirimi.Mililitre, "Mililitre (ml)"),
        new(OlcuBirimi.Adet, "Adet"),
    ];

    public override string ToString() => Ad;
}

public sealed partial class MalzemeFormu : KayitFormu
{
    public MalzemeFormu(MalzemeModeli? malzeme, IReadOnlyList<Secenek> tedarikciler)
        : base(malzeme is null)
    {
        Malzeme = malzeme;
        Tedarikciler = tedarikciler;
        Ad = malzeme?.Ad ?? string.Empty;
        Birim = BirimSecenegi.Hepsi.First(b => b.Birim == (malzeme?.Birim ?? OlcuBirimi.Gram));
        KritikSeviye = malzeme?.KritikSeviye ?? 0;
        Tedarikci = tedarikciler.FirstOrDefault(t => t.Id == (malzeme?.TedarikciId ?? 0)) ?? tedarikciler[0];
        IlkHaliniKaydet();
    }

    public MalzemeModeli? Malzeme { get; }

    public string Baslik => Malzeme?.Ad ?? "Yeni malzeme";

    public string MevcutMetni => Malzeme is null
        ? "Stok, kaydettikten sonra \"Mal girişi\" ile eklenir."
        : Malzeme.KritikSeviyedeMi
            ? $"Stokta {Malzeme.MevcutMiktarMetni} · kritik seviyenin ({Malzeme.KritikSeviyeMetni}) altında"
            : $"Stokta {Malzeme.MevcutMiktarMetni}";

    public bool KritikMi => Malzeme?.KritikSeviyedeMi == true;

    public IReadOnlyList<BirimSecenegi> Birimler => BirimSecenegi.Hepsi;

    /// <summary>İlk seçenek "Tedarikçi yok"tur (kimliği 0).</summary>
    public IReadOnlyList<Secenek> Tedarikciler { get; }

    [ObservableProperty]
    public partial string Ad { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KritikEtiketi))]
    public partial BirimSecenegi Birim { get; set; }

    [ObservableProperty]
    public partial decimal? KritikSeviye { get; set; }

    [ObservableProperty]
    public partial Secenek Tedarikci { get; set; }

    public string KritikEtiketi => $"Kritik seviye ({Birim.Birim.Kisaltma()}); altına düşünce uyarılır";

    protected override object Degerler => (Ad, Birim, KritikSeviye, Tedarikci);

    /// <summary>Son 30 günün stok hareketleri.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<StokHareketiModeli> Hareketler { get; set; } = [];

    public int? TedarikciId => Tedarikci.Id == 0 ? null : Tedarikci.Id;
}

/// <summary>Malzemeler, kritik seviyeleri, mal girişi, fire ve stok hareketleri.</summary>
public sealed partial class MalzemelerViewModel(SayfaBaglami baglam, IKabuk kabuk) : ListeFormSayfasiViewModel<MalzemeModeli, MalzemeFormu>(baglam)
{
    private static readonly IReadOnlyList<string> HazirFireNedenleri = ["Bozuldu", "Son kullanma tarihi geçti", "Döküldü", "Yanlış hazırlandı"];

    private IReadOnlyList<Secenek> _tedarikciler = [new(0, "Tedarikçi yok")];

    [ObservableProperty]
    public partial bool YalnizcaKritikler { get; set; }

    [ObservableProperty]
    public partial string Ozet { get; private set; } = string.Empty;

    partial void OnYalnizcaKritiklerChanged(bool value) => YenileCommand.Execute(null);

    protected override async Task<IReadOnlyList<MalzemeModeli>?> GetirAsync()
    {
        IReadOnlyList<MalzemeModeli> liste = [];
        IReadOnlyList<TedarikciModeli> tedarikciler = [];
        if (!await YurutAsync<StokServisi>(async servis =>
            {
                liste = await servis.MalzemeleriListeleAsync(YalnizcaKritikler);
                tedarikciler = await servis.TedarikcileriListeleAsync();
            }))
        {
            return null;
        }

        _tedarikciler = [new Secenek(0, "Tedarikçi yok"), .. tedarikciler.Select(t => new Secenek(t.Id, t.Ad))];
        Ozet = YalnizcaKritikler ? $"{liste.Count} kritik malzeme" : $"{liste.Count} malzeme · {liste.Count(m => m.KritikSeviyedeMi)} kritik";
        kabuk.StokUyarisiniYenile();
        return liste;
    }

    protected override int Kimlik(MalzemeModeli satir) => satir.Id;

    protected override MalzemeFormu FormOlustur(MalzemeModeli? satir)
    {
        var form = new MalzemeFormu(satir, _tedarikciler);
        if (satir is not null)
        {
            _ = HareketleriGetirAsync(form, satir.Id);
        }

        return form;
    }

    private async Task HareketleriGetirAsync(MalzemeFormu form, int malzemeId)
    {
        var bugun = DateOnly.FromDateTime(YerelSaat.Cevir(Baglam.Saat.GetUtcNow().UtcDateTime));
        IReadOnlyList<StokHareketiModeli> hareketler = [];
        var (basarili, _) = await DeneAsync<StokServisi>(async servis => hareketler = await servis.HareketleriListeleAsync(malzemeId, bugun.AddDays(-29), bugun));
        if (basarili)
        {
            form.Hareketler = hareketler;
        }
    }

    protected override async Task<int?> FormuKaydetAsync(MalzemeFormu form)
    {
        MalzemeModeli? sonuc = null;
        var kritik = form.KritikSeviye ?? 0;
        var basarili = await YurutAsync<StokServisi>(async servis => sonuc = form.Malzeme is { } malzeme
            ? await servis.MalzemeGuncelleAsync(malzeme.Id, form.Ad, kritik, form.TedarikciId)
            : await servis.MalzemeEkleAsync(form.Ad, form.Birim.Birim, kritik, form.TedarikciId));
        return basarili ? sonuc!.Id : null;
    }

    [RelayCommand]
    private async Task GirisYapAsync()
    {
        if (Form?.Malzeme is not { } malzeme)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new MiktarKartiViewModel(
            $"{malzeme.Ad} · Mal girişi",
            $"Tedarikçiden gelen mal stoğa eklenir. Şu an stokta {malzeme.MevcutMiktarMetni}.",
            malzeme.Birim.Kisaltma(),
            "Açıklama (isteğe bağlı, ör. irsaliye no)",
            aciklamaZorunlu: false,
            [],
            "Stoğa ekle"));
        if (sonuc is not null
            && await YurutAsync<StokServisi>(servis => servis.GirisYapAsync(malzeme.Id, sonuc.Miktar, sonuc.Aciklama), $"{malzeme.Ad}: {malzeme.Birim.MiktarYaz(sonuc.Miktar)} girildi."))
        {
            await YukleAsync(malzeme.Id);
        }
    }

    [RelayCommand]
    private async Task FireKaydetAsync()
    {
        if (Form?.Malzeme is not { } malzeme)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new MiktarKartiViewModel(
            $"{malzeme.Ad} · Fire",
            $"Kullanılamaz hâle gelen malzeme stoktan düşülür ve günlüğe yazılır. Şu an stokta {malzeme.MevcutMiktarMetni}.",
            malzeme.Birim.Kisaltma(),
            "Neden",
            aciklamaZorunlu: true,
            HazirFireNedenleri,
            "Fire kaydet"));
        if (sonuc is not null
            && await YurutAsync<StokServisi>(servis => servis.FireKaydetAsync(malzeme.Id, sonuc.Miktar, sonuc.Aciklama!), $"{malzeme.Ad}: {malzeme.Birim.MiktarYaz(sonuc.Miktar)} fire kaydedildi."))
        {
            await YukleAsync(malzeme.Id);
        }
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Malzeme is not { } malzeme
            ? Task.CompletedTask
            : OnaylayipYapAsync<StokServisi>(
                $"{malzeme.Ad} silinsin mi?",
                "Bir ürünün reçetesinde kullanılan malzeme silinemez. Geçmiş stok hareketleri raporlarda korunur.",
                "Sil",
                servis => servis.MalzemeSilAsync(malzeme.Id),
                $"{malzeme.Ad} silindi.");
    }
}

/// <summary>Sayım tablosundaki satır: sistemdeki miktar ve sayımda bulunan miktar.</summary>
public sealed partial class SayimGirdisi(MalzemeModeli malzeme) : ObservableObject
{
    public MalzemeModeli Malzeme { get; } = malzeme;

    public string Ad => Malzeme.Ad;

    /// <summary>Sayılan miktar da bu birimde yazıldığı için kg/l'ye çevrilmeden, temel birimde gösterilir.</summary>
    public string Sistemde => $"{Malzeme.MevcutMiktar.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))} {Birim}";

    public string Birim => Malzeme.Birim.Kisaltma();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FarkMetni), nameof(FarkliMi), nameof(HataliMi))]
    public partial string SayilanMetni { get; set; } = string.Empty;

    /// <summary>Yazılan miktar; boşsa ya da okunamıyorsa <c>null</c>.</summary>
    public decimal? Sayilan => Para.TryParse(SayilanMetni, out var deger) ? deger.Tutar : null;

    public bool GirildiMi => !string.IsNullOrWhiteSpace(SayilanMetni);

    public bool HataliMi => GirildiMi && Sayilan is null;

    public bool FarkliMi => Sayilan is { } s && s != Malzeme.MevcutMiktar;

    public string FarkMetni => HataliMi
        ? "Geçersiz"
        : Sayilan is not { } s
            ? string.Empty
            : s == Malzeme.MevcutMiktar
                ? "Fark yok"
                : $"{(s > Malzeme.MevcutMiktar ? "+" : "−")}{Math.Abs(s - Malzeme.MevcutMiktar).ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("tr-TR"))} {Birim}";
}

/// <summary>
/// Stok sayımı: tüm malzemeler tek tabloda; sayılan miktarı yazılan satırlar tek işlemde kaydedilir, boş bırakılanlar
/// sayılmamış sayılır. Farklı çıkan her malzeme için sayım farkı hareketi oluşturulur.
/// </summary>
public sealed partial class SayimViewModel(SayfaBaglami baglam, IKabuk kabuk) : SayfaViewModel(baglam), ISayfaYasamDongusu, IAyrilmaDenetimi
{
    public ObservableCollection<SayimGirdisi> Satirlar { get; } = [];

    [ObservableProperty]
    public partial string Aciklama { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Ozet { get; private set; } = string.Empty;

    public void Gosterildi()
    {
        if (!Satirlar.Any(s => s.GirildiMi))
        {
            _ = YukleAsync();
        }
    }

    public void Gizlendi()
    {
    }

    public async Task<bool> AyrilabilirMiAsync()
    {
        if (!Satirlar.Any(s => s.GirildiMi))
        {
            return true;
        }

        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            "Sayım kaydedilmedi",
            "Yazdığınız sayım miktarları kaydedilmedi. Kaydetmeden devam ederseniz silinecekler.",
            "Kaydetmeden devam et"));
        return yanit is not null;
    }

    private async Task YukleAsync()
    {
        IReadOnlyList<MalzemeModeli> liste = [];
        if (!await YurutAsync<StokServisi>(async servis => liste = await servis.MalzemeleriListeleAsync()))
        {
            return;
        }

        foreach (var eski in Satirlar)
        {
            eski.PropertyChanged -= SatirDegisti;
        }

        Satirlar.Clear();
        foreach (var malzeme in liste)
        {
            var satir = new SayimGirdisi(malzeme);
            satir.PropertyChanged += SatirDegisti;
            Satirlar.Add(satir);
        }

        Aciklama = string.Empty;
        OzetiYaz();
    }

    private void SatirDegisti(object? gonderen, System.ComponentModel.PropertyChangedEventArgs e) => OzetiYaz();

    private void OzetiYaz()
    {
        Ozet = $"{Satirlar.Count(s => s.Sayilan is not null)} / {Satirlar.Count} malzeme sayıldı · {Satirlar.Count(s => s.FarkliMi)} farklı";
        KaydetCommand.NotifyCanExecuteChanged();
    }

    private bool Kaydedilebilir() => Satirlar.Any(s => s.GirildiMi) && !Satirlar.Any(s => s.HataliMi);

    [RelayCommand(CanExecute = nameof(Kaydedilebilir))]
    private async Task KaydetAsync()
    {
        var sayilanlar = Satirlar.Where(s => s.Sayilan is not null).ToList();
        var farkli = sayilanlar.Count(s => s.FarkliMi);
        var yanit = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            "Sayım kaydedilsin mi?",
            $"{sayilanlar.Count} malzeme sayıldı; {farkli} malzemede sistemle fark var. Farklar stok düzeltmesi olarak kaydedilir ve " +
            "işlem günlüğüne yazılır. Boş bırakılan malzemelere dokunulmaz.",
            "Sayımı kaydet"));
        SayimSonucu? sonuc = null;
        if (yanit is not null
            && await YurutAsync<StokServisi>(async servis => sonuc = await servis.SayimGirAsync(
                sayilanlar.Select(s => new SayimSatiri(s.Malzeme.Id, s.Sayilan!.Value)).ToList(),
                string.IsNullOrWhiteSpace(Aciklama) ? null : Aciklama)))
        {
            Baglam.Bildirimler.Goster($"Sayım kaydedildi: {sonuc!.SayilanSayisi} malzeme, {sonuc.FarkliSayisi} düzeltme.");
            kabuk.StokUyarisiniYenile();
            await YukleAsync();
        }
    }

    [RelayCommand]
    private async Task TemizleAsync()
    {
        if (await AyrilabilirMiAsync())
        {
            await YukleAsync();
        }
    }
}

public sealed partial class TedarikciFormu : KayitFormu
{
    public TedarikciFormu(TedarikciModeli? tedarikci)
        : base(tedarikci is null)
    {
        Tedarikci = tedarikci;
        Ad = tedarikci?.Ad ?? string.Empty;
        YetkiliKisi = tedarikci?.YetkiliKisi ?? string.Empty;
        Telefon = tedarikci?.Telefon ?? string.Empty;
        Eposta = tedarikci?.Eposta ?? string.Empty;
        IlkHaliniKaydet();
    }

    public TedarikciModeli? Tedarikci { get; }

    public string Baslik => Tedarikci?.Ad ?? "Yeni tedarikçi";

    public string MalzemeMetni => Tedarikci is null ? string.Empty : $"{Tedarikci.MalzemeSayisi} malzeme bu tedarikçiden alınıyor.";

    [ObservableProperty]
    public partial string Ad { get; set; }

    [ObservableProperty]
    public partial string YetkiliKisi { get; set; }

    [ObservableProperty]
    public partial string Telefon { get; set; }

    [ObservableProperty]
    public partial string Eposta { get; set; }

    protected override object Degerler => (Ad, YetkiliKisi, Telefon, Eposta);

    public TedarikciBilgisi Bilgi() => new(
        Ad,
        string.IsNullOrWhiteSpace(YetkiliKisi) ? null : YetkiliKisi,
        string.IsNullOrWhiteSpace(Telefon) ? null : Telefon,
        string.IsNullOrWhiteSpace(Eposta) ? null : Eposta);
}

public sealed partial class TedarikcilerViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<TedarikciModeli, TedarikciFormu>(baglam)
{
    protected override async Task<IReadOnlyList<TedarikciModeli>?> GetirAsync()
    {
        IReadOnlyList<TedarikciModeli>? liste = null;
        await YurutAsync<StokServisi>(async servis => liste = await servis.TedarikcileriListeleAsync());
        return liste;
    }

    protected override int Kimlik(TedarikciModeli satir) => satir.Id;

    protected override TedarikciFormu FormOlustur(TedarikciModeli? satir) => new(satir);

    protected override async Task<int?> FormuKaydetAsync(TedarikciFormu form)
    {
        int? id = form.Tedarikci?.Id;
        var basarili = await YurutAsync<StokServisi>(async servis =>
        {
            if (id is { } varOlan)
            {
                await servis.TedarikciGuncelleAsync(varOlan, form.Bilgi());
            }
            else
            {
                id = (await servis.TedarikciEkleAsync(form.Bilgi())).Id;
            }
        });
        return basarili ? id : null;
    }

    [RelayCommand]
    private Task SilAsync()
    {
        return Form?.Tedarikci is not { } tedarikci
            ? Task.CompletedTask
            : OnaylayipYapAsync<StokServisi>(
                $"{tedarikci.Ad} silinsin mi?",
                "Malzemesi olan tedarikçi silinemez; önce malzemelerin tedarikçisini değiştirin.",
                "Sil",
                servis => servis.TedarikciSilAsync(tedarikci.Id),
                $"{tedarikci.Ad} silindi.");
    }
}
