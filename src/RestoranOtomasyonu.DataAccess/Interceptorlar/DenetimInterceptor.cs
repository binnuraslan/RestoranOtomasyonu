using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.DataAccess.Interceptorlar;

/// <summary>
/// Her kayıt işleminden hemen önce araya girer (EF Core interceptor):
/// <list type="bullet">
/// <item>Yeni eklenen kayıtlara oluşturma zamanını, değişen kayıtlara güncelleme zamanını yazar.</item>
/// <item>Yumuşak silinebilen bir kayıt silinmek istendiğinde DELETE yerine onu "silindi" olarak işaretler.</item>
/// </list>
/// Böylece bu kurallar her depoda ayrı ayrı yazılmaz ve unutulamaz.
/// </summary>
/// <param name="saat">Testlerde sabit zaman verilebilmesi için sistem saati yerine kullanılan saat sağlayıcı.</param>
public sealed class DenetimInterceptor(TimeProvider saat) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData olay, InterceptionResult<int> sonuc)
    {
        Isle(olay.Context);
        return base.SavingChanges(olay, sonuc);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData olay,
        InterceptionResult<int> sonuc,
        CancellationToken iptal = default)
    {
        Isle(olay.Context);
        return base.SavingChangesAsync(olay, sonuc, iptal);
    }

    private void Isle(DbContext? baglam)
    {
        if (baglam is null)
        {
            return;
        }

        var simdi = saat.GetUtcNow().UtcDateTime;
        foreach (var kayit in baglam.ChangeTracker.Entries())
        {
            if (kayit is { State: EntityState.Deleted, Entity: IYumusakSilinebilir silinebilir })
            {
                kayit.State = EntityState.Modified;
                silinebilir.Sil(simdi);
            }

            if (kayit.Entity is not IDenetlenebilir denetlenen)
            {
                continue;
            }

            switch (kayit.State)
            {
                case EntityState.Added:
                    denetlenen.OlusturulduOlarakIsaretle(simdi);
                    break;
                case EntityState.Modified:
                    denetlenen.GuncellendiOlarakIsaretle(simdi);
                    break;
            }
        }
    }
}
