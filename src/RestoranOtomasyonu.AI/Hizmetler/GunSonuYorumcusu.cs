using System.Globalization;
using System.Text.Json;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Raporlar;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.AI.Hizmetler;

/// <summary>Bir günün yapay zekayla yazılmış değerlendirmesi.</summary>
public sealed record GunSonuYorumu(
    DateOnly Gun,
    string GenelDurum,
    IReadOnlyList<string> OneCikanlar,
    IReadOnlyList<string> DikkatEdilecekler,
    IReadOnlyList<string> Oneriler,
    string SaglayiciAdi);

/// <summary>
/// Günün satış, ürün, personel, yoğunluk ve stok özetini, bir önceki haftanın aynı günüyle birlikte yapay zekaya
/// verip kısa bir değerlendirme yazdırır. Yanıt, şemaya uyan bir JSON nesnesi olarak istenir (yapılandırılmış çıktı).
/// </summary>
public sealed class GunSonuYorumcusu(RaporServisi raporlar, IslemBaglami baglam)
{
    internal static readonly JsonElement CiktiSemasi = JsonDocument.Parse("""
        {"type":"object","additionalProperties":false,
         "properties":{
           "genel_durum":{"type":"string","description":"Günün 2-3 cümlelik genel değerlendirmesi"},
           "one_cikanlar":{"type":"array","items":{"type":"string"},"description":"Olumlu ya da dikkat çekici 2-4 gözlem"},
           "dikkat_edilecekler":{"type":"array","items":{"type":"string"},"description":"Sorun ya da risk olabilecek 1-4 konu"},
           "yarin_icin_oneriler":{"type":"array","items":{"type":"string"},"description":"Uygulanabilir 2-4 öneri"}},
         "required":["genel_durum","one_cikanlar","dikkat_edilecekler","yarin_icin_oneriler"]}
        """).RootElement.Clone();

    /// <exception cref="YapayZekaIstisnasi">Sağlayıcı yanıt vermezse ya da yanıt beklenen biçimde değilse.</exception>
    public async Task<GunSonuYorumu> YorumlaAsync(IYapayZekaSaglayici saglayici, DateOnly gun, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.YapayZekaAsistani, iptal);
        var veri = await VeriAsync(gun, iptal);
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        var istek = new ModelIstegi(
            """
            Sen Ruh-i Revan adlı Türk mutfağı restoranının deneyimli işletme danışmanısın. Sana bir günün verileri ve
            karşılaştırma için bir önceki haftanın aynı günü veriliyor. Yöneticiye Türkçe, kısa ve somut bir gün sonu
            değerlendirmesi yaz. Yalnızca verilen rakamlara dayan; uydurma. Tutarları ₺1.234,50 biçiminde yaz.
            Öneriler uygulanabilir olsun (ör. hangi malzemeyi sipariş etmeli, hangi saatte ek personel gerekir).
            """,
            [new KullaniciMesaji($"{gun.ToString("d MMMM yyyy dddd", turkce)} gününün verileri:\n{JsonSerializer.Serialize(veri, YoneticiAsistani.JsonAyarlari)}")],
            [],
            CiktiSemasi,
            Ozen.Orta);
        var yanit = await saglayici.YanitlaAsync(istek, iptal);
        return Coz(yanit, gun, saglayici.Ad);
    }

    internal static GunSonuYorumu Coz(ModelYaniti yanit, DateOnly gun, string saglayiciAdi)
    {
        try
        {
            using var belge = JsonDocument.Parse(yanit.Mesaj.Metin);
            var kok = belge.RootElement;
            IReadOnlyList<string> Liste(string ad) => kok.TryGetProperty(ad, out var d) && d.ValueKind == JsonValueKind.Array
                ? d.EnumerateArray().Select(e => e.GetString() ?? string.Empty).Where(s => s.Length > 0).ToList()
                : [];
            return new GunSonuYorumu(
                gun,
                kok.GetProperty("genel_durum").GetString() ?? string.Empty,
                Liste("one_cikanlar"),
                Liste("dikkat_edilecekler"),
                Liste("yarin_icin_oneriler"),
                saglayiciAdi);
        }
        catch (Exception hata) when (hata is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new YapayZekaIstisnasi($"{saglayiciAdi}'in yanıtı beklenen biçimde değildi. Yeniden deneyin.", hata);
        }
    }

    private async Task<object> VeriAsync(DateOnly gun, CancellationToken iptal)
    {
        var gecenHafta = gun.AddDays(-7);
        var satis = await raporlar.SatisOzetiAsync(gun, gun, iptal);
        var onceki = await raporlar.SatisOzetiAsync(gecenHafta, gecenHafta, iptal);
        var urunler = await raporlar.UrunSatislariAsync(gun, gun, iptal);
        var personel = await raporlar.PersonelPerformansiAsync(gun, gun, iptal);
        var yogunluk = await raporlar.YogunlukAsync(gun, gun, iptal);
        var stok = await raporlar.StokRaporuAsync(gun, gun, iptal);
        var gunSirasi = ((int)gun.DayOfWeek + 6) % 7;

        return new
        {
            satis = Ozet(satis),
            gecen_haftanin_ayni_gunu = Ozet(onceki),
            en_cok_satan_10 = urunler.Urunler.Take(10).Select(u => new { u.UrunAdi, u.Adet, tutar = u.Tutar.Tutar }),
            en_az_satan_5 = urunler.AzSatanlar.Take(5).Select(u => new { u.UrunAdi, u.Adet }),
            kategoriler = urunler.Kategoriler.Select(k => new { k.KategoriAdi, tutar = k.Tutar.Tutar, yuzde_pay = k.Pay }),
            personel = personel.Select(p => new { garson = p.GarsonAdi, hesap = p.SiparisSayisi, ciro = p.Ciro.Tutar, iptal_kalem = p.IptalKalemSayisi }),
            saatlik_masa_acilisi = yogunluk.Saatler.Select((s, i) => new { saat = $"{s:00}:00", masa = yogunluk.Sayilar[gunSirasi, i] }),
            kritik_malzemeler = stok.Where(m => m.KritikMi).Select(m => new { malzeme = m.MalzemeAdi, su_an = m.MevcutMetni, kritik_seviye = m.KritikSeviyeMetni, bugunku_tuketim = m.TuketimMetni }),
            fireler = stok.Where(m => m.Fire > 0).Select(m => new { malzeme = m.MalzemeAdi, fire = m.FireMetni }),
        };
    }

    private static object Ozet(SatisOzeti s) => new
    {
        ciro = s.Ciro.Tutar,
        kapanan_hesap = s.SiparisSayisi,
        ortalama_adisyon = s.OrtalamaAdisyon.Tutar,
        misafir = s.KisiSayisi,
        nakit = s.Nakit.Tutar,
        kart = s.Kart.Tutar,
        indirim = s.IndirimToplami.Tutar,
        iptal_tutari = s.IptalTutari.Tutar,
        iptal_kalem = s.IptalKalemSayisi,
    };
}
