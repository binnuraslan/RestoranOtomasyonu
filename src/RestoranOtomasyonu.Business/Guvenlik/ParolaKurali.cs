using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Business.Guvenlik;

/// <summary>Yeni parolaların uyması gereken asgari kurallar.</summary>
public static class ParolaKurali
{
    public const int EnKisaUzunluk = 8;
    public const int EnUzunUzunluk = 128;

    /// <exception cref="GecersizDegerIstisnasi">Parola kurallara uymuyorsa; mesaj eksik olanı söyler.</exception>
    public static void Denetle(string? parola)
    {
        if (string.IsNullOrEmpty(parola) || parola.Length < EnKisaUzunluk)
        {
            throw new GecersizDegerIstisnasi("Parola", $"Parola en az {EnKisaUzunluk} karakter olmalıdır.");
        }

        if (parola.Length > EnUzunUzunluk)
        {
            throw new GecersizDegerIstisnasi("Parola", $"Parola en fazla {EnUzunUzunluk} karakter olabilir.");
        }

        if (!parola.Any(char.IsLetter) || !parola.Any(char.IsDigit))
        {
            throw new GecersizDegerIstisnasi("Parola", "Parola en az bir harf ve bir rakam içermelidir.");
        }
    }
}
