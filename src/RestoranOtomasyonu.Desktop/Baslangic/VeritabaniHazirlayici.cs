using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;
using RestoranOtomasyonu.Business.Kurulum;
using RestoranOtomasyonu.DataAccess;

namespace RestoranOtomasyonu.Desktop.Baslangic;

/// <summary>Başlangıç denetiminin sonucu: ya bir hata ya da ilk kurulumun gerekip gerekmediği.</summary>
public sealed record BaslangicSonucu(bool KurulumGerekli, BaslangicHatasi? Hata)
{
    public static BaslangicSonucu Hatali(BaslangicHatasi hata) => new(false, hata);
}

/// <param name="Baslik">Sorunun kısa adı.</param>
/// <param name="Aciklama">Kullanıcının ne yapması gerektiği.</param>
/// <param name="Komut">Sorunu çözmek için terminalde çalıştırılacak komut (varsa).</param>
/// <param name="TeknikAyrinti">Hata mesajının kendisi; destek ve hata ayıklama için.</param>
public sealed record BaslangicHatasi(string Baslik, string Aciklama, string? Komut, string TeknikAyrinti);

/// <summary>
/// Uygulama açılırken veritabanını kullanıma hazırlar: bağlantı dizesini denetler, bekleyen
/// migration'ları uygular ve ilk kurulumun gerekip gerekmediğini öğrenir. Karşılaşılan hataları
/// kullanıcının anlayacağı ve çözebileceği mesajlara çevirir.
/// </summary>
public sealed class VeritabaniHazirlayici(
    IConfiguration yapilandirma,
    IServiceScopeFactory kapsamlar,
    ILogger<VeritabaniHazirlayici> gunluk)
{
    private const string BaglantiDizesiKomutu =
        "dotnet user-secrets set \"ConnectionStrings:Restoran\" " +
        "\"Host=localhost;Port=5433;Database=restoran;Username=restoran;Password=<.env'deki POSTGRES_PASSWORD>\" " +
        "--project src/RestoranOtomasyonu.Desktop";

    public async Task<BaslangicSonucu> HazirlaAsync(CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(yapilandirma.GetConnectionString(UygulamaSunucusu.BaglantiDizesiAdi)))
        {
            return BaslangicSonucu.Hatali(new BaslangicHatasi(
                "Veritabanı bağlantı bilgisi bulunamadı",
                "Bağlantı dizesi güvenlik nedeniyle repoda tutulmaz. Proje klasöründe aşağıdaki komutu, " +
                ".env dosyanızdaki kullanıcı adı ve parolayla çalıştırıp tekrar deneyin.",
                BaglantiDizesiKomutu,
                "ConnectionStrings:Restoran yapılandırmada (user-secrets, ortam değişkeni) tanımlı değil."));
        }

        try
        {
            await using var kapsam = kapsamlar.CreateAsyncScope();
            var baglam = kapsam.ServiceProvider.GetRequiredService<RestoranDbContext>();
            await baglam.Database.MigrateAsync(iptal);

            var kurulum = kapsam.ServiceProvider.GetRequiredService<IlkKurulumServisi>();
            return new BaslangicSonucu(await kurulum.KurulumGerekliMiAsync(iptal), null);
        }
        catch (Exception hata) when (hata is not OperationCanceledException)
        {
            gunluk.LogError(hata, "Veritabanı hazırlanamadı");
            return BaslangicSonucu.Hatali(Siniflandir(hata));
        }
    }

    private static BaslangicHatasi Siniflandir(Exception hata)
    {
        return hata switch
        {
            PostgresException { SqlState: PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification } => new(
                "Veritabanı kullanıcı adı ya da parolası kabul edilmedi",
                "user-secrets'taki kullanıcı adı ve parola, .env dosyasındaki POSTGRES_USER ve POSTGRES_PASSWORD ile aynı olmalı. " +
                "Bağlantı dizesini doğru bilgilerle yeniden kaydedin.",
                BaglantiDizesiKomutu,
                hata.Message),

            PostgresException { SqlState: PostgresErrorCodes.InvalidCatalogName } => new(
                "Veritabanı bulunamadı",
                "Bağlantı dizesindeki Database adı, .env dosyasındaki POSTGRES_DB ile aynı olmalı.",
                BaglantiDizesiKomutu,
                hata.Message),

            NpgsqlException { InnerException: SocketException or TimeoutException } or TimeoutException => new(
                "Veritabanı sunucusuna ulaşılamadı",
                "PostgreSQL Docker içinde çalışır. Docker Desktop'ın açık olduğundan emin olun ve proje klasöründe " +
                "aşağıdaki komutla veritabanını başlatıp tekrar deneyin.",
                "docker compose up -d",
                hata.Message),

            ArgumentException => new(
                "Bağlantı dizesi geçersiz",
                "user-secrets'taki bağlantı dizesi okunamadı. Aşağıdaki biçimde yeniden kaydedin.",
                BaglantiDizesiKomutu,
                hata.Message),

            _ => new(
                "Veritabanı hazırlanamadı",
                "Beklenmeyen bir hata oluştu. Ayrıntılar aşağıdadır.",
                null,
                hata.ToString()),
        };
    }
}
