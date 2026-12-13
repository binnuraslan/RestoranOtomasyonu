using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using RestoranOtomasyonu.DataAccess.Donusturuculer;
using RestoranOtomasyonu.Domain.Gunluk;
using RestoranOtomasyonu.Domain.Menu;
using RestoranOtomasyonu.Domain.Odemeler;
using RestoranOtomasyonu.Domain.Ortak;
using RestoranOtomasyonu.Domain.Personeller;
using RestoranOtomasyonu.Domain.Rezervasyonlar;
using RestoranOtomasyonu.Domain.Salon;
using RestoranOtomasyonu.Domain.Siparisler;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.DataAccess;

/// <summary>
/// Uygulamanın PostgreSQL veritabanıyla konuşan EF Core bağlamı.
/// Tablo ayrıntıları <c>Yapilandirmalar</c> klasöründeki sınıflarda, tür bazlı ortak kurallar
/// (para, enum, eşzamanlılık) ise burada tanımlanır.
/// </summary>
public class RestoranDbContext : DbContext
{
    /// <summary>İyimser eşzamanlılık için her tabloya eşlenen PostgreSQL <c>xmin</c> sistem sütununun özellik adı.</summary>
    public const string SurumOzelligi = "Surum";

    public RestoranDbContext(DbContextOptions<RestoranDbContext> secenekler)
        : base(secenekler)
    {
        // Silinen bir kaydın bağlı kayıtları, silme işlemi kaydedilene kadar silinmiş sayılmaz.
        // Böylece yumuşak silinen bir ürün, DenetimInterceptor onu "silindi" olarak işaretlemeden
        // önce reçetesini ve fiyat geçmişini yanlışlıkla silmiş olmaz.
        ChangeTracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
    }

    public DbSet<Personel> Personeller => Set<Personel>();

    public DbSet<Kategori> Kategoriler => Set<Kategori>();

    public DbSet<Urun> Urunler => Set<Urun>();

    public DbSet<Alerjen> Alerjenler => Set<Alerjen>();

    public DbSet<Malzeme> Malzemeler => Set<Malzeme>();

    public DbSet<Tedarikci> Tedarikciler => Set<Tedarikci>();

    public DbSet<StokHareketi> StokHareketleri => Set<StokHareketi>();

    public DbSet<Bolge> Bolgeler => Set<Bolge>();

    public DbSet<Masa> Masalar => Set<Masa>();

    public DbSet<Siparis> Siparisler => Set<Siparis>();

    public DbSet<SiparisKalemi> SiparisKalemleri => Set<SiparisKalemi>();

    public DbSet<Odeme> Odemeler => Set<Odeme>();

    public DbSet<Musteri> Musteriler => Set<Musteri>();

    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();

    public DbSet<IslemKaydi> IslemKayitlari => Set<IslemKaydi>();

    protected override void ConfigureConventions(ModelConfigurationBuilder kurallar)
    {
        // Para: her yerde numeric(10,2) tek sütun.
        kurallar.Properties<Para>()
            .HaveConversion<ParaDonusturucu>()
            .HavePrecision(10, 2);

        // Enum'lar okunabilir olsun diye sayı değil metin olarak saklanır (ör. 'Acik', 'Kapandi').
        EnumMetinOlarak<SiparisDurumu>(kurallar);
        EnumMetinOlarak<KalemDurumu>(kurallar);
        EnumMetinOlarak<IndirimTuru>(kurallar);
        EnumMetinOlarak<OlcuBirimi>(kurallar);
        EnumMetinOlarak<StokHareketTuru>(kurallar);
        EnumMetinOlarak<RezervasyonDurumu>(kurallar);
        EnumMetinOlarak<IslemTuru>(kurallar, enUzun: 30);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.HasPostgresExtension("btree_gist");
        model.ApplyConfigurationsFromAssembly(typeof(RestoranDbContext).Assembly);

        // Anahtarsız rapor görünümleri (view) güncellenmediği için sürüm sütunu almaz.
        foreach (var tur in model.Model.GetEntityTypes().Where(t => t.BaseType is null && !t.IsPropertyBag && t.FindPrimaryKey() is not null))
        {
            // İyimser eşzamanlılık: satır her güncellendiğinde PostgreSQL'in değiştirdiği xmin değeri,
            // okunduğu andaki değerle karşılaştırılır; farklıysa kayıt başkası tarafından değiştirilmiştir.
            model.Entity(tur.ClrType)
                .Property<uint>(SurumOzelligi)
                .IsRowVersion();
        }

        // Varsayılan olarak hiçbir kayıt, ona bağlı kayıtlar varken silinemez (RESTRICT).
        // Yalnızca yapılandırmada açıkça Cascade denen parça-bütün ilişkileri (sipariş → kalemler,
        // ürün → reçete vb.) bütünle birlikte silinir.
        foreach (var iliski in model.Model.GetEntityTypes().SelectMany(t => t.GetDeclaredForeignKeys()))
        {
            if (((IConventionForeignKey)iliski).GetDeleteBehaviorConfigurationSource() != ConfigurationSource.Explicit)
            {
                iliski.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    private static void EnumMetinOlarak<TEnum>(ModelConfigurationBuilder kurallar, int enUzun = 20)
        where TEnum : struct, Enum
    {
        kurallar.Properties<TEnum>().HaveConversion<string>().HaveMaxLength(enUzun);
    }
}
