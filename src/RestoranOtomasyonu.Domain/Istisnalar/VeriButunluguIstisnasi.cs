namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Veritabanında tanımlı bir bütünlük kuralı (benzersizlik, kontrol kısıtı, rezervasyon çakışması vb.)
/// ihlal edildiğinde fırlatılır. Bu kurallar iş katmanında da denetlenir; veritabanı, aynı anda yapılan
/// iki işlem gibi durumlarda son savunma hattıdır.
/// </summary>
public class VeriButunluguIstisnasi : IsKuraliIstisnasi
{
    public VeriButunluguIstisnasi(string mesaj, string? kisitAdi, Exception icHata)
        : base(mesaj, icHata)
    {
        KisitAdi = kisitAdi;
    }

    /// <summary>İhlal edilen veritabanı kısıtının adı (biliniyorsa).</summary>
    public string? KisitAdi { get; }
}
