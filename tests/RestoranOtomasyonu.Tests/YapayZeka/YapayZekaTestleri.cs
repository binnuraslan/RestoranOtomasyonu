using System.Text.Json;
using Anthropic.Models.Beta.Messages;
using RestoranOtomasyonu.AI.Araclar;
using RestoranOtomasyonu.AI.Hizmetler;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Veri;
using RestoranOtomasyonu.Tests.Business;
using G = Google.GenAI.Types;

namespace RestoranOtomasyonu.Tests.YapayZeka;

/// <summary>Yapay zeka katmanı: asistan döngüsü, araçlar, yanıt denetimi ve sağlayıcıya çeviri. Hiçbiri ağa çıkmaz.</summary>
public class YapayZekaTestleri
{
    private static readonly DateOnly Pazartesi = new(2026, 12, 7);

    private readonly IsOrtami _ortam = new();

    public YapayZekaTestleri()
    {
        _ortam.OturumAc(_ortam.Yonetici);
        _ortam.RaporKaynagi.Siparisler.Add(new SiparisRaporSatiri(
            1, Pazartesi, 19, 1, Pazartesi, _ortam.Garson.Id, "Ayşe Yılmaz", false, 2, 500, 0, 500, 200, 300, 0, 0));
    }

    private YoneticiAsistani Asistan() => new(
        [new SatisOzetiAraci(_ortam.RaporServisi), new RezervasyonlarAraci(_ortam.RezervasyonServisi)],
        _ortam.Baglam);

    [Fact]
    public async Task Asistan_AraciCalistirmali_SonucuModeleVermeli_YanitiDondurmeli()
    {
        var saglayici = new SahteSaglayici()
            .Arac(("satis_ozeti", new { ilk_gun = "2026-12-07", son_gun = "2026-12-07" }))
            .Metin("7 Aralık'ta ciro ₺500,00.");

        var yanit = await Asistan().SorAsync(saglayici, [], "Pazartesi ciro ne?");

        Assert.Equal("7 Aralık'ta ciro ₺500,00.", yanit.Metin);
        Assert.Equal(["Satış özeti"], yanit.KullanilanVeriler);
        Assert.Equal(4, yanit.YeniMesajlar.Count); // soru, araç çağrısı, araç sonucu, yanıt
        var sonuc = Assert.Single(Assert.IsType<AracSonuclariMesaji>(yanit.YeniMesajlar[2]).Sonuclar);
        Assert.False(sonuc.HataMi);
        Assert.Equal(500m, JsonDocument.Parse(sonuc.Icerik).RootElement.GetProperty("ciro").GetDecimal());
        Assert.Contains("Bugün 7 Aralık 2026 Pazartesi", saglayici.Istekler[0].Sistem);
        Assert.Equal(["satis_ozeti", "rezervasyonlar"], saglayici.Istekler[0].Araclar.Select(a => a.Ad));
    }

    [Fact]
    public async Task Asistan_HataliTarihVeBilinmeyenAraci_ModeleHataOlarakBildirmeli()
    {
        var saglayici = new SahteSaglayici()
            .Arac(("satis_ozeti", new { ilk_gun = "dün", son_gun = "2026-12-07" }), ("olmayan_arac", new { }))
            .Metin("Tarihi anlayamadım.");

        var yanit = await Asistan().SorAsync(saglayici, [], "ciro?");

        var sonuclar = Assert.IsType<AracSonuclariMesaji>(yanit.YeniMesajlar[2]).Sonuclar;
        Assert.All(sonuclar, s => Assert.True(s.HataMi));
        Assert.Contains("yyyy-MM-dd", sonuclar[0].Icerik);
        Assert.Contains("olmayan_arac", sonuclar[1].Icerik);
    }

    [Fact]
    public async Task Asistan_SonuGelmeyenDongudeDurmali()
    {
        var saglayici = new SahteSaglayici();
        for (var i = 0; i < YoneticiAsistani.EnFazlaAdim; i++)
        {
            saglayici.Arac(("satis_ozeti", new { ilk_gun = "2026-12-07", son_gun = "2026-12-07" }));
        }

        await Assert.ThrowsAsync<YapayZekaIstisnasi>(() => Asistan().SorAsync(saglayici, [], "ciro?"));
        Assert.Equal(YoneticiAsistani.EnFazlaAdim, saglayici.Istekler.Count);
    }

    [Fact]
    public async Task Asistan_YalnizcaYetkiliyeAcikOlmali()
    {
        _ortam.OturumAc(_ortam.Garson);

        await Assert.ThrowsAsync<YetkisizIslemIstisnasi>(() => Asistan().SorAsync(new SahteSaglayici().Metin("x"), [], "ciro?"));
    }

    [Fact]
    public async Task RezervasyonAraci_MusteriBilgisiVermemeli()
    {
        var musteri = _ortam.Musteriler.Kayitli(new Musteri("Elif", "Şahin", "0532 555 44 33"));
        var baslangic = YerelSaat.UtcyeCevir(new DateTime(2026, 12, 8, 20, 0, 0));
        _ortam.Rezervasyonlar.Kayitli(new Rezervasyon(musteri, _ortam.Masa1, baslangic, baslangic.AddHours(2), 2, _ortam.Simdi));

        var sonuc = await new RezervasyonlarAraci(_ortam.RezervasyonServisi)
            .CalistirAsync(JsonSerializer.SerializeToElement(new { gun = "2026-12-08" }), CancellationToken.None);
        var json = JsonSerializer.Serialize(sonuc, YoneticiAsistani.JsonAyarlari);

        Assert.Contains("\"toplam\":1", json);
        Assert.Contains("20:00-22:00", json);
        Assert.DoesNotContain("Elif", json);
        Assert.DoesNotContain("5325554433", json.Replace(" ", string.Empty));
    }

    [Fact]
    public void MenuOnerisi_AdayDisiVeYinelenenUrunleriAtmali_EnFazlaUcVermeli()
    {
        MenuUrunu Urun(int id) => new(id, $"Ürün {id}", null, new Para(100), 5, [], true);
        var adaylar = new[] { Urun(1), Urun(2), Urun(3), Urun(4) };
        var metin = """{"oneriler":[{"urun_id":99,"gerekce":"yok"},{"urun_id":2,"gerekce":" Ayran iyi gider "},{"urun_id":2,"gerekce":"tekrar"},{"urun_id":1,"gerekce":"a"},{"urun_id":3,"gerekce":"b"},{"urun_id":4,"gerekce":"c"}]}""";

        var oneriler = MenuOnericisi.Coz(Yanit(metin), adaylar, "Sahte");

        Assert.Equal([2, 1, 3], oneriler.Select(o => o.Urun.Id));
        Assert.Equal("Ayran iyi gider", oneriler[0].Gerekce);
        Assert.Throws<YapayZekaIstisnasi>(() => MenuOnericisi.Coz(Yanit("öneri yok"), adaylar, "Sahte"));
    }

    [Fact]
    public void GunSonuYorumu_YapilandirilmisYanitiOkumali()
    {
        var metin = """{"genel_durum":"İyi bir gün.","one_cikanlar":["Ciro arttı"],"dikkat_edilecekler":[],"yarin_icin_oneriler":["Kıyma sipariş edin",""]}""";

        var yorum = GunSonuYorumcusu.Coz(Yanit(metin), Pazartesi, "Sahte");

        Assert.Equal("İyi bir gün.", yorum.GenelDurum);
        Assert.Equal(["Kıyma sipariş edin"], yorum.Oneriler);
        Assert.Empty(yorum.DikkatEdilecekler);
        Assert.Throws<YapayZekaIstisnasi>(() => GunSonuYorumcusu.Coz(Yanit("{}"), Pazartesi, "Sahte"));
    }

    [Fact]
    public async Task AnahtarsizSaglayici_AnlasilirHataVermeli_BaskaSaglayicininMesajiniKabulEtmemeli()
    {
        var claude = new ClaudeSaglayici("  ");
        Assert.False(claude.HazirMi);
        var hata = await Assert.ThrowsAsync<YapayZekaIstisnasi>(() => claude.YanitlaAsync(Istek([])));
        Assert.Contains("user-secrets", hata.Message);

        var gemini = new GeminiSaglayici("anahtar");
        var claudeMesaji = new ModelMesaji("x", [], "Claude", new List<BetaContentBlockParam>());
        await Assert.ThrowsAsync<InvalidOperationException>(() => gemini.YanitlaAsync(Istek([claudeMesaji])));
    }

    [Fact]
    public void Secim_AnahtariOlanIlkSaglayiciylaBaslamali_AnahtarsizSecilememeli()
    {
        var gemini = new GeminiSaglayici(null);
        var claude = new ClaudeSaglayici("anahtar");

        var secim = new YapayZekaSecimi([gemini, claude]);

        Assert.Same(claude, secim.Secili);
        Assert.Throws<InvalidOperationException>(() => secim.Sec(gemini));
    }

    [Fact]
    public void Claude_AraclariSemayiVeYedekModeliIstegeKoymali()
    {
        var arac = new SatisOzetiAraci(_ortam.RaporServisi).Tanim;
        var istek = new ModelIstegi("sistem", [new KullaniciMesaji("soru")], [arac], GunSonuYorumcusu.CiktiSemasi, Ozen.Dusuk);

        var parametreler = ClaudeSaglayici.IstekOlustur(istek);

        Assert.Equal(ClaudeSaglayici.ModelAdi, parametreler.Model.Raw());
        Assert.Contains("server-side-fallback-2026-07-01", parametreler.Betas!.Select(b => b.Raw()));
        var tool = Assert.Single(parametreler.Tools!).Value as BetaTool;
        Assert.Equal("satis_ozeti", tool!.Name);
        Assert.Equal(["ilk_gun", "son_gun"], tool.InputSchema.Required);
        Assert.NotNull(parametreler.OutputConfig?.Format);
    }

    [Fact]
    public void Gemini_AracSonuclariniKimlikleriyleGeriVermeli()
    {
        var modelIcerigi = new G.Content { Role = "model", Parts = [new G.Part { Text = "x" }] };
        var istek = Istek(
        [
            new KullaniciMesaji("soru"),
            new ModelMesaji(string.Empty, [], "Gemini", modelIcerigi),
            new AracSonuclariMesaji([new AracSonucu("abc", "satis_ozeti", """{"ciro":5}""", false), new AracSonucu("yerel-1", "menu", "hata oldu", true)]),
        ]);

        var (gecmis, ayarlar) = GeminiSaglayici.IstekOlustur(istek);

        Assert.Same(modelIcerigi, gecmis[1]);
        var parcalar = gecmis[2].Parts!;
        Assert.Equal("abc", parcalar[0].FunctionResponse!.Id);
        Assert.True(parcalar[0].FunctionResponse!.Response!.ContainsKey("output"));
        Assert.Null(parcalar[1].FunctionResponse!.Id);
        Assert.Equal("hata oldu", parcalar[1].FunctionResponse!.Response!["error"]);
        Assert.Equal(G.ThinkingLevel.Medium, ayarlar.ThinkingConfig!.ThinkingLevel);
    }

    private static ModelYaniti Yanit(string metin) => new(new ModelMesaji(metin, [], "Sahte", metin), BitisNedeni.Tamamlandi, 1, 1);

    private static ModelIstegi Istek(IReadOnlyList<SohbetMesaji> mesajlar) => new("sistem", mesajlar, [], null, Ozen.Orta);
}
