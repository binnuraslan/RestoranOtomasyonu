using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Giriş, hatalı deneme kilidi, oturum zaman aşımı ve parola değiştirme testleri.</summary>
public class GirisServisiTestleri
{
    private readonly IsOrtami _ortam = new();

    [Fact]
    public async Task DogruBilgilerle_OturumAcilmaliVeGunlugeYazilmali()
    {
        var kullanici = await _ortam.GirisServisi.GirisYapAsync("  AYSE ", IsOrtami.Parola);

        Assert.Equal(_ortam.Garson.Id, kullanici.PersonelId);
        Assert.Equal("Garson", kullanici.RolAdi);
        Assert.True(kullanici.YetkisiVarMi(Yetki.SiparisYonetimi));
        Assert.Same(kullanici, _ortam.Oturum.Kullanici);
        Assert.Single(_ortam.Gunluk(IslemTuru.GirisYapildi));
    }

    [Fact]
    public async Task HataliParolaVeBilinmeyenKullanici_AyniMesajiVermeli()
    {
        var hataliParola = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        var bilinmeyen = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("kimse", "Yanlis123"));

        Assert.Equal(GirisServisi.HataliGirisMesaji, hataliParola.Message);
        Assert.Equal(hataliParola.Message, bilinmeyen.Message);
        Assert.False(_ortam.Oturum.AcikMi);

        var kayitlar = _ortam.Gunluk(IslemTuru.BasariliOlmayanGiris);
        Assert.Equal(2, kayitlar.Count);
        Assert.Equal(_ortam.Garson.Id, kayitlar[0].PersonelId);
        Assert.Null(kayitlar[1].PersonelId);
        Assert.Equal("kimse", kayitlar[1].KullaniciAdi);
    }

    [Fact]
    public async Task BesHataliDenemede_GirisBesDakikaKilitlenmeli()
    {
        for (var i = 1; i < GirisDenemeSayaci.EnFazlaHataliDeneme; i++)
        {
            await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        }

        var kilit = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        Assert.Contains("5 dakika", kilit.Message);
        Assert.Single(_ortam.Gunluk(IslemTuru.GirisKilitlendi));

        // Kilitliyken doğru parola da kabul edilmez.
        _ortam.Saat.Advance(TimeSpan.FromMinutes(4));
        var halaKilitli = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola));
        Assert.Contains("1 dakika", halaKilitli.Message);

        _ortam.Saat.Advance(TimeSpan.FromMinutes(1));
        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);
        Assert.True(_ortam.Oturum.AcikMi);
    }

    [Fact]
    public async Task BasariliGiris_HataSayaciniSifirlamali()
    {
        for (var i = 1; i < GirisDenemeSayaci.EnFazlaHataliDeneme; i++)
        {
            await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        }

        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);
        await _ortam.GirisServisi.CikisYapAsync();

        var hata = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        Assert.Equal(GirisServisi.HataliGirisMesaji, hata.Message);
    }

    [Fact]
    public async Task PasifHesap_DogruParolaylaBileGirisYapamamali()
    {
        _ortam.Garson.Pasiflestir();

        var hata = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola));

        Assert.Contains("pasif", hata.Message);
        Assert.False(_ortam.Oturum.AcikMi);
    }

    [Fact]
    public async Task OnDakikaIslemYapilmazsa_OturumKapanmaliVeGunlugeYazilmali()
    {
        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);
        OturumKapanmaNedeni? neden = null;
        _ortam.Oturum.Kapandi += (_, n) => neden = n;

        _ortam.Saat.Advance(TimeSpan.FromMinutes(9));
        _ortam.Oturum.EtkinlikKaydet(); // fare ya da klavye kullanmak süreyi baştan başlatır
        _ortam.Saat.Advance(TimeSpan.FromMinutes(9));
        Assert.False(await _ortam.GirisServisi.ZamanAsiminiDenetleAsync());

        _ortam.Saat.Advance(TimeSpan.FromMinutes(1));
        await Assert.ThrowsAsync<OturumGerekliIstisnasi>(() => _ortam.SalonServisi.MasaDurumlariAsync());

        Assert.False(_ortam.Oturum.AcikMi);
        Assert.Equal(OturumKapanmaNedeni.ZamanAsimi, neden);
        Assert.Single(_ortam.Gunluk(IslemTuru.OturumZamanAsimi));
    }

    /// <summary>Salon ve kasa ekranları 5 saniyede bir kendiliğinden yenilenir; bu, oturumu açık tutmamalıdır.</summary>
    [Fact]
    public async Task EkraninKendiligindenYenilenmesi_ZamanAsiminiErtelememeli()
    {
        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);

        for (var dakika = 1; dakika < 10; dakika++)
        {
            _ortam.Saat.Advance(TimeSpan.FromMinutes(1));
            await _ortam.SalonServisi.MasaDurumlariAsync();
        }

        _ortam.Saat.Advance(TimeSpan.FromMinutes(1));

        await Assert.ThrowsAsync<OturumGerekliIstisnasi>(() => _ortam.SalonServisi.MasaDurumlariAsync());
        Assert.False(_ortam.Oturum.AcikMi);
    }

    [Fact]
    public async Task AsciOturumu_ZamanAsimiylaKapanmamali()
    {
        await _ortam.GirisServisi.GirisYapAsync("mehmet", IsOrtami.Parola);

        _ortam.Saat.Advance(TimeSpan.FromHours(3));

        Assert.False(await _ortam.GirisServisi.ZamanAsiminiDenetleAsync());
        await _ortam.MutfakServisi.MutfaktakileriListeleAsync();
        Assert.True(_ortam.Oturum.AcikMi);
        Assert.Empty(_ortam.Gunluk(IslemTuru.OturumZamanAsimi));
    }

    [Fact]
    public async Task Cikis_OturumuKapatipGunlugeYazmali()
    {
        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);

        await _ortam.GirisServisi.CikisYapAsync();

        Assert.False(_ortam.Oturum.AcikMi);
        Assert.Single(_ortam.Gunluk(IslemTuru.CikisYapildi));
        await Assert.ThrowsAsync<OturumGerekliIstisnasi>(() => _ortam.SalonServisi.MasaDurumlariAsync());
    }

    [Fact]
    public async Task GeciciParolali_Personel_ParolasiniDegistirmedenIslemYapamamali()
    {
        _ortam.Garson.ParolaOzetiniDegistir(_ortam.Ozetleyici.Ozetle("Gecici123"), geciciMi: true);
        var kullanici = await _ortam.GirisServisi.GirisYapAsync("ayse", "Gecici123");
        Assert.True(kullanici.ParolaDegistirilmeli);

        await Assert.ThrowsAsync<ParolaDegistirilmeliIstisnasi>(() => _ortam.SalonServisi.MasaDurumlariAsync());

        var guncel = await _ortam.GirisServisi.ParolamiDegistirAsync("Gecici123", "YeniParola1", "YeniParola1");

        Assert.False(guncel.ParolaDegistirilmeli);
        Assert.False(_ortam.Garson.ParolaDegistirilmeli);
        Assert.Equal("ozet:YeniParola1", _ortam.Garson.ParolaOzeti);
        Assert.Single(_ortam.Gunluk(IslemTuru.ParolaDegistirildi));
        await _ortam.SalonServisi.MasaDurumlariAsync();
    }

    [Theory]
    [InlineData("Yanlis123", "YeniParola1", "YeniParola1", "Mevcut parola hatalı.")]
    [InlineData(IsOrtami.Parola, "YeniParola1", "YeniParola2", "Parolalar eşleşmiyor.")]
    [InlineData(IsOrtami.Parola, IsOrtami.Parola, IsOrtami.Parola, "Yeni parola mevcut paroladan farklı olmalıdır.")]
    [InlineData(IsOrtami.Parola, "kisa1", "kisa1", "Parola en az 8 karakter olmalıdır.")]
    public async Task ParolaDegistirme_KurallaraUymayanIstegiReddetmeli(string mevcut, string yeni, string tekrar, string mesaj)
    {
        await _ortam.GirisServisi.GirisYapAsync("ayse", IsOrtami.Parola);

        var hata = await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() => _ortam.GirisServisi.ParolamiDegistirAsync(mevcut, yeni, tekrar));

        Assert.Equal(mesaj, hata.Message);
        Assert.Equal("ozet:" + IsOrtami.Parola, _ortam.Garson.ParolaOzeti);
    }

    [Fact]
    public async Task OturumdakiPersonelPasiflestirilirse_SonrakiIslemdeOturumKapanmali()
    {
        _ortam.OturumAc(_ortam.Garson);
        _ortam.Garson.Pasiflestir();

        var hata = await Assert.ThrowsAsync<OturumGerekliIstisnasi>(() => _ortam.SalonServisi.MasaDurumlariAsync());

        Assert.Contains("pasifleştirildiği", hata.Message);
        Assert.False(_ortam.Oturum.AcikMi);
    }
}
