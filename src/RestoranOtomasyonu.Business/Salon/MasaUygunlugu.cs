using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Salon;

/// <summary>
/// Bir masanın müşteriye açılıp açılamayacağını belirleyen kurallar: masada açık sipariş olmamalı ve
/// rezervasyonu yaklaşan masa rezervasyonsuz müşteriye verilmemelidir. Masa açma ve masa değiştirme
/// aynı kuralları kullanır.
/// </summary>
public sealed class MasaUygunlugu(IDepo<Siparis> siparisler, IDepo<Rezervasyon> rezervasyonlar, TimeProvider saat)
{
    /// <exception cref="GecersizIslemIstisnasi">Masada açık sipariş varsa.</exception>
    public async Task BosOlmaliAsync(Masa masa, CancellationToken iptal = default)
    {
        if (await siparisler.VarMiAsync(s => s.MasaId == masa.Id && s.Durum == SiparisDurumu.Acik, iptal))
        {
            throw new GecersizIslemIstisnasi($"{masa} dolu; masada açık bir sipariş var.");
        }
    }

    /// <summary>
    /// Başlamasına <see cref="RezervasyonKurallari.MasaKorumaSuresi"/>'nden az kalan ya da süren, müşterisi
    /// henüz gelmemiş rezervasyonlar (en erken başlayan önce).
    /// </summary>
    /// <param name="masaId">Yalnızca bu masanınkiler; <c>null</c> ise tüm masalarınki.</param>
    public async Task<IReadOnlyList<Rezervasyon>> KorunanRezervasyonlarAsync(int? masaId = null, CancellationToken iptal = default)
    {
        var simdi = saat.GetUtcNow().UtcDateTime;
        var sinir = simdi + RezervasyonKurallari.MasaKorumaSuresi;
        var liste = await rezervasyonlar.ListeleAsync(
            r => r.Durum == RezervasyonDurumu.Onaylandi
                && r.Baslangic < sinir
                && r.Bitis > simdi
                && (masaId == null || r.MasaId == masaId),
            iptal);
        return liste.OrderBy(r => r.Baslangic).ToList();
    }

    /// <exception cref="GecersizIslemIstisnasi">Masanın yaklaşan bir rezervasyonu varsa.</exception>
    public async Task RezervasyonsuzAcilabilirOlmaliAsync(Masa masa, CancellationToken iptal = default)
    {
        var korunan = (await KorunanRezervasyonlarAsync(masa.Id, iptal)).FirstOrDefault();
        if (korunan is not null)
        {
            throw new GecersizIslemIstisnasi(
                $"{masa} saat {YerelSaat.Cevir(korunan.Baslangic):HH:mm} için {korunan.Musteri.AdSoyad} adına ayrılmış; " +
                "rezervasyonsuz müşteriye açılamaz. Rezervasyonlu müşteri geldiyse masayı rezervasyonu seçerek açın.");
        }
    }
}
