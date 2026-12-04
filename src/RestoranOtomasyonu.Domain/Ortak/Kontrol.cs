using System.Net.Mail;
using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Domain.Ortak;

/// <summary>
/// Varlıkların kurucu ve metotlarında tekrar eden girdi doğrulamalarını tek yerde toplar.
/// Her metot geçerli (gerekirse düzenlenmiş) değeri döndürür, geçersiz değerde
/// <see cref="GecersizDegerIstisnasi"/> fırlatır. Böylece varlıklar hiçbir zaman geçersiz durumda oluşamaz.
/// </summary>
/// <remarks>
/// <c>alanAdi</c> parametreleri kullanıcıya gösterilecek Türkçe alan adlarıdır (ör. "Ürün adı").
/// </remarks>
internal static class Kontrol
{
    /// <summary>Zorunlu metni baştaki/sondaki boşluklardan arındırıp uzunluğunu denetler.</summary>
    public static string Metin(string? deger, string alanAdi, int enUzun)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} boş olamaz.");
        }

        var temiz = deger.Trim();
        if (temiz.Length > enUzun)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} en fazla {enUzun} karakter olabilir.");
        }

        return temiz;
    }

    /// <summary>İsteğe bağlı metni denetler; boş ya da yalnızca boşluksa <c>null</c> döndürür.</summary>
    public static string? IstegeBagliMetin(string? deger, string alanAdi, int enUzun)
    {
        return string.IsNullOrWhiteSpace(deger) ? null : Metin(deger, alanAdi, enUzun);
    }

    public static int Pozitif(int deger, string alanAdi)
    {
        if (deger <= 0)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} sıfırdan büyük olmalıdır.");
        }

        return deger;
    }

    public static decimal Pozitif(decimal deger, string alanAdi)
    {
        if (deger <= 0)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} sıfırdan büyük olmalıdır.");
        }

        return deger;
    }

    public static decimal NegatifOlmayan(decimal deger, string alanAdi)
    {
        if (deger < 0)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} negatif olamaz.");
        }

        return deger;
    }

    /// <summary>Ondalık basamak sayısını sınırlar (ör. stok miktarları en fazla 3 basamak: 0,125 kg).</summary>
    public static decimal EnFazlaOndalik(decimal deger, int basamak, string alanAdi)
    {
        if (decimal.Round(deger, basamak) != deger)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} en fazla {basamak} ondalık basamak içerebilir.");
        }

        return deger;
    }

    public static int Aralikta(int deger, int enKucuk, int enBuyuk, string alanAdi)
    {
        if (deger < enKucuk || deger > enBuyuk)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} {enKucuk} ile {enBuyuk} arasında olmalıdır.");
        }

        return deger;
    }

    /// <summary>
    /// Zamanın UTC olduğunu doğrular. Veritabanında tüm zamanlar <c>timestamptz</c> olarak
    /// UTC tutulur; yerel saate çeviri yalnızca arayüzde yapılır.
    /// </summary>
    public static DateTime Utc(DateTime zaman, string alanAdi)
    {
        if (zaman.Kind != DateTimeKind.Utc)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} UTC olarak verilmelidir.");
        }

        return zaman;
    }

    /// <summary>Tanımlı olmayan enum değerlerini (ör. <c>(Yetki)99</c>) reddeder.</summary>
    public static T TanimliDeger<T>(T deger, string alanAdi)
        where T : struct, Enum
    {
        if (!Enum.IsDefined(deger))
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} için geçersiz bir seçim yapıldı.");
        }

        return deger;
    }

    /// <summary>
    /// Türkiye telefon numarasını doğrular ve "05321234567" biçimine getirir.
    /// "0532 123 45 67", "(532) 123-4567" ve "+90 532 123 45 67" gibi yazımlar kabul edilir.
    /// </summary>
    public static string? Telefon(string? deger, string alanAdi, bool zorunlu)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            return zorunlu ? throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} boş olamaz.") : null;
        }

        var rakamlar = new string(deger.Where(char.IsAsciiDigit).ToArray());
        if (rakamlar.StartsWith("90", StringComparison.Ordinal) && rakamlar.Length == 12)
        {
            rakamlar = rakamlar[2..];
        }

        if (rakamlar.Length == 10)
        {
            rakamlar = "0" + rakamlar;
        }

        if (rakamlar.Length != 11 || rakamlar[0] != '0' || rakamlar[1] == '0')
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} geçerli bir telefon numarası değil (ör. 0532 123 45 67).");
        }

        return rakamlar;
    }

    /// <summary>İsteğe bağlı e-posta adresini doğrular ve küçük harfe çevirir.</summary>
    public static string? Eposta(string? deger, string alanAdi)
    {
        if (string.IsNullOrWhiteSpace(deger))
        {
            return null;
        }

        var temiz = Metin(deger, alanAdi, 254);
        if (!MailAddress.TryCreate(temiz, out var adres) || adres.Address != temiz)
        {
            throw new GecersizDegerIstisnasi(alanAdi, $"{alanAdi} geçerli bir e-posta adresi değil.");
        }

        return temiz.ToLowerInvariant();
    }
}
