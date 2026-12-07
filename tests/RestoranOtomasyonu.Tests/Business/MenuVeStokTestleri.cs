using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Stok;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Menü (fiyat, satış durumu, reçete, alerjen) ve stok (giriş, fire, sayım) servis testleri.</summary>
public class MenuVeStokTestleri
{
    private readonly IsOrtami _ortam = new();

    public MenuVeStokTestleri()
    {
        _ortam.OturumAc(_ortam.Yonetici);
    }

    [Fact]
    public async Task SiparisMenusu_KategoriSirasiylaYalnizcaSatistakileriGostermeli()
    {
        _ortam.Urunler.Kayitli(new Urun("Künefe", _ortam.Kategoriler.Kayitli(new Kategori("Tatlılar", 4)), new Para(220m), 15));
        await _ortam.MenuServisi.SatisDurumunuDegistirAsync(_ortam.Ayran.Id, satista: false);
        _ortam.OturumAc(_ortam.Garson);

        var menu = await _ortam.MenuServisi.SiparisMenusuAsync();

        Assert.Equal(["Ana Yemekler", "Tatlılar"], menu.Select(k => k.Ad));
        Assert.Equal("Adana Kebap", Assert.Single(menu[0].Urunler).Ad);
    }

    [Fact]
    public async Task SiparisMenusu_StoguYetmeyenUrunuIsaretlemeli()
    {
        _ortam.Kiyma.FireKaydet(4900, _ortam.Simdi, "Bozuldu");

        var menu = await _ortam.MenuServisi.SiparisMenusuAsync();

        Assert.False(menu.SelectMany(k => k.Urunler).Single(u => u.Ad == "Adana Kebap").StoktaVarMi);
        Assert.True(menu.SelectMany(k => k.Urunler).Single(u => u.Ad == "Ayran").StoktaVarMi);
    }

    [Fact]
    public async Task FiyatDegisikligi_GecmiseVeGunlugeYazilmaliAmaAcikSiparisiEtkilememeli()
    {
        var siparis = await _ortam.MasaAcVeEkleAsync((_ortam.Ayran, 1));
        _ortam.OturumAc(_ortam.Yonetici);

        var detay = await _ortam.MenuServisi.FiyatDegistirAsync(_ortam.Ayran.Id, new Para(60m));

        Assert.Equal(60m, detay.Ozet.Fiyat.Tutar);
        var degisiklik = Assert.Single(detay.FiyatGecmisi);
        Assert.Equal(50m, degisiklik.EskiFiyat.Tutar);
        Assert.Equal(20m, degisiklik.DegisimYuzdesi);
        Assert.Contains("Ayran", Assert.Single(_ortam.Gunluk(IslemTuru.FiyatDegistirildi)).Aciklama);
        Assert.Equal(50m, (await _ortam.SiparisServisi.GetirAsync(siparis.Id)).ToplamTutar.Tutar);
    }

    [Fact]
    public async Task AyniFiyat_GecmiseYazilmamali()
    {
        await _ortam.MenuServisi.FiyatDegistirAsync(_ortam.Ayran.Id, new Para(50m));

        Assert.Empty(_ortam.Gunluk(IslemTuru.FiyatDegistirildi));
        Assert.Equal(0, _ortam.UnitOfWork.KaydetmeSayisi);
    }

    [Fact]
    public async Task GarsonMenuyuDuzenleyememeli()
    {
        _ortam.OturumAc(_ortam.Garson);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.MenuServisi.FiyatDegistirAsync(_ortam.Ayran.Id, new Para(1m)));
    }

    [Fact]
    public async Task UrunEkleme_VeReceteDuzenleme()
    {
        var urun = await _ortam.MenuServisi.UrunEkleAsync(new UrunBilgisi("Kıymalı Pide", _ortam.AnaYemekler.Id, 15, "Bol kıymalı"), new Para(280m));
        Assert.True(urun.Ozet.SatistaMi);
        Assert.False(urun.Ozet.ReceteliMi);

        urun = await _ortam.MenuServisi.ReceteyeEkleVeyaGuncelleAsync(urun.Ozet.Id, _ortam.Kiyma.Id, 120);
        urun = await _ortam.MenuServisi.ReceteyeEkleVeyaGuncelleAsync(urun.Ozet.Id, _ortam.Kiyma.Id, 150);
        var satir = Assert.Single(urun.Recete);
        Assert.Equal(150m, satir.Miktar);
        Assert.Equal("150 g", satir.MiktarMetni);

        urun = await _ortam.MenuServisi.RecetedenCikarAsync(urun.Ozet.Id, _ortam.Kiyma.Id);
        Assert.Empty(urun.Recete);
    }

    [Fact]
    public async Task AlerjenAyarlama_ListeyeGoreEkleyipCikarmali()
    {
        var gluten = _ortam.Alerjenler.Kayitli(new Alerjen("Gluten"));
        var sut = _ortam.Alerjenler.Kayitli(new Alerjen("Süt"));
        await _ortam.MenuServisi.AlerjenleriAyarlaAsync(_ortam.Adana.Id, [gluten.Id, sut.Id]);

        var detay = await _ortam.MenuServisi.AlerjenleriAyarlaAsync(_ortam.Adana.Id, [sut.Id]);

        Assert.Equal(["Süt"], detay.Alerjenler.Select(a => a.Ad));
        var hata = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.MenuServisi.AlerjenSilAsync(sut.Id));
        Assert.Contains("Adana Kebap", hata.Message);
        await _ortam.MenuServisi.AlerjenSilAsync(gluten.Id);
    }

    [Fact]
    public async Task UrunuOlanKategoriSilinememeli()
    {
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.MenuServisi.KategoriSilAsync(_ortam.Icecekler.Id));

        await _ortam.MenuServisi.UrunSilAsync(_ortam.Ayran.Id);
        await _ortam.MenuServisi.KategoriSilAsync(_ortam.Icecekler.Id);

        Assert.Equal(["Ana Yemekler"], (await _ortam.MenuServisi.KategorileriListeleAsync()).Select(k => k.Ad));
    }

    [Fact]
    public async Task StokGirisi_VeFire_HareketDefterineYazilmali()
    {
        await _ortam.StokServisi.GirisYapAsync(_ortam.Kiyma.Id, 2000, "Kasap Ahmet");
        var malzeme = await _ortam.StokServisi.FireKaydetAsync(_ortam.Kiyma.Id, 250, "Soğuk zincir bozuldu");

        Assert.Equal(6750m, malzeme.MevcutMiktar);
        Assert.Equal("6,75 kg", malzeme.MevcutMiktarMetni);
        Assert.Contains("250 g fire", Assert.Single(_ortam.Gunluk(IslemTuru.FireKaydedildi)).Aciklama);

        var hareketler = await _ortam.StokServisi.HareketleriListeleAsync(_ortam.Kiyma.Id, new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 7));
        Assert.Equal([StokHareketTuru.Fire, StokHareketTuru.Giris, StokHareketTuru.Giris], hareketler.Select(h => h.Tur));
        Assert.Equal("-250 g", hareketler[0].MiktarMetni);
        Assert.Equal("+2 kg", hareketler[1].MiktarMetni);
    }

    [Fact]
    public async Task Sayim_FarklariDuzeltmeliVeOzetiGunlugeYazmali()
    {
        var sut = _ortam.Malzemeler.Kayitli(new Malzeme("Süt", OlcuBirimi.Mililitre, 2000));
        sut.Giris(10000, _ortam.Simdi);

        var sonuc = await _ortam.StokServisi.SayimGirAsync([new SayimSatiri(_ortam.Kiyma.Id, 4800), new SayimSatiri(sut.Id, 10000)]);

        Assert.Equal(2, sonuc.SayilanSayisi);
        Assert.Equal(1, sonuc.FarkliSayisi);
        Assert.Equal(4800m, _ortam.Kiyma.MevcutMiktar);
        Assert.Equal("2 malzeme sayıldı, 1 farklı: Kuzu kıyma -200 g", Assert.Single(_ortam.Gunluk(IslemTuru.SayimYapildi)).Aciklama);
    }

    [Fact]
    public async Task Sayim_AyniMalzemeyiIkiKezKabulEtmemeli()
    {
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _ortam.StokServisi.SayimGirAsync([new SayimSatiri(_ortam.Kiyma.Id, 1), new SayimSatiri(_ortam.Kiyma.Id, 2)]));
    }

    [Fact]
    public async Task KritikMalzemeler_OnceListelenmeli()
    {
        var sut = _ortam.Malzemeler.Kayitli(new Malzeme("Süt", OlcuBirimi.Mililitre, 2000));
        sut.Giris(500, _ortam.Simdi);

        var tumu = await _ortam.StokServisi.MalzemeleriListeleAsync();
        var kritikler = await _ortam.StokServisi.MalzemeleriListeleAsync(yalnizcaKritikler: true);

        Assert.Equal(["Süt", "Kuzu kıyma"], tumu.Select(m => m.Ad));
        Assert.Equal("Süt", Assert.Single(kritikler).Ad);
    }

    [Fact]
    public async Task RecetedeKullanilanMalzemeSilinememeli()
    {
        var hata = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.StokServisi.MalzemeSilAsync(_ortam.Kiyma.Id));

        Assert.Contains("Adana Kebap", hata.Message);
    }

    [Fact]
    public async Task MalzemesiOlanTedarikciSilinememeli()
    {
        var tedarikci = await _ortam.StokServisi.TedarikciEkleAsync(new TedarikciBilgisi("Kasap Ahmet", Telefon: "0532 000 11 22"));
        await _ortam.StokServisi.MalzemeGuncelleAsync(_ortam.Kiyma.Id, "Kuzu kıyma", 1000, tedarikci.Id);

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.StokServisi.TedarikciSilAsync(tedarikci.Id));
        Assert.Equal(1, (await _ortam.StokServisi.TedarikcileriListeleAsync()).Single().MalzemeSayisi);
    }

    [Fact]
    public async Task KasiyerStokIslemiYapamamali()
    {
        _ortam.OturumAc(_ortam.Kasiyer);

        var hata = await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.StokServisi.GirisYapAsync(_ortam.Kiyma.Id, 1));

        Assert.Equal(Yetki.StokYonetimi, hata.GerekenYetki);
    }
}
