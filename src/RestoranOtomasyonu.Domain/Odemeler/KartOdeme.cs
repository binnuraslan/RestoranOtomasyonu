using System.Text.RegularExpressions;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.Domain.Odemeler;

/// <summary>
/// POS cihazıyla alınan kart ödemesi. Kart bilgisi hiçbir şekilde tutulmaz;
/// yalnızca isteğe bağlı olarak POS fişindeki onay kodu kaydedilir.
/// </summary>
public sealed partial class KartOdeme : Odeme
{
    public const int OnayKoduEnUzun = 20;

    private KartOdeme()
    {
    }

    public KartOdeme(Para tutar, Personel alan, DateTime zaman, string? onayKodu = null)
        : base(tutar, alan, zaman)
    {
        var temiz = Kontrol.IstegeBagliMetin(onayKodu, "Onay kodu", OnayKoduEnUzun)?.ToUpperInvariant();
        if (temiz is not null && !OnayKoduKalibi().IsMatch(temiz))
        {
            throw new GecersizDegerIstisnasi("Onay kodu", "Onay kodu yalnızca harf ve rakamdan oluşmalıdır.");
        }

        OnayKodu = temiz;
    }

    /// <summary>POS fişindeki onay (provizyon) kodu.</summary>
    public string? OnayKodu { get; private set; }

    public override OdemeYontemi Yontem => OdemeYontemi.Kart;

    public override string FisAciklamasi()
    {
        return OnayKodu is null ? $"Kart: {Tutar}" : $"Kart: {Tutar} (onay {OnayKodu})";
    }

    [GeneratedRegex("^[A-Z0-9]+$")]
    private static partial Regex OnayKoduKalibi();
}
