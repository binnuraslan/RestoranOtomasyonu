using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.Desktop.ViewModels.Kartlar;

/// <summary>Fişteki bir satır.</summary>
public sealed record FisSatiri(string Metin, string Tutar, string? Ayrinti = null)
{
    public bool AyrintiVar => Ayrinti is not null;
}

public sealed record FisSonucu;

/// <summary>Hesabın fiş biçiminde önizlemesi: ürünler, indirim, toplam ve alınan ödemeler.</summary>
public sealed class FisKartiViewModel(SiparisDetayi hesap) : KartViewModel<FisSonucu>
{
    public string RestoranAdi => Marka.RestoranAdi;

    public string MasaMetni { get; } = $"{hesap.MasaAdi} · {hesap.BolgeAdi}";

    public string BilgiMetni { get; } =
        $"Adisyon no {hesap.Id} · {hesap.GarsonAdi} · {hesap.KisiSayisi} kişi";

    public string ZamanMetni { get; } =
        YerelSaat.Cevir(hesap.KapanisZamani ?? hesap.AcilisZamani).ToString("dd.MM.yyyy HH:mm") +
        (hesap.AcikMi ? " (açılış)" : string.Empty);

    /// <summary>Aynı üründen birkaç satır varsa (ör. farklı notla) fişte tek satırda toplanır; notlar yazılmaz.</summary>
    public IReadOnlyList<FisSatiri> Urunler { get; } = hesap.Kalemler
        .Where(k => k.Durum != KalemDurumu.IptalEdildi)
        .GroupBy(k => (k.UrunId, k.UrunAdi, k.BirimFiyat))
        .Select(g =>
        {
            var adet = g.Sum(k => k.Adet);
            return new FisSatiri(
                $"{adet} × {g.Key.UrunAdi}",
                Para.Topla(g.Select(k => k.Tutar)).ToString(),
                adet > 1 ? $"birim fiyat {g.Key.BirimFiyat}" : null);
        })
        .ToList();

    public string AraToplam { get; } = hesap.AraToplam.ToString();

    public bool IndirimVar { get; } = hesap.IndirimAciklamasi is not null;

    public string IndirimMetni { get; } = hesap.IndirimAciklamasi ?? string.Empty;

    public string IndirimTutari { get; } = $"−{hesap.IndirimTutari}";

    public string Toplam { get; } = hesap.ToplamTutar.ToString();

    public IReadOnlyList<string> Odemeler { get; } = hesap.Odemeler.Select(o => o.FisAciklamasi).ToList();

    public bool OdemeVar => Odemeler.Count > 0;

    public bool KalanVar { get; } = hesap.AcikMi && !hesap.OdenenTutar.SifirMi;

    public string Kalan { get; } = hesap.KalanTutar.ToString();
}
