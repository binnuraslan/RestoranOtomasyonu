using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Odemeler;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

/// <summary>
/// Ödeme hiyerarşisini tek "odemeler" tablosuna eşler (Table-per-Hierarchy).
/// Nakde özgü "alinan_tutar" ve karta özgü "onay_kodu" sütunları diğer türde boş kalır;
/// bu kural CHECK kısıtlarıyla korunur.
/// </summary>
internal sealed class OdemeYapilandirmasi : IEntityTypeConfiguration<Odeme>
{
    public void Configure(EntityTypeBuilder<Odeme> varlik)
    {
        varlik.ToTable("odemeler", tablo =>
        {
            tablo.EnumKisiti<Odeme, OdemeYontemi>("yontem");
            tablo.HasCheckConstraint("ck_odemeler_tutar", "tutar > 0");
            tablo.HasCheckConstraint(
                "ck_odemeler_yontem_alanlari",
                "(yontem = 'Nakit' AND alinan_tutar IS NOT NULL AND alinan_tutar >= tutar AND onay_kodu IS NULL) OR " +
                "(yontem = 'Kart' AND alinan_tutar IS NULL)");
        });

        varlik.HasDiscriminator<string>("yontem")
            .HasValue<NakitOdeme>(nameof(OdemeYontemi.Nakit))
            .HasValue<KartOdeme>(nameof(OdemeYontemi.Kart));
        varlik.Property("yontem").HasMaxLength(20);

        varlik.HasIndex(o => o.Zaman);
        varlik.HasOne(o => o.AlanPersonel).WithMany().HasForeignKey(o => o.AlanPersonelId);
    }
}

internal sealed class KartOdemeYapilandirmasi : IEntityTypeConfiguration<KartOdeme>
{
    public void Configure(EntityTypeBuilder<KartOdeme> varlik)
    {
        varlik.Property(k => k.OnayKodu).HasMaxLength(KartOdeme.OnayKoduEnUzun);
    }
}
