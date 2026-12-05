using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Rezervasyonlar;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

internal sealed class MusteriYapilandirmasi : IEntityTypeConfiguration<Musteri>
{
    public void Configure(EntityTypeBuilder<Musteri> varlik)
    {
        varlik.ToTable("musteriler");
        varlik.Property(m => m.Ad).HasMaxLength(Musteri.AdEnUzun);
        varlik.Property(m => m.Soyad).HasMaxLength(Musteri.AdEnUzun);
        varlik.Property(m => m.Telefon).HasMaxLength(11).IsFixedLength();
        varlik.Property(m => m.Eposta).HasMaxLength(254);
        varlik.Property(m => m.Notlar).HasMaxLength(Musteri.NotlarEnUzun);
        varlik.SilinmemislerdeBenzersiz("ux_musteriler_telefon", nameof(Musteri.Telefon));
    }
}

/// <summary>
/// Rezervasyon tablosu. Aynı masada çakışan rezervasyonları engelleyen EXCLUDE kısıtı EF Core'un
/// model API'sinde bulunmadığından ilk migration'da SQL ile eklenir (bkz. <see cref="CakismaKisiti"/>).
/// </summary>
internal sealed class RezervasyonYapilandirmasi : IEntityTypeConfiguration<Rezervasyon>
{
    public const string CakismaKisiti = "ex_rezervasyonlar_masa_zaman";

    public void Configure(EntityTypeBuilder<Rezervasyon> varlik)
    {
        varlik.ToTable("rezervasyonlar", tablo =>
        {
            tablo.EnumKisiti<Rezervasyon, RezervasyonDurumu>("durum");
            tablo.HasCheckConstraint("ck_rezervasyonlar_kisi_sayisi", "kisi_sayisi > 0");
            tablo.HasCheckConstraint("ck_rezervasyonlar_zaman", "bitis > baslangic");
            tablo.HasCheckConstraint("ck_rezervasyonlar_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
        });

        varlik.Property(r => r.Not).HasColumnName("not_metni").HasMaxLength(Rezervasyon.NotEnUzun);
        varlik.Property(r => r.IptalNedeni).HasMaxLength(Rezervasyon.NedenEnUzun);
        varlik.HasIndex(r => r.Baslangic);

        varlik.HasOne(r => r.Musteri).WithMany().HasForeignKey(r => r.MusteriId);
        varlik.HasOne(r => r.Masa).WithMany().HasForeignKey(r => r.MasaId);
    }
}
