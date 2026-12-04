using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Tests.Domain;

/// <summary>Varlık temel sınıfları ve denetim/yumuşak silme davranışı için testler.</summary>
public class VarlikTestleri
{
    private sealed class OrnekKayit : YumusakSilinebilirVarlik
    {
        public OrnekKayit(int id = 0)
        {
            Id = id;
        }
    }

    private sealed class BaskaKayit : YumusakSilinebilirVarlik
    {
        public BaskaKayit(int id)
        {
            Id = id;
        }
    }

    [Fact]
    public void AyniKayitMi_KaydedilmisVeKimligiEsitseDogru()
    {
        Assert.True(new OrnekKayit(5).AyniKayitMi(new OrnekKayit(5)));
        Assert.False(new OrnekKayit(5).AyniKayitMi(new OrnekKayit(6)));
    }

    [Fact]
    public void AyniKayitMi_YeniKayitlardaYalnizcaAyniNesneyiKabulEtmeli()
    {
        var kayit = new OrnekKayit();

        Assert.True(kayit.AyniKayitMi(kayit));
        Assert.False(kayit.AyniKayitMi(new OrnekKayit()));
    }

    [Fact]
    public void AyniKayitMi_FarkliTurlerdeYanlis()
    {
        Assert.False(new OrnekKayit(5).AyniKayitMi(new BaskaKayit(5)));
        Assert.False(new OrnekKayit(5).AyniKayitMi(null));
    }

    [Fact]
    public void Denetim_ArayuzUzerindenIsaretlenmeli()
    {
        var kayit = new OrnekKayit();
        IDenetlenebilir denetlenen = kayit;

        denetlenen.OlusturulduOlarakIsaretle(TestZamani.Simdi);
        denetlenen.GuncellendiOlarakIsaretle(TestZamani.Simdi.AddMinutes(5));

        Assert.Equal(TestZamani.Simdi, kayit.OlusturmaZamani);
        Assert.Equal(TestZamani.Simdi.AddMinutes(5), kayit.GuncellemeZamani);
    }

    [Fact]
    public void Sil_VeGeriYukle_DurumuDegistirmeli()
    {
        var kayit = new OrnekKayit();

        kayit.Sil(TestZamani.Simdi);
        Assert.True(kayit.SilindiMi);
        Assert.Equal(TestZamani.Simdi, kayit.SilinmeZamani);

        kayit.GeriYukle();
        Assert.False(kayit.SilindiMi);
        Assert.Null(kayit.SilinmeZamani);
    }

    [Fact]
    public void Sil_IkiKezSilinemez_SilinmemisGeriYuklenemez()
    {
        var kayit = new OrnekKayit();

        Assert.Throws<GecersizIslemIstisnasi>(kayit.GeriYukle);

        kayit.Sil(TestZamani.Simdi);
        Assert.Throws<GecersizIslemIstisnasi>(() => kayit.Sil(TestZamani.Simdi));
    }
}
