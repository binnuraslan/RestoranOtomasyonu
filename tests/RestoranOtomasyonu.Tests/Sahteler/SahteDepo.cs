using System.Linq.Expressions;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Tests.Sahteler;

/// <summary>
/// İş katmanı testleri için bellekte çalışan depo. Gerçek depo gibi silinmiş kayıtları listelemez;
/// eklenen kayıtlar ancak <see cref="SahteUnitOfWork.KaydetAsync"/> çağrılınca "kaydedilmiş" sayılır
/// ve o anda kimlik alır.
/// </summary>
internal sealed class SahteDepo<T> : IDepo<T>
    where T : Varlik
{
    private readonly List<T> _bekleyenler = [];

    public List<T> Kayitlar { get; } = [];

    private IEnumerable<T> Gorunenler => Kayitlar.Where(k => k is not IYumusakSilinebilir { SilindiMi: true });

    /// <summary>Test için önceden kaydedilmiş veri ekler (kimlik verilerek).</summary>
    public TAlt Kayitli<TAlt>(TAlt varlik)
        where TAlt : T
    {
        Kayitlar.Add(SahteKimlik.Ata(varlik));
        return varlik;
    }

    public Task<T?> GetirAsync(int id, CancellationToken iptal = default)
    {
        return Task.FromResult(Gorunenler.FirstOrDefault(k => k.Id == id));
    }

    public Task<IReadOnlyList<T>> ListeleAsync(CancellationToken iptal = default)
    {
        return Task.FromResult<IReadOnlyList<T>>(Gorunenler.ToList());
    }

    public Task<IReadOnlyList<T>> ListeleAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default)
    {
        return Task.FromResult<IReadOnlyList<T>>(Gorunenler.Where(kosul.Compile()).ToList());
    }

    public Task<bool> VarMiAsync(Expression<Func<T, bool>> kosul, CancellationToken iptal = default)
    {
        return Task.FromResult(Gorunenler.Any(kosul.Compile()));
    }

    public void Ekle(T varlik)
    {
        _bekleyenler.Add(varlik);
    }

    public void Sil(T varlik)
    {
        if (varlik is IYumusakSilinebilir silinebilir)
        {
            silinebilir.Sil(DateTime.UtcNow);
        }
        else
        {
            Kayitlar.Remove(varlik);
        }
    }

    internal void BekleyenleriKaydet()
    {
        Kayitlar.AddRange(_bekleyenler);
        _bekleyenler.Clear();
        foreach (var kayit in Kayitlar)
        {
            SahteKimlik.Ata(kayit);
        }
    }
}
