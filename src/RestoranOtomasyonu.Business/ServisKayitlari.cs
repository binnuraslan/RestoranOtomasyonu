using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Kurulum;

namespace RestoranOtomasyonu.Business;

/// <summary>İş katmanının bağımlılık enjeksiyonu (DI) kayıtları.</summary>
public static class ServisKayitlari
{
    /// <summary>
    /// İş servislerini kaydeder. Servisler depo ve Unit of Work arayüzlerini kullanır;
    /// bunların gerçeklemeleri veri erişim katmanınca (<c>AddVeriErisimi</c>) kaydedilir.
    /// </summary>
    public static IServiceCollection AddIsKatmani(this IServiceCollection servisler)
    {
        servisler.TryAddSingleton(TimeProvider.System);
        servisler.AddSingleton<IParolaOzetleyici, Pbkdf2ParolaOzetleyici>();
        servisler.AddScoped<IlkKurulumServisi>();
        return servisler;
    }
}
