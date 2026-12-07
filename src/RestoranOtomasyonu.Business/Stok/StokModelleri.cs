using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.Business.Stok;

public sealed record MalzemeModeli(
    int Id,
    string Ad,
    OlcuBirimi Birim,
    decimal MevcutMiktar,
    string MevcutMiktarMetni,
    decimal KritikSeviye,
    string KritikSeviyeMetni,
    bool KritikSeviyedeMi,
    int? TedarikciId,
    string? TedarikciAdi)
{
    internal static MalzemeModeli Olustur(Malzeme malzeme)
    {
        return new MalzemeModeli(
            malzeme.Id,
            malzeme.Ad,
            malzeme.Birim,
            malzeme.MevcutMiktar,
            malzeme.Birim.MiktarYaz(malzeme.MevcutMiktar),
            malzeme.KritikSeviye,
            malzeme.Birim.MiktarYaz(malzeme.KritikSeviye),
            malzeme.KritikSeviyedeMi,
            malzeme.TedarikciId,
            malzeme.Tedarikci?.Ad);
    }
}

public sealed record TedarikciModeli(int Id, string Ad, string? YetkiliKisi, string? Telefon, string? Eposta, int MalzemeSayisi);

public sealed record TedarikciBilgisi(string Ad, string? YetkiliKisi = null, string? Telefon = null, string? Eposta = null);

/// <param name="Miktar">Hareketin stoğa etkisi: giriş artı, tüketim ve fire eksi.</param>
/// <param name="SonrakiMiktar">Hareketten sonra stokta kalan miktar.</param>
public sealed record StokHareketiModeli(
    int Id,
    DateTime Zaman,
    StokHareketTuru Tur,
    string TurAdi,
    decimal Miktar,
    string MiktarMetni,
    decimal SonrakiMiktar,
    string? Aciklama)
{
    internal static StokHareketiModeli Olustur(StokHareketi hareket, OlcuBirimi birim)
    {
        return new StokHareketiModeli(
            hareket.Id,
            hareket.Zaman,
            hareket.Tur,
            TurAdiBul(hareket.Tur),
            hareket.Miktar,
            (hareket.Miktar > 0 ? "+" : string.Empty) + birim.MiktarYaz(hareket.Miktar),
            hareket.SonrakiMiktar,
            hareket.Aciklama);
    }

    private static string TurAdiBul(StokHareketTuru tur)
    {
        return tur switch
        {
            StokHareketTuru.Giris => "Giriş",
            StokHareketTuru.SiparisTuketimi => "Sipariş tüketimi",
            StokHareketTuru.Fire => "Fire",
            StokHareketTuru.SayimFarki => "Sayım farkı",
            _ => tur.ToString(),
        };
    }
}

/// <summary>Sayım formundaki bir satır: malzeme ve sayımda bulunan gerçek miktar.</summary>
public sealed record SayimSatiri(int MalzemeId, decimal SayilanMiktar);

/// <param name="FarkliSayisi">Sistemdeki miktardan farklı çıkan, düzeltme hareketi oluşturulan malzeme sayısı.</param>
public sealed record SayimSonucu(int SayilanSayisi, int FarkliSayisi, IReadOnlyList<MalzemeModeli> Malzemeler);
