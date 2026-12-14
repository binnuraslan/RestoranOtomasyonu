using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Tests.Sahteler;

/// <summary>Veritabanı görünümlerinin yerine, testte verilen satırları gün aralığına göre süzüp döndürür.</summary>
internal sealed class SahteRaporKaynagi : IRaporKaynagi
{
    public List<SiparisRaporSatiri> Siparisler { get; } = [];

    public List<UrunSatisSatiri> UrunSatislari { get; } = [];

    public List<StokHareketSatiri> StokHareketleri { get; } = [];

    public Task<IReadOnlyList<SiparisRaporSatiri>> SiparislerAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<SiparisRaporSatiri>>(Siparisler.Where(s => s.KapanisGunu >= ilkGun && s.KapanisGunu <= sonGun).ToList());

    public Task<IReadOnlyList<UrunSatisSatiri>> UrunSatislariAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<UrunSatisSatiri>>(UrunSatislari.Where(s => s.Gun >= ilkGun && s.Gun <= sonGun).ToList());

    public Task<IReadOnlyList<StokHareketSatiri>> StokHareketleriAsync(DateOnly ilkGun, DateOnly sonGun, CancellationToken iptal = default) =>
        Task.FromResult<IReadOnlyList<StokHareketSatiri>>(StokHareketleri.Where(s => s.Gun >= ilkGun && s.Gun <= sonGun).ToList());
}
