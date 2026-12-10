using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Business.Siparisler;

/// <summary>Bir siparişin (masa hesabının) ekranda gösterilen tüm bilgileri.</summary>
public sealed record SiparisDetayi(
    int Id,
    int MasaId,
    string MasaAdi,
    string BolgeAdi,
    int KisiSayisi,
    int GarsonId,
    string GarsonAdi,
    SiparisDurumu Durum,
    DateTime AcilisZamani,
    DateTime? KapanisZamani,
    DateTime? HesapIstendiZamani,
    string? Not,
    IReadOnlyList<SiparisKalemiModeli> Kalemler,
    IReadOnlyList<OdemeModeli> Odemeler,
    Para AraToplam,
    string? IndirimAciklamasi,
    string? IndirimNedeni,
    Para IndirimTutari,
    Para ToplamTutar,
    Para OdenenTutar,
    Para KalanTutar,
    bool GonderilmemisKalemVarMi)
{
    public bool AcikMi => Durum == SiparisDurumu.Acik;

    public bool HesapIstendiMi => HesapIstendiZamani is not null;

    /// <summary>Mutfakta hazırlanmış, servis edilmeyi bekleyen kalem sayısı.</summary>
    public int ServisBekleyenSayisi => Kalemler.Count(k => k.Durum == KalemDurumu.Hazir);

    internal static SiparisDetayi Olustur(Siparis siparis, DateTime simdi)
    {
        return new SiparisDetayi(
            siparis.Id,
            siparis.MasaId,
            siparis.Masa.ToString(),
            siparis.Masa.Bolge.Ad,
            siparis.KisiSayisi,
            siparis.GarsonId,
            siparis.Garson.AdSoyad,
            siparis.Durum,
            siparis.AcilisZamani,
            siparis.KapanisZamani,
            siparis.HesapIstendiZamani,
            siparis.Not,
            siparis.Kalemler.OrderBy(k => k.EklenmeZamani).ThenBy(k => k.Id).Select(k => SiparisKalemiModeli.Olustur(k, simdi)).ToList(),
            siparis.Odemeler.OrderBy(o => o.Zaman).Select(OdemeModeli.Olustur).ToList(),
            siparis.AraToplam,
            siparis.Indirim?.Aciklama,
            siparis.IndirimNedeni,
            siparis.IndirimTutari,
            siparis.ToplamTutar,
            siparis.OdenenTutar,
            siparis.KalanTutar,
            siparis.GonderilmemisKalemVarMi);
    }
}

public sealed record SiparisKalemiModeli(
    int Id,
    int UrunId,
    string UrunAdi,
    int Adet,
    Para BirimFiyat,
    Para Tutar,
    string? Not,
    KalemDurumu Durum,
    string DurumAdi,
    DateTime EklenmeZamani,
    DateTime? GonderilmeZamani,
    string? IptalNedeni,
    bool GecikmisMi)
{
    internal static SiparisKalemiModeli Olustur(SiparisKalemi kalem, DateTime simdi)
    {
        return new SiparisKalemiModeli(
            kalem.Id,
            kalem.UrunId,
            kalem.Urun.Ad,
            kalem.Adet,
            kalem.BirimFiyat,
            kalem.Tutar,
            kalem.Not,
            kalem.Durum,
            kalem.Durum.GorunenAd(),
            kalem.EklenmeZamani,
            kalem.GonderilmeZamani,
            kalem.IptalNedeni,
            kalem.GecikmisMi(simdi));
    }
}

public sealed record OdemeModeli(int Id, OdemeYontemi Yontem, Para Tutar, DateTime Zaman, string AlanPersonel, string FisAciklamasi)
{
    internal static OdemeModeli Olustur(Odeme odeme)
    {
        return new OdemeModeli(odeme.Id, odeme.Yontem, odeme.Tutar, odeme.Zaman, odeme.AlanPersonel.AdSoyad, odeme.FisAciklamasi());
    }
}

/// <summary>Seçim listelerinde (ör. masa devri) gösterilen personel.</summary>
public sealed record PersonelSecenegi(int Id, string AdSoyad);
