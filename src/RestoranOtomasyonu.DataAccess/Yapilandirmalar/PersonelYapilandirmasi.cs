using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Personeller;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

/// <summary>
/// Personel hiyerarşisini tek "personeller" tablosuna eşler (Table-per-Hierarchy).
/// "rol" sütunu satırın hangi alt sınıfa (Garson, Asci, Kasiyer, Yonetici) ait olduğunu belirler.
/// </summary>
internal sealed class PersonelYapilandirmasi : IEntityTypeConfiguration<Personel>
{
    public void Configure(EntityTypeBuilder<Personel> varlik)
    {
        varlik.ToTable("personeller", tablo =>
            tablo.HasCheckConstraint("ck_personeller_rol", "rol IN ('Garson', 'Asci', 'Kasiyer', 'Yonetici')"));

        varlik.HasDiscriminator<string>("rol")
            .HasValue<Garson>(nameof(Garson))
            .HasValue<Asci>(nameof(Asci))
            .HasValue<Kasiyer>(nameof(Kasiyer))
            .HasValue<Yonetici>(nameof(Yonetici));
        varlik.Property("rol").HasMaxLength(20);

        varlik.Property(p => p.Ad).HasMaxLength(Personel.AdEnUzun);
        varlik.Property(p => p.Soyad).HasMaxLength(Personel.AdEnUzun);
        varlik.Property(p => p.KullaniciAdi).HasMaxLength(Personel.KullaniciAdiEnUzun);
        varlik.Property(p => p.ParolaOzeti).HasMaxLength(Personel.ParolaOzetiEnUzun);
        varlik.Property(p => p.Telefon).HasMaxLength(11).IsFixedLength();

        varlik.SilinmemislerdeBenzersiz("ux_personeller_kullanici_adi", nameof(Personel.KullaniciAdi));
    }
}
