using System.Linq.Expressions;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.Domain.Veri;

/// <summary>
/// Bir varlık türü için genel veri erişim sözleşmesi (generic repository).
/// İş katmanı veritabanını değil yalnızca bu arayüzü tanır; uygulaması veri erişim katmanındadır.
/// Böylece iş kuralları testlerde gerçek veritabanı olmadan sınanabilir.
/// </summary>
/// <typeparam name="T">Depolanan varlık türü.</typeparam>
/// <remarks>
/// Yumuşak silinebilen türlerde (<see cref="IYumusakSilinebilir"/>) listeleme ve arama metotları
/// silinmiş kayıtları döndürmez. Silinmiş bir kayda başka bir kaydın üzerinden (ör. eski siparişin ürünü)
/// erişim ise her zaman mümkündür; geçmiş veriler bozulmaz.
/// </remarks>
public interface IDepo<T>
    where T : Varlik
{
    /// <summary>Kimliğe göre kaydı getirir; bulunamazsa ya da silinmişse <c>null</c>.</summary>
    Task<T?> GetirAsync(int id, CancellationToken iptal = default);

    /// <summary>Tüm kayıtları getirir.</summary>
    Task<IReadOnlyList<T>> ListeleAsync(CancellationToken iptal = default);

    /// <summary>Koşula uyan kayıtları getirir.</summary>
    Task<IReadOnlyList<T>> ListeleAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default);

    /// <summary>Koşula uyan en az bir kayıt olup olmadığını söyler.</summary>
    Task<bool> VarMiAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default);

    /// <summary>Yeni kaydı ekler; kalıcı olması için <see cref="IUnitOfWork.KaydetAsync"/> çağrılmalıdır.</summary>
    void Ekle(T varlik);

    /// <summary>
    /// Kaydı siler. Yumuşak silinebilen türler veritabanından kaldırılmaz, silindi olarak işaretlenir.
    /// Kalıcı olması için <see cref="IUnitOfWork.KaydetAsync"/> çağrılmalıdır.
    /// </summary>
    void Sil(T varlik);
}
