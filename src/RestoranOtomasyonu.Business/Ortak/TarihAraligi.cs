using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Business.Ortak;

/// <summary>Arayüzde Türkiye saatiyle seçilen günleri veritabanı sorguları için UTC aralığına çevirir.</summary>
public static class TarihAraligi
{
    /// <returns>İlk günün 00:00'ından son günün ertesi 00:00'ına kadar (bitiş hariç) UTC aralık.</returns>
    public static (DateTime Baslangic, DateTime Bitis) Utc(DateOnly ilkGun, DateOnly sonGun)
    {
        return (
            YerelSaat.UtcyeCevir(ilkGun.ToDateTime(TimeOnly.MinValue)),
            YerelSaat.UtcyeCevir(sonGun.AddDays(1).ToDateTime(TimeOnly.MinValue)));
    }

    /// <summary>UTC zamanın Türkiye saatine göre hangi güne düştüğü.</summary>
    public static DateOnly Gun(DateTime utc)
    {
        return DateOnly.FromDateTime(YerelSaat.Cevir(utc));
    }
}
