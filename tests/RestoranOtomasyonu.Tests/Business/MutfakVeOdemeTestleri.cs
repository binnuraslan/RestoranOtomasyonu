using RestoranOtomasyonu.Business.Odemeler;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Mutfak akışı (sıra, hazırlama, servis) ile ödeme ve hesap bölme testleri.</summary>
public class MutfakVeOdemeTestleri
{
    private readonly IsOrtami _ortam = new();

    [Fact]
    public async Task MutfakEkrani_GonderilenKalemleriGonderimSirasiylaGostermeli()
    {
        var siparis = await GonderAsync((_ortam.Adana, 2));
        _ortam.Saat.Advance(TimeSpan.FromMinutes(5));
        _ortam.OturumAc(_ortam.Garson);
        var ikinci = await _ortam.SiparisServisi.MasaAcAsync(_ortam.Masa2.Id, 1);
        await _ortam.SiparisServisi.KalemEkleAsync(ikinci.Id, _ortam.Ayran.Id);
        await _ortam.SiparisServisi.MutfagaGonderAsync(ikinci.Id);

        _ortam.OturumAc(_ortam.Asci);
        var liste = await _ortam.MutfakServisi.MutfaktakileriListeleAsync();

        Assert.Equal(["Masa 1", "Masa 2"], liste.Select(k => k.MasaAdi));
        Assert.Equal("Adana Kebap", liste[0].UrunAdi);
        Assert.Equal(2, liste[0].Adet);
        Assert.Equal("Ayşe Yılmaz", liste[0].GarsonAdi);
        Assert.Equal(TimeSpan.FromMinutes(5), liste[0].GecenSure);
        Assert.Equal(siparis.Id, liste[0].SiparisId);
    }

    [Fact]
    public async Task HazirlamaSuresiAsilanKalem_GecikmisGorunmeli()
    {
        await GonderAsync((_ortam.Adana, 1));
        _ortam.OturumAc(_ortam.Asci);

        _ortam.Saat.Advance(TimeSpan.FromMinutes(20)); // aşçının oturumu zaman aşımına uğramaz
        Assert.False((await _ortam.MutfakServisi.MutfaktakileriListeleAsync()).Single().GecikmisMi);

        _ortam.Saat.Advance(TimeSpan.FromMinutes(1));
        Assert.True((await _ortam.MutfakServisi.MutfaktakileriListeleAsync()).Single().GecikmisMi);
    }

    [Fact]
    public async Task HazirlananKalem_ServisBekleyenlereDusmeliVeServisEdilince_Kalkmali()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1), (_ortam.Ayran, 1));
        _ortam.OturumAc(_ortam.Asci);
        foreach (var kalem in siparis.Kalemler)
        {
            await _ortam.MutfakServisi.HazirlamayaBaslaAsync(kalem.Id);
        }

        var hazir = await _ortam.MutfakServisi.HazirOlarakIsaretleAsync(siparis.Kalemler[1].Id);
        Assert.Equal(KalemDurumu.Hazir, hazir.Durum);
        Assert.Single(await _ortam.MutfakServisi.MutfaktakileriListeleAsync());

        _ortam.OturumAc(_ortam.Garson);
        var bekleyenler = await _ortam.MutfakServisi.ServisBekleyenleriListeleAsync();
        Assert.Equal("Ayran", Assert.Single(bekleyenler).UrunAdi);

        var guncel = await _ortam.SiparisServisi.HazirlariServisEtAsync(siparis.Id);
        Assert.Equal(KalemDurumu.ServisEdildi, guncel.Kalemler[1].Durum);
        Assert.Empty(await _ortam.MutfakServisi.ServisBekleyenleriListeleAsync());
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.SiparisServisi.HazirlariServisEtAsync(siparis.Id));
    }

    [Fact]
    public async Task GeriAl_HazirKalemiMutfagaDondurmeli_ServisBekleyenlerdenKaldirmali()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1));
        var kalemId = siparis.Kalemler[0].Id;
        _ortam.OturumAc(_ortam.Asci);
        await _ortam.MutfakServisi.HazirlamayaBaslaAsync(kalemId);
        await _ortam.MutfakServisi.HazirOlarakIsaretleAsync(kalemId);

        var kalem = await _ortam.MutfakServisi.GeriAlAsync(kalemId, KalemDurumu.Hazir);

        Assert.Equal(KalemDurumu.Hazirlaniyor, kalem.Durum);
        Assert.Empty(await _ortam.MutfakServisi.ServisBekleyenleriListeleAsync());
        Assert.Single(await _ortam.MutfakServisi.MutfaktakileriListeleAsync());
    }

    [Fact]
    public async Task GeriAl_GarsonServisEttiyseReddedilmeli_VeMutfakYetkisiGerektirmeli()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1));
        var kalemId = siparis.Kalemler[0].Id;
        _ortam.OturumAc(_ortam.Asci);
        await _ortam.MutfakServisi.HazirlamayaBaslaAsync(kalemId);
        await _ortam.MutfakServisi.HazirOlarakIsaretleAsync(kalemId);
        _ortam.OturumAc(_ortam.Garson);
        await _ortam.SiparisServisi.ServisEdildiAsync(siparis.Id, kalemId);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.MutfakServisi.GeriAlAsync(kalemId, KalemDurumu.Hazir));
        _ortam.OturumAc(_ortam.Asci);
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.MutfakServisi.GeriAlAsync(kalemId, KalemDurumu.Hazir));
    }

    [Fact]
    public async Task GarsonMutfakIslemiYapamamali()
    {
        var siparis = await GonderAsync((_ortam.Ayran, 1));

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.MutfakServisi.HazirlamayaBaslaAsync(siparis.Kalemler[0].Id));
    }

    [Fact]
    public async Task HesabiOdenmisSiparisinKalemleri_MutfaktaKalmali()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1));
        _ortam.OturumAc(_ortam.Kasiyer);
        var sonuc = await _ortam.OdemeServisi.KartOdemeAlAsync(siparis.Id, new Para(400m));
        Assert.True(sonuc.HesapKapandiMi);

        _ortam.OturumAc(_ortam.Asci);
        Assert.Single(await _ortam.MutfakServisi.MutfaktakileriListeleAsync());
    }

    [Fact]
    public async Task NakitOdeme_ParaUstunuHesaplamaliVeTamOdemedeHesabiKapatmali()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1), (_ortam.Ayran, 2));
        _ortam.OturumAc(_ortam.Kasiyer);

        var sonuc = await _ortam.OdemeServisi.NakitOdemeAlAsync(siparis.Id, new Para(500m), new Para(600m));

        Assert.Equal(100m, sonuc.ParaUstu!.Value.Tutar);
        Assert.True(sonuc.HesapKapandiMi);
        Assert.Equal(SiparisDurumu.Kapandi, sonuc.Siparis.Durum);
        Assert.Equal("Zeynep Demir", Assert.Single(sonuc.Siparis.Odemeler).AlanPersonel);
        Assert.Empty(await _ortam.OdemeServisi.AcikHesaplariListeleAsync());
    }

    [Fact]
    public async Task HesapBolme_UcKisiyeEsitPayOnermeliVeHerPayAyriAlinabilmeli()
    {
        var siparis = await GonderAsync((_ortam.Adana, 1), (_ortam.Ayran, 2));
        _ortam.OturumAc(_ortam.Kasiyer);
        var indirimli = await _ortam.SiparisServisi.IndirimUygulaAsync(siparis.Id, IndirimTuru.Tutar, 0.01m, "Yuvarlama", _ortam.YoneticiOnayi);
        Assert.Equal(499.99m, indirimli.KalanTutar.Tutar);

        var paylar = await _ortam.OdemeServisi.EsitBolAsync(siparis.Id, 3);
        Assert.Equal([166.66m, 166.66m, 166.67m], paylar.Select(p => p.Tutar));

        var ilk = await _ortam.OdemeServisi.KartOdemeAlAsync(siparis.Id, paylar[0], "ab12");
        Assert.False(ilk.HesapKapandiMi);
        Assert.Equal(333.33m, ilk.Siparis.KalanTutar.Tutar);

        await _ortam.OdemeServisi.NakitOdemeAlAsync(siparis.Id, paylar[1], new Para(200m));
        var son = await _ortam.OdemeServisi.KartOdemeAlAsync(siparis.Id, paylar[2]);

        Assert.True(son.HesapKapandiMi);
        Assert.Equal(3, son.Siparis.Odemeler.Count);
        Assert.Equal("Kart: ₺166,66 (onay AB12)", son.Siparis.Odemeler[0].FisAciklamasi);
    }

    [Fact]
    public async Task KalanTutardanFazlaOdemeAlinamamali()
    {
        var siparis = await GonderAsync((_ortam.Ayran, 1));
        _ortam.OturumAc(_ortam.Kasiyer);

        await Assert.ThrowsAsync<OdemeTutariAsildiIstisnasi>(() => _ortam.OdemeServisi.KartOdemeAlAsync(siparis.Id, new Para(60m)));
    }

    [Fact]
    public async Task GarsonOdemeAlamamali()
    {
        var siparis = await GonderAsync((_ortam.Ayran, 1));

        var hata = await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.OdemeServisi.KartOdemeAlAsync(siparis.Id, new Para(50m)));

        Assert.Equal(Yetki.OdemeAlma, hata.GerekenYetki);
    }

    [Fact]
    public async Task YuzdeYuzIndirimliSiparis_OdemesizKapatilabilmeli()
    {
        var siparis = await GonderAsync((_ortam.Ayran, 1));
        _ortam.OturumAc(_ortam.Yonetici);
        await _ortam.SiparisServisi.IndirimUygulaAsync(siparis.Id, IndirimTuru.Yuzde, 100, "İkram");
        _ortam.OturumAc(_ortam.Kasiyer);

        var kapanan = await _ortam.OdemeServisi.OdemesizKapatAsync(siparis.Id);

        Assert.Equal(SiparisDurumu.Kapandi, kapanan.Durum);
        Assert.Single(_ortam.Gunluk(IslemTuru.OdemesizKapatildi));
    }

    [Theory]
    [InlineData(100, 3, new[] { 33.33, 33.33, 33.34 })]
    [InlineData(90, 2, new[] { 45.0, 45.0 })]
    [InlineData(0.05, 4, new[] { 0.01, 0.01, 0.01, 0.02 })]
    [InlineData(250, 1, new[] { 250.0 })]
    public void EsitBolme_PaylarinToplamiTutaraEsitOlmali(double tutar, int kisi, double[] beklenen)
    {
        var paylar = HesapBolucu.EsitBol(new Para((decimal)tutar), kisi);

        Assert.Equal(beklenen.Select(b => (decimal)b), paylar.Select(p => p.Tutar));
        Assert.Equal((decimal)tutar, Para.Topla(paylar).Tutar);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void EsitBolme_GecersizKisiSayisiniReddetmeli(int kisi)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => HesapBolucu.EsitBol(new Para(100m), kisi));
    }

    /// <summary>Garson oturumuyla Masa 1'i açar, ürünleri ekler ve mutfağa gönderir.</summary>
    private async Task<SiparisDetayi> GonderAsync(params (RestoranOtomasyonu.Domain.Menu.Urun Urun, int Adet)[] kalemler)
    {
        var siparis = await _ortam.MasaAcVeEkleAsync(kalemler);
        return await _ortam.SiparisServisi.MutfagaGonderAsync(siparis.Id);
    }
}
