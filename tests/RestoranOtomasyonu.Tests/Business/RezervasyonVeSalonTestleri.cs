using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Müşteri ve rezervasyon işlemleri, salon düzeni ve işlem günlüğü testleri.</summary>
public class RezervasyonVeSalonTestleri
{
    private readonly IsOrtami _ortam = new();

    public RezervasyonVeSalonTestleri()
    {
        _ortam.OturumAc(_ortam.Kasiyer);
    }

    [Fact]
    public async Task MusteriTelefonu_BaskaMusteridenFarkliOlmali()
    {
        await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "0532 555 44 33"));

        var hata = await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Ece", "Şahin", "+90 (532) 555-4433")));

        Assert.Equal("Telefon", hata.AlanAdi);
    }

    [Theory]
    [InlineData("elif")]
    [InlineData("şahin")]
    [InlineData("Elif Ş")]
    [InlineData("555 44")]
    public async Task MusteriArama_AdSoyadVeTelefonlaBulmali(string aranan)
    {
        await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "0532 555 44 33"));
        await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Murat", "Ekinci", "0533 111 22 33"));

        var sonuc = await _ortam.RezervasyonServisi.MusteriAraAsync(aranan);

        Assert.Equal("Elif Şahin", Assert.Single(sonuc).AdSoyad);
    }

    [Fact]
    public async Task UygunMasalar_KapasiteyeVeCakismayaGoreEnKucuktenBaslamali()
    {
        var musteri = await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "05325554433"));
        await _ortam.RezervasyonServisi.OlusturAsync(musteri.Id, new RezervasyonBilgisi(_ortam.Masa2.Id, _ortam.BugunSaat(21), _ortam.BugunSaat(23), 2));

        var uygunlar = await _ortam.RezervasyonServisi.UygunMasalariBulAsync(_ortam.BugunSaat(22), _ortam.BugunSaat(23, 30), 2);
        var sonradan = await _ortam.RezervasyonServisi.UygunMasalariBulAsync(_ortam.BugunSaat(23), _ortam.BugunSaat(23, 59), 2);

        Assert.Equal(["Masa 1", "Masa 3"], uygunlar.Select(m => m.MasaAdi));
        Assert.Equal("Masa 2", sonradan[0].MasaAdi); // bitişe denk gelen başlangıç çakışmaz
    }

    [Fact]
    public async Task CakisanRezervasyonOlusturulamamali()
    {
        var musteri = await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "05325554433"));
        await _ortam.RezervasyonServisi.OlusturAsync(musteri.Id, new RezervasyonBilgisi(_ortam.Masa1.Id, _ortam.BugunSaat(21), _ortam.BugunSaat(23), 2));

        await Assert.ThrowsAsync<RezervasyonCakismasiIstisnasi>(() =>
            _ortam.RezervasyonServisi.OlusturAsync(musteri.Id, new RezervasyonBilgisi(_ortam.Masa1.Id, _ortam.BugunSaat(22), _ortam.BugunSaat(23, 30), 2)));
    }

    [Fact]
    public async Task RezervasyonGuncelleme_KisiArtinciBuyukMasayaTasinabilmeli()
    {
        var musteri = await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "05325554433"));
        var rezervasyon = await _ortam.RezervasyonServisi.OlusturAsync(
            musteri.Id, new RezervasyonBilgisi(_ortam.Masa2.Id, _ortam.BugunSaat(21), _ortam.BugunSaat(23), 2));

        var guncel = await _ortam.RezervasyonServisi.GuncelleAsync(
            rezervasyon.Id, new RezervasyonBilgisi(_ortam.Masa3.Id, _ortam.BugunSaat(21, 30), _ortam.BugunSaat(23, 30), 6, "Doğum günü"));

        Assert.Equal("Masa 3", guncel.MasaAdi);
        Assert.Equal(6, guncel.KisiSayisi);
        Assert.Equal("Doğum günü", guncel.Not);
        Assert.Equal(_ortam.BugunSaat(21, 30), guncel.Baslangic);
    }

    [Fact]
    public async Task GunlukListe_VeGelmemeSayisi()
    {
        var musteri = await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "05325554433"));
        var rezervasyon = await _ortam.RezervasyonServisi.OlusturAsync(
            musteri.Id, new RezervasyonBilgisi(_ortam.Masa1.Id, _ortam.BugunSaat(20, 30), _ortam.BugunSaat(22, 30), 2));

        _ortam.Saat.Advance(TimeSpan.FromMinutes(61)); // 20:30 + 30 dk tolerans geçti
        _ortam.Oturum.EtkinlikKaydet();
        var liste = await _ortam.RezervasyonServisi.GunlukListeAsync(new DateOnly(2026, 12, 7));

        Assert.Equal(RezervasyonDurumu.Gelmedi, Assert.Single(liste).Durum);
        Assert.Equal(rezervasyon.Id, liste[0].Id);
        Assert.Equal(1, (await _ortam.RezervasyonServisi.MusteriGetirAsync(musteri.Id)).GelmemeSayisi);
    }

    [Fact]
    public async Task BekleyenRezervasyonuOlanMusteriSilinememeli()
    {
        var musteri = await _ortam.RezervasyonServisi.MusteriEkleAsync(new MusteriBilgisi("Elif", "Şahin", "05325554433"));
        var rezervasyon = await _ortam.RezervasyonServisi.OlusturAsync(
            musteri.Id, new RezervasyonBilgisi(_ortam.Masa1.Id, _ortam.BugunSaat(21), _ortam.BugunSaat(23), 2));

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.RezervasyonServisi.MusteriSilAsync(musteri.Id));

        await _ortam.RezervasyonServisi.IptalEtAsync(rezervasyon.Id, "Müşteri aradı");
        await _ortam.RezervasyonServisi.MusteriSilAsync(musteri.Id);
    }

    [Fact]
    public async Task AsciRezervasyonYapamamali()
    {
        _ortam.OturumAc(_ortam.Asci);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.RezervasyonServisi.MusteriAraAsync("elif"));
    }

    [Fact]
    public async Task SalonDuzeni_YalnizcaYoneticiDegistirebilmeli()
    {
        var hata = await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.SalonServisi.MasaEkleAsync(10, 4, _ortam.Salon.Id));
        Assert.Equal(Yetki.SalonYonetimi, hata.GerekenYetki);

        _ortam.OturumAc(_ortam.Yonetici);
        var teras = await _ortam.SalonServisi.BolgeEkleAsync("Teras", 3);
        await _ortam.SalonServisi.MasaEkleAsync(10, 4, teras.Id);
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() => _ortam.SalonServisi.MasaEkleAsync(10, 2, teras.Id));

        var bolgeler = await _ortam.SalonServisi.BolgeleriListeleAsync();
        Assert.Equal(["Salon", "Bahçe", "Teras"], bolgeler.Select(b => b.Ad));
        Assert.Equal("Masa 10", Assert.Single(bolgeler[2].Masalar).MasaAdi);
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SalonServisi.BolgeSilAsync(teras.Id));
    }

    [Fact]
    public async Task DoluYaDaRezervasyonluMasaSilinememeli()
    {
        await _ortam.MasaAcVeEkleAsync();
        var musteri = _ortam.Musteriler.Kayitli(new Musteri("Elif", "Şahin", "05325554433"));
        _ortam.Rezervasyonlar.Kayitli(new Rezervasyon(musteri, _ortam.Masa3, _ortam.BugunSaat(23), _ortam.BugunSaat(23, 59), 2, _ortam.Simdi));
        _ortam.OturumAc(_ortam.Yonetici);

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SalonServisi.MasaSilAsync(_ortam.Masa1.Id));
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SalonServisi.MasaSilAsync(_ortam.Masa3.Id));
        var kucuk = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SalonServisi.MasaGuncelleAsync(_ortam.Masa3.Id, 3, 1, _ortam.Bahce.Id));
        Assert.Contains("kapasite", kucuk.Message);

        await _ortam.SalonServisi.MasaSilAsync(_ortam.Masa2.Id);
        Assert.True(_ortam.Masa2.SilindiMi);
    }

    [Fact]
    public async Task IslemGunlugu_YalnizcaYoneticiyeAcikOlmaliVeSuzulebilmeli()
    {
        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() =>
            _ortam.IslemGunluguServisi.ListeleAsync(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 7)));

        _ortam.Oturum.Kapat(OturumKapanmaNedeni.Cikis);
        await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() => _ortam.GirisServisi.GirisYapAsync("ayse", "Yanlis123"));
        await _ortam.GirisServisi.GirisYapAsync("binnur", IsOrtami.Parola);
        _ortam.Saat.Advance(TimeSpan.FromMinutes(1));

        var tumu = await _ortam.IslemGunluguServisi.ListeleAsync(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 7));
        var hatalilar = await _ortam.IslemGunluguServisi.ListeleAsync(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 7), IslemTuru.BasariliOlmayanGiris);
        var dun = await _ortam.IslemGunluguServisi.ListeleAsync(new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 6));

        Assert.Equal([IslemTuru.GirisYapildi, IslemTuru.BasariliOlmayanGiris], tumu.Select(k => k.Tur));
        Assert.Equal("Binnur Aslan (binnur)", tumu[0].Personel);
        Assert.Equal("Hatalı giriş denemesi", Assert.Single(hatalilar).TurAdi);
        Assert.Empty(dun);
    }
}
