using System.Text.Json;
using RestoranOtomasyonu.Business.Gunluk;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.AI.Araclar;

public sealed class MenuAraci(MenuServisi menu) : AsistanAraci(
    "menu",
    "Menü",
    "Menüdeki ürünler: kategori, fiyat, satışta mı, reçetesi var mı, alerjenler ve hazırlama süresi.",
    """{"type":"object","properties":{}}""")
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var urunler = await menu.UrunleriListeleAsync(null, iptal);
        return urunler.Select(u => new
        {
            urun = u.Ad,
            kategori = u.KategoriAdi,
            fiyat = u.Fiyat.Tutar,
            satista = u.SatistaMi,
            receteli = u.ReceteliMi,
            alerjenler = u.Alerjenler,
            hazirlama_dk = u.HazirlamaSuresiDakika,
        });
    }
}

/// <summary>Müşteri adı ve telefonu bilerek verilmez; yalnızca saat, masa, kişi sayısı ve durum.</summary>
public sealed class RezervasyonlarAraci(RezervasyonServisi rezervasyonlar) : AsistanAraci(
    "rezervasyonlar",
    "Rezervasyonlar",
    "Bir günün rezervasyonları: saat, masa, bölge, kişi sayısı ve durum (müşteri bilgisi verilmez). Durumlara göre sayıları da verir.",
    """{"type":"object","properties":{"gun":{"type":"string","description":"Gün, YYYY-MM-DD"}},"required":["gun"]}""")
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var liste = await rezervasyonlar.GunlukListeAsync(Gun(girdi, "gun"), iptal);
        return new
        {
            toplam = liste.Count,
            toplam_kisi = liste.Sum(r => r.KisiSayisi),
            durumlara_gore = liste.GroupBy(r => r.DurumAdi).Select(g => new { durum = g.Key, sayi = g.Count() }),
            rezervasyonlar = liste.Select(r => new
            {
                saat = $"{YerelSaat.Cevir(r.Baslangic):HH:mm}-{YerelSaat.Cevir(r.Bitis):HH:mm}",
                masa = r.MasaAdi,
                bolge = r.BolgeAdi,
                kisi = r.KisiSayisi,
                durum = r.DurumAdi,
            }),
        };
    }
}

public sealed class SalonDurumuAraci(SalonServisi salon, TimeProvider saat) : AsistanAraci(
    "salon_durumu",
    "Salon durumu",
    "Şu anki salon durumu: boş, dolu ve rezerve masa sayıları; açık masaların kişi sayısı, açık kalma süresi, tutarı, garsonu ve hesap isteyip istemediği.",
    """{"type":"object","properties":{}}""")
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var masalar = await salon.MasaDurumlariAsync(iptal);
        var simdi = saat.GetUtcNow().UtcDateTime;
        return new
        {
            bos = masalar.Count(m => m.Doluluk == MasaDoluluk.Bos),
            dolu = masalar.Count(m => m.Doluluk == MasaDoluluk.Dolu),
            rezerve = masalar.Count(m => m.Doluluk == MasaDoluluk.Ayrilmis),
            acik_masalar = masalar.Where(m => m.Siparis is not null).Select(m => new
            {
                masa = m.MasaAdi,
                bolge = m.BolgeAdi,
                kisi = m.Siparis!.KisiSayisi,
                acik_dakika = (int)(simdi - m.Siparis.AcilisZamani).TotalMinutes,
                tutar = m.Siparis.ToplamTutar.Tutar,
                kalan = m.Siparis.KalanTutar.Tutar,
                garson = m.Siparis.GarsonAdi,
                hesap_istendi = m.Siparis.HesapIstendiMi,
                mutfakta_kalem = m.Siparis.MutfaktakiSayisi,
            }),
        };
    }
}

public sealed class IslemGunluguAraci(IslemGunluguServisi gunluk) : AsistanAraci(
    "islem_gunlugu",
    "İşlem günlüğü",
    "Verilen günlerdeki kritik işlemler (giriş, iptal, indirim, fiyat değişikliği, fire, sayım, personel işlemleri): türlere göre sayılar ve en yeni 30 kayıt.",
    AralikSemasi)
{
    public override async Task<object> CalistirAsync(JsonElement girdi, CancellationToken iptal)
    {
        var (ilk, son) = Aralik(girdi);
        var liste = await gunluk.ListeleAsync(ilk, son, iptal: iptal);
        return new
        {
            turlere_gore = liste.GroupBy(k => k.TurAdi).Select(g => new { tur = g.Key, sayi = g.Count() }).OrderByDescending(t => t.sayi),
            son_kayitlar = liste.Take(30).Select(k => new
            {
                zaman = $"{YerelSaat.Cevir(k.Zaman):yyyy-MM-dd HH:mm}",
                tur = k.TurAdi,
                personel = k.Personel,
                aciklama = k.Aciklama,
            }),
        };
    }
}
