using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.ViewModels.Kartlar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels;

/// <summary>Adisyondaki bir satır.</summary>
public sealed class KalemSatiri(SiparisKalemiModeli kalem) : GuncellenenOge<SiparisKalemiModeli>(kalem)
{
    public string AdetMetni => $"{Model.Adet} ×";

    public string UrunAdi => Model.UrunAdi;

    public string Tutar => Model.Tutar.ToString();

    public string? Not => Model.Not;

    public bool NotVar => Model.Not is not null;

    public string NotDugmesi => NotVar ? "Notu değiştir" : "Not ekle";

    public string DurumAdi => Model is { GecikmisMi: true } ? $"{Model.DurumAdi} · gecikti" : Model.DurumAdi;

    /// <summary>Mutfağa gönderilmemiş: adedi ve notu değiştirilebilir, çıkarılabilir.</summary>
    public bool GonderilmediMi => Model.Durum == KalemDurumu.Beklemede;

    public bool HazirMi => Model.Durum == KalemDurumu.Hazir;

    public bool IptalEdildiMi => Model.Durum == KalemDurumu.IptalEdildi;

    public bool GecikmisMi => Model.GecikmisMi;

    /// <summary>Gönderilmiş ve iptal edilmemiş: yalnızca yönetici onayıyla iptal edilebilir.</summary>
    public bool IptalEdilebilirMi => !GonderilmediMi && !IptalEdildiMi;

    public string? IptalMetni => IptalEdildiMi ? $"Neden: {Model.IptalNedeni}" : null;
}

/// <summary>
/// Bir masanın sipariş ekranı: solda kategori sekmeleri ve ürün kartları, sağda masanın adisyonu. Ürüne
/// dokununca hemen 1 adet eklenir; adet ve not adisyondaki satırdan değiştirilir.
/// </summary>
public sealed partial class SiparisViewModel(SayfaBaglami baglam, int siparisId, Action geriDon)
    : YenilenenSayfaViewModel(baglam), IAyrilmaDenetimi
{
    /// <summary>Not kartındaki hazır seçenekler.</summary>
    private static readonly IReadOnlyList<string> HazirNotlar =
        ["acısız", "az acılı", "bol acılı", "az pişmiş", "iyi pişmiş", "soğansız", "sossuz", "tuzsuz"];

    private static readonly IReadOnlyList<string> HazirIptalNedenleri =
        ["Müşteri vazgeçti", "Yanlış sipariş girildi", "Mutfak hatası", "Ürün kalmadı"];

    /// <summary>
    /// Siparişi değiştiren işlemler ve yenilemeler tek sırada yürür. Ürünlere art arda hızlı dokunulduğunda
    /// hepsi sırayla eklenir; o sırada gelen bir yenileme de ekrana eski veriyi yazamaz.
    /// </summary>
    private readonly SemaphoreSlim _sira = new(1, 1);

    private bool _menuYuklendi;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(Baslik), nameof(AltBaslik), nameof(SiparisNotu), nameof(SiparisNotuVar), nameof(AdisyonBos),
        nameof(AraToplam), nameof(IndirimVar), nameof(IndirimMetni), nameof(IndirimTutari), nameof(OdemeVar),
        nameof(Odenen), nameof(OdenecekEtiketi), nameof(Odenecek), nameof(GonderilmemisAdet),
        nameof(GonderMetni), nameof(HazirVar), nameof(HazirMetni), nameof(HesapIstendiMi), nameof(HesapMetni))]
    [NotifyCanExecuteChangedFor(nameof(MutfagaGonderCommand), nameof(HesapIsteDegistirCommand), nameof(IndirimiKaldirCommand))]
    public partial SiparisDetayi? Detay { get; private set; }

    public ObservableCollection<KalemSatiri> Kalemler { get; } = [];

    // ----------------------------------------------------------- Adisyon metinleri

    public string Baslik => Detay is null ? "Sipariş" : $"{Detay.MasaAdi} · {Detay.BolgeAdi}";

    public string AltBaslik => Detay is null
        ? string.Empty
        : $"{Detay.KisiSayisi} kişi · {Detay.GarsonAdi} · açılış {Sureler.Saat(Detay.AcilisZamani)}";

    public string? SiparisNotu => Detay?.Not;

    public bool SiparisNotuVar => SiparisNotu is not null;

    public bool AdisyonBos => Detay is { Kalemler.Count: 0 };

    public string AraToplam => Detay?.AraToplam.ToString() ?? string.Empty;

    public bool IndirimVar => Detay?.IndirimAciklamasi is not null;

    public string IndirimMetni => Detay?.IndirimAciklamasi ?? string.Empty;

    public string IndirimTutari => $"−{Detay?.IndirimTutari}";

    public bool OdemeVar => Detay is { OdenenTutar.SifirMi: false };

    public string Odenen => $"−{Detay?.OdenenTutar}";

    public string OdenecekEtiketi => OdemeVar ? "Kalan" : "Toplam";

    public string Odenecek => Detay?.KalanTutar.ToString() ?? string.Empty;

    /// <summary>Mutfağa gönderilmemiş toplam ürün adedi.</summary>
    public int GonderilmemisAdet => Detay?.Kalemler.Where(k => k.Durum == KalemDurumu.Beklemede).Sum(k => k.Adet) ?? 0;

    public string GonderMetni => GonderilmemisAdet > 0 ? $"Mutfağa gönder ({GonderilmemisAdet})" : "Mutfağa gönder";

    public bool HazirVar => Detay is { ServisBekleyenSayisi: > 0 };

    public string HazirMetni => $"Hazır olanları servis et ({Detay?.ServisBekleyenSayisi})";

    public bool HesapIstendiMi => Detay is { HesapIstendiMi: true };

    public string HesapMetni => HesapIstendiMi ? "Hesap isteğini geri al" : "Hesap iste";

    // ----------------------------------------------------------- Menü

    [ObservableProperty]
    public partial IReadOnlyList<MenuKategorisi> Kategoriler { get; private set; } = [];

    [ObservableProperty]
    public partial MenuKategorisi? SeciliKategori { get; set; }

    // ----------------------------------------------------------- Yenileme

    protected override async Task<string?> VerileriGetirAsync()
    {
        string? menuHatasi = null;
        if (!_menuYuklendi)
        {
            menuHatasi = await MenuyuGetirAsync();
        }

        // Kullanıcının bir işlemi sürüyorsa bu tur atlanır; işlem bitince ekran zaten güncellenir.
        if (!await _sira.WaitAsync(0))
        {
            return menuHatasi;
        }

        try
        {
            SiparisDetayi? yeni = null;
            var (basarili, hata) = await DeneAsync<SiparisServisi>(async servis => yeni = await servis.GetirAsync(siparisId));
            if (!basarili)
            {
                return hata;
            }

            Goster(yeni!);
            return menuHatasi;
        }
        finally
        {
            _sira.Release();
        }
    }

    private async Task<string?> MenuyuGetirAsync()
    {
        IReadOnlyList<MenuKategorisi> menu = [];
        var (basarili, hata) = await DeneAsync<MenuServisi>(async servis => menu = await servis.SiparisMenusuAsync());
        if (!basarili)
        {
            return hata;
        }

        var seciliId = SeciliKategori?.Id;
        Kategoriler = menu;
        SeciliKategori = menu.FirstOrDefault(k => k.Id == seciliId) ?? menu.FirstOrDefault();
        _menuYuklendi = true;
        return null;
    }

    private void Goster(SiparisDetayi detay)
    {
        if (!detay.AcikMi)
        {
            // Hesap kasada kapandı ya da sipariş iptal edildi; masa artık boş.
            if (Gorunur)
            {
                Baglam.Kaplama.Kapat();
                Baglam.Bildirimler.Goster(detay.Durum == SiparisDurumu.IptalEdildi
                    ? $"{detay.MasaAdi} siparişi iptal edildi."
                    : $"{detay.MasaAdi} hesabı kapandı.");
                geriDon();
            }

            return;
        }

        Detay = detay;
        Kalemler.Esitle(detay.Kalemler, k => k.Id, k => new KalemSatiri(k));
    }

    // ----------------------------------------------------------- Sipariş alma

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task UrunEkleAsync(MenuUrunu urun)
    {
        return IslemAsync(servis => servis.KalemEkleAsync(siparisId, urun.Id));
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AdetArtirAsync(KalemSatiri satir)
    {
        // Adet, sıra gelince okunur: art arda dokunuşlarda her biri bir öncekinin sonucunun üstüne eklenir.
        return IslemAsync(servis => servis.KalemAdediniDegistirAsync(siparisId, satir.Model.Id, satir.Model.Adet + 1));
    }

    /// <summary>Adedi azaltır; son adet de azaltılırsa satır çıkarılır.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task AdetAzaltAsync(KalemSatiri satir)
    {
        return IslemAsync(servis => satir.Model.Adet > 1
            ? servis.KalemAdediniDegistirAsync(siparisId, satir.Model.Id, satir.Model.Adet - 1)
            : servis.KalemCikarAsync(siparisId, satir.Model.Id));
    }

    [RelayCommand]
    private async Task NotDegistirAsync(KalemSatiri satir)
    {
        var sonuc = await Baglam.Kaplama.SorAsync(new MetinKartiViewModel(
            $"{satir.Model.Adet} × {satir.UrunAdi}",
            "Mutfak için not. Boş bırakırsanız not silinir.",
            "Kaydet",
            SiparisKalemi.NotEnUzun,
            HazirNotlar,
            cokluSecim: true,
            zorunlu: false,
            satir.Not));
        if (sonuc is not null)
        {
            await IslemAsync(servis => servis.KalemNotunuDegistirAsync(siparisId, satir.Model.Id, sonuc.Metin));
        }
    }

    private bool GonderilebilirMi()
    {
        return GonderilmemisAdet > 0;
    }

    [RelayCommand(CanExecute = nameof(GonderilebilirMi))]
    private Task MutfagaGonderAsync()
    {
        return GonderAsync();
    }

    private async Task<bool> GonderAsync()
    {
        var gonderildi = await IslemAsync(servis => servis.MutfagaGonderAsync(siparisId), "Mutfağa gönderildi.");

        // Gönderim stoğu düşürür; yetersiz kalan ürünler menüde soluk görünsün.
        await MenuyuGetirAsync();
        return gonderildi;
    }

    [RelayCommand]
    private Task ServisEtAsync(KalemSatiri satir)
    {
        return IslemAsync(servis => servis.ServisEdildiAsync(siparisId, satir.Model.Id), $"{satir.UrunAdi} servis edildi.");
    }

    [RelayCommand]
    private Task HazirlariServisEtAsync()
    {
        return IslemAsync(servis => servis.HazirlariServisEtAsync(siparisId), "Hazır ürünler servis edildi.");
    }

    private bool SiparisVarMi()
    {
        return Detay is not null;
    }

    /// <summary>Müşteri hesabı istedi (ya da yanlışlıkla basıldıysa geri alınır).</summary>
    [RelayCommand(CanExecute = nameof(SiparisVarMi))]
    private Task HesapIsteDegistirAsync()
    {
        return HesapIstendiMi
            ? IslemAsync(servis => servis.HesapIsteginiGeriAlAsync(siparisId), "Hesap isteği geri alındı.")
            : IslemAsync(servis => servis.HesapIsteAsync(siparisId), "Hesap istendi; kasaya bildirildi.");
    }

    // ----------------------------------------------------------- Yönetici onayı isteyen işlemler

    [RelayCommand]
    private async Task KalemIptalAsync(KalemSatiri satir)
    {
        var neden = await NedenSorAsync(
            $"{satir.Model.Adet} × {satir.UrunAdi} iptali",
            "Ürün mutfağa gönderildiği için kullanılan malzeme stoğa dönmez (fire sayılır).",
            "İptal et");
        if (neden is not null)
        {
            await OnayliIslemAsync(
                Yetki.IptalVeIndirim,
                $"{Detay!.MasaAdi} · {satir.Model.Adet} × {satir.UrunAdi} iptali ({satir.Tutar})",
                (servis, onay) => servis.GonderilmisKalemiIptalEtAsync(siparisId, satir.Model.Id, neden, onay),
                "Ürün iptal edildi.");
        }
    }

    [RelayCommand]
    private async Task IndirimUygulaAsync()
    {
        if (Detay is null)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new IndirimKartiViewModel(Detay.MasaAdi, Detay.AraToplam));
        if (sonuc is not null)
        {
            await OnayliIslemAsync(
                Yetki.IptalVeIndirim,
                $"{Detay.MasaAdi} · {Indirim.Olustur(sonuc.Tur, sonuc.Deger).Aciklama}",
                (servis, onay) => servis.IndirimUygulaAsync(siparisId, sonuc.Tur, sonuc.Deger, sonuc.Neden, onay),
                "İndirim uygulandı.");
        }
    }

    private bool IndirimVarMi()
    {
        return IndirimVar;
    }

    [RelayCommand(CanExecute = nameof(IndirimVarMi))]
    private Task IndirimiKaldirAsync()
    {
        return OnayliIslemAsync(
            Yetki.IptalVeIndirim,
            $"{Detay!.MasaAdi} · {IndirimMetni} kaldırılıyor",
            (servis, onay) => servis.IndirimiKaldirAsync(siparisId, onay),
            "İndirim kaldırıldı.");
    }

    [RelayCommand]
    private async Task SiparisiIptalEtAsync()
    {
        if (Detay is null)
        {
            return;
        }

        var neden = await NedenSorAsync(
            $"{Detay.MasaAdi} siparişini iptal et",
            $"Siparişin tamamı ({Detay.AraToplam}) iptal edilir ve masa boşalır. Bu işlem geri alınamaz.",
            "Siparişi iptal et");
        if (neden is not null)
        {
            await OnayliIslemAsync(
                Yetki.IptalVeIndirim,
                $"{Detay.MasaAdi} · siparişin tamamı iptal ({Detay.AraToplam})",
                (servis, onay) => servis.SiparisiIptalEtAsync(siparisId, neden, onay));
        }
    }

    [RelayCommand]
    private async Task GarsonDevretAsync()
    {
        if (Detay is null)
        {
            return;
        }

        IReadOnlyList<PersonelSecenegi> garsonlar = [];
        if (!await YurutAsync<SiparisServisi>(async servis => garsonlar = await servis.DevredilebilirGarsonlarAsync()))
        {
            return;
        }

        var secim = await Baglam.Kaplama.SorAsync(new SecimKartiViewModel(
            $"{Detay.MasaAdi} · Garson değiştir",
            $"Masa şu an {Detay.GarsonAdi} üzerinde. Kime devredilsin?",
            garsonlar.Where(g => g.Id != Detay.GarsonId).Select(g => new Secenek(g.Id, g.AdSoyad)).ToList(),
            "Masanın devredilebileceği başka garson yok."));
        if (secim is not null)
        {
            await OnayliIslemAsync(
                Yetki.MasaDevri,
                $"{Detay.MasaAdi} · {Detay.GarsonAdi} → {secim.Baslik}",
                (servis, onay) => servis.GarsonDevretAsync(siparisId, secim.Id, onay),
                $"Masa {secim.Baslik} üzerine devredildi.");
        }
    }

    // ----------------------------------------------------------- Diğer masa işlemleri

    [RelayCommand]
    private async Task MasaDegistirAsync()
    {
        if (Detay is null)
        {
            return;
        }

        IReadOnlyList<MasaDurumu> masalar = [];
        if (!await YurutAsync<SalonServisi>(async servis => masalar = await servis.MasaDurumlariAsync()))
        {
            return;
        }

        var secim = await Baglam.Kaplama.SorAsync(new SecimKartiViewModel(
            $"{Detay.MasaAdi} · Masa değiştir",
            "Sipariş hangi masaya taşınsın? Yalnızca boş masalar gösterilir.",
            masalar.Where(m => m.Doluluk == MasaDoluluk.Bos)
                .Select(m => new Secenek(m.MasaId, m.MasaAdi, $"{m.BolgeAdi} · {m.Kapasite} kişilik"))
                .ToList(),
            "Şu an boş masa yok."));
        if (secim is not null)
        {
            await IslemAsync(servis => servis.MasaDegistirAsync(siparisId, secim.Id), $"Sipariş taşındı: {secim.Baslik}.");
        }
    }

    [RelayCommand]
    private async Task KisiSayisiDegistirAsync()
    {
        if (Detay is null)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(
            new KisiSayisiKartiViewModel($"{Detay.MasaAdi} · Kaç kişi?", "Kaydet", Siparis.EnFazlaKisi, Detay.KisiSayisi));
        if (sonuc is not null)
        {
            await IslemAsync(servis => servis.KisiSayisiniDegistirAsync(siparisId, sonuc.KisiSayisi));
        }
    }

    [RelayCommand]
    private async Task SiparisNotuDegistirAsync()
    {
        if (Detay is null)
        {
            return;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new MetinKartiViewModel(
            $"{Detay.MasaAdi} · Sipariş notu",
            "Siparişin geneline ait not (ör. doğum günü, tatlıya mum). Boş bırakırsanız not silinir.",
            "Kaydet",
            Siparis.NotEnUzun,
            [],
            cokluSecim: false,
            zorunlu: false,
            Detay.Not));
        if (sonuc is not null)
        {
            await IslemAsync(servis => servis.NotGuncelleAsync(siparisId, sonuc.Metin));
        }
    }

    // ----------------------------------------------------------- Ayrılma

    [RelayCommand]
    private async Task GeriAsync()
    {
        if (await AyrilabilirMiAsync())
        {
            geriDon();
        }
    }

    /// <summary>Mutfağa gönderilmemiş ürün varsa garsonu uyarır; unutulan sipariş müşteriyi bekletmesin.</summary>
    public async Task<bool> AyrilabilirMiAsync()
    {
        // Sürmekte olan ürün ekleme işlemi varsa bitmesi beklenir; yoksa son dokunulan ürün sayılmazdı.
        await _sira.WaitAsync();
        _sira.Release();

        if (GonderilmemisAdet == 0)
        {
            return true;
        }

        var sonuc = await Baglam.Kaplama.SorAsync(new SoruKartiViewModel(
            $"Gönderilmemiş {GonderilmemisAdet} ürün var",
            $"{Detay!.MasaAdi} siparişinde mutfağa gönderilmemiş ürünler var. Göndermezseniz hazırlanmaya başlanmaz.",
            "Mutfağa gönder ve dön",
            "Sonra göndereceğim"));
        return sonuc?.Yanit switch
        {
            SoruYaniti.Birincil => await GonderAsync(),
            SoruYaniti.Ikincil => true,
            _ => false,
        };
    }

    // ----------------------------------------------------------- Yardımcılar

    private async Task<string?> NedenSorAsync(string baslik, string aciklama, string onayMetni)
    {
        var sonuc = await Baglam.Kaplama.SorAsync(new MetinKartiViewModel(
            baslik, aciklama, onayMetni, SiparisKalemi.IptalNedeniEnUzun, HazirIptalNedenleri, cokluSecim: false, zorunlu: true));
        return sonuc?.Metin;
    }

    private Task<bool> IslemAsync(Func<SiparisServisi, Task<SiparisDetayi>> islem, string? basariMesaji = null)
    {
        return SiradaAsync(guncelle => YurutAsync<SiparisServisi>(async servis => guncelle(await islem(servis)), basariMesaji));
    }

    private Task<bool> OnayliIslemAsync(
        Yetki gerekenYetki,
        string islemAdi,
        Func<SiparisServisi, YoneticiOnayi?, Task<SiparisDetayi>> islem,
        string? basariMesaji = null)
    {
        return SiradaAsync(guncelle => OnayliYurutAsync<SiparisServisi>(
            gerekenYetki,
            islemAdi,
            async (servis, onay) => guncelle(await islem(servis, onay)),
            basariMesaji));
    }

    /// <summary>İşlemi sıraya alır; başarılı olursa dönen siparişi ekranda gösterir.</summary>
    private async Task<bool> SiradaAsync(Func<Action<SiparisDetayi>, Task<bool>> islem)
    {
        await _sira.WaitAsync();
        try
        {
            SiparisDetayi? yeni = null;
            if (!await islem(detay => yeni = detay))
            {
                return false;
            }

            Goster(yeni!);
            return true;
        }
        finally
        {
            _sira.Release();
        }
    }
}
