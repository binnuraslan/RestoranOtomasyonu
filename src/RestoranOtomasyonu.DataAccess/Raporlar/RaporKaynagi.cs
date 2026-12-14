using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess.Raporlar;

/// <summary>Rapor görünümlerini (view) EF Core ile okur; satırlar salt okunurdur ve izlenmez.</summary>
internal sealed class RaporKaynagi(RestoranDbContext baglam) : IRaporKaynagi
{
    public async Task<IReadOnlyList<SiparisRaporSatiri>> SiparislerAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        return await baglam.Set<SiparisRaporSatiri>()
            .Where(s => s.KapanisGunu >= ilkGun && s.KapanisGunu <= sonGun)
            .ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<UrunSatisSatiri>> UrunSatislariAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        return await baglam.Set<UrunSatisSatiri>()
            .Where(s => s.Gun >= ilkGun && s.Gun <= sonGun)
            .ToListAsync(iptal);
    }

    public async Task<IReadOnlyList<StokHareketSatiri>> StokHareketleriAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default)
    {
        return await baglam.Set<StokHareketSatiri>()
            .Where(s => s.Gun >= ilkGun && s.Gun <= sonGun)
            .ToListAsync(iptal);
    }
}
