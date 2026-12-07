using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.DataAccess.Depolar;

// Bu dosyadaki depolar, genel Depo<T>'nin başlangıç sorgusunu ezerek (override) iş kurallarının
// ihtiyaç duyduğu ilişkili kayıtları da birlikte yükler. İş katmanı yine yalnızca IDepo<T>'yi tanır;
// hangi türün özel depoyla yüklendiğini bilmez (bkz. ServisKayitlari).

/// <summary>
/// Siparişi bütün hâlinde yükler: masa ve bölgesi, garson, kalemler ve ürünlerinin reçeteleri
/// (mutfağa gönderirken stok düşümü için), ödemeler.
/// </summary>
public sealed class SiparisDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<Siparis>(baglam, saat)
{
    protected override IQueryable<Siparis> Sorgu =>
        base.Sorgu
            .Include(s => s.Masa).ThenInclude(m => m.Bolge)
            .Include(s => s.Garson)
            .Include(s => s.IndirimUygulayan)
            .Include(s => s.Kalemler).ThenInclude(k => k.Urun).ThenInclude(u => u.ReceteKalemleri).ThenInclude(r => r.Malzeme)
            .Include(s => s.Odemeler).ThenInclude(o => o.AlanPersonel)
            .AsSplitQuery();
}

/// <summary>Ürünü kategorisi, alerjenleri, reçetesi (malzemeleriyle) ve fiyat geçmişiyle yükler.</summary>
public sealed class UrunDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<Urun>(baglam, saat)
{
    protected override IQueryable<Urun> Sorgu =>
        base.Sorgu
            .Include(u => u.Kategori)
            .Include(u => u.Alerjenler)
            .Include(u => u.ReceteKalemleri).ThenInclude(r => r.Malzeme)
            .Include(u => u.FiyatGecmisi)
            .AsSplitQuery();
}

/// <summary>Masayı bölgesiyle yükler.</summary>
public sealed class MasaDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<Masa>(baglam, saat)
{
    protected override IQueryable<Masa> Sorgu => base.Sorgu.Include(m => m.Bolge);
}

/// <summary>Malzemeyi tedarikçisiyle yükler (hareket defteri ayrıca sorgulanır).</summary>
public sealed class MalzemeDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<Malzeme>(baglam, saat)
{
    protected override IQueryable<Malzeme> Sorgu => base.Sorgu.Include(m => m.Tedarikci);
}

/// <summary>Rezervasyonu müşterisi, masası ve masanın bölgesiyle yükler.</summary>
public sealed class RezervasyonDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<Rezervasyon>(baglam, saat)
{
    protected override IQueryable<Rezervasyon> Sorgu =>
        base.Sorgu
            .Include(r => r.Musteri)
            .Include(r => r.Masa).ThenInclude(m => m.Bolge);
}

/// <summary>Stok hareketini malzemesiyle yükler.</summary>
public sealed class StokHareketiDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<StokHareketi>(baglam, saat)
{
    protected override IQueryable<StokHareketi> Sorgu => base.Sorgu.Include(h => h.Malzeme);
}

/// <summary>İşlem kaydını personeliyle yükler.</summary>
public sealed class IslemKaydiDeposu(RestoranDbContext baglam, TimeProvider saat) : Depo<IslemKaydi>(baglam, saat)
{
    protected override IQueryable<IslemKaydi> Sorgu => base.Sorgu.Include(k => k.Personel);
}
