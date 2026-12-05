using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Stok;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

internal sealed class TedarikciYapilandirmasi : IEntityTypeConfiguration<Tedarikci>
{
    public void Configure(EntityTypeBuilder<Tedarikci> varlik)
    {
        varlik.ToTable("tedarikciler");
        varlik.Property(t => t.Ad).HasMaxLength(Tedarikci.AdEnUzun);
        varlik.Property(t => t.YetkiliKisi).HasMaxLength(Tedarikci.YetkiliKisiEnUzun);
        varlik.Property(t => t.Telefon).HasMaxLength(11).IsFixedLength();
        varlik.Property(t => t.Eposta).HasMaxLength(254);
        varlik.SilinmemislerdeBenzersiz("ux_tedarikciler_ad", nameof(Tedarikci.Ad));
    }
}

internal sealed class MalzemeYapilandirmasi : IEntityTypeConfiguration<Malzeme>
{
    public void Configure(EntityTypeBuilder<Malzeme> varlik)
    {
        varlik.ToTable("malzemeler", tablo =>
        {
            tablo.EnumKisiti<Malzeme, OlcuBirimi>("birim");
            tablo.HasCheckConstraint("ck_malzemeler_mevcut_miktar", "mevcut_miktar >= 0");
            tablo.HasCheckConstraint("ck_malzemeler_kritik_seviye", "kritik_seviye >= 0");
        });

        varlik.Property(m => m.Ad).HasMaxLength(Malzeme.AdEnUzun);
        varlik.Property(m => m.MevcutMiktar).HasPrecision(12, 3);
        varlik.Property(m => m.KritikSeviye).HasPrecision(12, 3);
        varlik.SilinmemislerdeBenzersiz("ux_malzemeler_ad", nameof(Malzeme.Ad));

        varlik.HasOne(m => m.Tedarikci)
            .WithMany()
            .HasForeignKey(m => m.TedarikciId);

        varlik.HasMany(m => m.Hareketler)
            .WithOne(h => h.Malzeme)
            .HasForeignKey(h => h.MalzemeId);
    }
}

/// <summary>
/// Stok defteri. Hareketin türü ile miktarının işareti tutarlı olmak zorundadır:
/// giriş artı, tüketim ve fire eksi; sayım farkı her ikisi olabilir ama sıfır olamaz.
/// </summary>
internal sealed class StokHareketiYapilandirmasi : IEntityTypeConfiguration<StokHareketi>
{
    public void Configure(EntityTypeBuilder<StokHareketi> varlik)
    {
        varlik.ToTable("stok_hareketleri", tablo =>
        {
            tablo.EnumKisiti<StokHareketi, StokHareketTuru>("tur");
            tablo.HasCheckConstraint(
                "ck_stok_hareketleri_isaret",
                "(tur = 'Giris' AND miktar > 0) OR (tur IN ('SiparisTuketimi', 'Fire') AND miktar < 0) OR (tur = 'SayimFarki' AND miktar <> 0)");
            tablo.HasCheckConstraint("ck_stok_hareketleri_sonraki_miktar", "sonraki_miktar >= 0");
        });

        varlik.Property(h => h.Miktar).HasPrecision(12, 3);
        varlik.Property(h => h.SonrakiMiktar).HasPrecision(12, 3);
        varlik.Property(h => h.Aciklama).HasMaxLength(StokHareketi.AciklamaEnUzun);
        varlik.HasIndex(h => new { h.MalzemeId, h.Zaman });

        varlik.HasOne(h => h.SiparisKalemi)
            .WithMany()
            .HasForeignKey(h => h.SiparisKalemiId);
    }
}
