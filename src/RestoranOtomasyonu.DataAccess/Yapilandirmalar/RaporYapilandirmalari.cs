using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

// Rapor satırları anahtarsız (keyless) türlerdir ve tablo değil görünüm (view) olarak eşlenir. Görünümler
// RaporGorunumleri migration'ında SQL ile oluşturulur; EF Core onları yalnızca okur.

internal sealed class SiparisRaporSatiriYapilandirmasi : IEntityTypeConfiguration<SiparisRaporSatiri>
{
    public void Configure(EntityTypeBuilder<SiparisRaporSatiri> varlik)
    {
        varlik.HasNoKey().ToView(VeritabaniNesneleri.SiparisRaporu);
    }
}

internal sealed class UrunSatisSatiriYapilandirmasi : IEntityTypeConfiguration<UrunSatisSatiri>
{
    public void Configure(EntityTypeBuilder<UrunSatisSatiri> varlik)
    {
        varlik.HasNoKey().ToView(VeritabaniNesneleri.UrunSatislari);
    }
}

internal sealed class StokHareketSatiriYapilandirmasi : IEntityTypeConfiguration<StokHareketSatiri>
{
    public void Configure(EntityTypeBuilder<StokHareketSatiri> varlik)
    {
        varlik.HasNoKey().ToView(VeritabaniNesneleri.StokHareketleriGunluk);
    }
}
