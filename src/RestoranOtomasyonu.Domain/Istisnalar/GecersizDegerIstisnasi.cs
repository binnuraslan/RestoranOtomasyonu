namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Bir alana kurallara uymayan bir değer verildiğinde fırlatılır
/// (boş ad, negatif fiyat, sıfır adet, çok uzun metin vb.).
/// </summary>
public class GecersizDegerIstisnasi : IsKuraliIstisnasi
{
    public GecersizDegerIstisnasi(string alanAdi, string mesaj)
        : base(mesaj)
    {
        AlanAdi = alanAdi;
    }

    /// <summary>Hatalı değerin ait olduğu alanın kullanıcıya gösterilen adı (ör. "Ürün adı").</summary>
    public string AlanAdi { get; }
}
