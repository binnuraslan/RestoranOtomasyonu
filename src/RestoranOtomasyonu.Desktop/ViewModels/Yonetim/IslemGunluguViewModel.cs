using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Gunluk;
using RestoranOtomasyonu.Business.Personeller;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Süzgeç seçim kutusundaki bir seçenek; değeri <c>null</c> olan "Tümü"dür.</summary>
public sealed record Suzgec<T>(T? Deger, string Ad)
    where T : struct
{
    public override string ToString() => Ad;
}

/// <summary>Günlükteki bir satır, Türkiye saatiyle.</summary>
public sealed record GunlukSatiri(IslemKaydiModeli Kayit)
{
    public string Zaman => YerelSaat.Cevir(Kayit.Zaman).ToString("dd.MM.yyyy HH:mm:ss");

    public string Tur => Kayit.TurAdi;

    public string Personel => Kayit.Personel;

    public string Aciklama => Kayit.Aciklama;
}

/// <summary>Kritik işlemlerin kaydı; tarih aralığı, işlem türü ve personele göre süzülür.</summary>
public sealed partial class IslemGunluguViewModel : SayfaViewModel, ISayfaYasamDongusu
{
    private bool _yuklendi;

    public IslemGunluguViewModel(SayfaBaglami baglam)
        : base(baglam)
    {
        var bugun = YerelSaat.Cevir(baglam.Saat.GetUtcNow().UtcDateTime).Date;
        SonGun = bugun;
        IlkGun = bugun.AddDays(-6);
        Turler = [new Suzgec<IslemTuru>(null, "Tüm işlemler"), .. Enum.GetValues<IslemTuru>().Select(t => new Suzgec<IslemTuru>(t, t.GorunenAd()))];
        Tur = Turler[0];
        Personeller = [new Suzgec<int>(null, "Tüm personel")];
        Personel = Personeller[0];
    }

    [ObservableProperty]
    public partial DateTime? IlkGun { get; set; }

    [ObservableProperty]
    public partial DateTime? SonGun { get; set; }

    public IReadOnlyList<Suzgec<IslemTuru>> Turler { get; }

    [ObservableProperty]
    public partial Suzgec<IslemTuru> Tur { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<Suzgec<int>> Personeller { get; private set; }

    [ObservableProperty]
    public partial Suzgec<int>? Personel { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Ozet), nameof(ListeBos))]
    public partial IReadOnlyList<GunlukSatiri> Kayitlar { get; private set; } = [];

    public bool ListeBos => Kayitlar.Count == 0;

    public string Ozet => $"{Kayitlar.Count} kayıt";

    public string AralikIpucu => $"En fazla {IslemGunluguServisi.EnFazlaGun} günlük aralık seçilebilir.";

    public void Gosterildi()
    {
        if (!_yuklendi)
        {
            _yuklendi = true;
            _ = IlkYuklemeAsync();
        }
    }

    public void Gizlendi()
    {
    }

    private async Task IlkYuklemeAsync()
    {
        IReadOnlyList<PersonelOzeti> personeller = [];
        if (await YurutAsync<PersonelServisi>(async servis => personeller = await servis.ListeleAsync()))
        {
            Personeller = [Personeller[0], .. personeller.Select(p => new Suzgec<int>(p.Id, $"{p.AdSoyad} ({p.KullaniciAdi})"))];
            Personel = Personeller[0];
        }

        await ListeleAsync();
    }

    [RelayCommand]
    private async Task ListeleAsync()
    {
        if (IlkGun is not { } ilk || SonGun is not { } son)
        {
            HataMesaji = "Başlangıç ve bitiş günlerini seçin.";
            return;
        }

        IReadOnlyList<IslemKaydiModeli> liste = [];
        if (await YurutAsync<IslemGunluguServisi>(async servis => liste = await servis.ListeleAsync(
                DateOnly.FromDateTime(ilk), DateOnly.FromDateTime(son), Tur.Deger, Personel?.Deger)))
        {
            Kayitlar = liste.Select(k => new GunlukSatiri(k)).ToList();
        }
    }
}
