using Microsoft.Extensions.DependencyInjection;
using RestoranOtomasyonu.AI.Araclar;
using RestoranOtomasyonu.AI.Hizmetler;
using RestoranOtomasyonu.AI.Saglayicilar;

namespace RestoranOtomasyonu.AI;

/// <summary>Yapay zeka katmanının bağımlılık enjeksiyonu (DI) kayıtları.</summary>
public static class ServisKayitlari
{
    /// <summary>
    /// Sağlayıcıları (önce Gemini, sonra Claude) ve yapay zeka servislerini kaydeder. Anahtarı verilmeyen sağlayıcı
    /// yine kaydedilir ama "hazır değil" görünür ve seçilemez.
    /// </summary>
    /// <param name="geminiModeli">Boşsa <see cref="GeminiSaglayici.ModelAdi"/>.</param>
    public static IServiceCollection AddYapayZeka(this IServiceCollection servisler, string? geminiAnahtari, string? claudeAnahtari, string? geminiModeli = null)
    {
        servisler.AddSingleton<IYapayZekaSaglayici>(new GeminiSaglayici(geminiAnahtari, geminiModeli));
        servisler.AddSingleton<IYapayZekaSaglayici>(new ClaudeSaglayici(claudeAnahtari));
        servisler.AddSingleton<YapayZekaSecimi>();

        // Araçlar iş servislerini kullandığı için, onlar gibi her işlemde yeni kapsamda oluşturulur.
        servisler.AddScoped<IAsistanAraci, SatisOzetiAraci>();
        servisler.AddScoped<IAsistanAraci, UrunSatislariAraci>();
        servisler.AddScoped<IAsistanAraci, PersonelPerformansiAraci>();
        servisler.AddScoped<IAsistanAraci, YogunlukAraci>();
        servisler.AddScoped<IAsistanAraci, StokDurumuAraci>();
        servisler.AddScoped<IAsistanAraci, MenuAraci>();
        servisler.AddScoped<IAsistanAraci, RezervasyonlarAraci>();
        servisler.AddScoped<IAsistanAraci, SalonDurumuAraci>();
        servisler.AddScoped<IAsistanAraci, IslemGunluguAraci>();

        servisler.AddScoped<YoneticiAsistani>();
        servisler.AddScoped<GunSonuYorumcusu>();
        servisler.AddScoped<MenuOnericisi>();
        return servisler;
    }
}
