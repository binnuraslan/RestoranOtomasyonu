using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Business.Salon;

/// <summary>Salon planı (masaların anlık durumu) ile bölge ve masa tanımları.</summary>
public sealed class SalonServisi(
    IDepo<Bolge> bolgeler,
    IDepo<Masa> masalar,
    IDepo<Siparis> siparisler,
    IDepo<Rezervasyon> rezervasyonlar,
    MasaUygunlugu masaUygunlugu,
    GelmeyenRezervasyonTakibi gelmeyenler,
    IslemBaglami baglam)
{
    /// <summary>
    /// Salon planı: tüm masalar, bölge sırasına ve masa numarasına göre; doluysa açık siparişin özeti,
    /// varsa yaklaşan rezervasyonu ile.
    /// </summary>
    public async Task<IReadOnlyList<MasaDurumu>> MasaDurumlariAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync([Yetki.SiparisYonetimi, Yetki.OdemeAlma, Yetki.RezervasyonYonetimi], iptal);
        await gelmeyenler.IsaretleAsync(iptal);

        var tumMasalar = await masalar.ListeleAsync(iptal);
        var acikSiparisler = (await siparisler.ListeleAsync(s => s.Durum == SiparisDurumu.Acik, iptal)).ToDictionary(s => s.MasaId);
        var korunanlar = (await masaUygunlugu.KorunanRezervasyonlarAsync(iptal: iptal))
            .GroupBy(r => r.MasaId)
            .ToDictionary(g => g.Key, g => g.First());

        return tumMasalar
            .OrderBy(m => m.Bolge.SiraNo).ThenBy(m => m.No)
            .Select(m =>
            {
                var siparis = acikSiparisler.GetValueOrDefault(m.Id);
                var rezervasyon = korunanlar.GetValueOrDefault(m.Id);
                var doluluk = siparis is not null ? MasaDoluluk.Dolu
                    : rezervasyon is not null ? MasaDoluluk.Ayrilmis
                    : MasaDoluluk.Bos;
                return new MasaDurumu(
                    m.Id,
                    m.No,
                    m.ToString(),
                    m.Kapasite,
                    m.BolgeId,
                    m.Bolge.Ad,
                    doluluk,
                    siparis is null ? null : AcikMasaBilgisi.Olustur(siparis),
                    rezervasyon is null ? null : RezervasyonModeli.Olustur(rezervasyon));
            })
            .ToList();
    }

    /// <summary>Bölgeler ve masaları (salon düzeni ekranı için).</summary>
    public async Task<IReadOnlyList<BolgeModeli>> BolgeleriListeleAsync(CancellationToken iptal = default)
    {
        await baglam.PersonelAsync([Yetki.SalonYonetimi, Yetki.SiparisYonetimi, Yetki.RezervasyonYonetimi], iptal);
        var masaGruplari = (await masalar.ListeleAsync(iptal)).ToLookup(m => m.BolgeId);
        return (await bolgeler.ListeleAsync(iptal))
            .OrderBy(b => b.SiraNo).ThenBy(b => b.Ad)
            .Select(b => new BolgeModeli(b.Id, b.Ad, b.SiraNo, masaGruplari[b.Id].OrderBy(m => m.No).Select(MasaModeli.Olustur).ToList()))
            .ToList();
    }

    public async Task<BolgeModeli> BolgeEkleAsync(string ad, int siraNo, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var bolge = new Bolge(ad, siraNo);
        bolgeler.Ekle(bolge);
        await baglam.KaydetAsync(iptal);
        return new BolgeModeli(bolge.Id, bolge.Ad, bolge.SiraNo, []);
    }

    public async Task BolgeGuncelleAsync(int id, string ad, int siraNo, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var bolge = await BolgeBulAsync(id, iptal);
        bolge.BilgileriGuncelle(ad, siraNo);
        await baglam.KaydetAsync(iptal);
    }

    /// <exception cref="GecersizIslemIstisnasi">Bölgede masa varsa.</exception>
    public async Task BolgeSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var bolge = await BolgeBulAsync(id, iptal);
        if (await masalar.VarMiAsync(m => m.BolgeId == id, iptal))
        {
            throw new GecersizIslemIstisnasi($"{bolge.Ad} bölgesinde masalar var; önce masaları başka bölgeye taşıyın ya da silin.");
        }

        bolgeler.Sil(bolge);
        await baglam.KaydetAsync(iptal);
    }

    public async Task<MasaModeli> MasaEkleAsync(int no, int kapasite, int bolgeId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var bolge = await BolgeBulAsync(bolgeId, iptal);
        await NumaraBosOlmaliAsync(no, haricId: null, iptal);

        var masa = new Masa(no, kapasite, bolge);
        masalar.Ekle(masa);
        await baglam.KaydetAsync(iptal);
        return MasaModeli.Olustur(masa);
    }

    /// <exception cref="GecersizIslemIstisnasi">Yeni kapasite, masanın gelecekteki bir rezervasyonunun kişi sayısından azsa.</exception>
    public async Task<MasaModeli> MasaGuncelleAsync(int id, int no, int kapasite, int bolgeId, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var masa = await MasaBulAsync(id, iptal);
        var bolge = await BolgeBulAsync(bolgeId, iptal);
        await NumaraBosOlmaliAsync(no, haricId: id, iptal);

        var simdi = baglam.Simdi;
        var sigmayan = (await rezervasyonlar.ListeleAsync(
                r => r.MasaId == id && r.Durum == RezervasyonDurumu.Onaylandi && r.Bitis > simdi && r.KisiSayisi > kapasite,
                iptal))
            .FirstOrDefault();
        if (sigmayan is not null)
        {
            throw new GecersizIslemIstisnasi($"{masa} için {sigmayan.KisiSayisi} kişilik rezervasyon var ({sigmayan}); kapasite bundan az olamaz.");
        }

        masa.BilgileriGuncelle(no, kapasite, bolge);
        await baglam.KaydetAsync(iptal);
        return MasaModeli.Olustur(masa);
    }

    /// <summary>Masayı kullanımdan kaldırır; geçmiş siparişleri raporlarda görünmeye devam eder.</summary>
    /// <exception cref="GecersizIslemIstisnasi">Masada açık sipariş ya da gelecekte onaylı rezervasyon varsa.</exception>
    public async Task MasaSilAsync(int id, CancellationToken iptal = default)
    {
        await baglam.PersonelAsync(Yetki.SalonYonetimi, iptal);
        var masa = await MasaBulAsync(id, iptal);
        await masaUygunlugu.BosOlmaliAsync(masa, iptal);

        var simdi = baglam.Simdi;
        if (await rezervasyonlar.VarMiAsync(r => r.MasaId == id && r.Durum == RezervasyonDurumu.Onaylandi && r.Bitis > simdi, iptal))
        {
            throw new GecersizIslemIstisnasi($"{masa} için bekleyen rezervasyonlar var; önce rezervasyonları başka masaya taşıyın ya da iptal edin.");
        }

        masalar.Sil(masa);
        await baglam.KaydetAsync(iptal);
    }

    private async Task<Bolge> BolgeBulAsync(int id, CancellationToken iptal)
    {
        return await bolgeler.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Bölge", id);
    }

    private async Task<Masa> MasaBulAsync(int id, CancellationToken iptal)
    {
        return await masalar.GetirAsync(id, iptal) ?? throw new KayitBulunamadiIstisnasi("Masa", id);
    }

    private async Task NumaraBosOlmaliAsync(int no, int? haricId, CancellationToken iptal)
    {
        if (await masalar.VarMiAsync(m => m.No == no && m.Id != haricId, iptal))
        {
            throw new GecersizDegerIstisnasi("Masa no", $"Masa {no} zaten var.");
        }
    }
}
