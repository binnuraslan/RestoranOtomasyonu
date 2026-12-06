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
    /// <summary>Bilgileri .env dosyasından kendisi okuyan komut; parolanın elle yazılmasına gerek kalmaz.</summary>
    private const string BaglantiDizesiKomutu =
        "set -a; . ./.env; set +a; dotnet user-secrets set \"ConnectionStrings:Restoran\" " +
        "\"Host=localhost;Port=5433;Database=$POSTGRES_DB;Username=$POSTGRES_USER;Password=$POSTGRES_PASSWORD\" " +
        "--project src/RestoranOtomasyonu.Desktop";

    public async Task<BaslangicSonucu> HazirlaAsync(CancellationToken iptal = default)
    {
        if (string.IsNullOrWhiteSpace(yapilandirma.GetConnectionString(UygulamaSunucusu.BaglantiDizesiAdi)))
        {
            return BaslangicSonucu.Hatali(new BaslangicHatasi(
                "Veritabanı bağlantı bilgisi bulunamadı",
                "Bağlantı dizesi güvenlik nedeniyle repoda tutulmaz. Proje klasöründe aşağıdaki komutu çalıştırıp " +
                "tekrar deneyin; komut kullanıcı adı ve parolayı .env dosyasından kendisi okur.",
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
            var sonuc = Siniflandir(hata);
            if (sonuc.Komut is null)
            {
                // Beklenmeyen hata: ayrıntısıyla kaydedilir.
                gunluk.LogError(hata, "Veritabanı hazırlanamadı");
            }
            else
            {
                // Nedeni ve çözümü bilinen yapılandırma sorunu: ekranda zaten anlatılıyor.
                gunluk.LogWarning("{Baslik}: {Mesaj}", sonuc.Baslik, hata.Message);
            }

            return BaslangicSonucu.Hatali(sonuc);
        }
    }

    private static BaslangicHatasi Siniflandir(Exception hata)
    {
        return hata switch
        {
            PostgresException { SqlState: PostgresErrorCodes.InvalidPassword or PostgresErrorCodes.InvalidAuthorizationSpecification } => new(
                "Veritabanı kullanıcı adı ya da parolası kabul edilmedi",
                "user-secrets'taki kullanıcı adı ve parola, .env dosyasındaki POSTGRES_USER ve POSTGRES_PASSWORD ile aynı olmalı. " +
                "Proje klasöründe aşağıdaki komutla bağlantı dizesini .env'deki bilgilerle yeniden kaydedin.",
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
