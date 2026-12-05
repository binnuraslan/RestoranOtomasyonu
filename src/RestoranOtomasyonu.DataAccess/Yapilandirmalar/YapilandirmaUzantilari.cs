using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RestoranOtomasyonu.Domain.Ortak;

namespace RestoranOtomasyonu.DataAccess.Yapilandirmalar;

/// <summary>Tablo yapılandırmalarında tekrar eden işlemler için yardımcı (extension) metotlar.</summary>
internal static class YapilandirmaUzantilari
{
    /// <summary>
    /// String olarak saklanan bir enum sütununa, yalnızca tanımlı değerleri kabul eden CHECK kısıtı ekler.
    /// Böylece veritabanına elle "Acıkk" gibi hatalı bir değer yazılamaz.
    /// </summary>
    public static TableBuilder<T> EnumKisiti<T, TEnum>(this TableBuilder<T> tablo, string kolonAdi)
        where T : class
        where TEnum : struct, Enum
    {
        var degerler = string.Join(", ", Enum.GetNames<TEnum>().Select(ad => $"'{ad}'"));
        tablo.HasCheckConstraint($"ck_{tablo.Name}_{kolonAdi}", $"{kolonAdi} IN ({degerler})");
        return tablo;
    }

    /// <summary>
    /// Yumuşak silinen kayıtlarda yalnızca silinmemiş satırlar arasında benzersizlik sağlayan kısmi indeks.
    /// Böylece silinmiş "Masa 5"in numarası yeni bir masaya verilebilir.
    /// </summary>
    public static IndexBuilder<T> SilinmemislerdeBenzersiz<T>(this EntityTypeBuilder<T> varlik, string indeksAdi, params string[] ozellikler)
        where T : YumusakSilinebilirVarlik
    {
        return varlik.HasIndex(ozellikler)
            .HasDatabaseName(indeksAdi)
            .IsUnique()
            .HasFilter("silindi_mi = false");
    }
}
