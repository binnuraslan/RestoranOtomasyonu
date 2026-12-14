using System.Text.Json;
using RestoranOtomasyonu.Business.Raporlar;

namespace RestoranOtomasyonu.AI.Araclar;

public sealed class SatisOzetiAraci(RaporServisi raporlar) : AsistanAraci(
    "satis_ozeti",
    "Satış özeti",
    "Verilen günlerde kapanan hesapların cirosu, hesap sayısı, ortalama adisyon, kişi başı tutar, nakit/kart, indirim ve iptal toplamları. 31 günü geçmeyen aralıkta günlük döküm de verir. Ciro hesabın kapandığı güne yazılır.",
    AralikSemasi)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var s = await raporlar.SatisOzetiAsync(ilk, son, iptal);
        return new
        {
            aralik = $"{ilk:yyyy-MM-dd} / {son:yyyy-MM-dd}",
            ciro = s.Ciro.Tutar,
            kapanan_hesap = s.SiparisSayisi,
            ortalama_adisyon = s.OrtalamaAdisyon.Tutar,
            misafir = s.KisiSayisi,
            kisi_basi = s.KisiBasi.Tutar,
            nakit = s.Nakit.Tutar,
            kart = s.Kart.Tutar,
            indirim_toplami = s.IndirimToplami.Tutar,
            indirimli_hesap = s.IndirimliSiparisSayisi,
            iptal_tutari = s.IptalTutari.Tutar,
            iptal_kalem = s.IptalKalemSayisi,
            iptal_siparis = s.IptalSiparisSayisi,
            gunler = s.Gunler.Count > 31
                ? null
                : s.Gunler.Select(g => new { gun = g.Gun.ToString("yyyy-MM-dd dddd", Turkce), hesap = g.SiparisSayisi, ciro = g.Ciro.Tutar }),
        };
    }
}

public sealed class UrunSatislariAraci(RaporServisi raporlar) : AsistanAraci(
    "urun_satislari",
    "Ürün satışları",
    "Verilen günlerde kapanan hesaplardaki ürün satışları (adet, indirim öncesi tutar, yüzde pay) ve kategori payları. 'siralama' en_cok ya da en_az olabilir; en_az hiç satmayan ürünleri de içerir.",
    """
    {"type":"object","properties":{
      "ilk_gun":{"type":"string","description":"Başlangıç günü, YYYY-MM-DD"},
      "son_gun":{"type":"string","description":"Bitiş günü, YYYY-MM-DD (dahil)"},
      "siralama":{"type":"string","enum":["en_cok","en_az"],"description":"Varsayılan en_cok"},
      "adet":{"type":"integer","description":"Kaç ürün listelensin (1-30, varsayılan 10)"}},
     "required":["ilk_gun","son_gun"]}
    """)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var adet = Sayi(girdi, "adet", 10, 1, 30);
        var r = await raporlar.UrunSatislariAsync(ilk, son, iptal);
        var liste = Metin(girdi, "siralama") == "en_az" ? r.AzSatanlar : r.Urunler.Take(adet).ToList();
        return new
        {
            toplam_tutar = r.ToplamTutar.Tutar,
            urunler = liste.Take(adet).Select(u => new { u.UrunAdi, u.KategoriAdi, u.Adet, tutar = u.Tutar.Tutar, yuzde_pay = u.Pay }),
            kategoriler = r.Kategoriler.Select(k => new { k.KategoriAdi, k.Adet, tutar = k.Tutar.Tutar, yuzde_pay = k.Pay }),
        };
    }
}

public sealed class PersonelPerformansiAraci(RaporServisi raporlar) : AsistanAraci(
    "personel_performansi",
    "Personel performansı",
    "Verilen günlerde garson başına kapanan hesap, ciro, ortalama adisyon, misafir, indirim ve iptal sayıları (masayı açan garsona göre).",
    AralikSemasi)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var liste = await raporlar.PersonelPerformansiAsync(ilk, son, iptal);
        return liste.Select(p => new
        {
            garson = p.GarsonAdi,
            hesap = p.SiparisSayisi,
            ciro = p.Ciro.Tutar,
            ortalama_adisyon = p.OrtalamaAdisyon.Tutar,
            misafir = p.KisiSayisi,
            indirimli_hesap = p.IndirimliSiparisSayisi,
            indirim = p.IndirimToplami.Tutar,
            iptal_kalem = p.IptalKalemSayisi,
            iptal_siparis = p.IptalSiparisSayisi,
        });
    }
}

public sealed class YogunlukAraci(RaporServisi raporlar) : AsistanAraci(
    "yogunluk",
    "Saatlik yoğunluk",
    "Verilen günlerde masaların haftanın hangi günü ve saatinde açıldığı (masa açılış sayıları). En yoğun saatleri ve günlere göre toplamları da verir.",
    AralikSemasi)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var r = await raporlar.YogunlukAsync(ilk, son, iptal);
        var hucreler = Enumerable.Range(0, 7)
            .SelectMany(g => r.Saatler.Select((saat, i) => (Gun: YogunlukRaporu.GunAdlari[g], Saat: saat, Sayi: r.Sayilar[g, i])))
            .ToList();
        return new
        {
            gunlere_gore = Enumerable.Range(0, 7).Select(g => new { gun = YogunlukRaporu.GunAdlari[g], masa_acilisi = hucreler.Where(h => h.Gun == YogunlukRaporu.GunAdlari[g]).Sum(h => h.Sayi) }),
            saatlere_gore = r.Saatler.Select(s => new { saat = $"{s:00}:00", masa_acilisi = hucreler.Where(h => h.Saat == s).Sum(h => h.Sayi) }),
            en_yogun = hucreler.OrderByDescending(h => h.Sayi).Take(5).Select(h => new { h.Gun, saat = $"{h.Saat:00}:00", masa_acilisi = h.Sayi }),
        };
    }
}

public sealed class StokDurumuAraci(RaporServisi raporlar) : AsistanAraci(
    "stok_durumu",
    "Stok durumu",
    "Malzemelerin şu anki miktarı, kritik seviyesi ve verilen günlerdeki giriş, tüketim, fire ve sayım farkı. 'yalnizca_kritik' true ise yalnızca kritik seviyenin altındakiler.",
    """
    {"type":"object","properties":{
      "ilk_gun":{"type":"string","description":"Hareketler için başlangıç günü, YYYY-MM-DD"},
      "son_gun":{"type":"string","description":"Hareketler için bitiş günü, YYYY-MM-DD (dahil)"},
      "yalnizca_kritik":{"type":"boolean","description":"Yalnızca kritik seviyenin altındaki malzemeler"}},
     "required":["ilk_gun","son_gun"]}
    """)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var liste = await raporlar.StokRaporuAsync(ilk, son, iptal);
        return liste
            .Where(m => !Mantiksal(girdi, "yalnizca_kritik") || m.KritikMi)
            .Select(m => new
            {
                malzeme = m.MalzemeAdi,
                su_an = m.MevcutMetni,
                kritik_seviye = m.KritikSeviyeMetni,
                kritik_mi = m.KritikMi,
                giris = m.GirisMetni,
                tuketim = m.TuketimMetni,
                fire = m.FireMetni,
                sayim_farki = m.SayimFarkiMetni,
            });
    }
}
