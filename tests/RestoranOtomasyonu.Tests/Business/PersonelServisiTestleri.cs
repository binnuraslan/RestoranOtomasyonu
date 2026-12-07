using RestoranOtomasyonu.Business.Personeller;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>Personel yönetimi testleri: yetki, geçici parola, son yöneticinin korunması.</summary>
public class PersonelServisiTestleri
{
    private readonly IsOrtami _ortam = new();

    public PersonelServisiTestleri()
    {
        _ortam.OturumAc(_ortam.Yonetici);
    }

    [Fact]
    public async Task GarsonPersonelListesiniGorememeli()
    {
        _ortam.OturumAc(_ortam.Garson);

        var hata = await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => _ortam.PersonelServisi.ListeleAsync());

        Assert.Equal(Yetki.PersonelYonetimi, hata.GerekenYetki);
    }

    [Fact]
    public async Task YeniPersonel_GeciciParolaylaEklenmeliVeIlkGiristeDegistirmeli()
    {
        var eklenen = await _ortam.PersonelServisi.EkleAsync(
            PersonelRolu.Kasiyer,
            new PersonelBilgisi("Can", "Öztürk", "Can.Ozturk", "0532 111 22 33"),
            "Gecici123");

        Assert.Equal("can.ozturk", eklenen.KullaniciAdi);
        Assert.Equal(PersonelRolu.Kasiyer, eklenen.Rol);
        Assert.True(eklenen.ParolaDegistirilmeli);
        Assert.Equal(new DateOnly(2026, 12, 7), eklenen.IseGirisTarihi);

        var personel = Assert.IsType<Kasiyer>(_ortam.Personeller.Kayitlar.Single(p => p.Id == eklenen.Id));
        Assert.Equal("ozet:Gecici123", personel.ParolaOzeti);
        Assert.Contains("Can Öztürk", Assert.Single(_ortam.Gunluk(IslemTuru.PersonelEklendi)).Aciklama);
    }

    [Fact]
    public async Task KullanilanKullaniciAdiylaPersonelEklenememeli()
    {
        var hata = await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _ortam.PersonelServisi.EkleAsync(PersonelRolu.Garson, new PersonelBilgisi("Ayşe", "Kara", "AYSE", null), "Gecici123"));

        Assert.Equal("Kullanıcı adı", hata.AlanAdi);
    }

    [Fact]
    public async Task ZayifGeciciParolaReddedilmeli()
    {
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _ortam.PersonelServisi.EkleAsync(PersonelRolu.Garson, new PersonelBilgisi("Ali", "Kara", "ali", null), "12345678"));
        Assert.Equal(0, _ortam.UnitOfWork.KaydetmeSayisi);
    }

    [Fact]
    public async Task SonAktifYonetici_PasiflestirilememeliVeSilinememeli()
    {
        var ikinci = _ortam.Personeller.Kayitli(new Yonetici("Deniz", "Ak", "deniz", "ozet:x", new DateOnly(2025, 1, 1)));
        _ortam.OturumAc(ikinci);

        await _ortam.PersonelServisi.PasiflestirAsync(_ortam.Yonetici.Id);
        Assert.False(_ortam.Yonetici.AktifMi);

        // Artık tek aktif yönetici "deniz"; kendini kapatamaz, başkası da yok.
        var kendini = await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.PersonelServisi.SilAsync(ikinci.Id));
        Assert.Equal("Kendi hesabınızı silemezsiniz.", kendini.Message);
    }

    [Fact]
    public async Task SonAktifYoneticiyiBaskaYoneticiPasiflestirememeli()
    {
        var pasifYonetici = _ortam.Personeller.Kayitli(new Yonetici("Deniz", "Ak", "deniz", "ozet:x", new DateOnly(2025, 1, 1)));
        pasifYonetici.Pasiflestir();

        // Oturumdaki yönetici kendini kapatamaz; diğer yönetici zaten pasif.
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.PersonelServisi.PasiflestirAsync(_ortam.Yonetici.Id));
        Assert.True(_ortam.Yonetici.AktifMi);
    }

    [Fact]
    public async Task Pasiflestirme_VeAktiflestirme_GunlugeYazilmali()
    {
        await _ortam.PersonelServisi.PasiflestirAsync(_ortam.Garson.Id);
        await _ortam.PersonelServisi.AktiflestirAsync(_ortam.Garson.Id);

        Assert.True(_ortam.Garson.AktifMi);
        Assert.Single(_ortam.Gunluk(IslemTuru.PersonelPasiflestirildi));
        Assert.Single(_ortam.Gunluk(IslemTuru.PersonelAktiflestirildi));
    }

    [Fact]
    public async Task SilinenPersonel_ListedeGorunmemeli()
    {
        await _ortam.PersonelServisi.SilAsync(_ortam.Asci.Id);

        var liste = await _ortam.PersonelServisi.ListeleAsync();

        Assert.DoesNotContain(liste, p => p.Id == _ortam.Asci.Id);
        Assert.True(_ortam.Asci.SilindiMi);
        Assert.False(_ortam.Asci.AktifMi);
    }

    [Fact]
    public async Task ParolaSifirlama_GeciciParolaAtamaliVeKendiParolasindaCalismamali()
    {
        await _ortam.PersonelServisi.ParolaSifirlaAsync(_ortam.Garson.Id, "Sifirla123");

        Assert.Equal("ozet:Sifirla123", _ortam.Garson.ParolaOzeti);
        Assert.True(_ortam.Garson.ParolaDegistirilmeli);
        Assert.Single(_ortam.Gunluk(IslemTuru.ParolaSifirlandi));

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _ortam.PersonelServisi.ParolaSifirlaAsync(_ortam.Yonetici.Id, "Sifirla123"));
    }

    [Fact]
    public async Task Liste_AktiflerOnceRolSirasiylaGelmeli()
    {
        _ortam.Kasiyer.Pasiflestir();

        var liste = await _ortam.PersonelServisi.ListeleAsync();
        var yalnizcaAktifler = await _ortam.PersonelServisi.ListeleAsync(pasiflerDahil: false);

        Assert.Equal(["Garson", "Aşçı", "Yönetici", "Kasiyer"], liste.Select(p => p.RolAdi));
        Assert.Equal(3, yalnizcaAktifler.Count);
    }
}
