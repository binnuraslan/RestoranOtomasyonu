using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Rezervasyonlar;

/// <summary>Rezervasyonların masa açma ve gelmeyen müşterilerle ilgili zaman kuralları.</summary>
public static class RezervasyonKurallari
{
    /// <summary>
    /// Rezervasyonun başlamasına bundan az kalan masa rezervasyonsuz müşteriye açılamaz;
    /// rezervasyonlu müşteri ise bu süre içinde gelirse masası açılabilir.
    /// </summary>
    public static readonly TimeSpan MasaKorumaSuresi = TimeSpan.FromHours(2);

    /// <summary>Başlangıçtan bu kadar sonra gelmemiş müşterinin rezervasyonu kendiliğinden "Gelmedi" olur.</summary>
    public static readonly TimeSpan GelmemeToleransi = TimeSpan.FromMinutes(30);

    /// <summary>Yeni rezervasyon formunda önerilen süre.</summary>
    public static readonly TimeSpan VarsayilanSure = TimeSpan.FromHours(2);
}

/// <summary>
/// Başlangıcından <see cref="RezervasyonKurallari.GelmemeToleransi"/> kadar geçmiş, hâlâ onaylı bekleyen
/// rezervasyonları "Gelmedi" olarak işaretleyip masayı serbest bırakır.
/// </summary>
/// <remarks>
/// Arka planda çalışan bir zamanlayıcı yerine, masa durumu, masa açma ve rezervasyon listesi gibi
/// sonucun önemli olduğu her işlemin başında çağrılır. Böylece uygulama kapalıyken geçen rezervasyonlar da
/// ilk açılışta işaretlenir.
/// </remarks>
public sealed class GelmeyenRezervasyonTakibi(IDepo<Rezervasyon> rezervasyonlar, IUnitOfWork unitOfWork, TimeProvider saat)
{
    /// <returns>Bu çağrıda "Gelmedi" olarak işaretlenen rezervasyon sayısı.</returns>
    public async Task<int> IsaretleAsync(CancellationToken iptal = default)
    {
        var simdi = saat.GetUtcNow().UtcDateTime;
        var sinir = simdi - RezervasyonKurallari.GelmemeToleransi;
        var gecikenler = await rezervasyonlar.ListeleAsync(
            r => r.Durum == RezervasyonDurumu.Onaylandi && r.Baslangic <= sinir,
            iptal);
        if (gecikenler.Count == 0)
        {
            return 0;
        }

        foreach (var rezervasyon in gecikenler)
        {
            rezervasyon.GelmediOlarakIsaretle(simdi);
        }

        await unitOfWork.KaydetAsync(iptal);
        return gecikenler.Count;
    }
}
