using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>
/// Masa açma (rezervasyon kurallarıyla), mutfağa gönderme, yönetici onaylı iptal/indirim ve masa devri testleri.
/// </summary>
public class SiparisServisiTestleri
{
    private readonly IsOrtami _ortam = new();

    public SiparisServisiTestleri()
    {
        _ortam.OturumAc(_ortam.Garson);
    }

    [Fact]
    public async Task MasaAcma_SiparisiGarsonaKaydetmeli()
    {
        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 3);

        Assert.Equal("Masa 1", siparis.MasaAdi);
        Assert.Equal("Salon", siparis.BolgeAdi);
        Assert.Equal(_ortam.Garson.Id, siparis.GarsonId);
        Assert.Equal(3, siparis.KisiSayisi);
        Assert.True(siparis.AcikMi);
    }

    [Fact]
    public async Task DoluMasaTekrarAcilamamali()
    {
        await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2);

        var hata = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2));

        Assert.Equal("Masa 1 dolu; masada açık bir sipariş var.", hata.Message);
    }

    [Fact]
    public async Task AsciMasaAcamamali()
    {
        _ortam.OturumAc(_ortam.Asci);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2));
    }

    [Fact]
    public async Task RezervasyonunaIkiSaattenAzKalanMasa_RezervasyonsuzMusteriyeAcilamamali()
    {
        RezervasyonEkle(_ortam.BugunSaat(21, 30));

        var hata = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2));

        Assert.Contains("saat 21:30 için Elif Şahin adına ayrılmış", hata.Message);
    }

    [Fact]
    public async Task RezervasyonunaIkiSaattenFazlaKalanMasa_RezervasyonsuzMusteriyeAcilabilmeli()
    {
        RezervasyonEkle(_ortam.BugunSaat(22, 30));

        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2);

        Assert.True(siparis.AcikMi);
    }

    [Fact]
    public async Task RezervasyonluMusteriGelince_MasaAcilmaliVeRezervasyonGeldiOlmali()
    {
        var rezervasyon = RezervasyonEkle(_ortam.BugunSaat(20, 15));

        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 4, rezervasyon.Id);

        Assert.True(siparis.AcikMi);
        Assert.Equal(RezervasyonDurumu.Geldi, rezervasyon.Durum);
    }

    [Fact]
    public async Task BaskaMasaninRezervasyonuylaMasaAcilamamali()
    {
        var rezervasyon = RezervasyonEkle(_ortam.BugunSaat(20, 15), masa: _ortam.Masa3);

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2, rezervasyon.Id));
        Assert.Equal(RezervasyonDurumu.Onaylandi, rezervasyon.Durum);
    }

    [Fact]
    public async Task OtuzDakikaGecenRezervasyon_GelmediOlmaliVeMasaSerbestKalmali()
    {
        var rezervasyon = RezervasyonEkle(_ortam.BugunSaat(19, 25), olusturma: _ortam.Simdi.AddHours(-3));

        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2);

        Assert.True(siparis.AcikMi);
        Assert.Equal(RezervasyonDurumu.Gelmedi, rezervasyon.Durum);
    }

    [Fact]
    public async Task YirmiDakikaGecikenRezervasyon_HenuzGelmediSayilmamali()
    {
        var rezervasyon = RezervasyonEkle(_ortam.BugunSaat(19, 40), olusturma: _ortam.Simdi.AddHours(-3));

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2));

        Assert.Equal(RezervasyonDurumu.Onaylandi, rezervasyon.Durum);
        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2, rezervasyon.Id);
        Assert.True(siparis.AcikMi);
    }

    [Fact]
    public async Task MutfagaGonderme_StoktanDusmeliVeKalemleriSirayaAlmali()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Adana, 2), (_ortam.Ayran, 2));
        Assert.True(siparis.GonderilmemisKalemVarMi);
        Assert.Equal(900m, siparis.ToplamTutar.Tutar);

        siparis = await _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id);

        Assert.False(siparis.GonderilmemisKalemVarMi);
        Assert.All(siparis.Kalemler, k => Assert.Equal(KalemDurumu.MutfakSirasinda, k.Durum));
        Assert.Equal(4600m, _ortam.Kiyma.MevcutMiktar);
    }

    [Fact]
    public async Task StokYetmezse_HicbirKalemGonderilmemeli()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Ayran, 1), (_ortam.Adana, 30));

        var hata = await Assert.ThrowsAsync<StokYetersizIstisnasi>(() => _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id));

        Assert.Equal("Kuzu kıyma", hata.MalzemeAdi);
        Assert.Equal(5000m, _ortam.Kiyma.MevcutMiktar);
        Assert.All((await _ortam.SiparisServisi.GetirAsync(siparis.Id)).Kalemler, k => Assert.Equal(KalemDurumu.Beklemede, k.Durum));
    }

    [Fact]
    public async Task AyniUrunTekrarEklenince_AdetArtmali()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Ayran, 1), (_ortam.Ayran, 2));

        var kalem = Assert.Single(siparis.Kalemler);
        Assert.Equal(3, kalem.Adet);

        siparis = await _ortam.SiparisServisi.KalemAdediniDegistirAsync(siparis.Id, kalem.Id, 1);
        Assert.Equal(50m, siparis.ToplamTutar.Tutar);

        siparis = await _ortam.SiparisServisi.KalemCikarAsync(siparis.Id, kalem.Id);
        Assert.Empty(siparis.Kalemler);
    }

    [Fact]
    public async Task GonderilmisKalemIptali_OnaysizGarsondaYetkisizOlmali()
    {
        var (siparisId, kalemId) = await GonderilmisAdanaAsync();

        var hata = await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() =>
            _ortam.SiparisServisi.GonderilmisKalemiIptalEtAsync(siparisId, kalemId, "Müşteri vazgeçti"));

        Assert.Equal(Yetki.IptalVeIndirim, hata.GerekenYetki);
    }

    [Fact]
    public async Task GonderilmisKalemIptali_YoneticiOnayiylaYapilmaliVeIkisiDeGunlugeYazilmali()
    {
        var (siparisId, kalemId) = await GonderilmisAdanaAsync();

        var siparis = await _ortam.SiparisServisi.GonderilmisKalemiIptalEtAsync(siparisId, kalemId, "Müşteri vazgeçti", _ortam.YoneticiOnayi);

        Assert.Equal(KalemDurumu.IptalEdildi, siparis.Kalemler.Single(k => k.Id == kalemId).Durum);
        Assert.True(siparis.ToplamTutar.SifirMi);
        Assert.Equal(4800m, _ortam.Kiyma.MevcutMiktar); // malzeme stoğa dönmez
        var kayit = Assert.Single(_ortam.Gunluk(IslemTuru.KalemIptalEdildi));
        Assert.Equal(_ortam.Yonetici.Id, kayit.PersonelId);
        Assert.Contains("isteyen: Ayşe Yılmaz", kayit.Aciklama);
        Assert.Contains("Müşteri vazgeçti", kayit.Aciklama);
        Assert.Equal(_ortam.Garson.Id, _ortam.Oturum.Kullanici?.PersonelId); // garsonun oturumu sürer
    }

    [Fact]
    public async Task HataliYoneticiOnayi_ReddedilmeliVeGunlugeYazilmali()
    {
        var (siparisId, kalemId) = await GonderilmisAdanaAsync();

        var hata = await Assert.ThrowsAsync<GirisBasarisizIstisnasi>(() =>
            _ortam.SiparisServisi.GonderilmisKalemiIptalEtAsync(siparisId, kalemId, "Vazgeçti", new YoneticiOnayi("binnur", "Yanlis123")));

        Assert.Equal("Onaylayan kullanıcı adı ya da parola hatalı.", hata.Message);
        Assert.Contains("Yönetici onayında", Assert.Single(_ortam.Gunluk(IslemTuru.BasariliOlmayanGiris)).Aciklama);
        Assert.Empty(_ortam.Gunluk(IslemTuru.KalemIptalEdildi));
    }

    [Fact]
    public async Task BaskaGarsonunOnayi_YetkisizOlmali()
    {
        _ortam.Personeller.Kayitli(new Garson("Ali", "Kurt", "ali", "ozet:" + IsOrtami.Parola, new DateOnly(2025, 1, 1)));
        var (siparisId, kalemId) = await GonderilmisAdanaAsync();

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() =>
            _ortam.SiparisServisi.GonderilmisKalemiIptalEtAsync(siparisId, kalemId, "Vazgeçti", new YoneticiOnayi("ali", IsOrtami.Parola)));
    }

    [Fact]
    public async Task Indirim_YoneticiOturumundaOnaysizUygulanabilmeli()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Adana, 1), (_ortam.Ayran, 2));
        _ortam.OturumAc(_ortam.Yonetici);

        siparis = await _ortam.SiparisServisi.IndirimUygulaAsync(siparis.Id, IndirimTuru.Yuzde, 10, "Doğum günü");

        Assert.Equal(50m, siparis.IndirimTutari.Tutar);
        Assert.Equal(450m, siparis.ToplamTutar.Tutar);
        Assert.Contains("%10 indirim", Assert.Single(_ortam.Gunluk(IslemTuru.IndirimUygulandi)).Aciklama);

        siparis = await _ortam.SiparisServisi.IndirimiKaldirAsync(siparis.Id);
        Assert.Equal(500m, siparis.ToplamTutar.Tutar);
        Assert.Single(_ortam.Gunluk(IslemTuru.IndirimKaldirildi));
    }

    [Fact]
    public async Task SiparisIptali_MasayiBosaltmali()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Ayran, 1));

        siparis = await _ortam.SiparisServisi.SiparisiIptalEtAsync(siparis.Id, "Müşteri ayrıldı", _ortam.YoneticiOnayi);

        Assert.Equal(SiparisDurumu.IptalEdildi, siparis.Durum);
        Assert.Single(_ortam.Gunluk(IslemTuru.SiparisIptalEdildi));
        Assert.Null(await _ortam.SiparisServisi.MasaninAcikSiparisiAsync(_ortam.Masa1.Id));
    }

    [Fact]
    public async Task MasaDegistirme_DoluYaDaAyrilmisMasayaYapilamamali()
    {
        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2);
        await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa2.Id, 2);
        RezervasyonEkle(_ortam.BugunSaat(21), masa: _ortam.Masa3);

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaDegistirAsync(siparis.Id, _ortam.Masa2.Id));
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.MasaDegistirAsync(siparis.Id, _ortam.Masa3.Id));

        var yeniMasa = _ortam.Masalar.Kayitli(new RestoranOtomasyonu.Domain.Salon.Masa(4, 4, _ortam.Bahce));
        siparis = await _ortam.SiparisServisi.MasaDegistirAsync(siparis.Id, yeniMasa.Id);
        Assert.Equal("Masa 4", siparis.MasaAdi);
    }

    [Fact]
    public async Task MasaDevri_YoneticiOnayiylaYapilmali()
    {
        var ikinciGarson = _ortam.Personeller.Kayitli(new Garson("Ali", "Kurt", "ali", "ozet:x", new DateOnly(2025, 1, 1)));
        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa1.Id, 2);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.SiparisServisi.GarsonDevretAsync(siparis.Id, ikinciGarson.Id));
        siparis = await _ortam.SiparisServisi.GarsonDevretAsync(siparis.Id, ikinciGarson.Id, _ortam.YoneticiOnayi);

        Assert.Equal("Ali Kurt", siparis.GarsonAdi);
        Assert.Contains("Ayşe Yılmaz → Ali Kurt", Assert.Single(_ortam.Gunluk(IslemTuru.MasaDevredildi)).Aciklama);
    }

    [Fact]
    public async Task DevredilebilirGarsonlar_YalnizcaAktifSiparisYetkilileriOlmali()
    {
        var pasif = _ortam.Personeller.Kayitli(new Garson("Ali", "Kurt", "ali", "ozet:x", new DateOnly(2025, 1, 1)));
        pasif.Pasiflestir();

        var liste = await _ortam.SiparisServisi.DevredilebilirGarsonlarAsync();

        Assert.Equal(["Ayşe Yılmaz", "Binnur Aslan"], liste.Select(p => p.AdSoyad));
    }

    [Fact]
    public async Task SalonPlani_DoluAyrilmisVeBosMasalariGostermeli()
    {
        await _ortam.MasaAcVeEkleAsync((_ortam.Ayran, 2));
        var rezervasyon = RezervasyonEkle(_ortam.BugunSaat(21), masa: _ortam.Masa3);

        var durumlar = await _ortam.SalonServisi.MasaDurumlariAsync();

        Assert.Equal([1, 2, 3], durumlar.Select(d => d.No));
        Assert.Equal(MasaDoluluk.Dolu, durumlar[0].Doluluk);
        Assert.Equal(100m, durumlar[0].Siparis!.ToplamTutar.Tutar);
        Assert.True(durumlar[0].Siparis!.GonderilmemisKalemVarMi);
        Assert.Equal(MasaDoluluk.Bos, durumlar[1].Doluluk);
        Assert.Equal(MasaDoluluk.Ayrilmis, durumlar[2].Doluluk);
        Assert.Equal(rezervasyon.Id, durumlar[2].Rezervasyon!.Id);
    }

    [Fact]
    public async Task HesapIsteyenMasa_SalonPlanindaIsaretlenmeli_KasadaEnUsteCikmali()
    {
        var ilk = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa2.Id, 2);
        var (siparisId, _) = await GonderilmisAdanaMasa3teAsync();

        var siparis = await _ortam.SiparisServisi.HesapIsteAsync(siparisId);
        var durumlar = await _ortam.SalonServisi.MasaDurumlariAsync();
        _ortam.OturumAc(_ortam.Kasiyer);
        var hesaplar = await _ortam.OdemeServisi.AcikHesaplariListeleAsync();

        Assert.Equal(_ortam.Simdi, siparis.HesapIstendiZamani);
        Assert.True(durumlar.Single(d => d.MasaId == _ortam.Masa3.Id).Siparis!.HesapIstendiMi);
        Assert.False(durumlar.Single(d => d.MasaId == _ortam.Masa2.Id).Siparis!.HesapIstendiMi);
        Assert.Equal([siparisId, ilk.Id], hesaplar.Select(h => h.Id));
    }

    [Fact]
    public async Task HesapIstegiGeriAlinabilmeli_VeSiparisYetkisiGerektirmeli()
    {
        var (siparisId, _) = await GonderilmisAdanaAsync();
        await _ortam.SiparisServisi.HesapIsteAsync(siparisId);

        var siparis = await _ortam.SiparisServisi.HesapIsteginiGeriAlAsync(siparisId);

        Assert.False(siparis.HesapIstendiMi);
        _ortam.OturumAc(_ortam.Asci);
        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.SiparisServisi.HesapIsteAsync(siparisId));
    }

    [Fact]
    public async Task KalemNotu_MutfagaGonderilmedenDegistirilebilmeli()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Adana, 1));
        var kalemId = siparis.Kalemler.Single().Id;

        siparis = await _ortam.SiparisServisi.KalemNotunuDegistirAsync(siparis.Id, kalemId, "acısız");

        Assert.Equal("acısız", siparis.Kalemler.Single().Not);
        await _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id);
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(
            () => _ortam.SiparisServisi.KalemNotunuDegistirAsync(siparis.Id, kalemId, "bol acılı"));
    }

    private async Task<(int SiparisId, int KalemId)> GonderilmisAdanaMasa3teAsync()
    {
        var siparis = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa3.Id, 2);
        await _ortam.SiparisServisi.KalemEkleAsync(siparis.Id, _ortam.Adana.Id);
        siparis = await _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id);
        return (siparis.Id, siparis.Kalemler.Single().Id);
    }

    private async Task<(int SiparisId, int KalemId)> GonderilmisAdanaAsync()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Adana, 1));
        siparis = await _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id);
        return (siparis.Id, siparis.Kalemler.Single().Id);
    }

    private Rezervasyon RezervasyonEkle(DateTime baslangic, RestoranOtomasyonu.Domain.Salon.Masa? masa = null, DateTime? olusturma = null)
    {
        var musteri = _ortam.Musteriler.Kayitli(new Musteri("Elif", "Şahin", "0532 555 44 33"));
        return _ortam.Rezervasyonlar.Kayitli(new Rezervasyon(
            musteri,
            masa ?? _ortam.Masa1,
            baslangic,
            baslangic.AddHours(2),
            kisiSayisi: 2,
            olusturma ?? _ortam.Simdi));
    }
}
