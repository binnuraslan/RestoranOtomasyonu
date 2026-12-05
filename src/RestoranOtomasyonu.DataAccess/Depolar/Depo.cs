using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess.Depolar;

/// <summary>
/// <see cref="IDepo{T}"/> arayüzünün EF Core ile genel (generic) uygulaması. Tüm varlık türleri için
/// tek sınıf yeterlidir; bir tür için ilişkili kayıtların da yüklenmesi gerekirse bu sınıftan türeyen
/// özel bir depo, sanal (virtual) metotları ezerek (override) davranışı genişletir.
/// </summary>
public class Depo<T>(RestoranDbContext baglam, TimeProvider saat) : IDepo<T>
    where T : Varlik
{
    private static readonly bool YumusakSilinebilirMi = typeof(IYumusakSilinebilir).IsAssignableFrom(typeof(T));

    protected RestoranDbContext Baglam { get; } = baglam;

    protected DbSet<T> Kume => Baglam.Set<T>();

    /// <summary>
    /// Listeleme ve aramaların başlangıç sorgusu: yumuşak silinebilen türlerde silinmiş kayıtlar elenir.
    /// </summary>
    /// <remarks>
    /// Bu filtre bilinçli olarak EF Core'un genel sorgu filtresiyle (global query filter) değil burada uygulanır.
    /// Genel filtre, silinmiş bir ürünü içeren eski siparişleri ilişkili sorgularda gizleyip raporları bozardı.
    /// </remarks>
    protected virtual IQueryable<T> Sorgu =>
        YumusakSilinebilirMi
            ? Kume.Where(v => !EF.Property<bool>(v, nameof(IYumusakSilinebilir.SilindiMi)))
            : Kume;

    public virtual Task<T?> GetirAsync(int id, CancellationToken iptal = default)
    {
        return Sorgu.FirstOrDefaultAsync(v => v.Id == id, iptal);
    }

    public virtual async Task<IReadOnlyList<T>> ListeleAsync(CancellationToken iptal = default)
    {
        return await Sorgu.ToListAsync(iptal);
    }

    public virtual async Task<IReadOnlyList<T>> ListeleAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default)
    {
        return await Sorgu.Where(kosul).ToListAsync(iptal);
    }

    public virtual Task<bool> VarMiAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default)
    {
        return Sorgu.AnyAsync(kosul, iptal);
    }

    public void Ekle(T varlik)
    {
        Kume.Add(varlik);
    }

    public void Sil(T varlik)
    {
        if (varlik is IYumusakSilinebilir silinebilir)
        {
            silinebilir.Sil(saat.GetUtcNow().UtcDateTime);
        }
        else
        {
            Kume.Remove(varlik);
        }
    }
}
