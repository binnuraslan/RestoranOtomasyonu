using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Salon;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

internal sealed class BolgeYapilandirmasi : IEntityTypeConfiguration<Bolge>
{
    public void Configure(EntityTypeBuilder<Bolge> varlik)
    {
        varlik.ToTable("bolgeler");
        varlik.Property(b => b.Ad).HasMaxLength(Bolge.AdEnUzun);
        varlik.SilinmemislerdeBenzersiz("ux_bolgeler_ad", nameof(Bolge.Ad));
    }
}

internal sealed class MasaYapilandirmasi : IEntityTypeConfiguration<Masa>
{
    public void Configure(EntityTypeBuilder<Masa> varlik)
    {
        varlik.ToTable("masalar", tablo =>
        {
            tablo.HasCheckConstraint("ck_masalar_no", $"no BETWEEN 1 AND {Masa.EnBuyukNo}");
            tablo.HasCheckConstraint("ck_masalar_kapasite", $"kapasite BETWEEN 1 AND {Masa.EnBuyukKapasite}");
        });

        varlik.SilinmemislerdeBenzersiz("ux_masalar_no", nameof(Masa.No));

        varlik.HasOne(m => m.Bolge)
            .WithMany(b => b.Masalar)
            .HasForeignKey(m => m.BolgeId);
    }
}
