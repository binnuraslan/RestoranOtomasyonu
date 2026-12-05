using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Menu;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

internal sealed class KategoriYapilandirmasi : IEntityTypeConfiguration<Kategori>
{
    public void Configure(EntityTypeBuilder<Kategori> varlik)
    {
        varlik.ToTable("kategoriler");
        varlik.Property(k => k.Ad).HasMaxLength(Kategori.AdEnUzun);
        varlik.Property(k => k.Aciklama).HasMaxLength(Kategori.AciklamaEnUzun);
        varlik.SilinmemislerdeBenzersiz("ux_kategoriler_ad", nameof(Kategori.Ad));
    }
}

internal sealed class AlerjenYapilandirmasi : IEntityTypeConfiguration<Alerjen>
{
    public void Configure(EntityTypeBuilder<Alerjen> varlik)
    {
        varlik.ToTable("alerjenler");
        varlik.Property(a => a.Ad).HasMaxLength(Alerjen.AdEnUzun);
        varlik.HasIndex(a => a.Ad).HasDatabaseName("ux_alerjenler_ad").IsUnique();
    }
}

internal sealed class UrunYapilandirmasi : IEntityTypeConfiguration<Urun>
{
    public void Configure(EntityTypeBuilder<Urun> varlik)
    {
        varlik.ToTable("urunler", tablo =>
        {
            tablo.HasCheckConstraint("ck_urunler_fiyat", "fiyat > 0");
            tablo.HasCheckConstraint("ck_urunler_hazirlama_suresi", $"hazirlama_suresi_dakika BETWEEN 1 AND {Urun.EnUzunHazirlamaSuresi}");
        });

        varlik.Property(u => u.Ad).HasMaxLength(Urun.AdEnUzun);
        varlik.Property(u => u.Aciklama).HasMaxLength(Urun.AciklamaEnUzun);
        varlik.SilinmemislerdeBenzersiz("ux_urunler_ad", nameof(Urun.Ad));

        varlik.HasOne(u => u.Kategori)
            .WithMany(k => k.Urunler)
            .HasForeignKey(u => u.KategoriId);

        // Çoka çok ilişki: ara tablo "urun_alerjenleri" EF Core tarafından yönetilir.
        varlik.HasMany(u => u.Alerjenler)
            .WithMany()
            .UsingEntity(
                "urun_alerjenleri",
                sag => sag.HasOne(typeof(Alerjen)).WithMany().HasForeignKey("alerjen_id").OnDelete(DeleteBehavior.Restrict),
                sol => sol.HasOne(typeof(Urun)).WithMany().HasForeignKey("urun_id").OnDelete(DeleteBehavior.Cascade),
                ara => ara.HasKey("urun_id", "alerjen_id"));

        // Reçete ve fiyat geçmişi ürünün parçasıdır; yalnızca ürün üzerinden değiştirilebilir.
        varlik.HasMany(u => u.ReceteKalemleri)
            .WithOne()
            .HasForeignKey(r => r.UrunId)
            .OnDelete(DeleteBehavior.Cascade);

        varlik.HasMany(u => u.FiyatGecmisi)
            .WithOne()
            .HasForeignKey(f => f.UrunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class UrunFiyatGecmisiYapilandirmasi : IEntityTypeConfiguration<UrunFiyatGecmisi>
{
    public void Configure(EntityTypeBuilder<UrunFiyatGecmisi> varlik)
    {
        varlik.ToTable("urun_fiyat_gecmisi", tablo =>
        {
            tablo.HasCheckConstraint("ck_urun_fiyat_gecmisi_yeni_fiyat", "yeni_fiyat > 0");
            tablo.HasCheckConstraint("ck_urun_fiyat_gecmisi_degisim", "eski_fiyat <> yeni_fiyat");
        });

        varlik.HasIndex(f => new { f.UrunId, f.DegisimZamani });
    }
}

internal sealed class ReceteKalemiYapilandirmasi : IEntityTypeConfiguration<ReceteKalemi>
{
    public void Configure(EntityTypeBuilder<ReceteKalemi> varlik)
    {
        varlik.ToTable("receteler", tablo =>
            tablo.HasCheckConstraint("ck_receteler_miktar", "miktar > 0"));

        varlik.Property(r => r.Miktar).HasPrecision(12, 3);
        varlik.HasIndex(r => new { r.UrunId, r.MalzemeId }).HasDatabaseName("ux_receteler_urun_malzeme").IsUnique();

        varlik.HasOne(r => r.Malzeme)
            .WithMany()
            .HasForeignKey(r => r.MalzemeId);
    }
}
