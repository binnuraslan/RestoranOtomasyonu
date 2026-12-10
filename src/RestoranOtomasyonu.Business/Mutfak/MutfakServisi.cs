using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Mutfak;

/// <summary>Mutfak ekranındaki bir kalem.</summary>
/// <param name="GecenSure">Mutfağa gönderilmesinden bu yana (hazırsa hazır olana kadar) geçen süre.</param>
/// <param name="GecikmisMi">Ürünün ortalama hazırlama süresi aşıldı mı?</param>
public sealed record MutfakKalemi(
    int KalemId,
    int SiparisId,
    string MasaAdi,
    string GarsonAdi,
    string UrunAdi,
    int Adet,
    string? Not,
    KalemDurumu Durum,
    string DurumAdi,
    DateTime GonderilmeZamani,
    DateTime? HazirOlmaZamani,
    int HazirlamaSuresiDakika,
    TimeSpan GecenSure,
    bool GecikmisMi)
{
    internal static MutfakKalemi Olustur(Siparis siparis, SiparisKalemi kalem, DateTime simdi)
    {
        return new MutfakKalemi(
            kalem.Id,
            siparis.Id,
            siparis.Masa.ToString(),
            siparis.Garson.AdSoyad,
            kalem.Urun.Ad,
            kalem.Adet,
            kalem.Not,
            kalem.Durum,
            kalem.Durum.GorunenAd(),
            kalem.GonderilmeZamani!.Value,
            kalem.HazirOlmaZamani,
            kalem.Urun.HazirlamaSuresiDakika,
            kalem.MutfaktaGecenSure(simdi) ?? TimeSpan.Zero,
            kalem.GecikmisMi(simdi));
    }
}

/// <summary>
/// Aşçının mutfak ekranı (sıradaki ve hazırlanan kalemler) ve garsonun "servis bekleyenler" listesi.
/// </summary>
/// <remarks>
/// Hesabı ödenmiş bir siparişin kalemleri de hâlâ mutfakta olabilir; bu yüzden listeler siparişin
/// durumuna değil yalnızca kalemin durumuna bakar.
/// </remarks>
public sealed class MutfakServisi(IDepo<Siparis> siparisler, IslemBaglami baglam)
{
    /// <summary>Mutfak sırasındaki ve hazırlanan kalemler; en önce gönderilen önce.</summary>
    public async Task<IReadOnlyList<MutfakKalemi>> MutfaktakileriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MutfakIslemleri, iptal);
        var liste = await siparisler.ListeleAsync(
            s => s.Kalemler.Any(k => k.Durum == KalemDurumu.MutfakSirasinda || k.Durum == KalemDurumu.Hazirlaniyor),
            iptal);
        return Kalemler(liste, k => k.MutfaktaMi).OrderBy(m => m.GonderilmeZamani).ThenBy(m => m.KalemId).ToList();
    }

    /// <summary>Hazırlanmış, garsonun servis etmesini bekleyen kalemler; en önce hazır olan önce.</summary>
    public async Task<IReadOnlyList<MutfakKalemi>> ServisBekleyenleriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync([Yetki.SiparisYonetimi, Yetki.MutfakIslemleri], iptal);
        var liste = await siparisler.ListeleAsync(s => s.Kalemler.Any(k => k.Durum == KalemDurumu.Hazir), iptal);
        return Kalemler(liste, k => k.Durum == KalemDurumu.Hazir).OrderBy(m => m.HazirOlmaZamani).ThenBy(m => m.KalemId).ToList();
    }

    /// <summary>Aşçı kalemi hazırlamaya aldı.</summary>
    public async Task<MutfakKalemi> HazirlamayaBaslaAsync(int kalemId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MutfakIslemleri, iptal);
        var (siparis, kalem) = await KalemBulAsync(kalemId, iptal);
        kalem.HazirlamayaBasla(baglam.Simdi);
        await baglam.KaydetAsync(iptal);
        return MutfakKalemi.Olustur(siparis, kalem, baglam.Simdi);
    }

    /// <summary>Aşçı kalemi hazır olarak işaretledi; kalem garsonun "servis bekleyenler" listesine düşer.</summary>
    public async Task<MutfakKalemi> HazirOlarakIsaretleAsync(int kalemId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MutfakIslemleri, iptal);
        var (siparis, kalem) = await KalemBulAsync(kalemId, iptal);
        kalem.HazirOlarakIsaretle(baglam.Simdi);
        await baglam.KaydetAsync(iptal);
        return MutfakKalemi.Olustur(siparis, kalem, baglam.Simdi);
    }

    /// <summary>Yanlışlıkla ilerletilen kalemi bir önceki aşamaya döndürür (garson henüz servis etmediyse).</summary>
    /// <param name="beklenenDurum">Aşçının kalemi getirdiği durum; kalem bu arada değiştiyse işlem reddedilir.</param>
    /// <exception cref="GecersizIslemIstisnasi">Kalem artık geri alınamayacak bir durumdaysa.</exception>
    public async Task<MutfakKalemi> GeriAlAsync(int kalemId, KalemDurumu beklenenDurum, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.MutfakIslemleri, iptal);
        var (siparis, kalem) = await KalemBulAsync(kalemId, iptal);
        kalem.MutfakAdiminiGeriAl(beklenenDurum);
        await baglam.KaydetAsync(iptal);
        return MutfakKalemi.Olustur(siparis, kalem, baglam.Simdi);
    }

    private IEnumerable<MutfakKalemi> Kalemler(IEnumerable<Siparis> liste, Func<SiparisKalemi, bool> kosul)
    {
        var simdi = baglam.Simdi;
        return liste.SelectMany(s => s.Kalemler.Where(kosul).Select(k => MutfakKalemi.Olustur(s, k, simdi)));
    }

    private async Task<(Siparis Siparis, SiparisKalemi Kalem)> KalemBulAsync(int kalemId, CancellationToken iptal)
    {
        var siparis = (await siparisler.ListeleAsync(s => s.Kalemler.Any(k => k.Id == kalemId), iptal)).FirstOrDefault()
            ?? throw new KayitBulunamadiIstisnasi("Sipariş kalemi", kalemId);
        return (siparis, siparis.Kalemler.First(k => k.Id == kalemId));
    }
}
