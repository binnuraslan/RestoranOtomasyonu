using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Stok;

/// <summary>Malzeme satın alınan firma.</summary>
public class Tedarikci : YumusakSilinebilirVarlik
{
    public const int AdEnUzun = 100;
    public const int YetkiliKisiEnUzun = 100;

    private Tedarikci()
    {
    }

    public Tedarikci(string ad, string? yetkiliKisi = null, string? telefon = null, string? eposta = null)
    {
        BilgileriGuncelle(ad, yetkiliKisi, telefon, eposta);
    }

    public string Ad { get; private set; } = null!;

    public string? YetkiliKisi { get; private set; }

    public string? Telefon { get; private set; }

    public string? Eposta { get; private set; }

    public void BilgileriGuncelle(string ad, string? yetkiliKisi, string? telefon, string? eposta)
    {
        Ad = Kontrol.Metin(ad, "Tedarikçi adı", AdEnUzun);
        YetkiliKisi = Kontrol.IstegeBagliMetin(yetkiliKisi, "Yetkili kişi", YetkiliKisiEnUzun);
        Telefon = Kontrol.Telefon(telefon, "Telefon", zorunlu: false);
        Eposta = Kontrol.Eposta(eposta, "E-posta");
    }

    public override string ToString()
    {
        return Ad;
    }
}
