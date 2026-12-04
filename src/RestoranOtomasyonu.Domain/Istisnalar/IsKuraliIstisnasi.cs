namespace RestoranOtomasyonu.Domain.Istisnalar;

/// <summary>
/// Uygulamadaki tüm iş kuralı ihlallerinin ortak temel sınıfı.
/// Arayüz katmanı bu türü yakalayarak kullanıcıya <see cref="Exception.Message"/> içindeki
/// anlaşılır mesajı gösterir; beklenmeyen diğer hatalar ise ayrıca ele alınır.
/// </summary>
/// <remarks>
/// Sınıf soyuttur: doğrudan fırlatılamaz, her ihlal kendi anlamlı alt sınıfıyla bildirilir.
/// </remarks>
public abstract class IsKuraliIstisnasi : Exception
{
    protected IsKuraliIstisnasi(string mesaj)
        : base(mesaj)
    {
    }

    protected IsKuraliIstisnasi(string mesaj, Exception icHata)
        : base(mesaj, icHata)
    {
    }
}
