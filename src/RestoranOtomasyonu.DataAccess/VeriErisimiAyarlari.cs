using Microsoft.EntityFrameworkCore;

namespace RestoranOtomasyonu.DataAccess;

/// <summary>Bağlamın PostgreSQL ayarlarını uygulama ve tasarım zamanı için tek yerde tutar.</summary>
public static class VeriErisimiAyarlari
{
    public static DbContextOptionsBuilder Yapilandir(DbContextOptionsBuilder secenekler, string baglantiDizesi)
    {
        return secenekler
            .UseNpgsql(baglantiDizesi, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_gecmisi"))
            .UseSnakeCaseNamingConvention();
    }
}
