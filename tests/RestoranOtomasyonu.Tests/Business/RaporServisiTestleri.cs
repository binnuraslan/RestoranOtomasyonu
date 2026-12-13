using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Raporların görünüm satırlarından doğru özetlendiğini denetler (görünümlerin yerine sahte kaynak).</summary>
public class RaporServisiTestleri
{
    private static readonly DateOnly Pazartesi = new(2026, 12, 7);

    private readonly IsOrtami _ortam = new();

    public RaporServisiTestleri()
    {
        _ortam.OturumAc(_ortam.Yonetici);
    }

    [Fact]
    public async Task SatisOzeti_CiroyuOdemeleriVeIptalleriOzetlemeli_BosGunleriSifirlaGostermeli()
    {
        Ekle(1, Pazartesi, toplam: 300, nakit: 300, kisi: 2);
        Ekle(2, Pazartesi, toplam: 450, kart: 450, kisi: 3, indirim: 50, iptalKalem: 1, iptalTutar: 120);
        Ekle(3, Pazartesi.AddDays(2), toplam: 200, nakit: 100, kart: 100, kisi: 1);
        Ekle(4, Pazartesi.AddDays(2), toplam: 0, iptalMi: true, iptalKalem: 2, iptalTutar: 400);
        Ekle(5, Pazartesi.AddDays(9), toplam: 999, nakit: 999); // aralık dışında

        var ozet = await _ortam.RaporServisi.SatisOzetiAsync(Pazartesi, Pazartesi.AddDays(2));

        Assert.Equal(new Para(950), ozet.Ciro);
        Assert.Equal(3, ozet.SiparisSayisi);
        Assert.Equal(new Para(316.67m), ozet.OrtalamaAdisyon);
        Assert.Equal(new Para(158.33m), ozet.KisiBasi);
        Assert.Equal(new Para(400), ozet.Nakit);
        Assert.Equal(new Para(550), ozet.Kart);
        Assert.Equal(1, ozet.IndirimliSiparisSayisi);
        Assert.Equal(1, ozet.IptalSiparisSayisi);
        Assert.Equal(3, ozet.IptalKalemSayisi);
        Assert.Equal(new Para(520), ozet.IptalTutari);
        Assert.Equal([2, 0, 1], ozet.Gunler.Select(g => g.SiparisSayisi));
        Assert.Equal(Para.Sifir, ozet.Gunler[1].Ciro);
    }

    [Fact]
    public async Task UrunSatislari_PaylariHesaplamali_HicSatmayaniAzSatanlardaGostermeli()
    {
        _ortam.RaporKaynagi.UrunSatislari.AddRange(
        [
            new UrunSatisSatiri(Pazartesi, _ortam.Adana.Id, "Adana Kebap", _ortam.AnaYemekler.Id, "Ana Yemekler", 3, 1200),
            new UrunSatisSatiri(Pazartesi.AddDays(1), _ortam.Adana.Id, "Adana Kebap", _ortam.AnaYemekler.Id, "Ana Yemekler", 1, 400),
        ]);

        var rapor = await _ortam.RaporServisi.UrunSatislariAsync(Pazartesi, Pazartesi.AddDays(1));

        var adana = Assert.Single(rapor.Urunler);
        Assert.Equal(4, adana.Adet);
        Assert.Equal(100m, adana.Pay);
        Assert.Equal(new Para(1600), rapor.ToplamTutar);
        Assert.Equal("Ana Yemekler", Assert.Single(rapor.Kategoriler).KategoriAdi);
        Assert.Equal(["Ayran", "Adana Kebap"], rapor.AzSatanlar.Select(u => u.UrunAdi));
        Assert.Equal(0, rapor.AzSatanlar[0].Adet);
    }

    [Fact]
    public async Task PersonelPerformansi_GarsonaGoreOzetlemeli_CiroyaGoreSiralamali()
    {
        Ekle(1, Pazartesi, toplam: 300, nakit: 300, garson: (7, "Ali Can"));
        Ekle(2, Pazartesi, toplam: 900, kart: 900, garson: (8, "Ece Su"), indirim: 100);
        Ekle(3, Pazartesi, toplam: 0, iptalMi: true, garson: (7, "Ali Can"), iptalKalem: 1, iptalTutar: 50);

        var liste = await _ortam.RaporServisi.PersonelPerformansiAsync(Pazartesi, Pazartesi);

        Assert.Equal(["Ece Su", "Ali Can"], liste.Select(p => p.GarsonAdi));
        Assert.Equal(1, liste[1].SiparisSayisi);
        Assert.Equal(1, liste[1].IptalSiparisSayisi);
        Assert.Equal(1, liste[1].IptalKalemSayisi);
        Assert.Equal(new Para(100), liste[0].IndirimToplami);
    }

    [Fact]
    public async Task Yogunluk_HaftaGunuVeSaateGoreSaymali()
    {
        Ekle(1, Pazartesi, toplam: 100, nakit: 100, saat: 12, haftaGunu: 1);
        Ekle(2, Pazartesi, toplam: 100, nakit: 100, saat: 12, haftaGunu: 1);
        Ekle(3, Pazartesi.AddDays(5), toplam: 100, nakit: 100, saat: 20, haftaGunu: 6);

        var rapor = await _ortam.RaporServisi.YogunlukAsync(Pazartesi, Pazartesi.AddDays(6));

        Assert.Equal(Enumerable.Range(12, 9), rapor.Saatler);
        Assert.Equal(2, rapor.Sayilar[0, 0]);
        Assert.Equal(1, rapor.Sayilar[5, 8]);
        Assert.Equal(2, rapor.EnYogun);
    }

    [Fact]
    public async Task StokRaporu_HareketleriTureGoreToplamali_KritikleriOneAlmali()
    {
        _ortam.RaporKaynagi.StokHareketleri.AddRange(
        [
            new StokHareketSatiri(Pazartesi, _ortam.Kiyma.Id, nameof(StokHareketTuru.Giris), 5000),
            new StokHareketSatiri(Pazartesi, _ortam.Kiyma.Id, nameof(StokHareketTuru.SiparisTuketimi), -800),
            new StokHareketSatiri(Pazartesi.AddDays(1), _ortam.Kiyma.Id, nameof(StokHareketTuru.SiparisTuketimi), -400),
            new StokHareketSatiri(Pazartesi.AddDays(1), _ortam.Kiyma.Id, nameof(StokHareketTuru.Fire), -150),
        ]);

        var rapor = await _ortam.RaporServisi.StokRaporuAsync(Pazartesi, Pazartesi.AddDays(1));

        var kiyma = rapor.Single(s => s.MalzemeId == _ortam.Kiyma.Id);
        Assert.Equal(5000, kiyma.Giris);
        Assert.Equal(1200, kiyma.Tuketim);
        Assert.Equal(150, kiyma.Fire);
        Assert.Equal("1,2 kg", kiyma.TuketimMetni);
    }

    [Fact]
    public async Task Rapor_YetkiVeGecerliAralikIstemeli()
    {
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() => _ortam.RaporServisi.SatisOzetiAsync(Pazartesi, Pazartesi.AddDays(-1)));
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() => _ortam.RaporServisi.SatisOzetiAsync(Pazartesi, Pazartesi.AddDays(400)));

        _ortam.OturumAc(_ortam.Garson);
        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.RaporServisi.SatisOzetiAsync(Pazartesi, Pazartesi));
    }

    private void Ekle(
        int id,
        DateOnly gun,
        decimal toplam,
        decimal nakit = 0,
        decimal kart = 0,
        int kisi = 2,
        decimal indirim = 0,
        bool iptalMi = false,
        int iptalKalem = 0,
        decimal iptalTutar = 0,
        (int Id, string Ad)? garson = null,
        int saat = 19,
        int haftaGunu = 1)
    {
        var (garsonId, garsonAdi) = garson ?? (1, "Ayşe Yılmaz");
        _ortam.RaporKaynagi.Siparisler.Add(new SiparisRaporSatiri(
            id, gun, saat, haftaGunu, gun, garsonId, garsonAdi, iptalMi, kisi,
            toplam + indirim, indirim, toplam, nakit, kart, iptalKalem, iptalTutar));
    }
}
