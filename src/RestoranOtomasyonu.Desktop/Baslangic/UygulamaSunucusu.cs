using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RestoranOtomasyonu.Business;
using RestoranOtomasyonu.DataAccess;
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

    public static IHost Olustur(string[] argumanlar)
    {
        var insaci = Host.CreateApplicationBuilder(argumanlar);

        // Varsayılan olarak user-secrets yalnızca "Development" ortamında okunur; bu masaüstü uygulaması
        // gizli bilgileri her ortamda oradan aldığı için açıkça ekleniyor.
        insaci.Configuration.AddUserSecrets<App>(optional: true);

        // EF Core her SQL komutunu Information düzeyinde günlüğe yazar; örnek veri yüklenirken
        // binlerce satır üretip uygulamayı yavaşlatmasın.
        insaci.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

        var baglantiDizesi = insaci.Configuration.GetConnectionString(BaglantiDizesiAdi) ?? string.Empty;
        insaci.Services
            .AddVeriErisimi(baglantiDizesi)
            .AddIsKatmani();

        insaci.Services.AddSingleton<VeritabaniHazirlayici>();

        insaci.Services.AddSingleton<AnaPencereViewModel>();
        insaci.Services.AddSingleton<IGezgin>(servisler => servisler.GetRequiredService<AnaPencereViewModel>());
        insaci.Services.AddTransient<BaslangicViewModel>();
        insaci.Services.AddTransient<IlkKurulumViewModel>();

        return insaci.Build();
    }
}
