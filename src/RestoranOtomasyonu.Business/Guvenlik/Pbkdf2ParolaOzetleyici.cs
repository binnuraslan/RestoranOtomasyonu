using System.Security.Cryptography;
using System.Text;

namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>
/// PBKDF2 (HMAC-SHA512, 210.000 tekrar) ile parola özetleyici. Tekrar sayısı OWASP'ın önerdiği
/// değerdir: tek bir girişte fark edilmeyecek kadar kısa, ama çalınan özetlerin tek tek denenerek
/// kırılmasını çok yavaşlatacak kadar uzun sürer.
/// </summary>
/// <remarks>
/// Özet "pbkdf2-sha512$tekrar$tuz$özet" biçiminde saklanır (tuz ve özet Base64). Algoritma ve tekrar
/// sayısı özetin içinde durduğu için ileride değiştirilse bile eski parolalar doğrulanmaya devam eder.
/// </remarks>
public sealed class Pbkdf2ParolaOzetleyici : IParolaOzetleyici
{
    private const string Onek = "pbkdf2-sha512";
    private const int TuzUzunlugu = 16;
    private const int OzetUzunlugu = 32;
    private const int VarsayilanTekrar = 210_000;

    private static readonly HashAlgorithmName Algoritma = HashAlgorithmName.SHA512;

    public string Ozetle(string parola)
    {
        ArgumentNullException.ThrowIfNull(parola);

        var tuz = RandomNumberGenerator.GetBytes(TuzUzunlugu);
        var ozet = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(parola), tuz, VarsayilanTekrar, Algoritma, OzetUzunlugu);
        return $"{Onek}${VarsayilanTekrar}${Convert.ToBase64String(tuz)}${Convert.ToBase64String(ozet)}";
    }

    public bool Dogrula(string parola, string ozet)
    {
        ArgumentNullException.ThrowIfNull(parola);

        var parcalar = ozet.Split('$');
        if (parcalar.Length != 4 || parcalar[0] != Onek || !int.TryParse(parcalar[1], out var tekrar) || tekrar <= 0)
        {
            return false;
        }

        try
        {
            var tuz = Convert.FromBase64String(parcalar[2]);
            var beklenen = Convert.FromBase64String(parcalar[3]);
            var hesaplanan = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(parola), tuz, tekrar, Algoritma, beklenen.Length);

            // Sabit sürede karşılaştırma: kaç baytın eşleştiği süreden tahmin edilemez.
            return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
