using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RestoranOtomasyonu.DataAccess;

/// <summary>
/// <c>dotnet ef migrations add</c> komutunun bağlamı uygulamayı çalıştırmadan oluşturabilmesi için.
/// Migration oluşturmak veritabanına bağlanmayı gerektirmez; bu yüzden burada parola içermeyen
/// bir bağlantı dizesi yeterlidir. Uygulama gerçek bağlantı dizesini user-secrets'tan okur.
/// </summary>
internal sealed class TasarimZamaniBaglamFabrikasi : IDesignTimeDbContextFactory<RestoranDbContext>
{
    public RestoranDbContext CreateDbContext(string[] args)
    {
        var secenekler = new DbContextOptionsBuilder<RestoranDbContext>();
        VeriErisimiAyarlari.Yapilandir(secenekler, "Host=localhost;Port=5433;Database=restoran");
        return new RestoranDbContext(secenekler.Options);
    }
}
