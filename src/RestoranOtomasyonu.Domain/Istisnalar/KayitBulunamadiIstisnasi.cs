namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Kimliği verilen bir kayıt bulunamadığında (ya da silinmiş olduğunda) fırlatılır.
/// </summary>
public class KayitBulunamadiIstisnasi : IsKuraliIstisnasi
{
    public KayitBulunamadiIstisnasi(string kayitTuru, int id)
        : base($"{kayitTuru} bulunamadı (No: {id}). Kayıt silinmiş olabilir.")
    {
        KayitTuru = kayitTuru;
        Id = id;
    }

    /// <summary>Aranan kaydın türü (ör. "Ürün", "Masa").</summary>
    public string KayitTuru { get; }

    /// <summary>Aranan kaydın kimliği.</summary>
    public int Id { get; }
}
