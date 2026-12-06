using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.Tests.Sahteler;

/// <summary>Kaydetme çağrılarını sayan ve bağlı sahte depoların bekleyen kayıtlarını kalıcı yapan sahte Unit of Work.</summary>
internal sealed class SahteUnitOfWork(params Action[] kaydedilecekler) : IUnitOfWork
{
    public int KaydetmeSayisi { get; private set; }

    public Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        foreach (var kaydet in kaydedilecekler)
        {
            kaydet();
        }

        KaydetmeSayisi++;
        return Task.FromResult(1);
    }
}
