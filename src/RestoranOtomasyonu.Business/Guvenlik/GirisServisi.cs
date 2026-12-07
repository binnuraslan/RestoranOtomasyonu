using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>Giriş, çıkış, oturum zaman aşımı ve personelin kendi parolasını değiştirmesi.</summary>
public sealed class GirisServisi(
    IDepo<Personel> personeller,
    IslemBaglami baglam,
    IParolaOzetleyici parolaOzetleyici,
    GirisDenemeSayaci denemeSayaci,
    Oturum oturum)
{
    /// <summary>Kullanıcı adının mı parolanın mı hatalı olduğunu bilerek söylemeyen ortak mesaj.</summary>
    public const string HataliGirisMesaji = "Kullanıcı adı ya da parola hatalı.";

    /// <summary>Kullanıcı adı ve parolayı doğrulayıp oturumu açar.</summary>
    /// <returns>
    /// Oturum açan personel. <see cref="AktifKullanici.ParolaDegistirilmeli"/> ise arayüz önce
    /// parola değiştirme ekranını açmalıdır; o zamana kadar diğer işlemler reddedilir.
    /// </returns>
    /// <exception cref="GirisBasarisizIstisnasi">Bilgiler hatalıysa, giriş kilitliyse ya da hesap pasifse.</exception>
    public async Task<AktifKullanici> GirisYapAsync(string kullaniciAdi, string parola, CancellationToken iptal = default)
    {
        if (oturum.AcikMi)
        {
            throw new GecersizIslemIstisnasi("Zaten açık bir oturum var; önce çıkış yapın.");
        }

        var ad = GirisDenemeSayaci.Anahtar(kullaniciAdi ?? string.Empty);
        if (ad.Length == 0 || string.IsNullOrEmpty(parola))
        {
            throw new GecersizDegerIstisnasi("Kullanıcı adı", "Kullanıcı adı ve parola girilmelidir.");
        }

        if (denemeSayaci.KalanKilitSuresi(ad) is { } kalan)
        {
            throw new GirisBasarisizIstisnasi(GirisDenemeSayaci.KilitMesaji(kalan));
        }

        var personel = (await personeller.ListeleAsync(p => p.KullaniciAdi == ad, iptal)).FirstOrDefault();
        if (!baglam.ParolaDogruMu(personel, parola))
        {
            var kilitlendi = denemeSayaci.HataliDenemeKaydet(ad);
            baglam.Gunluge(IslemTuru.BasariliOlmayanGiris, personel, ad, personel is null ? "Kayıtlı olmayan kullanıcı adı." : "Hatalı parola.");
            if (kilitlendi)
            {
                baglam.Gunluge(
                    IslemTuru.GirisKilitlendi,
                    personel,
                    ad,
                    $"{GirisDenemeSayaci.EnFazlaHataliDeneme} hatalı deneme; giriş {(int)GirisDenemeSayaci.KilitSuresi.TotalMinutes} dakika engellendi.");
            }

            await baglam.KaydetAsync(iptal);
            throw new GirisBasarisizIstisnasi(kilitlendi ? GirisDenemeSayaci.KilitMesaji(GirisDenemeSayaci.KilitSuresi) : HataliGirisMesaji);
        }

        // Parola doğru olduğu için hesabın durumunu söylemek bilgi sızdırmaz.
        if (!personel!.AktifMi)
        {
            baglam.Gunluge(IslemTuru.BasariliOlmayanGiris, personel, ad, "Pasif hesapla giriş denemesi.");
            await baglam.KaydetAsync(iptal);
            throw new GirisBasarisizIstisnasi("Hesabınız pasif durumda; yöneticinize başvurun.");
        }

        denemeSayaci.Sifirla(ad);
        baglam.Gunluge(IslemTuru.GirisYapildi, personel, $"{personel.RolAdi} olarak giriş yapıldı.");
        await baglam.KaydetAsync(iptal);

        var kullanici = AktifKullanici.Olustur(personel);
        oturum.Baslat(kullanici);
        return kullanici;
    }

    /// <summary>Oturumu kapatır. Oturum zaten kapalıysa bir şey yapmaz.</summary>
    public Task CikisYapAsync(CancellationToken iptal = default)
    {
        return baglam.OturumuKapatAsync(OturumKapanmaNedeni.Cikis, iptal);
    }

    /// <summary>
    /// Arayüzün zamanlayıcısı tarafından düzenli aralıklarla çağrılır; süre dolduysa oturumu kapatır
    /// (<see cref="IOturum.Kapandi"/> olayı tetiklenir).
    /// </summary>
    /// <returns>Oturum bu çağrıyla kapandıysa <c>true</c>.</returns>
    public async Task<bool> ZamanAsiminiDenetleAsync(CancellationToken iptal = default)
    {
        if (!oturum.ZamanAsimiDolduMu())
        {
            return false;
        }

        await baglam.OturumuKapatAsync(OturumKapanmaNedeni.ZamanAsimi, iptal);
        return true;
    }

    /// <summary>
    /// Oturumdaki personelin kendi parolasını değiştirir. Parolası yönetici tarafından belirlenmiş
    /// (değiştirmesi zorunlu) personel de bu metodu kullanır.
    /// </summary>
    /// <exception cref="OturumGerekliIstisnasi">Oturum yoksa.</exception>
    /// <exception cref="GecersizDegerIstisnasi">Mevcut parola hatalıysa, yeni parola kurallara uymuyorsa ya da eşleşmiyorsa.</exception>
    public async Task<AktifKullanici> ParolamiDegistirAsync(string mevcutParola, string yeniParola, string yeniParolaTekrar, CancellationToken iptal = default)
    {
        var kullanici = oturum.Kullanici ?? throw new OturumGerekliIstisnasi("Parola değiştirmek için giriş yapmalısınız.");
        var personel = await personeller.GetirAsync(kullanici.PersonelId, iptal)
            ?? throw new OturumGerekliIstisnasi("Hesabınız bulunamadı; yeniden giriş yapın.");

        if (!parolaOzetleyici.Dogrula(mevcutParola ?? string.Empty, personel.ParolaOzeti))
        {
            throw new GecersizDegerIstisnasi("Mevcut parola", "Mevcut parola hatalı.");
        }

        ParolaKurali.Denetle(yeniParola);
        if (yeniParola != yeniParolaTekrar)
        {
            throw new GecersizDegerIstisnasi("Parola tekrarı", "Parolalar eşleşmiyor.");
        }

        if (yeniParola == mevcutParola)
        {
            throw new GecersizDegerIstisnasi("Yeni parola", "Yeni parola mevcut paroladan farklı olmalıdır.");
        }

        personel.ParolaOzetiniDegistir(parolaOzetleyici.Ozetle(yeniParola));
        baglam.Gunluge(IslemTuru.ParolaDegistirildi, personel, "Personel kendi parolasını değiştirdi.");
        await baglam.KaydetAsync(iptal);

        var guncel = AktifKullanici.Olustur(personel);
        oturum.Guncelle(guncel);
        oturum.EtkinlikKaydet();
        return guncel;
    }
}
