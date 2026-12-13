using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RestoranOtomasyonu.DataAccess.Depolar;
using RestoranOtomasyonu.DataAccess.Interceptorlar;
using RestoranOtomasyonu.DataAccess.OrnekVeri;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess;

/// <summary>Veri erişim katmanının bağımlılık enjeksiyonu (DI) kayıtları.</summary>
public static class ServisKayitlari
{
    /// <summary>
    /// Bağlamı, depoları ve Unit of Work'ü kaydeder. Uygulama yalnızca bu metodu çağırır;
    /// hangi sınıfların kullanıldığını bilmez.
    /// </summary>
    public static IServiceCollection AddVeriErisimi(this IServiceCollection servisler, string baglantiDizesi)
    {
        servisler.TryAddSingleton(TimeProvider.System);
        servisler.AddSingleton<DenetimInterceptor>();

        servisler.AddDbContext<RestoranDbContext>((saglayici, secenekler) =>
            VeriErisimiAyarlari.Yapilandir(secenekler, baglantiDizesi)
                .AddInterceptors(saglayici.GetRequiredService<DenetimInterceptor>()));

        servisler.AddScoped(typeof(IDepo<>), typeof(Depo<>));

        // İlişkili kayıtlarıyla yüklenmesi gereken türler için özel depolar. Kapalı (closed) tür kaydı
        // açık genel kayıttan önceliklidir; örneğin IDepo<Siparis> istendiğinde SiparisDeposu verilir.
        servisler.AddScoped<IDepo<Siparis>, SiparisDeposu>();
        servisler.AddScoped<IDepo<Urun>, UrunDeposu>();
        servisler.AddScoped<IDepo<Masa>, MasaDeposu>();
        servisler.AddScoped<IDepo<Malzeme>, MalzemeDeposu>();
        servisler.AddScoped<IDepo<Rezervasyon>, RezervasyonDeposu>();
        servisler.AddScoped<IDepo<StokHareketi>, StokHareketiDeposu>();
        servisler.AddScoped<IDepo<IslemKaydi>, IslemKaydiDeposu>();
        servisler.AddScoped<IUnitOfWork, UnitOfWork>();
        servisler.AddScoped<IRaporKaynagi, Raporlar.RaporKaynagi>();
        servisler.AddScoped<IOrnekVeriYukleyici, OrnekVeriYukleyici>();
        return servisler;
    }
}
