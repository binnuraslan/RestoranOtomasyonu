using System.Text.Json;
using RestoranOtomasyonu.AI.Saglayicilar;
using RestoranOtomasyonu.AI.Sohbet;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.AI.Hizmetler;

/// <summary>Garsona gösterilen bir ürün önerisi.</summary>
public sealed record MenuOnerisi(MenuUrunu Urun, string Gerekce);

/// <summary>
/// Masanın siparişine bakıp yanına gidebilecek en fazla üç ürün önerir. Yalnızca satışta ve stokta olan,
/// siparişte henüz bulunmayan ürünler önerilebilir; modelin verdiği kimlikler bu listeye göre denetlenir.
/// </summary>
public sealed class MenuOnericisi(SiparisServisi siparisler, MenuServisi menu, IslemBaglami baglam)
{
    public const int EnFazlaOneri = 3;

    internal static readonly JsonElement CiktiSemasi = JsonDocument.Parse("""
        {"type":"object","additionalProperties":false,
         "properties":{"oneriler":{"type":"array","items":{"type":"object","additionalProperties":false,
           "properties":{"urun_id":{"type":"integer"},"gerekce":{"type":"string","description":"En fazla 12 kelimelik, garsonun müşteriye söyleyebileceği gerekçe"}},
           "required":["urun_id","gerekce"]}}},
         "required":["oneriler"]}
        """).RootElement.Clone();

    /// <returns>En fazla <see cref="EnFazlaOneri"/> öneri; uygun ürün yoksa boş liste.</returns>
    /// <exception cref="YapayZekaIstisnasi">Sağlayıcı yanıt vermezse.</exception>
    public async Task<IReadOnlyList<MenuOnerisi>> OnerAsync(IYapayZekaSaglayici saglayici, int siparisId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SiparisYonetimi, iptal);
        var siparis = await siparisler.GetirAsync(siparisId, iptal);
        var kategoriler = await menu.SiparisMenusuAsync(iptal);
        var siparistekiler = siparis.Kalemler.Where(k => k.Durum != KalemDurumu.IptalEdildi).Select(k => k.UrunId).ToHashSet();
        var adaylar = kategoriler
            .SelectMany(k => k.Urunler.Select(u => (Kategori: k.Ad, Urun: u)))
            .Where(a => a.Urun.StoktaVarMi && !siparistekiler.Contains(a.Urun.Id))
            .ToList();
        if (adaylar.Count == 0)
        {
            return [];
        }

        var veri = new
        {
            kisi_sayisi = siparis.KisiSayisi,
            saat = $"{YerelSaat.Cevir(baglam.Simdi):HH:mm}",
            siparisteki_urunler = siparis.Kalemler.Where(k => k.Durum != KalemDurumu.IptalEdildi).Select(k => new { urun = k.UrunAdi, adet = k.Adet }),
            onerilebilecek_urunler = adaylar.Select(a => new { id = a.Urun.Id, urun = a.Urun.Ad, kategori = a.Kategori, fiyat = a.Urun.Fiyat.Tutar }),
        };
        var istek = new ModelIstegi(
            $"""
            Sen Ruh-i Revan adlı Türk mutfağı restoranında garsona yardım eden bir asistansın. Masanın siparişine bakıp
            yanına iyi gidecek en fazla {EnFazlaOneri} ürün öner: eksik kalan öğünü tamamlayan (çorba, meze, içecek, tatlı)
            ve birbirinden farklı kategorilerden ürünler seç. Yalnızca "onerilebilecek_urunler" listesindeki id'leri kullan.
            Gerekçeler Türkçe, kısa ve garsonun müşteriye söyleyebileceği gibi olsun.
            """,
            [new KullaniciMesaji(JsonSerializer.Serialize(veri, YoneticiAsistani.JsonAyarlari))],
            [],
            CiktiSemasi,
            Ozen.Dusuk,
            EnFazlaCikti: 4000);
        var yanit = await saglayici.YanitlaAsync(istek, iptal);
        return Coz(yanit, adaylar.Select(a => a.Urun).ToList(), saglayici.Ad);
    }

    /// <summary>Modelin yanıtını okur; aday listesinde olmayan ya da yinelenen ürünleri atar.</summary>
    internal static IReadOnlyList<MenuOnerisi> Coz(ModelYaniti yanit, IReadOnlyList<MenuUrunu> adaylar, string saglayiciAdi)
    {
        try
        {
            using var belge = JsonDocument.Parse(yanit.Mesaj.Metin);
            var sonuc = new List<MenuOnerisi>();
            foreach (var oneri in belge.RootElement.GetProperty("oneriler").EnumerateArray())
            {
                if (!oneri.TryGetProperty("urun_id", out var id) || !id.TryGetInt32(out var urunId))
                {
                    continue;
                }

                var urun = adaylar.FirstOrDefault(u => u.Id == urunId);
                if (urun is not null && sonuc.All(o => o.Urun.Id != urunId))
                {
                    var gerekce = oneri.TryGetProperty("gerekce", out var g) ? g.GetString() ?? string.Empty : string.Empty;
                    sonuc.Add(new MenuOnerisi(urun, gerekce.Trim()));
                }
            }

            return sonuc.Take(EnFazlaOneri).ToList();
        }
        catch (Exception hata) when (hata is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new YapayZekaIstisnasi($"{saglayiciAdi}'in yanıtı beklenen biçimde değildi. Yeniden deneyin.", hata);
        }
    }
}
