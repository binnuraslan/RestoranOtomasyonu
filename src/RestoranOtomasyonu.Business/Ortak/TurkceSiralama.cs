using System.Globalization;

namespace RestoranOtomasyonu.Business.Ortak;

/// <summary>
/// Listelerin, bilgisayarın dil ayarından bağımsız olarak Türk alfabesine göre (Ç, Ğ, İ, Ö, Ş, Ü doğru yerde)
/// sıralanması için karşılaştırıcı.
/// </summary>
public static class TurkceSiralama
{
    public static readonly StringComparer Karsilastirici = StringComparer.Create(CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: false);
}
