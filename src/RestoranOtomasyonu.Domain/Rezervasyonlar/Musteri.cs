using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Rezervasyonlar;

/// <summary>Rezervasyon yaptıran müşteri. Telefon numarası müşteriyi benzersiz tanımlar.</summary>
public class Musteri : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 50;
    public const int NotlarEnUzun = 500;

    private Musteri()
    {
    }

    public Musteri(string ad, string soyad, string telefon, string? eposta = null, string? notlar = null)
    {
        BilgileriGuncelle(ad, soyad, telefon, eposta, notlar);
    }

    public string Ad { get; private set; } = null!;

    public string Soyad { get; private set; } = null!;

    /// <summary>"05321234567" biçiminde, zorunlu ve benzersiz.</summary>
    public string Telefon { get; private set; } = null!;

    public string? Eposta { get; private set; }

    /// <summary>Müşteriye dair kalıcı notlar (ör. "fıstık alerjisi var", "cam kenarı sever").</summary>
    public string? Notlar { get; private set; }

    public string AdSoyad => $"{Ad} {Soyad}";

    public void BilgileriGuncelle(string ad, string soyad, string telefon, string? eposta, string? notlar)
    {
        Ad = Kontrol.Metin(ad, "Ad", AdEnUzun);
        Soyad = Kontrol.Metin(soyad, "Soyad", AdEnUzun);
        Telefon = Kontrol.Telefon(telefon, "Telefon", zorunlu: true)!;
        Eposta = Kontrol.Eposta(eposta, "E-posta");
        Notlar = Kontrol.IstegeBagliMetin(notlar, "Notlar", NotlarEnUzun);
    }

    public override string ToString()
    {
        return $"{AdSoyad} ({Telefon})";
    }
}
