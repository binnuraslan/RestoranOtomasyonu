using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Gunluk;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

/// <summary>
/// İşlem günlüğü tablosu. Satırların sonradan değiştirilmesini ya da silinmesini veritabanındaki
/// bir tetikleyici engeller (bkz. <see cref="VeritabaniNesneleri.IslemGunluguDegistirilemez"/>).
/// </summary>
internal sealed class IslemKaydiYapilandirmasi : IEntityTypeConfiguration<IslemKaydi>
{
    public void Configure(EntityTypeBuilder<IslemKaydi> varlik)
    {
        varlik.ToTable("islem_kayitlari", tablo => tablo.EnumKisiti<IslemKaydi, IslemTuru>("tur"));

        varlik.Property(k => k.KullaniciAdi).HasMaxLength(IslemKaydi.KullaniciAdiEnUzun);
        varlik.Property(k => k.Aciklama).HasMaxLength(IslemKaydi.AciklamaEnUzun);

        // Günlük ekranı en yeni kayıtları önce, gerekirse türe ya da personele göre süzerek listeler.
        varlik.HasIndex(k => k.Zaman).IsDescending();
        varlik.HasIndex(k => new { k.PersonelId, k.Zaman });

        varlik.HasOne(k => k.Personel)
            .WithMany()
            .HasForeignKey(k => k.PersonelId);
    }
}
