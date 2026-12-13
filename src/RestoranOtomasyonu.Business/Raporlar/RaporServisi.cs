using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Raporlar;

/// <summary>
/// Yöneticinin raporları. Satırlar veritabanındaki görünümlerden (view) okunur, burada seçilen günlere göre
/// özetlenir. Günler Türkiye saatine göredir; ciro, hesabın kapandığı güne yazılır.
/// </summary>
public sealed class RaporServisi(
    IRaporKaynagi kaynak,
    IDepo<Urun> urunler,
    IDepo<Malzeme> malzemeler,
    IslemBaglami baglam)
{
    /// <summary>Tek seferde en fazla bu kadar günlük rapor alınabilir.</summary>
    public const int EnFazlaGun = 366;

    /// <summary>"Az satanlar" listesindeki ürün sayısı.</summary>
    public const int AzSatanSayisi = 10;

    public async Task<SatisOzeti> SatisOzetiAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await HazirlaAsync(ilkGun, sonGun, iptal);
        var tumu = await kaynak.SiparislerAsync(ilkGun, sonGun, iptal);
        var kapanan = tumu.Where(s => !s.IptalMi).ToList();
        var ciro = Topla(kapanan.Select(s => s.Toplam));
        var kisi = kapanan.Sum(s => s.KisiSayisi);

        var gunler = new List<GunlukSatis>();
        var gunlereGore = kapanan.ToLookup(s => s.KapanisGunu);
        for (var gun = ilkGun; gun <= sonGun; gun = gun.AddDays(1))
        {
            var o = gunlereGore[gun].ToList();
            var gunCirosu = Topla(o.Select(s => s.Toplam));
            gunler.Add(new GunlukSatis(
                gun,
                o.Count,
                gunCirosu,
                Ortalama(gunCirosu, o.Count),
                Topla(o.Select(s => s.Nakit)),
                Topla(o.Select(s => s.Kart)),
                Topla(o.Select(s => s.IndirimTutari))));
        }

        return new SatisOzeti(
            ciro,
            kapanan.Count,
            Ortalama(ciro, kapanan.Count),
            kisi,
            Ortalama(ciro, kisi),
            Topla(kapanan.Select(s => s.Nakit)),
            Topla(kapanan.Select(s => s.Kart)),
            Topla(kapanan.Select(s => s.IndirimTutari)),
            kapanan.Count(s => s.IndirimTutari > 0),
            tumu.Count(s => s.IptalMi),
            tumu.Sum(s => s.IptalKalemSayisi),
            Topla(tumu.Select(s => s.IptalKalemTutari)),
            gunler);
    }

    public async Task<UrunRaporu> UrunSatislariAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await HazirlaAsync(ilkGun, sonGun, iptal);
        var satirlar = await kaynak.UrunSatislariAsync(ilkGun, sonGun, iptal);
        var toplam = satirlar.Sum(s => s.Tutar);

        var urunSatislari = satirlar
            .GroupBy(s => s.UrunId)
            .Select(g => new UrunSatisi(g.Key, g.First().UrunAdi, g.First().KategoriAdi, g.Sum(s => s.Adet), new Para(g.Sum(s => s.Tutar)), Yuzde(g.Sum(s => s.Tutar), toplam)))
            .OrderByDescending(u => u.Tutar).ThenByDescending(u => u.Adet).ThenBy(u => u.UrunAdi, TurkceSiralama.Karsilastirici)
            .ToList();

        var kategoriler = satirlar
            .GroupBy(s => s.KategoriAdi)
            .Select(g => new KategoriSatisi(g.Key, g.Sum(s => s.Adet), new Para(g.Sum(s => s.Tutar)), Yuzde(g.Sum(s => s.Tutar), toplam)))
            .OrderByDescending(k => k.Tutar)
            .ToList();

        // Hiç satmayan ürünler de görünsün diye satıştaki tüm ürünlerden hesaplanır.
        var satilan = urunSatislari.ToDictionary(u => u.UrunId);
        var azSatanlar = (await urunler.ListeleAsync(u => u.SatistaMi, iptal))
            .Select(u => satilan.GetValueOrDefault(u.Id) ?? new UrunSatisi(u.Id, u.Ad, u.Kategori.Ad, 0, Para.Sifir, 0))
            .OrderBy(u => u.Adet).ThenBy(u => u.Tutar).ThenBy(u => u.UrunAdi, TurkceSiralama.Karsilastirici)
            .Take(AzSatanSayisi)
            .ToList();

        return new UrunRaporu(urunSatislari, kategoriler, azSatanlar, new Para(toplam));
    }

    public async Task<IReadOnlyList<PersonelPerformansi>> PersonelPerformansiAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await HazirlaAsync(ilkGun, sonGun, iptal);
        var satirlar = await kaynak.SiparislerAsync(ilkGun, sonGun, iptal);
        return satirlar
            .GroupBy(s => s.GarsonId)
            .Select(g =>
            {
                var kapanan = g.Where(s => !s.IptalMi).ToList();
                var ciro = Topla(kapanan.Select(s => s.Toplam));
                return new PersonelPerformansi(
                    g.Key,
                    g.First().GarsonAdi,
                    kapanan.Count,
                    ciro,
                    Ortalama(ciro, kapanan.Count),
                    kapanan.Sum(s => s.KisiSayisi),
                    kapanan.Count(s => s.IndirimTutari > 0),
                    Topla(kapanan.Select(s => s.IndirimTutari)),
                    g.Sum(s => s.IptalKalemSayisi),
                    g.Count(s => s.IptalMi));
            })
            .OrderByDescending(p => p.Ciro).ThenBy(p => p.GarsonAdi, TurkceSiralama.Karsilastirici)
            .ToList();
    }

    /// <summary>Masaların hangi gün ve saatte açıldığı (iptal edilen siparişler dahil: masa yine de doldu).</summary>
    public async Task<YogunlukRaporu> YogunlukAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await HazirlaAsync(ilkGun, sonGun, iptal);
        var satirlar = await kaynak.SiparislerAsync(ilkGun, sonGun, iptal);
        if (satirlar.Count == 0)
        {
            return new YogunlukRaporu([], new int[7, 0], 0);
        }

        var ilkSaat = satirlar.Min(s => s.AcilisSaati);
        var sonSaat = satirlar.Max(s => s.AcilisSaati);
        var saatler = Enumerable.Range(ilkSaat, sonSaat - ilkSaat + 1).ToList();
        var sayilar = new int[7, saatler.Count];
        foreach (var s in satirlar)
        {
            sayilar[s.AcilisHaftaGunu - 1, s.AcilisSaati - ilkSaat]++;
        }

        return new YogunlukRaporu(saatler, sayilar, sayilar.Cast<int>().Max());
    }

    /// <summary>Malzemelerin seçilen günlerdeki girişi, tüketimi, firesi ve sayım farkı; en çok tüketilen önce.</summary>
    public async Task<IReadOnlyList<StokRaporSatiri>> StokRaporuAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        await HazirlaAsync(ilkGun, sonGun, iptal);
        var hareketler = (await kaynak.StokHareketleriAsync(ilkGun, sonGun, iptal)).ToLookup(h => h.MalzemeId);
        decimal Toplam(int malzemeId, StokHareketTuru tur) =>
            hareketler[malzemeId].Where(h => h.Tur == tur.ToString()).Sum(h => h.Miktar);

        return (await malzemeler.ListeleAsync(iptal))
            .Select(m => new StokRaporSatiri(
                m.Id,
                m.Ad,
                m.Birim,
                Toplam(m.Id, StokHareketTuru.Giris),
                -Toplam(m.Id, StokHareketTuru.SiparisTuketimi),
                -Toplam(m.Id, StokHareketTuru.Fire),
                Toplam(m.Id, StokHareketTuru.SayimFarki),
                m.MevcutMiktar,
                m.KritikSeviye,
                m.KritikSeviyedeMi))
            .OrderByDescending(s => s.KritikMi).ThenByDescending(s => s.Tuketim).ThenBy(s => s.MalzemeAdi, TurkceSiralama.Karsilastirici)
            .ToList();
    }

    private async Task HazirlaAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal)
    {
        await baglam.PersonelAsync(Yetki.Raporlar, iptal);
        if (sonGun < ilkGun)
        {
            throw new GecersizDegerIstisnasi("Tarih aralığı", "Bitiş günü başlangıç gününden önce olamaz.");
        }

        if (sonGun.DayNumber - ilkGun.DayNumber >= EnFazlaGun)
        {
            throw new GecersizDegerIstisnasi("Tarih aralığı", $"En fazla {EnFazlaGun} günlük rapor alınabilir.");
        }
    }

    private static Para Topla(IEnumerable<decimal> tutarlar) => new(tutarlar.Sum());

    private static Para Ortalama(Para toplam, int adet) => adet == 0 ? Para.Sifir : Para.Yuvarla(toplam.Tutar / adet);

    private static decimal Yuzde(decimal parca, decimal butun) => butun == 0 ? 0 : Math.Round(parca / butun * 100, 1);
}
