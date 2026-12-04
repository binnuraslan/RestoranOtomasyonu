using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Malzeme stok defteri ve tedarikçi için testler.</summary>
public class StokTestleri
{
    private static Malzeme Domates(decimal baslangic = 0)
    {
        var domates = new Malzeme("Domates", OlcuBirimi.Gram, kritikSeviye: 1000);
        if (baslangic > 0)
        {
            domates.Giris(baslangic, TestZamani.Simdi);
        }

        return domates;
    }

    [Fact]
    public void YeniMalzeme_StoguSifirOlmali()
    {
        var domates = Domates();

        Assert.Equal(0, domates.MevcutMiktar);
        Assert.Empty(domates.Hareketler);
    }

    [Fact]
    public void Giris_StoguArtirmali_VeHareketKaydetmeli()
    {
        var domates = Domates();

        var hareket = domates.Giris(5000, TestZamani.Simdi, "Hal alımı");

        Assert.Equal(5000, domates.MevcutMiktar);
        Assert.Equal(StokHareketTuru.Giris, hareket.Tur);
        Assert.Equal(5000, hareket.Miktar);
        Assert.Equal(5000, hareket.SonrakiMiktar);
        Assert.Equal("Hal alımı", hareket.Aciklama);
        Assert.Single(domates.Hareketler);
    }

    [Fact]
    public void Tuket_StoguDusurmeli_HareketMiktariEksiOlmali()
    {
        var domates = Domates(5000);

        var hareket = domates.Tuket(200, TestZamani.Simdi);

        Assert.Equal(4800, domates.MevcutMiktar);
        Assert.Equal(-200, hareket.Miktar);
        Assert.Equal(StokHareketTuru.SiparisTuketimi, hareket.Tur);
    }

    [Fact]
    public void Tuket_StokYetmezseHataVermeli_VeStoguDegistirmemeli()
    {
        var domates = Domates(50);

        var hata = Assert.Throws<StokYetersizIstisnasi>(() => domates.Tuket(200, TestZamani.Simdi));

        Assert.Equal("Domates için stok yetersiz: 200 g gerekli, 50 g mevcut.", hata.Message);
        Assert.Equal(50, domates.MevcutMiktar);
        Assert.Single(domates.Hareketler);
    }

    [Fact]
    public void FireKaydet_NedenZorunluOlmali()
    {
        var domates = Domates(5000);

        Assert.Throws<GecersizDegerIstisnasi>(() => domates.FireKaydet(300, TestZamani.Simdi, " "));

        var hareket = domates.FireKaydet(300, TestZamani.Simdi, "Çürüdü");
        Assert.Equal(StokHareketTuru.Fire, hareket.Tur);
        Assert.Equal(4700, domates.MevcutMiktar);
    }

    [Theory]
    [InlineData(4500, -500)]
    [InlineData(5200, 200)]
    public void SayimSonucuGir_FarkKadarHareketOlusturmali(decimal sayilan, decimal beklenenFark)
    {
        var domates = Domates(5000);

        var hareket = domates.SayimSonucuGir(sayilan, TestZamani.Simdi);

        Assert.NotNull(hareket);
        Assert.Equal(beklenenFark, hareket.Miktar);
        Assert.Equal(sayilan, domates.MevcutMiktar);
    }

    [Fact]
    public void SayimSonucuGir_FarkYoksaHareketOlusturmamali()
    {
        var domates = Domates(5000);

        Assert.Null(domates.SayimSonucuGir(5000, TestZamani.Simdi));
        Assert.Single(domates.Hareketler);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.2345)]
    public void Giris_GecersizMiktariReddetmeli(decimal miktar)
    {
        Assert.Throws<GecersizDegerIstisnasi>(() => Domates().Giris(miktar, TestZamani.Simdi));
    }

    [Fact]
    public void KritikSeviyedeMi_SeviyeyeGoreDegismeli()
    {
        var domates = Domates(1500);
        Assert.False(domates.KritikSeviyedeMi);

        domates.Tuket(500, TestZamani.Simdi);
        Assert.True(domates.KritikSeviyedeMi);
    }

    [Fact]
    public void YurumeBakiyesi_HerHarekettenSonrakiMiktariTutmali()
    {
        var domates = Domates();

        domates.Giris(1000, TestZamani.Simdi);
        domates.Tuket(250, TestZamani.Simdi);
        domates.Giris(500, TestZamani.Simdi);

        Assert.Equal([1000m, 750m, 1250m], domates.Hareketler.Select(h => h.SonrakiMiktar));
    }

    [Theory]
    [InlineData(OlcuBirimi.Gram, 1500, "1,5 kg")]
    [InlineData(OlcuBirimi.Gram, 250, "250 g")]
    [InlineData(OlcuBirimi.Mililitre, 2000, "2 L")]
    [InlineData(OlcuBirimi.Adet, 12, "12 adet")]
    public void MiktarYaz_OkunakliBicimVermeli(OlcuBirimi birim, decimal miktar, string beklenen)
    {
        Assert.Equal(beklenen, birim.MiktarYaz(miktar));
    }

    [Fact]
    public void Malzeme_TedarikciyleIliskilendirilebilmeli()
    {
        var tedarikci = new Tedarikci("Yeşil Hal Gıda", "Ali Veli", "0212 555 44 33", "satis@yesilhal.com");

        var malzeme = new Malzeme("Maydanoz", OlcuBirimi.Adet, 10, tedarikci);

        Assert.Same(tedarikci, malzeme.Tedarikci);
        Assert.Equal("02125554433", tedarikci.Telefon);
    }
}
