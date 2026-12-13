using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Personeller;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Desktop.ViewModels.Yonetim;

/// <summary>Görev seçim kutusundaki bir seçenek.</summary>
public sealed record RolSecenegi(PersonelRolu Rol, string Ad)
{
    public static IReadOnlyList<RolSecenegi> Hepsi { get; } =
        Enum.GetValues<PersonelRolu>().Select(r => new RolSecenegi(r, r.GorunenAd())).ToList();

    public override string ToString() => Ad;
}

/// <summary>Personel ekleme ve düzenleme formu. Görev, işe giriş tarihi ve geçici parola yalnızca eklerken girilir.</summary>
public sealed partial class PersonelFormu : KayitFormu
{
    public PersonelFormu(PersonelOzeti? personel, DateTime bugun)
        : base(personel is null)
    {
        Personel = personel;
        Ad = personel?.Ad ?? string.Empty;
        Soyad = personel?.Soyad ?? string.Empty;
        KullaniciAdi = personel?.KullaniciAdi ?? string.Empty;
        Telefon = personel?.Telefon ?? string.Empty;
        Rol = RolSecenegi.Hepsi.First(r => r.Rol == (personel?.Rol ?? PersonelRolu.Garson));
        IseGiris = personel?.IseGirisTarihi.ToDateTime(TimeOnly.MinValue) ?? bugun;
        IlkHaliniKaydet();
    }

    public PersonelOzeti? Personel { get; }

    public string Baslik => Personel?.AdSoyad ?? "Yeni personel";

    public string DurumMetni => Personel switch
    {
        null => "Personel ilk girişte geçici parolasını değiştirmek zorundadır.",
        { AktifMi: false } => "Pasif: giriş yapamaz. Geçmiş kayıtları korunur.",
        { ParolaDegistirilmeli: true } => "Aktif · ilk girişte parolasını değiştirecek.",
        _ => "Aktif",
    };

    public string AktiflikDugmesi => Personel is { AktifMi: false } ? "Aktifleştir" : "Pasifleştir";

    public string ParolaIpucu => $"En az {ParolaKurali.EnKisaUzunluk} karakter; harf ve rakam içermeli.";

    public IReadOnlyList<RolSecenegi> Roller => RolSecenegi.Hepsi;

    [ObservableProperty]
    public partial string Ad { get; set; }

    [ObservableProperty]
    public partial string Soyad { get; set; }

    [ObservableProperty]
    public partial string KullaniciAdi { get; set; }

    [ObservableProperty]
    public partial string Telefon { get; set; }

    [ObservableProperty]
    public partial RolSecenegi Rol { get; set; }

    [ObservableProperty]
    public partial DateTime? IseGiris { get; set; }

    [ObservableProperty]
    public partial string GeciciParola { get; set; } = string.Empty;

    protected override object Degerler => (Ad, Soyad, KullaniciAdi, Telefon, Rol, IseGiris, GeciciParola);

    public PersonelBilgisi Bilgi() => new(Ad, Soyad, KullaniciAdi, string.IsNullOrWhiteSpace(Telefon) ? null : Telefon);
}

/// <summary>Personel hesapları: ekleme, düzenleme, pasifleştirme, silme ve geçici parola atama.</summary>
public sealed partial class PersonelViewModel(SayfaBaglami baglam) : ListeFormSayfasiViewModel<PersonelOzeti, PersonelFormu>(baglam)
{
    [ObservableProperty]
    public partial bool PasiflerGorunsun { get; set; } = true;

    partial void OnPasiflerGorunsunChanged(bool value)
    {
        YenileCommand.Execute(null);
    }

    protected override async Task<IReadOnlyList<PersonelOzeti>?> GetirAsync()
    {
        IReadOnlyList<PersonelOzeti>? liste = null;
        await YurutAsync<PersonelServisi>(async servis => liste = await servis.ListeleAsync(PasiflerGorunsun));
        return liste;
    }

    protected override int Kimlik(PersonelOzeti satir) => satir.Id;

    protected override PersonelFormu FormOlustur(PersonelOzeti? satir) =>
        new(satir, YerelSaat.Cevir(Baglam.Saat.GetUtcNow().UtcDateTime).Date);

    protected override async Task<int?> FormuKaydetAsync(PersonelFormu form)
    {
        PersonelOzeti? sonuc = null;
        var basarili = await YurutAsync<PersonelServisi>(async servis => sonuc = form.Personel is { } personel
            ? await servis.GuncelleAsync(personel.Id, form.Bilgi())
            : await servis.EkleAsync(
                form.Rol.Rol,
                form.Bilgi(),
                form.GeciciParola,
                form.IseGiris is { } tarih ? DateOnly.FromDateTime(tarih) : null));
        return basarili ? sonuc!.Id : null;
    }

    protected override string KaydedildiMesaji(PersonelFormu form) =>
        form.YeniMi ? $"{form.Ad} {form.Soyad} eklendi; ilk girişte parolasını değiştirecek." : "Personel bilgileri kaydedildi.";

    [RelayCommand]
    private async Task ParolaSifirlaAsync()
    {
        if (Form?.Personel is not { } personel)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new MetinKartiViewModel(
            $"{personel.AdSoyad} · Geçici parola",
            $"Personel bu parolayla girip hemen kendi parolasını belirleyecek. {Form.ParolaIpucu}",
            "Parolayı ata",
            ParolaKurali.EnUzunUzunluk,
            [],
            cokluSecim: false,
            zorunlu: true));
        if (sonuc is not null)
        {
            await YurutAsync<PersonelServisi>(
                servis => servis.ParolaSifirlaAsync(personel.Id, sonuc.Metin),
                $"{personel.AdSoyad} için geçici parola atandı.");
            await YukleAsync(personel.Id);
        }
    }

    [RelayCommand]
    private Task AktiflikDegistirAsync()
    {
        if (Form?.Personel is not { } personel)
        {
            return Task.CompletedTask;
        }

        return personel.AktifMi
            ? OnaylayipYapAsync<PersonelServisi>(
                $"{personel.AdSoyad} pasifleştirilsin mi?",
                "Personel giriş yapamaz ve açık oturumu kapanır. Geçmiş kayıtları korunur; sonradan aktifleştirilebilir.",
                "Pasifleştir",
                servis => servis.PasiflestirAsync(personel.Id),
                $"{personel.AdSoyad} pasifleştirildi.",
                personel.Id)
            : YurutVeYukleAsync(servis => servis.AktiflestirAsync(personel.Id), $"{personel.AdSoyad} aktifleştirildi.", personel.Id);
    }

    [RelayCommand]
    private Task SilAsync()
    {
        if (Form?.Personel is not { } personel)
        {
            return Task.CompletedTask;
        }

        return OnaylayipYapAsync<PersonelServisi>(
            $"{personel.AdSoyad} silinsin mi?",
            "Personel listeden kaldırılır ve giriş yapamaz. Aldığı siparişler, ödemeler ve işlem günlüğü kayıtları raporlarda korunur.",
            "Sil",
            servis => servis.SilAsync(personel.Id),
            $"{personel.AdSoyad} silindi.");
    }

    private async Task YurutVeYukleAsync(Func<PersonelServisi, Task> islem, string mesaj, int secilecekId)
    {
        if (await YurutAsync(islem, mesaj))
        {
            await YukleAsync(secilecekId);
        }
    }
}
