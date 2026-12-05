using RestoranOtomasyonu.Domain.Istisnalar;

namespace RestoranOtomasyonu.Domain.Veri;

/// <summary>
/// Bir iş adımında depolar üzerinde yapılan tüm değişiklikleri tek seferde, bölünmeden
/// (ya hepsi ya hiçbiri) veritabanına yazar (Unit of Work deseni).
/// </summary>
/// <example>
/// Mutfağa gönderme: kalemlerin durumu ve stok hareketleri aynı <see cref="KaydetAsync"/> çağrısıyla
/// kaydedilir; biri başarısız olursa hiçbiri kaydedilmez.
/// </example>
public interface IUnitOfWork
{
    /// <summary>Bekleyen değişiklikleri kaydeder ve etkilenen satır sayısını döndürür.</summary>
    /// <exception cref="EszamanliDegisiklikIstisnasi">Kayıt bu arada başka bir kullanıcı tarafından değiştirildiyse.</exception>
    /// <exception cref="VeriButunluguIstisnasi">Veritabanındaki bir kural (benzersizlik, çakışma vb.) ihlal edildiyse.</exception>
    Task<int> KaydetAsync(CancellationToken iptal = default);
}
