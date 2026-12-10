using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Siparisler;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

internal sealed class SiparisYapilandirmasi : IEntityTypeConfiguration<Siparis>
{
    /// <summary>Bir masada aynı anda yalnızca bir açık sipariş olabilmesini sağlayan kısmi benzersiz indeks.</summary>
    public const string MasadaTekAcikSiparisIndeksi = "ux_siparisler_masa_acik";

    public void Configure(EntityTypeBuilder<Siparis> varlik)
    {
        varlik.ToTable("siparisler", tablo =>
        {
            tablo.EnumKisiti<Siparis, SiparisDurumu>("durum");
            tablo.EnumKisiti<Siparis, IndirimTuru>("indirim_turu");
            tablo.HasCheckConstraint("ck_siparisler_kisi_sayisi", $"kisi_sayisi BETWEEN 1 AND {Siparis.EnFazlaKisi}");
            tablo.HasCheckConstraint("ck_siparisler_kapanis", "(durum = 'Acik') = (kapanis_zamani IS NULL)");
            tablo.HasCheckConstraint("ck_siparisler_hesap_istendi", "hesap_istendi_zamani IS NULL OR durum = 'Acik'");
            tablo.HasCheckConstraint("ck_siparisler_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
            tablo.HasCheckConstraint(
                "ck_siparisler_indirim",
                "(indirim_turu IS NULL AND indirim_degeri IS NULL AND indirim_nedeni IS NULL AND indirim_uygulayan_id IS NULL) OR " +
                "(indirim_turu = 'Yuzde' AND indirim_degeri > 0 AND indirim_degeri <= 100 AND indirim_nedeni IS NOT NULL) OR " +
                "(indirim_turu = 'Tutar' AND indirim_degeri > 0 AND indirim_nedeni IS NOT NULL)");
        });

        varlik.Ignore(s => s.Indirim);
        varlik.Property(s => s.IndirimDegeri).HasPrecision(10, 2);
        varlik.Property(s => s.Not).HasColumnName("not_metni").HasMaxLength(Siparis.NotEnUzun);
        varlik.Property(s => s.IptalNedeni).HasMaxLength(Siparis.NedenEnUzun);
        varlik.Property(s => s.IndirimNedeni).HasMaxLength(Siparis.NedenEnUzun);

        varlik.HasIndex(s => s.MasaId)
            .HasDatabaseName(MasadaTekAcikSiparisIndeksi)
            .IsUnique()
            .HasFilter("durum = 'Acik'");
        varlik.HasIndex(s => s.AcilisZamani);

        varlik.HasOne(s => s.Masa).WithMany().HasForeignKey(s => s.MasaId);
        varlik.HasOne(s => s.Garson).WithMany().HasForeignKey(s => s.GarsonId);
        varlik.HasOne(s => s.IndirimUygulayan).WithMany().HasForeignKey(s => s.IndirimUygulayanId);

        varlik.HasMany(s => s.Kalemler)
            .WithOne()
            .HasForeignKey(k => k.SiparisId)
            .OnDelete(DeleteBehavior.Cascade);

        varlik.HasMany(s => s.Odemeler)
            .WithOne()
            .HasForeignKey(o => o.SiparisId);
    }
}

internal sealed class SiparisKalemiYapilandirmasi : IEntityTypeConfiguration<SiparisKalemi>
{
    public void Configure(EntityTypeBuilder<SiparisKalemi> varlik)
    {
        varlik.ToTable("siparis_kalemleri", tablo =>
        {
            tablo.EnumKisiti<SiparisKalemi, KalemDurumu>("durum");
            tablo.HasCheckConstraint("ck_siparis_kalemleri_adet", $"adet BETWEEN 1 AND {SiparisKalemi.EnFazlaAdet}");
            tablo.HasCheckConstraint("ck_siparis_kalemleri_birim_fiyat", "birim_fiyat >= 0");
            tablo.HasCheckConstraint("ck_siparis_kalemleri_iptal_nedeni", "(durum = 'IptalEdildi') = (iptal_nedeni IS NOT NULL)");
            tablo.HasCheckConstraint(
                "ck_siparis_kalemleri_gonderilme",
                "(durum = 'Beklemede') = (gonderilme_zamani IS NULL) OR durum = 'IptalEdildi'");
        });

        varlik.Property(k => k.Not).HasColumnName("not_metni").HasMaxLength(SiparisKalemi.NotEnUzun);
        varlik.Property(k => k.IptalNedeni).HasMaxLength(SiparisKalemi.IptalNedeniEnUzun);

        // Mutfak ekranı mutfaktaki kalemleri sık sorgular.
        varlik.HasIndex(k => k.Durum);

        varlik.HasOne(k => k.Urun).WithMany().HasForeignKey(k => k.UrunId);
    }
}
