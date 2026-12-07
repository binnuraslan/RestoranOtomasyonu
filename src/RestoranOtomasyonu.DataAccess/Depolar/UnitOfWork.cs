using Microsoft.EntityFrameworkCore;
using Npgsql;
using RestoranOtomasyonu.DataAccess.Yapilandirmalar;
using RestoranOtomasyonu.Domain.Istisnalar;
using RestoranOtomasyonu.Domain.Veri;

namespace RestoranOtomasyonu.DataAccess.Depolar;

/// <summary>
/// Değişiklikleri tek işlemde (transaction) kaydeder ve veritabanı hatalarını, arayüzde doğrudan
/// gösterilebilecek Türkçe iş kuralı istisnalarına çevirir. Böylece üst katmanlar Npgsql ya da
/// EF Core türlerini hiç tanımak zorunda kalmaz.
/// </summary>
/// <remarks>
/// Kaydetme başarısız olursa bağlamdaki değişiklikler geri alınmaz; iş katmanı her işlemi
/// kendi kapsamında (scope) yürüttüğü için hatalı bağlam bir sonraki işlemde kullanılmaz.
/// </remarks>
public sealed class UnitOfWork(RestoranDbContext baglam) : IUnitOfWork
{
    /// <summary>Kısıt adı → kullanıcıya gösterilecek mesaj.</summary>
    private static readonly IReadOnlyDictionary<string, string> KisitMesajlari = new Dictionary<string, string>
    {
        [SiparisYapilandirmasi.MasadaTekAcikSiparisIndeksi] = "Bu masada zaten açık bir sipariş var.",
        [RezervasyonYapilandirmasi.CakismaKisiti] = "Bu masa seçilen saatlerde başka bir rezervasyona ayrılmış.",
        [VeritabaniNesneleri.OdemeToplamiKisiti] = "Ödemelerin toplamı sipariş tutarını aşamaz.",
        [VeritabaniNesneleri.IslemGunluguDegistirilemez] = "İşlem günlüğü kayıtları değiştirilemez ve silinemez.",
        ["ux_masalar_no"] = "Bu numarada başka bir masa var.",
        ["ux_personeller_kullanici_adi"] = "Bu kullanıcı adı başka bir personel tarafından kullanılıyor.",
        ["ux_musteriler_telefon"] = "Bu telefon numarasıyla kayıtlı başka bir müşteri var.",
        ["ux_urunler_ad"] = "Bu adda başka bir ürün var.",
        ["ux_kategoriler_ad"] = "Bu adda başka bir kategori var.",
        ["ux_malzemeler_ad"] = "Bu adda başka bir malzeme var.",
        ["ux_tedarikciler_ad"] = "Bu adda başka bir tedarikçi var.",
        ["ux_bolgeler_ad"] = "Bu adda başka bir bölge var.",
        ["ux_alerjenler_ad"] = "Bu adda başka bir alerjen var.",
        ["ux_receteler_urun_malzeme"] = "Bu malzeme ürünün reçetesinde zaten var.",
    };

    public async Task<int> KaydetAsync(CancellationToken iptal = default)
    {
        try
        {
            return await baglam.SaveChangesAsync(iptal);
        }
        catch (DbUpdateConcurrencyException hata)
        {
            throw new EszamanliDegisiklikIstisnasi(hata);
        }
        catch (DbUpdateException hata) when (hata.InnerException is PostgresException pg)
        {
            throw new VeriButunluguIstisnasi(MesajBul(pg), pg.ConstraintName, hata);
        }
        catch (PostgresException pg)
        {
            // Ertelenmiş (deferred) tetikleyiciler işlem onaylanırken (commit) çalışır;
            // bu aşamadaki hatalar EF Core tarafından sarmalanmadan gelir.
            throw new VeriButunluguIstisnasi(MesajBul(pg), pg.ConstraintName, pg);
        }
    }

    private static string MesajBul(PostgresException hata)
    {
        if (hata.ConstraintName is { } kisit && KisitMesajlari.TryGetValue(kisit, out var mesaj))
        {
            return mesaj;
        }

        return hata.SqlState switch
        {
            PostgresErrorCodes.UniqueViolation => "Aynı bilgilerle başka bir kayıt zaten var.",
            PostgresErrorCodes.ForeignKeyViolation => "Kayıt başka kayıtlarda kullanıldığı için bu işlem yapılamaz.",
            PostgresErrorCodes.CheckViolation => "Girilen değerler veritabanı kurallarına uymuyor.",
            PostgresErrorCodes.ExclusionViolation => "Kayıt, mevcut bir kayıtla çakışıyor.",
            _ => "Kayıt sırasında beklenmeyen bir veritabanı hatası oluştu.",
        };
    }
}
