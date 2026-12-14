using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.AI;
using RestoranOtomasyonu.Business;
using RestoranOtomasyonu.DataAccess;
using RestoranOtomasyonu.Desktop.Altyapi;
using RestoranOtomasyonu.Desktop.DisaAktarma;
using RestoranOtomasyonu.Desktop.ViewModels;

namespace RestoranOtomasyonu.Desktop.Baslangic;

/// <summary>
/// Uygulamanın bileşim kökü (composition root): yapılandırmayı okur ve tüm katmanların servislerini
/// tek bir DI kapsayıcısında birleştirir. Hangi arayüze hangi sınıfın verileceğine yalnızca burada karar verilir.
/// </summary>
internal static class UygulamaSunucusu
{
    /// <summary>user-secrets'taki bağlantı dizesinin adı: <c>ConnectionStrings:Restoran</c>.</summary>
    public const string BaglantiDizesiAdi = "Restoran";

    /// <summary>user-secrets'taki yapay zeka anahtarlarının adları. Anahtarlar repoya hiçbir zaman yazılmaz.</summary>
    public const string GeminiAnahtariAdi = "YapayZeka:GeminiAnahtari";

    public const string ClaudeAnahtariAdi = "YapayZeka:ClaudeAnahtari";

    /// <summary>İsteğe bağlı: Gemini modeli (ör. bir model yoğunsa başkasına geçmek için).</summary>
    public const string GeminiModeliAdi = "YapayZeka:GeminiModeli";

    public static IHost Olustur(string[] argumanlar)
    {
        var insaci = Host.CreateApplicationBuilder(argumanlar);

        // Varsayılan olarak user-secrets yalnızca "Development" ortamında okunur; bu masaüstü uygulaması
        // gizli bilgileri her ortamda oradan aldığı için açıkça ekleniyor. Ardından ortam değişkenleri ve
        // komut satırı yeniden eklenir: .NET'teki alışılmış önceliğe uygun olarak bunlar user-secrets'ı
        // geçersiz kılabilsin (ör. ConnectionStrings__Restoran ile başka bir veritabanında çalıştırmak).
        insaci.Configuration
            .AddUserSecrets<App>(optional: true)
            .AddEnvironmentVariables()
            .AddCommandLine(argumanlar);

        // EF Core her SQL komutunu Information düzeyinde günlüğe yazar; örnek veri yüklenirken
        // binlerce satır üretip uygulamayı yavaşlatmasın.
        insaci.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

        // Başarısız komut ve bağlantıları EF ayrıca "fail" olarak yazar. Bu hatalar zaten istisna olarak
        // uygulamaya ulaşıp orada ele alındığı ve günlüğe yazıldığı için ikinci kez yazılmaz. Boş veritabanında
        // migration geçmişi tablosunu arayan zararsız ilk sorgu da böylece hata gibi görünmez.
        insaci.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.None);
        insaci.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Connection", LogLevel.None);

        var baglantiDizesi = insaci.Configuration.GetConnectionString(BaglantiDizesiAdi) ?? string.Empty;
        insaci.Services
            .AddVeriErisimi(baglantiDizesi)
            .AddIsKatmani()
            .AddYapayZeka(insaci.Configuration[GeminiAnahtariAdi], insaci.Configuration[ClaudeAnahtariAdi], insaci.Configuration[GeminiModeliAdi]);

        insaci.Services.AddSingleton<VeritabaniHazirlayici>();

        // Arayüz altyapısı: tek pencere hem sayfa gezgini hem de onay kartlarının kaplamasıdır.
        insaci.Services.AddSingleton<AnaPencereViewModel>();
        insaci.Services.AddSingleton<IGezgin>(servisler => servisler.GetRequiredService<AnaPencereViewModel>());
        insaci.Services.AddSingleton<IKaplama>(servisler => servisler.GetRequiredService<AnaPencereViewModel>());
        insaci.Services.AddSingleton<Bildirimler>();
        insaci.Services.AddSingleton<SaatGostergesi>();
        insaci.Services.AddSingleton<IDosyaKaydedici, PencereDosyaKaydedici>();
        insaci.Services.AddSingleton<IPano, PencerePanosu>();

        // Raporlar ekranı, kayıtlı her yazıcı için bir dışa aktarma düğmesi gösterir.
        insaci.Services.AddSingleton<IRaporYazici, ExcelRaporYazici>();
        insaci.Services.AddSingleton<IRaporYazici, PdfRaporYazici>();
        insaci.Services.AddSingleton<OturumYonlendirici>();
        insaci.Services.AddSingleton<SayfaBaglami>();

        // Sayfalar her gösterilişte yeniden oluşturulur (transient); eski sayfanın durumu taşınmaz.
        insaci.Services.AddTransient<BaslangicViewModel>();
        insaci.Services.AddTransient<IlkKurulumViewModel>();
        insaci.Services.AddTransient<GirisViewModel>();

        return insaci.Build();
    }
}
