using RestoranOtomasyonu.Domain.Rezervasyonlar;

namespace RestoranOtomasyonu.Business.Rezervasyonlar;

public sealed record RezervasyonModeli(
    int Id,
    int MusteriId,
    string MusteriAdi,
    string Telefon,
    int MasaId,
    string MasaAdi,
    string BolgeAdi,
    DateTime Baslangic,
    DateTime Bitis,
    int KisiSayisi,
    RezervasyonDurumu Durum,
    string DurumAdi,
    string? Not,
    string? IptalNedeni)
{
    internal static RezervasyonModeli Olustur(Rezervasyon rezervasyon)
    {
        return new RezervasyonModeli(
            rezervasyon.Id,
            rezervasyon.MusteriId,
            rezervasyon.Musteri.AdSoyad,
            rezervasyon.Musteri.Telefon,
            rezervasyon.MasaId,
            rezervasyon.Masa.ToString(),
            rezervasyon.Masa.Bolge.Ad,
            rezervasyon.Baslangic,
            rezervasyon.Bitis,
            rezervasyon.KisiSayisi,
            rezervasyon.Durum,
            rezervasyon.Durum.GorunenAd(),
            rezervasyon.Not,
            rezervasyon.IptalNedeni);
    }
}

/// <param name="RezervasyonSayisi">Müşterinin tüm rezervasyonları (iptal edilenler dahil).</param>
/// <param name="GelmemeSayisi">Müşterinin gelmediği rezervasyon sayısı; sık gelmeyen müşteriyi fark etmek için.</param>
public sealed record MusteriModeli(
    int Id,
    string Ad,
    string Soyad,
    string AdSoyad,
    string Telefon,
    string? Eposta,
    string? Notlar,
    int RezervasyonSayisi,
    int GelmemeSayisi)
{
    internal static MusteriModeli Olustur(Musteri musteri, IReadOnlyCollection<Rezervasyon> rezervasyonlari)
    {
        return new MusteriModeli(
            musteri.Id,
            musteri.Ad,
            musteri.Soyad,
            musteri.AdSoyad,
            musteri.Telefon,
            musteri.Eposta,
            musteri.Notlar,
            rezervasyonlari.Count,
            rezervasyonlari.Count(r => r.Durum == RezervasyonDurumu.Gelmedi));
    }
}

/// <summary>Müşteri ekleme ve güncelleme formunun bilgileri.</summary>
public sealed record MusteriBilgisi(string Ad, string Soyad, string Telefon, string? Eposta = null, string? Notlar = null);

/// <summary>Rezervasyon oluşturma ve güncelleme formunun bilgileri. Zamanlar UTC'dir.</summary>
public sealed record RezervasyonBilgisi(int MasaId, DateTime Baslangic, DateTime Bitis, int KisiSayisi, string? Not = null);

/// <summary>Seçilen saat ve kişi sayısı için boş olan bir masa.</summary>
public sealed record UygunMasa(int MasaId, string MasaAdi, int Kapasite, string BolgeAdi);
