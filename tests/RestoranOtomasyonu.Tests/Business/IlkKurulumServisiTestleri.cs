using Microsoft.Extensions.Time.Testing;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Kurulum;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Veri;
using RestoranOtomasyonu.Tests.Sahteler;

namespace RestoranOtomasyonu.Tests.Business;

/// <summary>İlk açılış kurulumu için testler (veritabanı yerine sahte depolarla).</summary>
public class IlkKurulumServisiTestleri
{
    private readonly SahteDepo<Personel> _personeller = new();
    private readonly SahteUnitOfWork _unitOfWork;
    private readonly SahteOrnekVeriYukleyici _ornekVeri = new();
    private readonly IlkKurulumServisi _servis;

    public IlkKurulumServisiTestleri()
    {
        _unitOfWork = new SahteUnitOfWork(_personeller.BekleyenleriKaydet);
        var saat = new FakeTimeProvider(new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero));
        _servis = new IlkKurulumServisi(_personeller, _unitOfWork, new SahteParolaOzetleyici(), _ornekVeri, saat);
    }

    [Fact]
    public async Task BosVeritabaninda_KurulumGerekliOlmali()
    {
        Assert.True(await _servis.KurulumGerekliMiAsync());
    }

    [Fact]
    public async Task BosKurulum_YoneticiyiOzetlenmisParolaylaKaydetmeli()
    {
        var yonetici = await _servis.BosKurulumYapAsync("Binnur", "Aslan", "binnur", "Ruhirevan2026", "Ruhirevan2026");

        Assert.Equal("ozet:Ruhirevan2026", yonetici.ParolaOzeti);
        Assert.Equal(new DateOnly(2026, 12, 6), yonetici.IseGirisTarihi);
        Assert.Same(yonetici, Assert.Single(_personeller.Kayitlar));
        Assert.Equal(1, _unitOfWork.KaydetmeSayisi);
        Assert.False(await _servis.KurulumGerekliMiAsync());
    }

    [Fact]
    public async Task BosKurulum_ParolalarEslesmezseKaydetmemeli()
    {
        var hata = await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _servis.BosKurulumYapAsync("Binnur", "Aslan", "binnur", "Ruhirevan2026", "Ruhirevan2025"));

        Assert.Equal("Parolalar eşleşmiyor.", hata.Message);
        Assert.Equal(0, _unitOfWork.KaydetmeSayisi);
    }

    [Fact]
    public async Task BosKurulum_ZayifParolayiReddetmeli()
    {
        await Assert.ThrowsAsync<GecersizDegerIstisnasi>(() =>
            _servis.BosKurulumYapAsync("Binnur", "Aslan", "binnur", "1234", "1234"));
    }

    [Fact]
    public async Task KurulumYapildiktanSonra_TekrarKurulumYapilamaz()
    {
        await _servis.BosKurulumYapAsync("Binnur", "Aslan", "binnur", "Ruhirevan2026", "Ruhirevan2026");

        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() =>
            _servis.BosKurulumYapAsync("Ali", "Can", "ali", "Ruhirevan2026", "Ruhirevan2026"));
        await Assert.ThrowsAsync<GecersizIslemIstisnasi>(() => _servis.OrnekVeriyleKurAsync());
    }

    [Fact]
    public async Task OrnekVeriyleKurulum_YukleyiciyeOrnekParolaOzetiniVermeli()
    {
        await _servis.OrnekVeriyleKurAsync();

        Assert.True(_ornekVeri.CagrildiMi);
        Assert.Equal("ozet:" + IlkKurulumServisi.OrnekVeriParolasi, _ornekVeri.UretilenOzet);
    }

    private sealed class SahteParolaOzetleyici : IParolaOzetleyici
    {
        public string Ozetle(string parola) => "ozet:" + parola;

        public bool Dogrula(string parola, string ozet) => ozet == "ozet:" + parola;
    }

    private sealed class SahteOrnekVeriYukleyici : IOrnekVeriYukleyici
    {
        public bool CagrildiMi { get; private set; }

        public string? UretilenOzet { get; private set; }

        public Task YukleAsync(Func<string> parolaOzetiUret, IProgress<OrnekVeriIlerlemesi>? ilerleme = null, CancellationToken iptal = default)
        {
            CagrildiMi = true;
            UretilenOzet = parolaOzetiUret();
            return Task.CompletedTask;
        }
    }
}
