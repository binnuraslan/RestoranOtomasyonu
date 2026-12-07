using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Personeller;

/// <summary>
/// Personel ekleme, düzenleme, pasifleştirme, silme ve parola sıfırlama. Tüm işlemler
/// <see cref="Yetki.PersonelYonetimi"/> ister ve işlem günlüğüne yazılır.
/// </summary>
/// <remarks>
/// Restoranın yöneticisiz kalmaması için son aktif yönetici pasifleştirilemez ve silinemez;
/// yönetici kendi hesabını da pasifleştiremez ve silemez.
/// </remarks>
public sealed class PersonelServisi(
    IDepo<Personel> personeller,
    IslemBaglami baglam,
    IParolaOzetleyici parolaOzetleyici)
{
    public async Task<IReadOnlyList<PersonelOzeti>> ListeleAsync(bool pasiflerDahil = true, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var liste = pasiflerDahil
            ? await personeller.ListeleAsync(iptal)
            : await personeller.ListeleAsync(p => p.AktifMi, iptal);
        return liste
            .OrderByDescending(p => p.AktifMi)
            .ThenBy(p => PersonelRoluUzantilari.Bul(p))
            .ThenBy(p => p.Ad, TurkceSiralama.Karsilastirici)
            .ThenBy(p => p.Soyad, TurkceSiralama.Karsilastirici)
            .Select(PersonelOzeti.Olustur)
            .ToList();
    }

    /// <summary>
    /// Yeni personel ekler. Yöneticinin belirlediği geçici parola ilk girişte değiştirilmek zorundadır.
    /// </summary>
    /// <exception cref="GecersizDegerIstisnasi">Bilgiler ya da parola kurallara uymuyorsa, kullanıcı adı kullanılıyorsa.</exception>
    public async Task<PersonelOzeti> EkleAsync(PersonelRolu rol, PersonelBilgisi bilgi, string geciciParola, DateOnly? iseGirisTarihi = null, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        ParolaKurali.Denetle(geciciParola);
        await KullaniciAdiBosOlmaliAsync(bilgi.KullaniciAdi, haricId: null, iptal);

        var tarih = iseGirisTarihi ?? DateOnly.FromDateTime(Domain.Ortak.YerelSaat.Cevir(baglam.Simdi));
        var ozet = parolaOzetleyici.Ozetle(geciciParola);
        var personel = rol.Olustur(bilgi, ozet, tarih);
        personel.ParolaOzetiniDegistir(ozet, geciciMi: true);
        personeller.Ekle(personel);
        baglam.Gunluge(IslemTuru.PersonelEklendi, yonetici, $"{personel} eklendi (kullanıcı adı: {personel.KullaniciAdi}).");
        await baglam.KaydetAsync(iptal);
        return PersonelOzeti.Olustur(personel);
    }

    /// <exception cref="KayitBulunamadiIstisnasi">Personel yoksa.</exception>
    public async Task<PersonelOzeti> GuncelleAsync(int id, PersonelBilgisi bilgi, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var personel = await BulAsync(id, iptal);
        await KullaniciAdiBosOlmaliAsync(bilgi.KullaniciAdi, haricId: id, iptal);

        var eski = $"{personel.AdSoyad}, {personel.KullaniciAdi}";
        personel.BilgileriGuncelle(bilgi.Ad, bilgi.Soyad, bilgi.Telefon);
        personel.KullaniciAdiniDegistir(bilgi.KullaniciAdi);
        baglam.Gunluge(IslemTuru.PersonelGuncellendi, yonetici, $"{personel} güncellendi (önceki: {eski}).");
        await baglam.KaydetAsync(iptal);
        return PersonelOzeti.Olustur(personel);
    }

    /// <summary>Personelin girişini ve tüm işlemlerini durdurur; geçmiş kayıtları korunur.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Kendi hesabıysa, son aktif yöneticiyse ya da zaten pasifse.</exception>
    public async Task PasiflestirAsync(int id, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var personel = await BulAsync(id, iptal);
        await KapatilabilirOlmaliAsync(yonetici, personel, "pasifleştiremezsiniz", iptal);

        personel.Pasiflestir();
        baglam.Gunluge(IslemTuru.PersonelPasiflestirildi, yonetici, $"{personel} pasifleştirildi.");
        await baglam.KaydetAsync(iptal);
    }

    public async Task AktiflestirAsync(int id, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var personel = await BulAsync(id, iptal);

        personel.Aktiflestir();
        baglam.Gunluge(IslemTuru.PersonelAktiflestirildi, yonetici, $"{personel} aktifleştirildi.");
        await baglam.KaydetAsync(iptal);
    }

    /// <summary>
    /// Personeli listeden kaldırır (yumuşak silme). Aldığı siparişler, ödemeler ve günlük kayıtları
    /// raporlarda adıyla görünmeye devam eder.
    /// </summary>
    /// <exception cref="GecersizIslemIstisnasi">Kendi hesabıysa ya da son aktif yöneticiyse.</exception>
    public async Task SilAsync(int id, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var personel = await BulAsync(id, iptal);
        await KapatilabilirOlmaliAsync(yonetici, personel, "silemezsiniz", iptal);

        personeller.Sil(personel);
        baglam.Gunluge(IslemTuru.PersonelSilindi, yonetici, $"{personel} silindi.");
        await baglam.KaydetAsync(iptal);
    }

    /// <summary>
    /// Parolasını unutan personele geçici parola belirler; personel ilk girişte kendi parolasını
    /// belirlemek zorunda kalır. Yönetici kendi parolasını buradan değil, "Parolamı değiştir"den değiştirir.
    /// </summary>
    public async Task ParolaSifirlaAsync(int id, string geciciParola, CancellationToken iptal = default)
    {
        var yonetici = await baglam.PersonelAsync(Yetki.PersonelYonetimi, iptal);
        var personel = await BulAsync(id, iptal);
        if (personel.AyniKayitMi(yonetici))
        {
            throw new GecersizIslemIstisnasi("Kendi parolanızı \"Parolamı değiştir\" ekranından değiştirin.");
        }

        ParolaKurali.Denetle(geciciParola);
        personel.ParolaOzetiniDegistir(parolaOzetleyici.Ozetle(geciciParola), geciciMi: true);
        baglam.Gunluge(IslemTuru.ParolaSifirlandi, yonetici, $"{personel} için geçici parola belirlendi.");
        await baglam.KaydetAsync(iptal);
    }

    private async Task<Personel> BulAsync(int id, CancellationToken iptal)
    {
        return await personeller.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Personel", id);
    }

    private async Task KullaniciAdiBosOlmaliAsync(string kullaniciAdi, int? haricId, CancellationToken iptal)
    {
        var ad = (kullaniciAdi ?? string.Empty).Trim().ToLowerInvariant();
        if (await personeller.VarMiAsync(p => p.KullaniciAdi == ad && p.Id != haricId, iptal))
        {
            throw new GecersizDegerIstisnasi("Kullanıcı adı", "Bu kullanıcı adı başka bir personel tarafından kullanılıyor.");
        }
    }

    /// <summary>Restoranın yöneticisiz kalmasını ve yöneticinin kendini dışarıda bırakmasını engeller.</summary>
    private async Task KapatilabilirOlmaliAsync(Personel yonetici, Personel personel, string fiil, CancellationToken iptal)
    {
        if (personel.AyniKayitMi(yonetici))
        {
            throw new GecersizIslemIstisnasi($"Kendi hesabınızı {fiil}.");
        }

        if (personel is Yonetici && personel.AktifMi
            && !await personeller.VarMiAsync(p => p is Yonetici && p.AktifMi && p.Id != personel.Id, iptal))
        {
            throw new GecersizIslemIstisnasi($"{personel.AdSoyad} son aktif yönetici; restoran yöneticisiz kalamaz.");
        }
    }
}
