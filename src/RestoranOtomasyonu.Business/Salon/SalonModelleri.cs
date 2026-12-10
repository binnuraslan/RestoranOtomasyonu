using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Business.Salon;

/// <summary>Salon planında masanın rengi.</summary>
public enum MasaDoluluk
{
    Bos,

    /// <summary>Masada açık sipariş var.</summary>
    Dolu,

    /// <summary>
    /// Masa boş ama rezervasyonun başlamasına <see cref="RezervasyonKurallari.MasaKorumaSuresi"/>'nden az kaldı;
    /// yalnızca rezervasyon sahibine açılabilir.
    /// </summary>
    Ayrilmis,
}

/// <summary>Salon planındaki bir masanın anlık durumu.</summary>
/// <param name="Siparis">Masa doluysa açık siparişin özeti.</param>
/// <param name="Rezervasyon">Masanın yaklaşan (koruma süresi içinde başlayacak) ya da süren rezervasyonu.</param>
public sealed record MasaDurumu(
    int MasaId,
    int No,
    string MasaAdi,
    int Kapasite,
    int BolgeId,
    string BolgeAdi,
    MasaDoluluk Doluluk,
    AcikMasaBilgisi? Siparis,
    RezervasyonModeli? Rezervasyon);

public sealed record AcikMasaBilgisi(
    int SiparisId,
    int KisiSayisi,
    string GarsonAdi,
    DateTime AcilisZamani,
    DateTime? HesapIstendiZamani,
    Para ToplamTutar,
    Para KalanTutar,
    bool GonderilmemisKalemVarMi,
    int MutfaktakiSayisi,
    int ServisBekleyenSayisi)
{
    public bool HesapIstendiMi => HesapIstendiZamani is not null;

    internal static AcikMasaBilgisi Olustur(Siparis siparis)
    {
        return new AcikMasaBilgisi(
            siparis.Id,
            siparis.KisiSayisi,
            siparis.Garson.AdSoyad,
            siparis.AcilisZamani,
            siparis.HesapIstendiZamani,
            siparis.ToplamTutar,
            siparis.KalanTutar,
            siparis.GonderilmemisKalemVarMi,
            siparis.Kalemler.Count(k => k.MutfaktaMi),
            siparis.Kalemler.Count(k => k.Durum == KalemDurumu.Hazir));
    }
}

public sealed record MasaModeli(int Id, int No, string MasaAdi, int Kapasite, int BolgeId, string BolgeAdi)
{
    internal static MasaModeli Olustur(Masa masa)
    {
        return new MasaModeli(masa.Id, masa.No, masa.ToString(), masa.Kapasite, masa.BolgeId, masa.Bolge.Ad);
    }
}

public sealed record BolgeModeli(int Id, string Ad, int SiraNo, IReadOnlyList<MasaModeli> Masalar);
