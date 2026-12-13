using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RestoranOtomasyonu.Business.Gunluk;
using RestoranOtomasyonu.Business.Guvenlik;
using RestoranOtomasyonu.Business.Kurulum;
using RestoranOtomasyonu.Business.Menu;
using RestoranOtomasyonu.Business.Mutfak;
using RestoranOtomasyonu.Business.Odemeler;
using RestoranOtomasyonu.Business.Ortak;
using RestoranOtomasyonu.Business.Personeller;
using RestoranOtomasyonu.Business.Rezervasyonlar;
using RestoranOtomasyonu.Business.Salon;
using RestoranOtomasyonu.Business.Siparisler;
using RestoranOtomasyonu.Business.Stok;

namespace RestoranOtomasyonu.Business;

/// <summary>İş katmanının bağımlılık enjeksiyonu (DI) kayıtları.</summary>
public static class ServisKayitlari
{
    /// <summary>
    /// İş servislerini kaydeder. Servisler depo ve Unit of Work arayüzlerini kullanır;
    /// bunların gerçeklemeleri veri erişim katmanınca (<c>AddVeriErisimi</c>) kaydedilir.
    /// </summary>
    /// <remarks>
    /// Oturum ve giriş deneme sayacı uygulama boyunca tektir (singleton). İş servisleri ise kapsamlıdır (scoped):
    /// arayüz her işlem için yeni bir kapsam açar; böylece her işlem kendi veritabanı bağlamıyla çalışır ve
    /// başarısız bir işlemin yarım kalan değişiklikleri sonraki işleme taşınmaz.
    /// </remarks>
    public static IServiceCollection AddIsKatmani(this IServiceCollection servisler)
    {
        servisler.TryAddSingleton(TimeProvider.System);
        servisler.AddSingleton<IParolaOzetleyici, Pbkdf2ParolaOzetleyici>();
        servisler.AddSingleton<GirisDenemeSayaci>();
        servisler.AddSingleton<Oturum>();
        servisler.AddSingleton<IOturum>(saglayici => saglayici.GetRequiredService<Oturum>());

        servisler.AddScoped<IslemBaglami>();
        servisler.AddScoped<GelmeyenRezervasyonTakibi>();
        servisler.AddScoped<MasaUygunlugu>();

        servisler.AddScoped<IlkKurulumServisi>();
        servisler.AddScoped<GirisServisi>();
        servisler.AddScoped<PersonelServisi>();
        servisler.AddScoped<IslemGunluguServisi>();
        servisler.AddScoped<SalonServisi>();
        servisler.AddScoped<SiparisServisi>();
        servisler.AddScoped<MutfakServisi>();
        servisler.AddScoped<OdemeServisi>();
        servisler.AddScoped<MenuServisi>();
        servisler.AddScoped<StokServisi>();
        servisler.AddScoped<RezervasyonServisi>();
        servisler.AddScoped<Raporlar.RaporServisi>();
        return servisler;
    }
}
